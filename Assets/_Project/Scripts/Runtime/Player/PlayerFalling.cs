using System.Collections;
using Raidou.Core;
using Raidou.Interaction;
using Raidou.UI;
using Raidou.Visuals;
using UnityEngine;

namespace Raidou.Player
{
    /// <summary>
    /// What a fall does. A long drop knocks the player down for a moment and is loud enough for enemies to hear.
    /// A deadly one, or a drop into nothing, goes black and puts them back where they last stood safely.
    /// </summary>
    public class PlayerFalling : MonoBehaviour
    {
        private const float FadeOutTime = 0.2f;
        private const float FadeInTime = 0.7f;
        private const float LandingDust = 1.4f;

        [Tooltip("Falling further than this knocks the player down.")]
        [SerializeField] private float hurtHeight = 17f;
        [Tooltip("Falling further than this is deadly.")]
        [SerializeField] private float deadlyHeight = 42f;
        [Tooltip("How long the player lies on the floor, in seconds.")]
        [SerializeField] private float downTime = 1f;
        [Tooltip("How far enemies hear a hard landing.")]
        [SerializeField] private float noiseRadius = 70f;
        [SerializeField] private float blackTime = 0.9f;
        [SerializeField] private AudioClip hurtSound;
        [SerializeField] private AudioClip deadlySound;
        [Tooltip("Optional. Without one the player is put back at once.")]
        [SerializeField] private ScreenFader fader;

        private PlayerController player;
        private float highestPoint;
        private float downLeft;
        private bool isFalling;

        /// <summary>True while the screen is black and the player is being put back.</summary>
        public bool IsBlackedOut { get; private set; }
        /// <summary>True while the player stands or walks, or holds on to something.</summary>
        public bool IsSteady => !isFalling && !IsDown && !IsBlackedOut;
        /// <summary>True while the player lies on the floor.</summary>
        public bool IsDown => downLeft > 0f;

        private void Awake()
        {
            player = GetComponent<PlayerController>();
        }

        /// <summary>Watches falls and landings for this frame. Returns true while the player cannot do anything.</summary>
        public bool Tick()
        {
            if (IsBlackedOut)
            {
                return true;
            }

            downLeft -= Time.deltaTime;
            if (player.IsGrounded || player.IsHoldingOn)
            {
                if (isFalling && player.IsGrounded)
                {
                    Land(highestPoint - transform.position.y);
                }

                isFalling = false;
            }
            else
            {
                highestPoint = isFalling ? Mathf.Max(highestPoint, transform.position.y) : transform.position.y;
                isFalling = true;
            }

            return IsDown || IsBlackedOut;
        }

        /// <summary>Goes black and wakes up where the player last stood safely.</summary>
        public void BlackOut()
        {
            if (!IsBlackedOut)
            {
                StartCoroutine(PassOut());
            }
        }

        private void Land(float height)
        {
            if (height < hurtHeight || (player.Ground != null && player.Ground.TryGetComponent(out SoftGround _)))
            {
                return;
            }

            CameraShake.Shake(0.5f);
            DustPuffs.Kick(transform.position, LandingDust);
            if (height > deadlyHeight)
            {
                Sound.Play(deadlySound, transform.position);
                BlackOut();
                return;
            }

            Sound.Play(hurtSound, transform.position);
            Noise.Make(transform.position, noiseRadius);
            downLeft = downTime;
        }

        private IEnumerator PassOut()
        {
            IsBlackedOut = true;
            if (fader != null)
            {
                fader.FadeOut(FadeOutTime);
                yield return new WaitForSeconds(FadeOutTime);
            }

            player.ReturnToSafety();
            if (fader != null)
            {
                yield return new WaitForSeconds(blackTime);
                fader.FadeIn(FadeInTime);
            }

            isFalling = false;
            IsBlackedOut = false;
        }
    }
}
