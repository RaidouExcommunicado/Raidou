using UnityEditor;
using UnityEngine;

namespace Raidou.Editor
{
    /// <summary>Draws a vision cone in the Scene view.</summary>
    internal static class FieldOfViewHandles
    {
        public static void Draw(Transform viewer, float radius, float angle, Transform visibleTarget)
        {
            Vector3 position = viewer.position;
            float yaw = viewer.eulerAngles.y;

            Handles.color = Color.white;
            Handles.DrawWireArc(position, Vector3.up, Vector3.forward, 360f, radius);

            Handles.color = Color.yellow;
            Handles.DrawLine(position, position + DirectionFromAngle(yaw - angle / 2f) * radius);
            Handles.DrawLine(position, position + DirectionFromAngle(yaw + angle / 2f) * radius);

            if (visibleTarget != null)
            {
                Handles.color = Color.green;
                Handles.DrawLine(position, visibleTarget.position);
            }
        }

        private static Vector3 DirectionFromAngle(float degrees)
        {
            float radians = degrees * Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(radians), 0f, Mathf.Cos(radians));
        }
    }
}
