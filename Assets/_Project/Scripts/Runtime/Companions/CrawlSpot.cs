using System.Collections;
using Raidou.Core;
using Raidou.Player;
using UnityEngine;
using UnityEngine.Events;

namespace Raidou.Companions
{
    /// <summary>
    /// A hole that only the smaller of the two fits through. The companion waits next to it until the player calls,
    /// crawls through and works something on the other side.
    /// </summary>
    public class CrawlSpot : HelpSpot
    {
        private const float CrawlSpeed = 7f;
        private const float WorkTime = 0.7f;

        [Tooltip("The way through: the first point is in front of the hole, the last one is where the companion works.")]
        [SerializeField] private Transform[] way;
        [Tooltip("What the companion works on the other side.")]
        [SerializeField] private Transform handle;
        [Tooltip("How long the companion waits for a call before going anyway, in seconds.")]
        [SerializeField] private float longestWait = 14f;
        [SerializeField] private AudioClip crawlSound;
        [Tooltip("What the companion does over there, for example opening a door.")]
        [SerializeField] private UnityEvent onWorked;

        public override IEnumerator Help(Companion companion)
        {
            PlayerTeamwork player = companion.Teamwork;
            Transform entrance = way[0];
            float noticedAt = Time.time; // A call on the way there counts as well.
            yield return companion.GoTo(entrance.position, 12f);

            float waited = 0f;
            while (player.LastCall < noticedAt && waited < longestWait)
            {
                if (HasLeft(companion))
                {
                    yield break;
                }

                Explain(companion);
                waited += Time.deltaTime;
                Vector3 hole = way[1].position + Vector3.up;
                companion.StandFacing(Vector3.Lerp(hole, player.transform.position, 0.45f) - companion.transform.position, BodyPose.Move);
                companion.Look.PointAt(hole, 0.2f);
                yield return null;
            }

            IsDone = true;
            Sound.Play(crawlSound, entrance.position);
            for (int i = 1; i < way.Length; i++)
            {
                yield return companion.CrawlTo(way[i].position, CrawlSpeed);
            }

            for (float time = 0f; time < WorkTime; time += Time.deltaTime)
            {
                companion.StandFacing(handle.position - companion.transform.position, BodyPose.Move);
                yield return null;
            }

            companion.Look.Use();
            yield return new WaitForSeconds(WorkTime * 0.5f);
            onWorked.Invoke();
            yield return new WaitForSeconds(WorkTime);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.green;
            for (int i = 1; way != null && i < way.Length; i++)
            {
                Gizmos.DrawLine(way[i - 1].position, way[i].position);
            }
        }
    }
}
