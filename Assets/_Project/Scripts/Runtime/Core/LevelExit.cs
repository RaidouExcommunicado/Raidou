using Raidou.Items;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Raidou.Core
{
    /// <summary>Loads the next scene when the player enters this trigger.</summary>
    public class LevelExit : MonoBehaviour
    {
        [Tooltip("Scene to load. It must be in the build's scene list.")]
        [SerializeField] private string nextScene = SceneNames.Level2;

        private void OnTriggerEnter(Collider other)
        {
            if (other.CompareTag(GameTags.Player))
            {
                other.GetComponent<Inventory>().Save();
                SceneManager.LoadScene(nextScene);
            }
        }
    }
}
