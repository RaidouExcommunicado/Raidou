using Raidou.Companions;
using Raidou.Items;
using UnityEngine;
using UnityEngine.Events;

namespace Raidou.Core
{
    /// <summary>Remembers how far the player got, so that retrying continues from here instead of from the start of the level.</summary>
    [DefaultExecutionOrder(-200)]
    [RequireComponent(typeof(Collider))]
    public class Checkpoint : MonoBehaviour
    {
        private const int None = -1;

        private static string savedScene;
        private static int savedOrder = None;

        [Tooltip("Later checkpoints need a higher number. Going back past an earlier one does not lose progress.")]
        [SerializeField] private int order;
        [Tooltip("Runs when the level starts from this checkpoint, for example to put a chase back in progress.")]
        [SerializeField] private UnityEvent onRestored;

        /// <summary>The level to load when the player tries again.</summary>
        public static string SceneToRetry => savedScene ?? SceneNames.Level1;

        private bool IsSaved => savedScene == gameObject.scene.name && savedOrder == order;

        /// <summary>Forgets all progress, for a new game.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Clear()
        {
            savedScene = null;
            savedOrder = None;
            Inventory.ClearSaved();
            CompanionBond.Clear();
        }

        private void Awake()
        {
            // Runs before the player's own Awake, which stores this as the first safe position.
            if (IsSaved)
            {
                GameObject player = GameObject.FindGameObjectWithTag(GameTags.Player);
                CharacterController controller = player.GetComponent<CharacterController>();
                controller.enabled = false;
                player.transform.SetPositionAndRotation(transform.position, transform.rotation);
                controller.enabled = true;
            }
        }

        private void Start()
        {
            if (IsSaved)
            {
                onRestored.Invoke();
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            bool isProgress = savedScene != gameObject.scene.name || order > savedOrder;
            if (isProgress && other.CompareTag(GameTags.Player))
            {
                savedScene = gameObject.scene.name;
                savedOrder = order;
                other.GetComponent<Inventory>().Save();
            }
        }
    }
}
