using Raidou.Core;
using Raidou.Enemies;
using UnityEngine;

namespace Raidou.Interaction
{
    /// <summary>A floor plate that stays down while someone stands on it: the player or a creature. Thrown objects are too light.</summary>
    public class PressurePlate : MonoBehaviour
    {
        private const float SenseHeight = 0.8f;

        private static readonly Collider[] Found = new Collider[32];

        [Tooltip("Width and depth of the plate in units.")]
        [SerializeField] private Vector2 size = new Vector2(8f, 8f);
        [Tooltip("The part that sinks.")]
        [SerializeField] private Transform top;
        [SerializeField] private float sinkDepth = 0.22f;
        [SerializeField] private float sinkSpeed = 2.5f;
        [Tooltip("Lights up while the plate is down.")]
        [SerializeField] private Light lamp;
        [SerializeField] private AudioClip downSound;
        [SerializeField] private AudioClip upSound;

        private Vector3 raisedPosition;
        private float lampIntensity;
        private float sunk;

        public bool IsPressed { get; private set; }

        private void Awake()
        {
            raisedPosition = top.localPosition;
            lampIntensity = lamp.intensity;
            lamp.intensity = 0f;
        }

        private void Update()
        {
            bool isPressed = HasWeight();
            if (isPressed != IsPressed)
            {
                IsPressed = isPressed;
                Sound.Play(isPressed ? downSound : upSound, transform.position);
            }

            sunk = Mathf.MoveTowards(sunk, IsPressed ? sinkDepth : 0f, sinkSpeed * Time.deltaTime);
            top.localPosition = raisedPosition + Vector3.down * sunk;
            lamp.intensity = lampIntensity * sunk / sinkDepth;
        }

        private bool HasWeight()
        {
            Vector3 center = transform.position + Vector3.up * SenseHeight;
            Vector3 halfSize = new Vector3(size.x * 0.5f, SenseHeight * 0.5f, size.y * 0.5f);
            int count = Physics.OverlapBoxNonAlloc(center, halfSize, Found, transform.rotation, ~0, QueryTriggerInteraction.Collide);
            for (int i = 0; i < count; i++)
            {
                if (Found[i].CompareTag(GameTags.Player) || Found[i].TryGetComponent(out Creature _))
                {
                    return true;
                }
            }

            return false;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan;
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawWireCube(Vector3.zero, new Vector3(size.x, 0.1f, size.y));
        }
    }
}
