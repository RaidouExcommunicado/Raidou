using System.Collections.Generic;
using Raidou.Interaction;
using Raidou.Player;
using UnityEngine;

namespace Raidou.Companions
{
    /// <summary>
    /// Remembers the way the player went, including jumps, climbs and swings, so that somebody else can take it too.
    /// A jump only counts once the player has landed safely, so nobody follows them into a hole.
    /// </summary>
    public class PlayerTrail
    {
        private const float WalkSpacing = 0.8f;
        private const float AirSpacing = 1f / 40f;
        private const float MinClimbStep = 0.04f;
        private const float SettleTime = 0.12f;
        private const float LoopDistance = 1f;
        private const int MaxSteps = 4000;
        private const int StepsToForget = 1000;

        private readonly List<TrailStep> steps = new List<TrailStep>();
        private readonly PlayerController player;
        private readonly PlayerClimbing climbing;
        private readonly PlayerSwinging swinging;
        private readonly PlayerFalling falling;
        private readonly PlayerTeamwork teamwork;

        private float landedAt;

        public PlayerTrail(PlayerController player)
        {
            this.player = player;
            climbing = player.GetComponent<PlayerClimbing>();
            swinging = player.GetComponent<PlayerSwinging>();
            falling = player.GetComponent<PlayerFalling>();
            teamwork = player.GetComponent<PlayerTeamwork>();
        }

        /// <summary>How many steps are safe to take. Later ones are not finished yet.</summary>
        public int End { get; private set; }

        public TrailStep this[int index] => steps[index];

        /// <summary>Starts over from where the player is now.</summary>
        public void Restart()
        {
            steps.Clear();
            End = 0;
            Add(Travel.Walk);
            End = 1;
        }

        /// <summary>Notes where the player is this frame. Returns how many old steps were forgotten to save space.</summary>
        public int Record()
        {
            Travel kind = CurrentKind();
            bool isOnFoot = kind == Travel.Walk || kind == Travel.Sneak;
            if (!isOnFoot || !falling.IsSteady)
            {
                landedAt = Time.time;
            }

            if (IsNew(kind))
            {
                Add(kind);
            }

            if (isOnFoot && Time.time > landedAt + SettleTime && End < steps.Count)
            {
                Finish();
            }

            return ForgetOldSteps();
        }

        /// <summary>The player was put back somewhere. Forgets everything after the last time they were there.</summary>
        public void CutBack(Vector3 position)
        {
            int last = End - 1;
            while (last > 0 && (steps[last].Position - position).sqrMagnitude > WalkSpacing * WalkSpacing * 9f)
            {
                last--;
            }

            steps.RemoveRange(last + 1, steps.Count - last - 1);
            End = steps.Count;
        }

        /// <summary>How far it is from a place along the trail to its end, counted up to a limit.</summary>
        public float DistanceToEnd(Vector3 from, int next, float limit)
        {
            float distance = 0f;
            for (int i = next; i < End && distance < limit; i++)
            {
                Vector3 place = steps[i].Position;
                distance += Vector3.Distance(from, place);
                from = place;
            }

            return distance;
        }

        /// <summary>True if the way leads on to a floor that can be trusted.</summary>
        public bool HasSteadyGround(int from)
        {
            for (int i = from; i < End; i++)
            {
                if (steps[i].IsOnFoot && steps[i].IsSteady)
                {
                    return true;
                }
            }

            return false;
        }

        private Travel CurrentKind()
        {
            if (swinging.IsActive)
            {
                return Travel.Swing;
            }

            if (climbing.IsActive)
            {
                return climbing.IsHanging ? Travel.Hang : Travel.Climb;
            }

            if (!player.IsGrounded && !teamwork.IsWorking)
            {
                return Travel.Air;
            }

            return player.IsCrouching || player.IsSliding ? Travel.Sneak : Travel.Walk;
        }

        private bool IsNew(Travel kind)
        {
            if (steps.Count == 0 || steps[steps.Count - 1].Kind != kind)
            {
                return true;
            }

            TrailStep last = steps[steps.Count - 1];
            float distance = Vector3.Distance(last.Position, player.transform.position);
            switch (kind)
            {
                case Travel.Walk:
                case Travel.Sneak:
                    return distance > WalkSpacing;
                case Travel.Climb:
                case Travel.Hang:
                    return Time.time > last.Time + AirSpacing && distance > MinClimbStep;
                default:
                    return Time.time > last.Time + AirSpacing;
            }
        }

        private void Add(Travel kind)
        {
            Collider ground = player.Ground;
            var step = new TrailStep
            {
                Kind = kind,
                Time = Time.time,
                Facing = player.transform.eulerAngles.y,
                Rope = swinging.Rope,
                NeedsHand = teamwork.IsBusy && !teamwork.IsWorking,
                IsSteady = ground == null || ground.GetComponentInParent<LooseBoard>() == null
            };
            step.SetPlace(player.transform.position, ground != null ? ground.GetComponentInParent<Platform>() : null);
            steps.Add(step);
        }

        /// <summary>The player stands safely, so what they did since the last time can be copied, without the detours.</summary>
        private void Finish()
        {
            DropLoops(End);
            DropHops(Mathf.Max(End, 1));
            End = steps.Count;
        }

        /// <summary>Someone who hangs on a rope for a while passes the same place again and again. Only the last time matters.</summary>
        private void DropLoops(int from)
        {
            for (int i = from; i < steps.Count - 1; i++)
            {
                if (steps[i].Kind != Travel.Swing)
                {
                    continue;
                }

                Vector3 way = steps[i + 1].Position - steps[i].Position;
                for (int j = steps.Count - 2; j > i + 1; j--)
                {
                    bool isSamePlace = steps[j].Rope == steps[i].Rope && Vector3.Distance(steps[j].Position, steps[i].Position) < LoopDistance;
                    if (isSamePlace && Vector3.Dot(steps[j + 1].Position - steps[j].Position, way) > 0f)
                    {
                        CutOut(i + 1, j - i);
                        break;
                    }
                }
            }
        }

        /// <summary>A hop across ground that can be walked is no reason to jump.</summary>
        private void DropHops(int from)
        {
            int landing = steps.Count - 1;
            for (int i = from; i < landing; i++)
            {
                if (steps[i].Kind != Travel.Air && !steps[i].IsOnFoot)
                {
                    return;
                }
            }

            int takeoff = from - 1;
            if (landing > from && !steps[from].NeedsHand && Footing.CanWalk(steps[takeoff].Position, steps[landing].Position))
            {
                steps.RemoveRange(from, landing - from);
            }
        }

        /// <summary>Takes out steps and closes the gap in time.</summary>
        private void CutOut(int start, int count)
        {
            float saved = steps[start + count - 1].Time - steps[start - 1].Time;
            steps.RemoveRange(start, count);
            for (int i = start; i < steps.Count; i++)
            {
                TrailStep step = steps[i];
                step.Time -= saved;
                steps[i] = step;
            }
        }

        private int ForgetOldSteps()
        {
            if (steps.Count < MaxSteps || End < StepsToForget)
            {
                return 0;
            }

            steps.RemoveRange(0, StepsToForget);
            End -= StepsToForget;
            return StepsToForget;
        }
    }
}
