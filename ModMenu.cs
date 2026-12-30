using System.Collections.Generic;
using UnityEngine;

namespace ModMenuTemplate
{
    public sealed class ModMenu : MonoBehaviour
    {
        private const float Unit = .001f;
        private const int RowsPerPage = 7;
        private MenuGraphics graphics;
        private GameObject root, content, flatPointer, spherePointer;
        private Material sphereMaterial;
        private Mesh sphereMesh;
        private readonly List<Control> controls = new List<Control>();
        private readonly List<GradientText> labels = new List<GradientText>();
        private readonly Stack<Categorie> trail = new Stack<Categorie>();
        private GameObject footerRoot;
        private GradientText footerLabel;
        private string footerText;
        private bool footerHasPages;
        private int tab, page, tabPage;
        private bool open, previousOpen, previousSelect, suppressSelect = true, lastHanded, near, pointerReady, poseReady;
        private float visibility, pointerMorph;
        private Vector2 pointerPosition, pointerVelocity;
        private Vector3 poseVelocity;
        private bool built;

        private void Start()
        {
            graphics = new MenuGraphics();
            root = new GameObject("Mod Menu Template");
            DontDestroyOnLoad(root);
            root.transform.localScale = Vector3.one * Unit;
            content = new GameObject("Panel");
            content.transform.SetParent(root.transform, false);
            BuildPage();
            CreatePointer();
            root.SetActive(false);
            built = true;
            lastHanded = Plugin.Instance.RightHanded.Value;
        }

