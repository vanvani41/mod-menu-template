using UnityEngine;

namespace ModMenuTemplate
{
    internal sealed class Control
    {
        internal Rect Bounds { get; }
        internal System.Action Activate { get; }
        internal string Description { get; }
        internal GradientText Label { get; }
        private readonly Transform group;
        private readonly Renderer background;
        private readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        private readonly bool selected;
        private readonly Vector3 origin;
        private readonly Mesh accentMesh;
        private readonly Color[] accentColors = new Color[34];
        private float hover;
        private float lastPaint = -1;

        internal Control(MenuGraphics graphics, Transform parent, Rect bounds, string name,
            System.Action activate, bool selected, bool centered, bool category, bool? toggle, string description)
        {
            Bounds = bounds; Activate = activate; this.selected = selected; Description = description;
            var go = new GameObject("Control " + name);
            group = go.transform;
            group.SetParent(parent, false);
            origin = new Vector3(bounds.center.x, bounds.center.y, -3);
            group.localPosition = origin;
            var bg = graphics.Shape(group, graphics.Quad, Vector3.zero,
                new Vector2(bounds.width, bounds.height), Color.white, 3);
            background = bg.GetComponent<Renderer>();
            float x = centered ? 0 : -bounds.width / 2 + 12;
            Label = graphics.Text(group, name, new Vector3(x, 0, -4), centered ? 19 : 21,
                selected ? Color.white : new Color(.72f, .72f, .74f), 6, centered);

            accentMesh = new Mesh { name = "Mod Menu highlight" };
            var vertices = new Vector3[34];
            var triangles = new int[16 * 6];
            var uv = new Vector2[34];
            for (int i = 0; i <= 16; i++)
            {
                float stripX = i / 16f - .5f;
                vertices[i * 2] = new Vector3(stripX, -.5f, 0);
                vertices[i * 2 + 1] = new Vector3(stripX, .5f, 0);
                uv[i * 2] = new Vector2(i / 16f, 0);
                uv[i * 2 + 1] = new Vector2(i / 16f, 1);
                if (i == 16) continue;
                int n = i * 2, t = i * 6;
                triangles[t] = n; triangles[t + 1] = n + 1; triangles[t + 2] = n + 3;
                triangles[t + 3] = n; triangles[t + 4] = n + 3; triangles[t + 5] = n + 2;
            }
            accentMesh.vertices = vertices; accentMesh.uv = uv; accentMesh.triangles = triangles;
            graphics.Shape(group, accentMesh, new Vector3(0, -bounds.height / 2 + 1, -2),
                new Vector2(bounds.width - 10, 2), Color.white, 5);
            if (category)
            {
                float r = bounds.width / 2 - 22;
                var ink = new Color(.84f, .84f, .84f);
                graphics.Line(group, new Vector2(r - 8, -8), new Vector2(r + 5, -8), 1.5f, ink, 6);
                graphics.Line(group, new Vector2(r - 8, -8), new Vector2(r - 8, 5), 1.5f, ink, 6);
                graphics.Line(group, new Vector2(r - 8, 5), new Vector2(r - 3, 5), 1.5f, ink, 6);
                graphics.Line(group, new Vector2(r + 5, -8), new Vector2(r + 5, -3), 1.5f, ink, 6);
                graphics.Line(group, new Vector2(r - 2, -2), new Vector2(r + 8, 8), 1.8f, ink, 6);
                graphics.Line(group, new Vector2(r + 1, 8), new Vector2(r + 8, 8), 1.8f, ink, 6);
                graphics.Line(group, new Vector2(r + 8, 1), new Vector2(r + 8, 8), 1.8f, ink, 6);
            }
            if (toggle.HasValue)
            {
                float r = bounds.width / 2 - 30;
                graphics.Shape(group, graphics.Disc, new Vector3(r - 11, 0, -2), new Vector2(20, 20),
                    toggle.Value ? Color.white : new Color(.28f, .28f, .3f), 5);
                graphics.Shape(group, graphics.Disc, new Vector3(r + 5, 0, -2), new Vector2(20, 20),
                    toggle.Value ? Color.white : new Color(.28f, .28f, .3f), 5);
                graphics.Shape(group, graphics.Quad, new Vector3(r - 3, 0, -2), new Vector2(16, 20),
                    toggle.Value ? Color.white : new Color(.28f, .28f, .3f), 5);
                graphics.Shape(group, graphics.Disc, new Vector3(toggle.Value ? r + 5 : r - 11, 0, -3),
                    new Vector2(12, 12), Color.black, 6);
            }
            UpdateVisual(false, false, 0, 0);
        }

        internal void UpdateVisual(bool over, bool animate, float dt, float time)
        {
            float target = over || selected ? 1 : 0;
            hover = animate ? Mathf.MoveTowards(hover, target, dt * 6) : target;
            float ease = hover * hover * (3 - 2 * hover);
            group.localPosition = origin + new Vector3(0, 0, -4 * ease);
            group.localScale = Vector3.one * (1 + .008f * ease);
            float shade = Mathf.Lerp(.065f, .19f, ease);
            block.SetColor("_Color", new Color(shade, shade, shade + .008f));
            background.SetPropertyBlock(block);
            if (ease > .001f || lastPaint > .001f || lastPaint < 0)
            {
                Label.Paint(ease, animate ? time : 0);
                for (int i = 0; i < accentColors.Length; i++)
                {
                    float wave = .5f + .5f * Mathf.Sin((i / 2) * .35f - (animate ? time * 2 : 0));
                    accentColors[i] = Color.Lerp(Color.black, Color.white, wave * ease);
                }
                accentMesh.colors = accentColors;
            }
            lastPaint = ease;
        }

        internal void Dispose() { UnityEngine.Object.Destroy(accentMesh); }
    }
}
