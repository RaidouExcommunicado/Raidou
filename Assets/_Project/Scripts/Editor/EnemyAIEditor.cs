using Raidou.Enemies;
using UnityEditor;

namespace Raidou.Editor
{
    [CustomEditor(typeof(EnemyAI))]
    public class EnemyAIEditor : UnityEditor.Editor
    {
        private void OnSceneGUI()
        {
            EnemyAI enemy = (EnemyAI)target;
            FieldOfViewHandles.Draw(enemy.transform, enemy.Radius, enemy.Angle, enemy.CanSeePlayer ? enemy.Player : null);
        }
    }
}