        private void Update()
        {
            if (!built || Plugin.Instance == null) return;
            var input = ControllerInputPoller.instance;
            var tagger = GorillaTagger.Instance;
            if (input == null || tagger == null)
            {
                if (root.activeSelf) root.SetActive(false);
                open = false; visibility = 0; poseReady = false; pointerReady = false;
                previousOpen = false; previousSelect = false; suppressSelect = true;
                return;
            }

            bool handed = Plugin.Instance.RightHanded.Value;
            bool openButton = handed ? input.rightControllerSecondaryButton : input.leftControllerSecondaryButton;
            bool selectButton = handed
                ? input.leftControllerTriggerButton || input.leftControllerPrimaryButton || input.leftControllerSecondaryButton
                : input.rightControllerTriggerButton || input.rightControllerPrimaryButton || input.rightControllerSecondaryButton;
            if (handed != lastHanded)
            {
                lastHanded = handed;
                previousOpen = openButton;
                suppressSelect = true;
                pointerReady = false;
                near = false;
            }
            bool openPressed = openButton && !previousOpen;
            if (openPressed)
            {
                suppressSelect = true;
                pointerReady = false;
            }
            if (Plugin.Instance.ToggleMenu.Value)
            {
                if (openPressed) open = !open;
            }
            else open = openButton;
            previousOpen = openButton;
            bool click = selectButton && !previousSelect && !suppressSelect;
            if (!selectButton) suppressSelect = false;
            previousSelect = selectButton;

            float dt = Mathf.Min(Time.unscaledDeltaTime, .05f);
            float target = open ? 1 : 0;
            visibility = Plugin.Instance.Animate.Value
                ? Mathf.MoveTowards(visibility, target, dt * 4.5f) : target;
            if (visibility <= 0)
            {
                if (root.activeSelf) root.SetActive(false);
                poseReady = false; pointerReady = false;
                return;
            }

            var rig = tagger.offlineVRRig;
            Transform left = rig != null && rig.leftHandTransform != null ? rig.leftHandTransform : tagger.leftHandTransform;
            Transform right = rig != null && rig.rightHandTransform != null ? rig.rightHandTransform : tagger.rightHandTransform;
            Transform head = tagger.mainCamera != null ? tagger.mainCamera.transform : (Camera.main != null ? Camera.main.transform : null);
            if (left == null || right == null || head == null)
            {
                root.SetActive(false);
                pointerReady = false;
                return;
            }

            Transform holder = handed ? right : left;
            Transform pointerHand = handed ? left : right;
            Vector3 desiredPosition = holder.position + head.up * .16f + head.right * (handed ? -.10f : .10f);
            Vector3 forward = desiredPosition - head.position;
            if (forward.sqrMagnitude < .001f) forward = head.forward;
            Quaternion desiredRotation = Quaternion.LookRotation(forward.normalized, head.up);
            if (!poseReady)
            {
                root.transform.SetPositionAndRotation(desiredPosition, desiredRotation);
                poseVelocity = Vector3.zero;
                poseReady = true;
            }
            else
            {
                root.transform.position = Vector3.SmoothDamp(root.transform.position, desiredPosition, ref poseVelocity, .045f,
                    Mathf.Infinity, dt);
                root.transform.rotation = Quaternion.Slerp(root.transform.rotation, desiredRotation, 1 - Mathf.Exp(-18 * dt));
            }
            float eased = visibility * visibility * (3 - 2 * visibility);
            root.transform.localScale = Vector3.one * (Unit * Mathf.Lerp(.74f, 1, eased));
            if (!root.activeSelf) root.SetActive(true);
            if (graphics.FontChanged)
            {
                graphics.RefreshFont();
                BuildPage();
            }

            bool valid = false;
            if (open && visibility > .85f)
            {
                Vector3 handLocal = root.transform.InverseTransformPoint(pointerHand.position);
                float distance = Mathf.Abs(handLocal.z) * root.transform.lossyScale.z;
                bool close = distance < (near ? .3f : .2f);
                Vector3 tipLocal = root.transform.InverseTransformPoint(
                    pointerHand.TransformPoint(new Vector3(0f, -0.1f, 0f)));
                bool handInside = Mathf.Abs(handLocal.x) <= 330 && Mathf.Abs(handLocal.y) <= 235;
                bool tipInside = Mathf.Abs(tipLocal.x) <= 330 && Mathf.Abs(tipLocal.y) <= 235;
                valid = handInside || (close && tipInside);
                if (valid)
                {
                    near = close;
                    Vector2 projected = new Vector2(handLocal.x, handLocal.y);
                    if (!pointerReady)
                    {
                        pointerPosition = projected;
                        pointerVelocity = Vector2.zero;
                        pointerReady = true;
                    }
                    else pointerPosition = Vector2.SmoothDamp(pointerPosition, projected, ref pointerVelocity, .045f, Mathf.Infinity, dt);
                    flatPointer.transform.localPosition = new Vector3(pointerPosition.x, pointerPosition.y, -14);

                }
            }
            if (!valid)
            {
                flatPointer.SetActive(false); spherePointer.SetActive(false);
                pointerReady = false; near = false; pointerMorph = 0;
            }

            Control hit = null;
            if (valid)
            {
                float targetMorph = near ? 1 : 0;
                pointerMorph = Plugin.Instance.Animate.Value
                    ? Mathf.MoveTowards(pointerMorph, targetMorph, dt * 7)
                    : targetMorph;
                float blend = pointerMorph * pointerMorph * (3 - 2 * pointerMorph);
                flatPointer.SetActive(blend < .99f);
                flatPointer.transform.localScale = Vector3.one * Mathf.Max(.001f, 1 - blend);
                spherePointer.SetActive(blend > .01f);

                Vector3 panelPoint = root.transform.TransformPoint(new Vector3(pointerPosition.x, pointerPosition.y, -14));
                Vector3 handPoint = pointerHand.TransformPoint(new Vector3(0f, -0.1f, 0f));
                spherePointer.transform.position = Vector3.Lerp(panelPoint, handPoint, blend);
                spherePointer.transform.localScale = new Vector3(
                    Mathf.Lerp(15, 10, blend), Mathf.Lerp(15, 10, blend), Mathf.Lerp(.1f, 10, blend));
                var handRotation = Quaternion.Inverse(root.transform.rotation) * pointerHand.rotation;
                spherePointer.transform.localRotation = Quaternion.Slerp(Quaternion.identity, handRotation, blend);
                bool sphereOnly = blend >= .99f;
                foreach (var control in controls)
                {
                    bool over;
                    if (sphereOnly)
                    {
                        Vector3 center = spherePointer.transform.localPosition;
                        float radius = Mathf.Abs(spherePointer.transform.localScale.x) * .5f;
                        Rect bounds = control.Bounds;
                        Vector3 closest = new Vector3(
                            Mathf.Clamp(center.x, bounds.xMin, bounds.xMax),
                            Mathf.Clamp(center.y, bounds.yMin, bounds.yMax), -3f);
                        over = (center - closest).sqrMagnitude <= radius * radius;
                    }
                    else over = control.Bounds.Contains(pointerPosition);
                    if (over) { hit = control; break; }
                }
            }
            foreach (var control in controls)
                control.UpdateVisual(control == hit, Plugin.Instance.Animate.Value, dt, Time.unscaledTime);
            SetFooter(hit != null ? hit.Description : null);
            if (click && hit != null) hit.Activate?.Invoke();
        }

