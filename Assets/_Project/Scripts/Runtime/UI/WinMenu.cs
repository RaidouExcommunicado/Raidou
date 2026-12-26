using Raidou.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Raidou.UI
{
    /// <summary>Button handlers for the win screen.</summary>
    public class WinMenu : MonoBehaviour
    {
        public void ReturnToMainMenu()
        {
            SceneManager.LoadScene(SceneNames.MainMenu);
        }
    }
}
