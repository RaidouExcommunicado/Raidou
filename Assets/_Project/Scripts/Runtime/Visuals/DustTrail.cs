using System.Collections.Generic;
using UnityEngine;

namespace Raidou.Visuals
{
    /// <summary>
    /// Remembers where the dust on the floor was walked or wiped away. It draws the marks around the player into a map
    /// that the Grimy Surface shader reads. The marks stay for as long as the level is loaded.
    /// </summary>
    public class DustTrail : MonoBehaviour
    {
        private const int PixelsPerUnit = 16;
        private const float RedrawDistance = 8f;

        private static readonly int MapId = Shader.PropertyToID("_DustTrail");
        private static readonly int WindowId = Shader.PropertyToID("_DustTrailWindow");

        private static DustTrail active;

        [SerializeField] private Material markMaterial;
        [Tooltip("Width and depth of the floor around the player that the map covers.")]
        [SerializeField] private Vector2Int area = new Vector2Int(128, 96);
        [Tooltip("The oldest marks disappear when there are more than this.")]
        [SerializeField] private int maxMarks = 6000;

        private readonly Queue<Mark> marks = new Queue<Mark>();

        private RenderTexture map;
        private Vector2 corner;

        private struct Mark
        {
            public Vector2 Position;
            public Vector2 Forward;
            public Vector2 HalfSize;
            public float Strength;
            public bool IsSole;
        }

        private void OnEnable()
        {
            active = this;
            RenderTextureFormat format = SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.R8) ? RenderTextureFormat.R8 : RenderTextureFormat.ARGB32;
            map = new RenderTexture(area.x * PixelsPerUnit, area.y * PixelsPerUnit, 0, format, RenderTextureReadWrite.Linear)
            {
                name = "Dust Trail",
                useMipMap = true,
                autoGenerateMips = false,
                anisoLevel = 8,
                wrapMode = TextureWrapMode.Clamp,
            };
            CenterOn(transform.position);
        }

        private void OnDisable()
        {
            if (active == this)
            {
                active = null;
            }

            Shader.SetGlobalVector(WindowId, Vector4.zero);
            map.Release();
            Destroy(map);
        }

        /// <summary>Leaves a footprint. A left foot mirrors the shape of a right one.</summary>
        public static void Print(Vector3 position, Vector3 forward, Vector2 size, float strength, bool isLeft)
        {
            Vector2 halfSize = new Vector2(isLeft ? -size.x : size.x, size.y) * 0.5f;
            Add(position, forward, halfSize, strength, true);
        }

        /// <summary>Wipes the dust off a soft-edged patch.</summary>
        public static void Wipe(Vector3 position, Vector3 forward, Vector2 size, float strength)
        {
            Add(position, forward, size * 0.5f, strength, false);
        }

        private static void Add(Vector3 position, Vector3 forward, Vector2 halfSize, float strength, bool isSole)
        {
            if (active == null)
            {
                return;
            }

            Mark mark = new Mark
            {
                Position = new Vector2(position.x, position.z),
                Forward = new Vector2(forward.x, forward.z).normalized,
                HalfSize = halfSize,
                Strength = strength,
                IsSole = isSole,
            };
            active.Remember(mark, position);
        }

        private void Remember(Mark mark, Vector3 position)
        {
            marks.Enqueue(mark);
            if (marks.Count > maxMarks)
            {
                marks.Dequeue();
            }

            Vector2 middle = corner + (Vector2)area * 0.5f;
            bool isFarFromMiddle = Mathf.Abs(mark.Position.x - middle.x) > RedrawDistance || Mathf.Abs(mark.Position.y - middle.y) > RedrawDistance;
            if (isFarFromMiddle || !map.IsCreated())
            {
                CenterOn(position);
            }
            else
            {
                BeginDrawing(false);
                Draw(mark);
                EndDrawing();
            }
        }

        /// <summary>Moves the map and draws every remembered mark that lies on it.</summary>
        private void CenterOn(Vector3 position)
        {
            corner = new Vector2(Mathf.Round(position.x) - area.x / 2, Mathf.Round(position.z) - area.y / 2);
            BeginDrawing(true);
            foreach (Mark mark in marks)
            {
                Draw(mark);
            }

            EndDrawing();
            Shader.SetGlobalTexture(MapId, map);
            Shader.SetGlobalVector(WindowId, new Vector4(corner.x, corner.y, 1f / area.x, 1f / area.y));
        }

        private void BeginDrawing(bool clear)
        {
            Graphics.SetRenderTarget(map);
            if (clear)
            {
                GL.Clear(false, true, Color.clear);
            }

            GL.PushMatrix();
            GL.LoadOrtho();
            markMaterial.SetPass(0);
            GL.Begin(GL.QUADS);
        }

        private void EndDrawing()
        {
            GL.End();
            GL.PopMatrix();
            Graphics.SetRenderTarget(null);
            map.GenerateMips();
        }

        private void Draw(Mark mark)
        {
            Vector2 middle = mark.Position - corner;
            float margin = Mathf.Abs(mark.HalfSize.x) + mark.HalfSize.y;
            if (middle.x < -margin || middle.y < -margin || middle.x > area.x + margin || middle.y > area.y + margin)
            {
                return;
            }

            Vector2 right = new Vector2(mark.Forward.y, -mark.Forward.x) * mark.HalfSize.x;
            Vector2 forward = mark.Forward * mark.HalfSize.y;
            float left = mark.IsSole ? 0f : 0.5f; // The sole is the left half of the picture and the smudge the right half.
            GL.Color(new Color(mark.Strength, 0f, 0f, 1f));
            Corner(middle - right - forward, left, 0f);
            Corner(middle - right + forward, left, 1f);
            Corner(middle + right + forward, left + 0.5f, 1f);
            Corner(middle + right - forward, left + 0.5f, 0f);
        }

        private void Corner(Vector2 point, float u, float v)
        {
            GL.TexCoord2(u, v);
            GL.Vertex3(point.x / area.x, point.y / area.y, 0f);
        }
    }
}
