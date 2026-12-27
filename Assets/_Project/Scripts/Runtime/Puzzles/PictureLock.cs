using System.Collections;
using Raidou.Core;
using Raidou.Interaction;
using Raidou.Visuals;
using UnityEngine;

namespace Raidou.Puzzles
{
    /// <summary>
    /// Picture drums that have to show the right pictures in the right order when the handle is pulled.
    /// A wrong try says only that it is wrong and turns every drum back, so trying them all takes far longer than reading the clues.
    /// </summary>
    public class PictureLock : Puzzle
    {
        private const float MistakeTime = 25f;

        [Header("Lock")]
        [SerializeField] private PictureDrum[] drums;
        [SerializeField] private int[] solution;
        [SerializeField] private PullHandle tryHandle;

        [Header("Wrong try")]
        [SerializeField] private AudioClip wrongSound;
        [Tooltip("Something outside hears it and answers.")]
        [SerializeField] private AudioClip answerSound;
        [SerializeField] private Transform answerFrom;
        [SerializeField] private float answerDelay = 1.1f;
        [SerializeField] private float shake = 0.25f;

        private bool isBusy;

        protected override void Awake()
        {
            base.Awake();
            tryHandle.Pulled += Try;
        }

        private void Try()
        {
            if (IsSolved || isBusy)
            {
                return;
            }

            if (IsRight())
            {
                SetDrums(false);
                Solve();
            }
            else
            {
                StartCoroutine(Refuse());
            }
        }

        private bool IsRight()
        {
            for (int i = 0; i < drums.Length; i++)
            {
                if (drums[i].Picture != solution[i])
                {
                    return false;
                }
            }

            return true;
        }

        private IEnumerator Refuse()
        {
            isBusy = true;
            SetDrums(false);
            CountMistake(MistakeTime);
            Sound.Play(wrongSound, transform.position);
            foreach (PictureDrum drum in drums)
            {
                drum.ReturnToStart();
            }

            yield return new WaitForSeconds(answerDelay);
            Sound.Play(answerSound, answerFrom.position);
            CameraShake.Shake(shake);
            yield return new WaitUntil(() => System.Array.TrueForAll(drums, d => d.IsStill));
            SetDrums(true);
            isBusy = false;
        }

        private void SetDrums(bool canTurn)
        {
            foreach (PictureDrum drum in drums)
            {
                drum.CanTurn = canTurn;
            }
        }
    }
}
