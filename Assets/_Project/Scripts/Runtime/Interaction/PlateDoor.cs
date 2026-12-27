using Raidou.Core;
using UnityEngine;

namespace Raidou.Interaction
{
    /// <summary>Holds a door open while its pressure plates are down and a little longer. It never comes down on the player.</summary>
    [RequireComponent(typeof(SlidingDoor))]
    public class PlateDoor : MonoBehaviour
    {
        [SerializeField] private PressurePlate[] plates;
        [Tooltip("Off: any one plate opens the door. On: all of them have to be down at the same moment.")]
        [SerializeField] private bool needsAll;
        [Tooltip("How long the door stays open after the plates came up, in seconds.")]
        [SerializeField] private float extraTime = 0.4f;
        [Tooltip("How far around the door counts as standing in the doorway.")]
        [SerializeField] private float doorwayMargin = 1.4f;

        private SlidingDoor door;
        private Transform player;
        private Bounds doorway;
        private float closeAt;
        private bool isOpen;

        private void Awake()
        {
            door = GetComponent<SlidingDoor>();
            player = GameObject.FindGameObjectWithTag(GameTags.Player).transform;
            doorway = GetComponentInChildren<Collider>().bounds;
            doorway.Expand(doorwayMargin * 2f);
        }

        private void Update()
        {
            if (ArePlatesDown())
            {
                closeAt = Time.time + extraTime;
                if (!isOpen)
                {
                    isOpen = true;
                    door.Open();
                }
            }
            else if (isOpen && Time.time >= closeAt && !doorway.Contains(player.position))
            {
                isOpen = false;
                door.Close();
            }
        }

        /// <summary>Shuts for good, for example when the player has gone through.</summary>
        public void Lock()
        {
            isOpen = false;
            enabled = false;
            door.Close();
        }

        /// <summary>Something tears it open. It never closes again.</summary>
        public void BreakOpen()
        {
            enabled = false;
            door.Open();
        }

        private bool ArePlatesDown()
        {
            int down = 0;
            foreach (PressurePlate plate in plates)
            {
                down += plate.IsPressed ? 1 : 0;
            }

            return down >= (needsAll ? plates.Length : 1);
        }
    }
}
