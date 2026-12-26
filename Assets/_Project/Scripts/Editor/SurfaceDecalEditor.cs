using System.Collections.Generic;
using System.Linq;
using Raidou.Visuals;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Raidou.Editor
{
    /// <summary>Adds the "Stick To Surface" button, which cuts the stain out of the geometry it touches.</summary>
    [CustomEditor(typeof(SurfaceDecal)), CanEditMultipleObjects]
    public class SurfaceDecalEditor : UnityEditor.Editor
    {
        private const float MinFacing = 0.25f;
        private const float LiftFromSurface = 0.02f;

        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();

            if (GUILayout.Button("Stick To Surface"))
            {
                foreach (SurfaceDecal decal in targets.Cast<SurfaceDecal>())
                {
                    Rebuild(decal);
                    EditorSceneManager.MarkSceneDirty(decal.gameObject.scene);
                }
            }
        }

        private struct Corner
        {
            public Vector3 Position;
            public Vector3 Normal;

            public static Corner Between(Corner from, Corner to, float amount)
            {
                return new Corner
                {
                    Position = Vector3.Lerp(from.Position, to.Position, amount),
                    Normal = Vector3.Lerp(from.Normal, to.Normal, amount)
                };
            }
        }

        /// <summary>Rebuilds the stain's mesh. Returns the number of triangles, or 0 if it touches nothing.</summary>
        public static int Rebuild(SurfaceDecal decal)
        {
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();
            var known = new Dictionary<(Vector3Int, Vector3Int), int>();

            decal.transform.localScale = Vector3.one;
            foreach (MeshFilter surface in FindSurfaces(decal))
            {
                AddSurface(decal, surface, vertices, normals, uvs, triangles, known);
            }

            var mesh = new Mesh { name = "Decal" };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetTangents(Enumerable.Repeat(new Vector4(1f, 0f, 0f, -1f), vertices.Count).ToList());
            mesh.SetUVs(0, uvs);
            mesh.SetColors(Enumerable.Repeat((Color32)new Color(decal.Dryness, 0f, 0f), vertices.Count).ToList());
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            decal.GetComponent<MeshFilter>().sharedMesh = mesh;
            return triangles.Count / 3;
        }

        private static IEnumerable<MeshFilter> FindSurfaces(SurfaceDecal decal)
        {
            Vector3 half = decal.Size * 0.5f;
            var area = new Bounds(decal.transform.position, Vector3.zero);
            for (int corner = 0; corner < 8; corner++)
            {
                var sign = new Vector3((corner & 1) * 2 - 1, (corner & 2) - 1, (corner >> 2) * 2 - 1);
                area.Encapsulate(decal.transform.TransformPoint(Vector3.Scale(half, sign)));
            }

            // Moving objects are left out, because the stain would stay behind.
            return decal.gameObject.scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<MeshRenderer>())
                .Where(renderer => renderer.enabled && renderer.bounds.Intersects(area))
                .Where(renderer => renderer.GetComponent<SurfaceDecal>() == null && renderer.GetComponentInParent<Rigidbody>() == null)
                .Where(renderer => renderer.GetComponentInParent<Animator>() == null && renderer.GetComponentInParent<Sway>() == null)
                .Select(renderer => renderer.GetComponent<MeshFilter>())
                .Where(filter => filter != null && filter.sharedMesh != null);
        }

        private static void AddSurface(SurfaceDecal decal, MeshFilter surface, List<Vector3> vertices, List<Vector3> normals, List<Vector2> uvs, List<int> triangles, Dictionary<(Vector3Int, Vector3Int), int> known)
        {
            Matrix4x4 toDecal = decal.transform.worldToLocalMatrix * surface.transform.localToWorldMatrix;
            bool isMirrored = toDecal.determinant < 0f;
            Vector3[] points = surface.sharedMesh.vertices.Select(toDecal.MultiplyPoint3x4).ToArray();
            Matrix4x4 normalToDecal = toDecal.inverse.transpose;
            Vector3[] directions = surface.sharedMesh.normals.Select(n => normalToDecal.MultiplyVector(n).normalized).ToArray();
            int[] indices = surface.sharedMesh.triangles;
            Vector3 half = decal.Size * 0.5f;
            Rect area = decal.TextureArea;

            for (int i = 0; i < indices.Length; i += 3)
            {
                int[] corners = { indices[i], indices[i + (isMirrored ? 2 : 1)], indices[i + (isMirrored ? 1 : 2)] };
                Vector3 facing = Vector3.Cross(points[corners[1]] - points[corners[0]], points[corners[2]] - points[corners[0]]).normalized;
                if (facing.z > -MinFacing)
                {
                    continue;
                }

                List<Corner> polygon = ClipToBox(corners.Select(c => new Corner { Position = points[c], Normal = directions[c] }).ToList(), half);
                var placed = new List<int>();
                foreach (Corner corner in polygon)
                {
                    Vector3 point = corner.Position;
                    Vector3 normal = corner.Normal.normalized;
                    var key = (Vector3Int.RoundToInt(point * 200f), Vector3Int.RoundToInt(normal * 50f));
                    if (!known.TryGetValue(key, out int index))
                    {
                        index = vertices.Count;
                        known.Add(key, index);
                        vertices.Add(point + normal * LiftFromSurface);
                        normals.Add(normal);
                        uvs.Add(area.min + Vector2.Scale(area.size, new Vector2(point.x / decal.Size.x + 0.5f, point.y / decal.Size.y + 0.5f)));
                    }

                    placed.Add(index);
                }

                for (int corner = 2; corner < polygon.Count; corner++)
                {
                    triangles.Add(placed[0]);
                    triangles.Add(placed[corner - 1]);
                    triangles.Add(placed[corner]);
                }
            }
        }

        private static List<Corner> ClipToBox(List<Corner> polygon, Vector3 half)
        {
            for (int axis = 0; axis < 3; axis++)
            {
                polygon = Clip(polygon, axis, 1f, half[axis]);
                polygon = Clip(polygon, axis, -1f, half[axis]);
            }

            return polygon;
        }

        private static List<Corner> Clip(List<Corner> polygon, int axis, float side, float limit)
        {
            var result = new List<Corner>();
            for (int i = 0; i < polygon.Count; i++)
            {
                Corner from = polygon[i];
                Corner to = polygon[(i + 1) % polygon.Count];
                float fromInside = limit - from.Position[axis] * side;
                float toInside = limit - to.Position[axis] * side;

                if (fromInside >= 0f)
                {
                    result.Add(from);
                }

                if (fromInside >= 0f != toInside >= 0f)
                {
                    result.Add(Corner.Between(from, to, fromInside / (fromInside - toInside)));
                }
            }

            return result;
        }
    }
}
