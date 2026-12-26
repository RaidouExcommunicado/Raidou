using Raidou.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Raidou.UI
{
    /// <summary>Button handlers for the main menu and the story screen.</summary>
    public class MainMenu : MonoBehaviour
    {
        public void PlayGame()
        {
            SceneManager.LoadScene(SceneNames.Story);
        }

        public void StartGame()
        {
            Checkpoint.Clear();
            SceneManager.LoadScene(SceneNames.Level1);
        }
    }
}
