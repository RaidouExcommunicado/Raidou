using UnityEngine;
using UnityEngine.Serialization;

namespace Raidou.Enemies
{
    /// <summary>Moves this object through a loop of waypoints at a constant speed.</summary>
    public class WaypointMover : MonoBehaviour
    {
        [FormerlySerializedAs("pos")]
        [SerializeField] private Transform[] waypoints;
        [SerializeField] private float speed;

        private int waypointIndex;

        private void Update()
        {
            Vector3 destination = waypoints[waypointIndex].position;

            if (transform.position == destination)
            {
                waypointIndex = (waypointIndex + 1) % waypoints.Length;
            }
            else
            {
                transform.position = Vector3.MoveTowards(transform.position, destination, speed * Time.deltaTime);
            }
        }
    }
}
