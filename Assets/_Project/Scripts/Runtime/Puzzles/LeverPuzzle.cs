using System.Collections;
using Raidou.Core;
using Raidou.Interaction;
using UnityEngine;
using UnityEngine.Serialization;

namespace Raidou.Puzzles
{
    /// <summary>
    /// Every lever has to be down except one. Pulling that one springs them all back up, so pulling everything never works.
    /// </summary>
    public class LeverPuzzle : Puzzle
    {
        private const float MistakeTime = 20f;

        [Header("Levers")]
        [FormerlySerializedAs("leverSys")]
        [SerializeField] private Lever[] levers;
        [Tooltip("The lever that has to stay up.")]
        [SerializeField] private Lever forbidden;
        [Tooltip("The levers do nothing until Unlock is called.")]
        [SerializeField] private bool startsLocked;
        [SerializeField] private float springBackDelay = 0.5f;
        [SerializeField] private AudioClip wrongSound;

        private bool isSpringingBack;

        private void Start()
        {
            SetLevers(!startsLocked);
        }

        protected override void Update()
        {
            base.Update();
            if (IsSolved || isSpringingBack)
            {
                return;
            }

            if (forbidden.IsPulled)
            {
                StartCoroutine(SpringBack());
            }
            else if (AreOthersDown())
            {
                SetLevers(false);
                Solve();
            }
        }

        public void Unlock()
        {
            SetLevers(true);
        }

        private IEnumerator SpringBack()
        {
            isSpringingBack = true;
            SetLevers(false);
            CountMistake(MistakeTime);
            yield return new WaitForSeconds(springBackDelay);

            Sound.Play(wrongSound, transform.position);
            foreach (Lever lever in levers)
            {
                lever.SpringBack();
            }

            yield return new WaitForSeconds(springBackDelay);
            SetLevers(true);
            isSpringingBack = false;
        }

        private bool AreOthersDown()
        {
            foreach (Lever lever in levers)
            {
                if (lever != forbidden && !lever.IsPulled)
                {
                    return false;
                }
            }

            return true;
        }

        private void SetLevers(bool canBePulled)
        {
            foreach (Lever lever in levers)
            {
                lever.CanBePulled = canBePulled;
            }
        }
    }
}
