using Raidou.Enemies;
using UnityEditor;

namespace Raidou.Editor
{
    [CustomEditor(typeof(SpotlightDetector))]
    public class SpotlightDetectorEditor : UnityEditor.Editor
    {
        private void OnSceneGUI()
        {
            SpotlightDetector spotlight = (SpotlightDetector)target;
            FieldOfViewHandles.Draw(spotlight.transform, spotlight.Radius, spotlight.Angle, spotlight.CanSeePlayer ? spotlight.Player : null);
        }
    }
}
