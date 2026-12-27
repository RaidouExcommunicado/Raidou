using Raidou.Core;
using UnityEngine;

namespace Raidou.Visuals
{
    /// <summary>What the camera follows in a tall room: it goes all the way up with the player, but only a little sideways, so both walls stay in view.</summary>
    [DefaultExecutionOrder(200)] // After the player has moved.
    public class CameraGuide : MonoBehaviour
    {
        [Tooltip("How much of the player's way to the side it follows, from 0 to 1.")]
        [Range(0f, 1f)]
        [SerializeField] private float sideways = 0.3f;
        [Tooltip("How far above the feet it looks.")]
        [SerializeField] private float above = 6f;
        [SerializeField] private float lowest = 10f;
        [SerializeField] private float highest = 1000f;

        private Transform player;
        private Vector3 middle;

        private void Awake()
        {
            middle = transform.position;
            player = GameObject.FindGameObjectWithTag(GameTags.Player).transform;
            Follow();
        }

        private void LateUpdate()
        {
            Follow();
        }

        private void Follow()
        {
            float side = (player.position.x - middle.x) * sideways;
            float height = Mathf.Clamp(player.position.y + above, lowest, highest);
            transform.position = new Vector3(middle.x + side, height, middle.z);
        }
    }
}
