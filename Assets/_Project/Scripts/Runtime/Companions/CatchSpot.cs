using System.Collections;
using Raidou.Player;
using UnityEngine;

namespace Raidou.Companions
{
    /// <summary>
    /// The far side of a gap that is too wide for the player. The companion jumps first, kneels here and catches the player.
    /// Its blue arrow points back across the gap.
    /// </summary>
    public class CatchSpot : HelpSpot
    {
        private const float HandHeight = 3.1f;
        private const float HangHeight = 3.1f;
        private const float RaisedHands = 3.2f;
        private const float EdgeGap = 1.45f;
        private const float StandGap = 1.7f;
        private const float DangleTime = 0.4f;
        private const float JumpHeight = 6f;
        private const float ShuffleSpeed = 6f;
        private const float ShuffleDistance = 2.5f;
        private const float RunSpeed = 15f;

        [Tooltip("Where the companion jumps off, on the near side.")]
        [SerializeField] private Transform takeoff;
        [Tooltip("How far the edge is in front of this spot.")]
        [SerializeField] private float edgeAhead = 1.1f;
        [Tooltip("How far from their hands they can still catch the player's.")]
        [SerializeField] private float catchRadius = 4f;
        [Tooltip("How far to each side they move along the edge to stay opposite the player.")]
        [SerializeField] private float width = 6f;

        private Vector3 Edge => transform.position + transform.forward * edgeAhead;

        protected override bool IsWanted(Companion companion)
        {
            return base.IsWanted(companion) && !IsAcross(companion);
        }

        public override IEnumerator Help(Companion companion)
        {
            PlayerTeamwork player = companion.Teamwork;
            Vector3 aside = transform.right * SideOf(player.transform.position);
            yield return companion.GoTo(takeoff.position + aside, RunSpeed);
            yield return companion.LeapTo(transform.position + aside, JumpHeight);
            companion.Look.Answer();

            while (!IsAcross(companion))
            {
                if (HasLeft(companion))
                {
                    yield break;
                }

                Explain(companion);
                yield return StayOpposite(companion);
                companion.Look.LookAt(player.transform.position + Vector3.up * 2f, 0.2f);
                Vector3 hands = companion.transform.position + transform.forward * (edgeAhead + 0.8f);
                Vector3 reaching = player.transform.position + Vector3.up * HandHeight;
                bool isFlying = !player.IsBusy && !companion.Player.IsGrounded && !companion.Player.IsHanging && !companion.Player.IsDown;
                bool isOverGap = Vector3.Dot(player.transform.position - Edge, transform.forward) > 0f;
                if (isFlying && isOverGap && Vector3.Distance(reaching, hands) < catchRadius)
                {
                    yield return Catch(companion, player);
                }
            }

            IsDone = true;
        }

        private IEnumerator Catch(Companion companion, PlayerTeamwork player)
        {
            Vector3 kneel = companion.transform.position;
            Vector3 edge = kneel + transform.forward * edgeAhead;
            Vector3 hang = edge + transform.forward * EdgeGap + Vector3.down * HangHeight;
            Vector3 stand = edge - transform.forward * StandGap + transform.right * 2.4f + Vector3.up * 0.12f;
            player.BeCaught(hang, stand, DangleTime);
            companion.Look.Strain();
            Vector3 reach = kneel + transform.forward * 1.5f + Vector3.up * 0.6f;
            while (player.IsBusy)
            {
                companion.StandFacing(transform.forward, BodyPose.Reach);
                if (player.Pose == BodyPose.Hang)
                {
                    Vector3 grip = Vector3.Lerp(player.transform.position + Vector3.up * RaisedHands, reach, 0.5f);
                    companion.Look.ReachFor(grip);
                    player.ReachFor(grip);
                }

                yield return null;
            }

            companion.Player.Halt();
        }

        /// <summary>Moves along the edge with the player, so the jump does not have to be aimed.</summary>
        private IEnumerator StayOpposite(Companion companion)
        {
            Vector3 place = transform.position + transform.right * SideOf(companion.Player.transform.position);
            Vector3 position = companion.transform.position;
            if (companion.Player.IsGrounded && Vector3.Distance(position, place) > ShuffleDistance)
            {
                yield return companion.GoTo(place, RunSpeed);
                yield break;
            }

            companion.transform.position = Vector3.MoveTowards(position, place, ShuffleSpeed * Time.deltaTime);
            companion.StandFacing(transform.forward, BodyPose.Reach);
            yield return null;
        }

        /// <summary>How far to the side of this spot a place is, no further than the edge reaches.</summary>
        private float SideOf(Vector3 position)
        {
            return Mathf.Clamp(Vector3.Dot(position - transform.position, transform.right), -width, width);
        }

        private bool IsAcross(Companion companion)
        {
            Vector3 gap = companion.Player.transform.position - Edge;
            return companion.Player.IsGrounded && Vector3.Dot(gap, transform.forward) < 0f && Mathf.Abs(gap.y) < HangHeight;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(Edge + transform.forward * 0.8f, catchRadius);
            Gizmos.DrawLine(Edge - transform.right * width, Edge + transform.right * width);
            if (takeoff != null)
            {
                Gizmos.DrawLine(takeoff.position, transform.position);
            }
        }
    }
}
