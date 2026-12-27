using System.Collections;
using Raidou.Player;
using UnityEngine;

namespace Raidou.Companions
{
    /// <summary>
    /// Something that needs more weight than the companion has, for example a plate in the floor. They try it once,
    /// so the player knows that this one takes another idea.
    /// </summary>
    public class TooLightSpot : HelpSpot
    {
        private const int Hops = 3;
        private const float HopHeight = 1.6f;
        private const float PauseTime = 0.25f;
        private const float ShrugTime = 1.2f;

        public override IEnumerator Help(Companion companion)
        {
            yield return companion.GoTo(transform.position, 13f);
            for (int i = 0; i < Hops; i++)
            {
                yield return companion.LeapTo(transform.position, HopHeight);
                yield return new WaitForSeconds(PauseTime);
            }

            Explain(companion);
            companion.Look.Answer();
            for (float time = 0f; time < ShrugTime; time += Time.deltaTime)
            {
                Vector3 eyes = companion.Player.transform.position + Vector3.up * 3.5f;
                companion.StandFacing(eyes - companion.transform.position, BodyPose.Move);
                companion.Look.LookAt(eyes, 0.2f);
                yield return null;
            }

            IsDone = true;
        }
    }
}
