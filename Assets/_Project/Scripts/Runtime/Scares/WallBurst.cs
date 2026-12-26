using System.Collections;
using Raidou.Interaction;
using UnityEngine;

namespace Raidou.Scares
{
    /// <summary>Blows a wall to pieces from behind, together with a scare that comes through it.</summary>
    public class WallBurst : MonoBehaviour
    {
        [SerializeField] private Breakable wall;
        [SerializeField] private float delay = 0.05f;

        public void Burst()
        {
            StartCoroutine(BurstAfterDelay());
        }

        private IEnumerator BurstAfterDelay()
        {
            yield return new WaitForSeconds(delay);
            wall.Hit(transform.TransformDirection(Vector3.back));
        }
    }
}
