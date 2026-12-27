using UnityEngine;

namespace Raidou.Player
{
    /// <summary>Bends an arm so that the hand ends up at a point.</summary>
    public static class ArmSolver
    {
        private const float MaxStretch = 0.995f;

        /// <summary>Moves the hand to the goal, or as far toward it as the arm reaches. The elbow bends down.</summary>
        public static void Reach(Transform upperArm, Transform foreArm, Transform hand, Vector3 goal)
        {
            float upperLength = Vector3.Distance(upperArm.position, foreArm.position);
            float lowerLength = Vector3.Distance(foreArm.position, hand.position);
            Vector3 toGoal = Vector3.ClampMagnitude(goal - upperArm.position, (upperLength + lowerLength) * MaxStretch);
            goal = upperArm.position + toGoal;

            float distance = Mathf.Max(toGoal.magnitude, 0.01f);
            float along = (distance * distance + upperLength * upperLength - lowerLength * lowerLength) / (2f * distance);
            float below = Mathf.Sqrt(Mathf.Max(0f, upperLength * upperLength - along * along));
            Vector3 down = Vector3.ProjectOnPlane(Vector3.down, toGoal).normalized;

            Swing(upperArm, foreArm, upperArm.position + toGoal / distance * along + down * below);
            Swing(foreArm, hand, goal);
        }

        /// <summary>Turns a bone so that its end comes to lie in the direction of the goal.</summary>
        private static void Swing(Transform bone, Transform end, Vector3 goal)
        {
            bone.rotation = Quaternion.FromToRotation(end.position - bone.position, goal - bone.position) * bone.rotation;
        }
    }
}
