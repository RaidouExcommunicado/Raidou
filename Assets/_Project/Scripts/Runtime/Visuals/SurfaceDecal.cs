using UnityEngine;

namespace Raidou.Visuals
{
    /// <summary>
    /// A blood stain that wraps around the surfaces in front of it.
    /// Point its blue arrow into the surface, then press "Stick To Surface" in the Inspector.
    /// </summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class SurfaceDecal : MonoBehaviour
    {
        public enum BloodPattern { Splatter, Spray, Pool, Drips, TwoHands, DragMark, Specks, ManyHands }

        private const int Columns = 4;
        private const int Rows = 2;

        [SerializeField] private BloodPattern pattern;
        [Tooltip("Width, height and reach of the stain.")]
        [SerializeField] private Vector3 size = new Vector3(8f, 8f, 3f);
        [Tooltip("0 is bright and wet, 1 is brown and dull.")]
        [Range(0f, 1f)]
        [SerializeField] private float dryness = 0.35f;

        public Vector3 Size => size;
        public float Dryness => dryness;

        /// <summary>The part of the blood texture that holds this pattern.</summary>
        public Rect TextureArea
        {
            get
            {
                int index = (int)pattern;
                int row = Rows - 1 - index / Columns;
                return new Rect((index % Columns) / (float)Columns, row / (float)Rows, 1f / Columns, 1f / Rows);
            }
        }

        public void Configure(BloodPattern newPattern, Vector3 newSize, float newDryness)
        {
            pattern = newPattern;
            size = newSize;
            dryness = newDryness;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.8f, 0.1f, 0.1f);
            Gizmos.matrix = Matrix4x4.TRS(transform.position, transform.rotation, Vector3.one);
            Gizmos.DrawWireCube(Vector3.zero, size);
            Gizmos.DrawRay(Vector3.zero, Vector3.forward * size.z);
        }
    }
}