        private void CreatePointer()
        {
            flatPointer = new GameObject("2D Pointer");
            flatPointer.transform.SetParent(root.transform, false);
            graphics.Shape(flatPointer.transform, graphics.Disc, Vector3.zero, new Vector2(22, 22), Color.black, 40);
            graphics.Shape(flatPointer.transform, graphics.Disc, new Vector3(0, 0, -1), new Vector2(15, 15), Color.white, 41);

            spherePointer = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            spherePointer.name = "3D Pointer";
            spherePointer.transform.SetParent(root.transform, false);
            spherePointer.transform.localScale = Vector3.one * 25;
            spherePointer.transform.localPosition = Vector3.zero;
            Destroy(spherePointer.GetComponent<Collider>());
            var filter = spherePointer.GetComponent<MeshFilter>();
            sphereMesh = Instantiate(filter.sharedMesh);
            filter.sharedMesh = sphereMesh;
            var colors = new Color[sphereMesh.vertexCount];
            for (int i = 0; i < colors.Length; i++) colors[i] = Color.white;
            sphereMesh.colors = colors;
            sphereMaterial = new Material(graphics.Flat);
            sphereMaterial.color = Color.white;
            var renderer = spherePointer.GetComponent<Renderer>();
            renderer.sharedMaterial = sphereMaterial;
            renderer.sortingOrder = 42;
            flatPointer.SetActive(false); spherePointer.SetActive(false);
        }

