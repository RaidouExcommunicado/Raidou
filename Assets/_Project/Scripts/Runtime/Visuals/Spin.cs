using UnityEngine;

namespace Raidou.Visuals
{
    /// <summary>Turns an object steadily around one of its own axes, such as a fan.</summary>
    public class Spin : MonoBehaviour
    {
        [SerializeField] private Vector3 axis = Vector3.forward;
        [Tooltip("Degrees per second.")]
        [SerializeField] private float speed = 90f;

        private void Update()
        {
            transform.Rotate(axis, speed * Time.deltaTime, Space.Self);
        }
    }
}
