using System.Collections;
using Raidou.Player;
using UnityEngine;

namespace Raidou.Companions
{
    /// <summary>
    /// The foot of a ledge that is too high for one. The companion folds their hands into a step and lifts the player up.
    /// From the edge, the player can then pull the companion up. Its blue arrow points away from the wall.
    /// </summary>
    public class BoostSpot : HelpSpot
    {
        private const float LiftReach = 4.2f;
        private const float HangHeight = 3.1f;
        private const float KneelGap = 0.9f;
        private const float RaisedHands = 3.2f;
        private const float EdgeGap = 1.45f;
        private const float StandGap = 1.5f;
        private const float Clearance = 0.12f;
        private const float EdgeReach = 6f;
        private const float DropHeight = 3f;
        private const float PullTime = 0.75f;
        private const float DangleTime = 0.3f;

        [Tooltip("The edge above, with its blue arrow pointing away from the drop.")]
        [SerializeField] private Transform edge;
        [Tooltip("Where the companion's hands are while they offer a step, seen from this spot.")]
        [SerializeField] private Vector3 handStep = new Vector3(0f, 1.25f, 1.1f);
        [SerializeField] private float liftTime = 0.55f;
        [Tooltip("Shown when the player is up and the companion is not.")]
        [SerializeField] private string pullUpMessage;
        [Tooltip("The companion finds another way once the player is this far from the edge.")]
        [SerializeField] private float leaveDistance = 30f;

        private bool isPullExplained;

        public override IEnumerator Help(Companion companion)
        {
            PlayerTeamwork player = companion.Teamwork;
            yield return companion.GoTo(transform.position, 14f);
            while (!player.AsksForHelp || Vector3.Distance(player.transform.position, transform.position) > LiftReach)
            {
                if (HasLeft(companion))
                {
                    yield break;
                }

                Explain(companion);
                companion.StandFacing(transform.forward, BodyPose.OfferStep);
                yield return null;
            }

            yield return Lift(companion, player);
            yield return WaitBelow(companion, player);
        }

        private IEnumerator Lift(Companion companion, PlayerTeamwork player)
        {
            Vector3 hang = edge.position - edge.forward * EdgeGap + Vector3.down * HangHeight;
            Vector3 stand = edge.position + edge.forward * StandGap + Vector3.up * Clearance;
            player.RideUp(transform.TransformPoint(handStep), hang, stand, liftTime);
            companion.Look.Strain();
            while (player.IsBusy)
            {
                bool hasSteppedIn = player.Pose != BodyPose.Crouch;
                companion.StandFacing(transform.forward, hasSteppedIn ? BodyPose.Lift : BodyPose.OfferStep);
                yield return null;
            }
        }

        /// <summary>Looks up and waits for a hand.</summary>
        private IEnumerator WaitBelow(Companion companion, PlayerTeamwork player)
        {
            while (true)
            {
                Vector3 gap = player.transform.position - edge.position;
                if (gap.y < -DropHeight && companion.Player.IsGrounded)
                {
                    yield break; // Back down again, so the player may need another lift.
                }

                if (gap.magnitude > leaveDistance)
                {
                    yield break;
                }

                if (!isPullExplained && !string.IsNullOrEmpty(pullUpMessage))
                {
                    isPullExplained = true;
                    player.GetComponent<Items.Inventory>().Notify(pullUpMessage);
                }

                companion.StandFacing(-transform.forward, BodyPose.ReachUp);
                companion.Look.LookAt(player.transform.position + Vector3.up * 2f, 0.2f);
                if (player.AsksForHelp && gap.magnitude < EdgeReach)
                {
                    break;
                }

                yield return null;
            }

            yield return PullUp(companion, player);
        }

        private IEnumerator PullUp(Companion companion, PlayerTeamwork player)
        {
            Vector3 kneel = edge.position + edge.forward * KneelGap;
            Vector3 reach = edge.position - edge.forward * 0.5f + Vector3.up * 0.6f;
            Vector3 hang = edge.position - edge.forward * EdgeGap + Vector3.down * HangHeight;
            Vector3 stand = edge.position + edge.forward * StandGap + edge.right * 2.4f;
            player.KneelAt(kneel, -edge.forward);
            companion.Look.Strain();
            yield return companion.ScrambleTo(hang, edge.forward);

            float total = DangleTime + PullTime;
            for (float time = 0f; time < total; time += Time.deltaTime)
            {
                float progress = Mathf.Clamp01((time - DangleTime) / PullTime);
                Vector3 position = Vector3.Lerp(hang, stand, Mathf.SmoothStep(0f, 1f, (progress - 0.5f) * 2f));
                position.y = Mathf.Lerp(hang.y, stand.y, Mathf.SmoothStep(0f, 1f, progress / 0.7f));
                companion.transform.position = position;
                companion.StandFacing(edge.forward, progress < 0.6f ? BodyPose.Hang : BodyPose.Climb);

                Vector3 hands = Vector3.Lerp(position + Vector3.up * RaisedHands, reach, 0.5f);
                companion.Look.ReachFor(hands);
                player.ReachFor(hands);
                yield return null;
            }

            companion.transform.position = stand;
            player.Release();
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(transform.TransformPoint(handStep), 0.4f);
            if (edge != null)
            {
                Gizmos.DrawLine(transform.position, edge.position);
                Gizmos.DrawWireSphere(edge.position, 0.4f);
            }
        }
    }
}