        private void BuildPage()
        {
            footerLabel?.Dispose();
            footerLabel = null; footerRoot = null; footerText = null;
            foreach (var label in labels) label.Dispose();
            foreach (var control in controls) control.Dispose();
            labels.Clear(); controls.Clear();
            for (int i = content.transform.childCount - 1; i >= 0; i--)
            {
                var child = content.transform.GetChild(i).gameObject;
                child.SetActive(false);
                Destroy(child);
            }
            var p = content.transform;
            var black = new Color(.025f, .025f, .03f);
            var edge = new Color(.19f, .19f, .20f);
            graphics.Shape(p, graphics.Quad, Vector3.zero, new Vector2(660, 470), edge, 0);
            graphics.Shape(p, graphics.Quad, new Vector3(0, 0, -1), new Vector2(656, 466), black, 1);
            graphics.Shape(p, graphics.Quad, new Vector3(0, 231, -2), new Vector2(638, 2), Color.white, 2);
            labels.Add(graphics.Text(p, "MOD MENU", new Vector3(-308, 205, -4), 30, Color.white, 6));


            if (trail.Count > 0)
                AddControl(new Rect(228, 182, 80, 35), "Back", () => { trail.Pop(); page = 0; BuildPage(); }, false, true);

            var tabs = MenuRegistry.Tabs;
            const int tabsPerPage = 5;
            int tabCount = Mathf.Min(tabsPerPage, tabs.Count - tabPage * tabsPerPage);
            float tabWidth = 610f / Mathf.Max(1, tabCount);
            for (int i = 0; i < tabCount; i++)
            {
                int index = tabPage * tabsPerPage + i;
                var rect = new Rect(-305 + i * tabWidth, 128, tabWidth - 4, 35);
                AddControl(rect, tabs[index].name, () =>
                {
                    tab = index; trail.Clear(); page = 0; BuildPage();
                }, index == tab, true);
            }
            graphics.Shape(p, graphics.Quad, new Vector3(0, 122, -2), new Vector2(610, 1), edge, 2);

            if (tabs.Count == 0) return;
            var category = trail.Count == 0 ? tabs[tab] : trail.Peek();
            if (trail.Count > 0)
                labels.Add(graphics.Text(p, category.name, new Vector3(-308, 108, -4), 13, new Color(.8f,.8f,.8f), 6));
            var entries = MenuRegistry.Entries(category);
            int pages = Mathf.Max(1, (entries.Count + RowsPerPage - 1) / RowsPerPage);
            page = Mathf.Clamp(page, 0, pages - 1);
            for (int i = 0; i < RowsPerPage; i++)
            {
                int index = page * RowsPerPage + i;
                if (index >= entries.Count) break;
                var entry = entries[index];
                var rect = new Rect(-305, 63 - i * 43, 610, 39);
                AddControl(rect, entry.Name, () =>
                {
                    if (entry.Category != null)
                    {
                        int rootIndex = entry.Category is MainCategorie main ? tabs.IndexOf(main) : -1;
                        if (rootIndex >= 0)
                        {
                            tab = rootIndex; tabPage = rootIndex / 5; trail.Clear();
                        }
                        else trail.Push(entry.Category);
                        page = 0;
                    }
                    else entry.Mod?.Toggle();
                    BuildPage();
                }, false, false, entry.Category != null, entry.Mod != null ? (bool?)entry.Mod.enabled : null, entry.Mod?.desc);
            }
            if (entries.Count == 0)
                labels.Add(graphics.Text(p, "No mods in this category", new Vector3(-294, 80, -4), 19, new Color(.6f,.6f,.6f), 6));
            graphics.Shape(p, graphics.Quad, new Vector3(0, -194, -2), new Vector2(610, 1), edge, 2);
            footerHasPages = pages > 1;
            footerRoot = new GameObject("Description");
            footerRoot.transform.SetParent(p, false);
            SetFooter(null);
            if (pages > 1)
            {
                if (page > 0) AddControl(new Rect(70, -232, 45, 32), "<", () => { page--; BuildPage(); }, false, true);
                labels.Add(graphics.Text(p, (page + 1) + "/" + pages, new Vector3(175, -216, -4), 16, Color.white, 6, true));
                if (page < pages - 1) AddControl(new Rect(230, -232, 55, 32), ">", () => { page++; BuildPage(); }, false, true);
            }
            if (tabs.Count > tabsPerPage)
            {
                AddControl(new Rect(125, 183, 85, 34), "Tabs >", () =>
                {
                    tabPage = (tabPage + 1) % ((tabs.Count + tabsPerPage - 1) / tabsPerPage);
                    tab = tabPage * tabsPerPage; trail.Clear(); page = 0; BuildPage();
                }, false, true);
            }
        }

        private void SetFooter(string description)
        {
            if (footerRoot == null) return;
            string text = string.IsNullOrEmpty(description) ? "Trigger / button to select" : description;
            int max = footerHasPages ? 36 : 60;
            if (text.Length > max) text = text.Substring(0, max - 3) + "...";
            if (text == footerText) return;
            footerText = text;
            footerLabel?.Dispose();
            for (int i = footerRoot.transform.childCount - 1; i >= 0; i--)
            {
                var child = footerRoot.transform.GetChild(i).gameObject;
                child.SetActive(false);
                Destroy(child);
            }
            footerLabel = graphics.Text(footerRoot.transform, text, new Vector3(-305, -216, -4),
                14, new Color(.65f, .65f, .65f), 6);
        }

        private void AddControl(Rect rect, string name, System.Action action, bool selected, bool centered,
            bool category = false, bool? toggle = null, string description = null)
        {
            var c = new Control(graphics, content.transform, rect, name, action, selected, centered, category, toggle, description);
            controls.Add(c);
            labels.Add(c.Label);
        }

        private void OnDestroy()
        {
            footerLabel?.Dispose();
            foreach (var label in labels) label.Dispose();
            foreach (var control in controls) control.Dispose();
            if (root != null) Destroy(root);
            if (sphereMesh != null) Destroy(sphereMesh);
            if (sphereMaterial != null) Destroy(sphereMaterial);
            graphics?.Dispose();
        }
    }
}
