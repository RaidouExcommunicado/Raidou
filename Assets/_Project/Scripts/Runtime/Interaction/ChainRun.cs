using UnityEngine;

namespace Raidou.Interaction
{
    /// <summary>The chain between a pulley and what hangs on it. Links that would be past the pulley are hidden, so it seems to wind up.</summary>
    public class ChainRun : MonoBehaviour
    {
        [Tooltip("The links, from the bottom up. They move with whatever hangs on the chain.")]
        [SerializeField] private Renderer[] links;
        [Tooltip("The world height of the pulley.")]
        [SerializeField] private float pulleyHeight;

        private void LateUpdate()
        {
            foreach (Renderer link in links)
            {
                bool isBelow = link.transform.position.y < pulleyHeight;
                if (link.enabled != isBelow)
                {
                    link.enabled = isBelow;
                }
            }
        }
    }
}
