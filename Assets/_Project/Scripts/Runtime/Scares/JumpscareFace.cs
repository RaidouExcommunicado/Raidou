using Raidou.Enemies;
using UnityEngine;

namespace Raidou.Scares
{
    /// <summary>Marks the face an enemy shoves at the camera when it catches the player.</summary>
    public class JumpscareFace : MonoBehaviour
    {
        [Tooltip("The middle of the face. The face looks along the enemy's own forward axis.")]
        [SerializeField] private Transform face;
        [Tooltip("Height of the face in units, used to fill the screen with it.")]
        [SerializeField] private float size = 3f;
        [SerializeField] private AudioClip scream;
        [Tooltip("Optional. Its jaw opens wide during the scare.")]
        [SerializeField] private CreatureRig rig;
        [Tooltip("Whether it reaches for the camera. Turn off when its hands would hide the face.")]
        [SerializeField] private bool reachesOut = true;

        public Vector3 Center => face.position;
        public float Size => size;
        public AudioClip Scream => scream;
        public CreatureRig Rig => rig;
        public bool ReachesOut => reachesOut;
    }
}
