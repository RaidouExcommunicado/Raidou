using System.Collections;
using Raidou.Core;
using UnityEngine;

namespace Raidou.Puzzles
{
    /// <summary>
    /// Water is poured from one tank into another until the first is empty or the second is full.
    /// The lock opens when one tank holds exactly the right amount. No water is ever lost, so there is no dead end.
    /// </summary>
    public class WaterTanks : Puzzle
    {
        [Header("Tanks")]
        [SerializeField] private WaterTank[] tanks;
        [SerializeField] private WaterTank goalTank;
        [SerializeField] private int goalAmount = 4;

        [Header("Sound")]
        [SerializeField] private AudioClip pourSound;
        [Tooltip("When nothing can flow: the first tank is empty or the second is full.")]
        [SerializeField] private AudioClip drySound;

        private WaterTank source;
        private bool isPouring;

        protected override void Awake()
        {
            base.Awake();
            foreach (WaterTank tank in tanks)
            {
                tank.Tap.Pulled += () => Use(tank);
            }
        }

        private void Use(WaterTank tank)
        {
            if (IsSolved || isPouring)
            {
                return;
            }

            if (source == null)
            {
                Choose(tank);
            }
            else if (tank == source)
            {
                CloseTaps();
            }
            else
            {
                StartCoroutine(Pour(source, tank));
            }
        }

        private void Choose(WaterTank tank)
        {
            if (tank.Amount == 0)
            {
                Sound.Play(drySound, tank.transform.position);
                return;
            }

            source = tank;
            tank.SetOpen(true);
        }

        private IEnumerator Pour(WaterTank from, WaterTank to)
        {
            isPouring = true;
            to.SetOpen(true);
            int units = Mathf.Min(from.Amount, to.Room);
            Sound.Play(units > 0 ? pourSound : drySound, to.transform.position);
            from.Add(-units);
            to.Add(units);
            yield return new WaitForSeconds(0.3f);
            yield return new WaitUntil(() => from.IsStill && to.IsStill);

            CloseTaps();
            isPouring = false;
            if (goalTank.Amount == goalAmount)
            {
                Solve();
            }
        }

        private void CloseTaps()
        {
            source = null;
            foreach (WaterTank tank in tanks)
            {
                tank.SetOpen(false);
            }
        }
    }
}
