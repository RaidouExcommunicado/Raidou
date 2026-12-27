using System;
using UnityEngine;

namespace Raidou.Player
{
    /// <summary>Stretches an arm out to a point on top of the animation, for example to hold somebody's hand.</summary>
    [DefaultExecutionOrder(-5)] // After the animator and AimPose, before hair and cloth.
    public class ArmReach : MonoBehaviour
    {
        [Serializable]
        private class Arm
        {
            public Transform Upper;
            public Transform Fore;
            public Transform Hand;

            [NonSerialized] public Vector3 Goal;
            [NonSerialized] public float Weight;
            [NonSerialized] public bool IsWanted;
        }

        [SerializeField] private Arm left;
        [SerializeField] private Arm right;
        [Tooltip("How quickly an arm stretches out and drops again.")]
        [SerializeField] private float speed = 6f;

        /// <summary>Call every frame while the hand should stay at this point.</summary>
        public void Reach(bool isRight, Vector3 goal)
        {
            Arm arm = isRight ? right : left;
            arm.Goal = goal;
            arm.IsWanted = true;
        }

        public Vector3 Shoulder(bool isRight)
        {
            return (isRight ? right : left).Upper.position;
        }

        private void LateUpdate()
        {
            Stretch(left);
            Stretch(right);
        }

        private void Stretch(Arm arm)
        {
            arm.Weight = Mathf.MoveTowards(arm.Weight, arm.IsWanted ? 1f : 0f, speed * Time.deltaTime);
            arm.IsWanted = false;
            if (arm.Weight > 0f)
            {
                Vector3 goal = Vector3.Lerp(arm.Hand.position, arm.Goal, Mathf.SmoothStep(0f, 1f, arm.Weight));
                ArmSolver.Reach(arm.Upper, arm.Fore, arm.Hand, goal);
            }
        }
    }
}
