using System;
using System.Collections.Generic;
using UnityEngine;

namespace ModMenuTemplate
{
    internal sealed class MenuGraphics : IDisposable
    {
        internal readonly Material Flat;
        internal readonly Material TextMaterial;
        internal readonly Font Font;
        internal readonly Mesh Quad;
        internal readonly Mesh Disc;
        private readonly List<Mesh> ownedMeshes = new List<Mesh>();
        internal bool FontChanged;

        internal MenuGraphics()
        {
            var shader = Shader.Find("Sprites/Default") ?? Shader.Find("Unlit/Color");
            Flat = new Material(shader);
            Font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (Font == null) Font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            Font.RequestCharactersInTexture(Ascii, 64, FontStyle.Normal);
            TextMaterial = new Material(Font.material);
            var textShader = Shader.Find("GUI/Text Shader");
            if (textShader != null) TextMaterial.shader = textShader;
            TextMaterial.mainTexture = Font.material.mainTexture;
            Font.textureRebuilt += OnFontRebuilt;
            Quad = MakeShape(new[] {
                new Vector3(-.5f,-.5f,0), new Vector3(-.5f,.5f,0),
                new Vector3(.5f,.5f,0), new Vector3(.5f,-.5f,0)
            }, new[] { 0, 1, 2, 0, 2, 3 });
            var points = new List<Vector3> { Vector3.zero };
            var triangles = new List<int>();
            for (int i = 0; i < 32; i++)
            {
                float a = -i * Mathf.PI * 2 / 32;
                points.Add(new Vector3(Mathf.Cos(a) * .5f, Mathf.Sin(a) * .5f, 0));
                triangles.Add(0); triangles.Add(i + 1); triangles.Add((i + 1) % 32 + 1);
            }
            Disc = MakeShape(points.ToArray(), triangles.ToArray());
        }

        private const string Ascii = " !\"#$%&'()*+,-./0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ[\\]^_`abcdefghijklmnopqrstuvwxyz{|}~";
        internal void RefreshFont()
        {
            Font.RequestCharactersInTexture(Ascii, 64, FontStyle.Normal);
            TextMaterial.mainTexture = Font.material.mainTexture;
            FontChanged = false;
        }

        private void OnFontRebuilt(Font font)
        {
            if (font != Font) return;
            TextMaterial.mainTexture = font.material.mainTexture;
            FontChanged = true;
        }

        private Mesh MakeShape(Vector3[] vertices, int[] triangles)
        {
            var mesh = new Mesh { vertices = vertices, triangles = triangles };
            var colors = new Color[vertices.Length];
            for (int i = 0; i < colors.Length; i++) colors[i] = Color.white;
            mesh.colors = colors;
            var uv = new Vector2[vertices.Length];
            for (int i = 0; i < uv.Length; i++) uv[i] = new Vector2(vertices[i].x + .5f, vertices[i].y + .5f);
            mesh.uv = uv;
            mesh.RecalculateBounds();
            ownedMeshes.Add(mesh);
            return mesh;
        }

        internal GameObject Shape(Transform parent, Mesh mesh, Vector3 position, Vector2 size, Color color, int order)
        {
            var go = new GameObject("Shape");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = new Vector3(size.x, size.y, 1);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = Flat;
            renderer.sortingOrder = order;
            SetColor(renderer, color);
            return go;
        }

        internal static void SetColor(Renderer renderer, Color color)
        {
            var block = new MaterialPropertyBlock();
            renderer.GetPropertyBlock(block);
            block.SetColor("_Color", color);
            renderer.SetPropertyBlock(block);
        }

        internal void Line(Transform parent, Vector2 a, Vector2 b, float width, Color color, int order)
        {
            Vector2 delta = b - a;
            var line = Shape(parent, Quad, new Vector3((a.x + b.x) / 2, (a.y + b.y) / 2, -2),
                new Vector2(delta.magnitude, width), color, order);
            line.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
        }

        internal GradientText Text(Transform parent, string text, Vector3 position, float size, Color color, int order, bool centered = false)
        {
            var vertices = new List<Vector3>();
            var uv = new List<Vector2>();
            var indices = new List<int>();
            float cursor = 0, minY = float.MaxValue, maxY = float.MinValue;
            float scale = size / 64f;
            foreach (char c in text)
            {
                if (!Font.GetCharacterInfo(c, out CharacterInfo info, 64, FontStyle.Normal)) continue;
                float x0 = (cursor + info.minX) * scale, x1 = (cursor + info.maxX) * scale;
                float y0 = info.minY * scale, y1 = info.maxY * scale;
                if (x1 > x0 && y1 > y0)
                {
                    int n = vertices.Count;
                    vertices.Add(new Vector3(x0, y0, 0)); vertices.Add(new Vector3(x0, y1, 0));
                    vertices.Add(new Vector3(x1, y1, 0)); vertices.Add(new Vector3(x1, y0, 0));
                    uv.Add(info.uvBottomLeft); uv.Add(info.uvTopLeft); uv.Add(info.uvTopRight); uv.Add(info.uvBottomRight);
                    indices.Add(n); indices.Add(n + 1); indices.Add(n + 2);
                    indices.Add(n); indices.Add(n + 2); indices.Add(n + 3);
                    minY = Mathf.Min(minY, y0); maxY = Mathf.Max(maxY, y1);
                }
                cursor += info.advance;
            }
            float shiftX = centered ? -cursor * scale / 2 : 0;
            float shiftY = vertices.Count == 0 ? 0 : -(minY + maxY) / 2;
            for (int i = 0; i < vertices.Count; i++) vertices[i] += new Vector3(shiftX, shiftY, 0);
            var mesh = new Mesh { name = "Mod Menu text" };
            mesh.SetVertices(vertices); mesh.SetUVs(0, uv); mesh.SetTriangles(indices, 0);
            var go = new GameObject(text);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = TextMaterial;
            renderer.sortingOrder = order;
            var label = new GradientText(mesh, vertices, color);
            label.Paint(0, 0);
            return label;
        }

        public void Dispose()
        {
            Font.textureRebuilt -= OnFontRebuilt;
            foreach (var mesh in ownedMeshes) UnityEngine.Object.Destroy(mesh);
            UnityEngine.Object.Destroy(Flat);
            UnityEngine.Object.Destroy(TextMaterial);
        }
    }

    internal sealed class GradientText : IDisposable
    {
        private readonly Mesh mesh;
        private readonly List<Vector3> vertices;
        private readonly Color[] colors;
        private readonly Color baseColor;
        internal GradientText(Mesh mesh, List<Vector3> vertices, Color color)
        {
            this.mesh = mesh; this.vertices = vertices; baseColor = color;
            colors = new Color[vertices.Count];
        }
        internal void Paint(float strength, float time)
        {
            for (int i = 0; i < colors.Length; i++)
            {
                float wave = .5f + .5f * Mathf.Sin(vertices[i].x * .035f - time * 2.5f);
                Color gradient = Color.Lerp(Color.black, Color.white, .55f + .45f * wave);
                colors[i] = Color.Lerp(baseColor, Color.Lerp(Color.white, gradient, .75f), strength);
            }
            mesh.colors = colors;
        }
        public void Dispose() { UnityEngine.Object.Destroy(mesh); }
    }
}
