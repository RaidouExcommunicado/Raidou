using Raidou.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Raidou.UI
{
    /// <summary>Button handlers for the game over screen.</summary>
    public class GameOverMenu : MonoBehaviour
    {
        public void Retry()
        {
            SceneManager.LoadScene(Checkpoint.SceneToRetry);
        }

        public void Quit()
        {
            Application.Quit();
        }
    }
}
