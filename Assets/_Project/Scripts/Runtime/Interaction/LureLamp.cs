using System.Collections.Generic;
using Raidou.Core;
using UnityEngine;

namespace Raidou.Interaction
{
    /// <summary>A lamp that can be switched on to draw a Lamplighter away. It is dark for good once drained.</summary>
    public class LureLamp : MonoBehaviour
    {
        private static readonly List<LureLamp> Lamps = new List<LureLamp>();

        [SerializeField] private Light lamp;
        [Tooltip("Shown only while the lamp is lit.")]
        [SerializeField] private GameObject glow;
        [SerializeField] private AudioClip breakSound;

        private bool isBroken;

        public static IReadOnlyList<LureLamp> All => Lamps;
        public bool IsLit => lamp.enabled;

        private void Awake()
        {
            SetLit(false);
        }

        private void OnEnable()
        {
            Lamps.Add(this);
        }

        private void OnDisable()
        {
            Lamps.Remove(this);
        }

        public void TurnOn()
        {
            if (!isBroken)
            {
                SetLit(true);
            }
        }

        public void Break()
        {
            isBroken = true;
            SetLit(false);
            Sound.Play(breakSound, transform.position);
        }

        private void SetLit(bool lit)
        {
            lamp.enabled = lit;
            glow.SetActive(lit);
        }
    }
}
