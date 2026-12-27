using Raidou.Core;
using UnityEngine;

namespace Raidou.Puzzles
{
    /// <summary>
    /// A big scale that opens a lock when both sides weigh the same. The needle moves one mark for every unit of difference,
    /// so the player can read how far off they are. Standing on a pan is far too heavy to help.
    /// </summary>
    public class BalanceScale : Puzzle
    {
        private const float StandingHeight = 1.5f;
        private const float StillTilt = 0.35f;

        [Header("Scale")]
        [SerializeField] private Transform beam;
        [SerializeField] private Transform needle;
        [SerializeField] private ScalePan leftPan;
        [SerializeField] private ScalePan rightPan;
        [SerializeField] private ScaleWeight[] weights;
        [SerializeField] private float armLength = 9f;
        [SerializeField] private float playerWeight = 17f;
        [Tooltip("How long it has to stay level, in seconds.")]
        [SerializeField] private float levelTime = 1.2f;

        [Header("Movement")]
        [Tooltip("Degrees the beam tilts for each unit of difference.")]
        [SerializeField] private float tiltPerUnit = 1f;
        [SerializeField] private float maxTilt = 10f;
        [Tooltip("Degrees the needle turns for each unit of difference.")]
        [SerializeField] private float needlePerUnit = 6f;
        [SerializeField] private float stiffness = 26f;
        [SerializeField] private float damping = 3.4f;

        [Header("Sound")]
        [SerializeField] private AudioClip weightSound;
        [SerializeField] private AudioClip creakSound;

        private Quaternion beamRest;
        private Quaternion needleRest;
        private float tilt;
        private float tiltSpeed;
        private float lastDifference;
        private float timeLevel;

        /// <summary>How much heavier the right side is.</summary>
        public float Difference { get; private set; }

        protected override void Awake()
        {
            base.Awake();
            beamRest = beam.localRotation;
            needleRest = needle.localRotation;
            lastDifference = Difference = rightPan.FixedWeight - leftPan.FixedWeight;
            tilt = TargetTilt;
        }

        private float TargetTilt => Mathf.Clamp(Difference * tiltPerUnit, -maxTilt, maxTilt);

        private void Start()
        {
            Place();
        }

        protected override void Update()
        {
            base.Update();
            if (!IsSolved)
            {
                CatchWeights();
                Weigh();
            }

            tiltSpeed += ((TargetTilt - tilt) * stiffness - tiltSpeed * damping) * Time.deltaTime;
            tilt += tiltSpeed * Time.deltaTime;
            Place();

            if (IsSolved)
            {
                return;
            }

            bool isLevel = Mathf.Approximately(Difference, 0f) && Mathf.Abs(tilt) < StillTilt;
            timeLevel = isLevel ? timeLevel + Time.deltaTime : 0f;
            if (timeLevel >= levelTime)
            {
                foreach (ScaleWeight weight in weights)
                {
                    weight.Lock();
                }

                Solve();
            }
        }

        private void CatchWeights()
        {
            foreach (ScaleWeight weight in weights)
            {
                if (!weight.IsLoose)
                {
                    continue;
                }

                Vector3 position = weight.transform.position;
                ScalePan pan = leftPan.Reaches(position) ? leftPan : rightPan.Reaches(position) ? rightPan : null;
                Transform seat = pan != null ? pan.FindSeat(position, weights) : null;
                if (seat != null)
                {
                    weight.SitOn(seat);
                    Sound.Play(weightSound, seat.position);
                }
            }
        }

        private void Weigh()
        {
            Difference = LoadOf(rightPan) - LoadOf(leftPan);
            if (!Mathf.Approximately(Difference, lastDifference))
            {
                lastDifference = Difference;
                Sound.Play(creakSound, transform.position);
            }
        }

        private float LoadOf(ScalePan pan)
        {
            float load = pan.FixedWeight;
            foreach (ScaleWeight weight in weights)
            {
                if (pan.Holds(weight))
                {
                    load += weight.Weight;
                }
            }

            Vector3 feet = Player.position;
            bool isPlayerOnIt = pan.Reaches(feet) && feet.y - pan.transform.position.y < StandingHeight && feet.y > pan.transform.position.y - 0.2f;
            return isPlayerOnIt ? load + playerWeight : load;
        }

        /// <summary>The heavier side goes down.</summary>
        private void Place()
        {
            beam.localRotation = beamRest * Quaternion.Euler(0f, 0f, -tilt);
            needle.localRotation = needleRest * Quaternion.Euler(0f, 0f, -tilt / tiltPerUnit * needlePerUnit);
            float drop = Mathf.Sin(tilt * Mathf.Deg2Rad) * armLength;
            leftPan.SetHeight(drop);
            rightPan.SetHeight(-drop);
        }
    }
}
