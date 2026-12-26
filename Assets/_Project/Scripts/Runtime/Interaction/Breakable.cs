using Raidou.Core;
using Raidou.Player;
using Raidou.Visuals;
using UnityEngine;
using UnityEngine.Events;

namespace Raidou.Interaction
{
    /// <summary>Something only a huge enemy can smash, such as a barricade. Each hit knocks part of it loose.</summary>
    public class Breakable : MonoBehaviour
    {
        private const float PieceLifetime = 7f;

        [Tooltip("How many hits it takes.")]
        [SerializeField] private int hits = 1;
        [Tooltip("What blocks the way until it breaks.")]
        [SerializeField] private Collider blocker;
        [Tooltip("Loose parts that fly off, in the order they go.")]
        [SerializeField] private Rigidbody[] pieces;
        [SerializeField] private float pieceSpeed = 26f;
        [SerializeField] private AudioClip sound;
        [SerializeField] private UnityEvent onBroken;

        private int hitsTaken;
        private int piecesGone;

        public bool IsBroken => hitsTaken >= hits;

        /// <summary>Knocks pieces off in the given direction. Returns true if this hit broke it.</summary>
        public bool Hit(Vector3 direction)
        {
            if (IsBroken)
            {
                return false;
            }

            hitsTaken++;
            Sound.Play(sound, transform.position);
            CameraShake.Shake(0.8f);

            int keep = IsBroken ? 0 : pieces.Length - pieces.Length * hitsTaken / hits;
            while (piecesGone < pieces.Length - keep)
            {
                Loosen(pieces[piecesGone++], direction);
            }

            if (IsBroken)
            {
                blocker.enabled = false;
                onBroken.Invoke();
            }

            return IsBroken;
        }

        /// <summary>Removes it without any show, for a level that starts after it was broken.</summary>
        public void RemoveSilently()
        {
            hitsTaken = hits;
            blocker.enabled = false;
            foreach (Rigidbody piece in pieces)
            {
                piece.gameObject.SetActive(false);
            }
        }

        private void Loosen(Rigidbody piece, Vector3 direction)
        {
            Collider player = FindFirstObjectByType<PlayerController>().GetComponent<Collider>();
            if (piece.TryGetComponent(out Collider shape))
            {
                Physics.IgnoreCollision(shape, player); // Debris must never trip the player.
                Physics.IgnoreCollision(shape, blocker);
                shape.enabled = true;
            }

            piece.gameObject.layer = 0; // Debris is neither a wall nor a floor to anyone.
            piece.isKinematic = false;
            piece.linearVelocity = (direction + Random.insideUnitSphere * 0.7f + Vector3.up * 0.35f) * (pieceSpeed * Random.Range(0.5f, 1f));
            piece.angularVelocity = Random.insideUnitSphere * 9f;
            Destroy(piece.gameObject, PieceLifetime);
        }
    }
}
