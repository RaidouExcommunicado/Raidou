using System.Collections.Generic;
using UnityEngine;

namespace Raidou.Visuals
{
    /// <summary>Lets hair and cloth lag behind, swing and flutter. Each chain runs from a root bone down its first children.</summary>
    [DefaultExecutionOrder(50)]
    public class SpringBones : MonoBehaviour
    {
        private const float LongestStep = 1f / 30f;
        private const float TeleportDistance = 4f;

        [Tooltip("First bone of each chain. The last bone of a chain only marks its end.")]
        [SerializeField] private Transform[] roots;
        [Tooltip("How quickly the bones return to their rest pose. Higher is stiffer.")]
        [SerializeField] private float stiffness = 6f;
        [Tooltip("How quickly the swinging dies down.")]
        [SerializeField] private float drag = 3f;
        [SerializeField] private float gravity = 12f;
        [SerializeField] private float wind = 7f;

        [Header("Body")]
        [Tooltip("The chains stay outside a ball around this bone.")]
        [SerializeField] private Transform body;
        [SerializeField] private float bodyRadius = 0.5f;

        private readonly List<Joint> joints = new List<Joint>();

        private void Awake()
        {
            foreach (Transform root in roots)
            {
                for (Transform bone = root; bone.childCount > 0; bone = bone.GetChild(0))
                {
                    joints.Add(new Joint(bone));
                }
            }
        }

        private void OnEnable()
        {
            foreach (Joint joint in joints)
            {
                joint.Reset();
            }
        }

        // After the animator, so the chains follow the final pose.
        private void LateUpdate()
        {
            float step = Mathf.Min(Time.deltaTime, LongestStep);
            if (step <= 0f)
            {
                return;
            }

            Vector3 push = Vector3.down * gravity + Gust() * wind;
            foreach (Joint joint in joints)
            {
                Move(joint, push, step);
            }
        }

        private void Move(Joint joint, Vector3 push, float step)
        {
            joint.Bone.localRotation = joint.RestRotation;
            Vector3 start = joint.Bone.position;
            Vector3 restTip = joint.Bone.TransformPoint(joint.TipOffset);
            float length = Vector3.Distance(start, restTip);

            if ((joint.Tip - restTip).sqrMagnitude > TeleportDistance * TeleportDistance)
            {
                joint.Reset();
            }

            joint.Velocity = joint.Velocity * Mathf.Exp(-drag * step) + push * step;
            Vector3 tip = Vector3.Lerp(joint.Tip + joint.Velocity * step, restTip, 1f - Mathf.Exp(-stiffness * step));
            tip = KeepOutsideBody(tip);
            tip = start + (tip - start).normalized * length;

            joint.Velocity = (tip - joint.Tip) / step;
            joint.Tip = tip;
            joint.Bone.rotation = Quaternion.FromToRotation(restTip - start, tip - start) * joint.Bone.rotation;
        }

        private Vector3 KeepOutsideBody(Vector3 point)
        {
            if (body == null)
            {
                return point;
            }

            Vector3 outward = point - body.position;
            return outward.sqrMagnitude < bodyRadius * bodyRadius ? body.position + outward.normalized * bodyRadius : point;
        }

        private static Vector3 Gust()
        {
            float time = Time.time;
            float strength = Mathf.PerlinNoise(time * 0.7f, 0.3f);
            return new Vector3(Mathf.PerlinNoise(time * 0.9f, 7f) - 0.4f, 0f, Mathf.PerlinNoise(3f, time * 0.8f) - 0.5f) * strength * 2f;
        }

        private sealed class Joint
        {
            public readonly Transform Bone;
            public readonly Quaternion RestRotation;
            public readonly Vector3 TipOffset;
            public Vector3 Tip;
            public Vector3 Velocity;

            public Joint(Transform bone)
            {
                Bone = bone;
                RestRotation = bone.localRotation;
                TipOffset = bone.GetChild(0).localPosition;
                Reset();
            }

            public void Reset()
            {
                Tip = Bone.TransformPoint(TipOffset);
                Velocity = Vector3.zero;
            }
        }
    }
}
