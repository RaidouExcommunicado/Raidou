using Raidou.Core;
using UnityEngine;

namespace Raidou.Puzzles
{
    /// <summary>
    /// A tray and a basket on the same chain: whichever is heavier goes down and pulls the other one up.
    /// The basket has to outweigh the player while they stand on the tray. If the tray goes up without them,
    /// the basket tips out its load at the bottom, and everything can be tried again.
    /// </summary>
    [DefaultExecutionOrder(-60)] // Before the platforms that carry the player.
    public class SackLift : Puzzle
    {
        private const float StandingHeight = 1.5f;
        private const float MistakeSeconds = 20f;
        private const float StillSpeed = 0.05f;

        [Header("Lift")]
        [SerializeField] private ScalePan tray;
        [SerializeField] private ScalePan basket;
        [SerializeField] private ScaleWeight[] sacks;
        [SerializeField] private float playerWeight = 17f;
        [Tooltip("How far the tray goes up and the basket goes down.")]
        [SerializeField] private float travel = 22f;
        [SerializeField] private float maxSpeed = 6.5f;
        [SerializeField] private float acceleration = 7f;
        [Tooltip("The wheels the chain runs over. They turn as it moves.")]
        [SerializeField] private Transform[] wheels;
        [SerializeField] private float wheelRadius = 1.6f;
        [Tooltip("How long the basket stays at the bottom before it tips out, in seconds.")]
        [SerializeField] private float tipTime = 1.5f;

        [Header("Sound")]
        [SerializeField] private AudioClip sackSound;
        [SerializeField] private AudioClip moveSound;
        [SerializeField] private AudioClip stopSound;

        private float height;
        private float speed;
        private float timeAtTop;
        private bool wasMoving;

        /// <summary>How far up the tray is, from 0 to 1.</summary>
        public float Height => height / travel;

        protected override void Update()
        {
            base.Update();
            CatchSacks();
            Move();

            bool isPlayerOnTray = IsPlayerOn(tray);
            bool isAtTop = height >= travel;
            if (isAtTop && isPlayerOnTray && !IsSolved)
            {
                Solve();
            }

            timeAtTop = isAtTop && !isPlayerOnTray ? timeAtTop + Time.deltaTime : 0f;
            if (timeAtTop > tipTime)
            {
                TipOut();
            }
        }

        private void Move()
        {
            float difference = LoadOf(basket) - LoadOf(tray);
            float wanted = Mathf.Approximately(difference, 0f) ? 0f : Mathf.Sign(difference) * maxSpeed;
            speed = Mathf.MoveTowards(speed, wanted, acceleration * Time.deltaTime);
            float next = Mathf.Clamp(height + speed * Time.deltaTime, 0f, travel);
            if (Mathf.Approximately(next, height))
            {
                speed = 0f;
            }

            height = next;
            tray.SetHeight(height);
            basket.SetHeight(-height);
            foreach (Transform wheel in wheels)
            {
                wheel.localRotation = Quaternion.Euler(0f, 0f, -height / wheelRadius * Mathf.Rad2Deg);
            }

            PlaySounds();
        }

        private void PlaySounds()
        {
            bool isMoving = Mathf.Abs(speed) > StillSpeed;
            if (isMoving != wasMoving)
            {
                Sound.Play(isMoving ? moveSound : stopSound, transform.position);
            }

            wasMoving = isMoving;
        }

        private void CatchSacks()
        {
            foreach (ScaleWeight sack in sacks)
            {
                if (!sack.IsLoose)
                {
                    continue;
                }

                Vector3 position = sack.transform.position;
                ScalePan side = basket.Reaches(position) ? basket : null;
                if (side == null && !sack.WasJustThrown && tray.Reaches(position))
                {
                    side = tray; // One that was just thrown is on its way out of here.
                }

                Transform seat = side != null ? side.FindSeat(position, sacks) : null;
                if (seat != null)
                {
                    sack.SitOn(seat);
                    Sound.Play(sackSound, seat.position);
                }
            }
        }

        private void TipOut()
        {
            timeAtTop = 0f;
            foreach (ScaleWeight sack in sacks)
            {
                if (basket.Holds(sack) || tray.Holds(sack))
                {
                    sack.ReturnHome();
                }
            }

            CountMistake(MistakeSeconds);
            Sound.Play(sackSound, basket.transform.position);
        }

        private float LoadOf(ScalePan side)
        {
            float load = side.FixedWeight;
            foreach (ScaleWeight sack in sacks)
            {
                if (side.Holds(sack))
                {
                    load += sack.Weight;
                }
            }

            if (!IsPlayerOn(side))
            {
                return load;
            }

            load += playerWeight;
            foreach (ScaleWeight sack in sacks)
            {
                if (sack.IsCarried)
                {
                    load += sack.Weight;
                }
            }

            return load;
        }

        private bool IsPlayerOn(ScalePan side)
        {
            Vector3 feet = Player.position;
            float above = feet.y - side.transform.position.y;
            return side.Reaches(feet) && above < StandingHeight && above > -0.3f;
        }
    }
}
