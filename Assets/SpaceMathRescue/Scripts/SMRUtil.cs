using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace SpaceMathRescue
{
    /// <summary>
    /// Small helpers for building things out of primitives at runtime.
    /// Convention: things that face the player have their "front" on local -Z
    /// (so TextMeshPro text is readable and LookRotation(pos - camera) points them at you).
    /// </summary>
    public static class SMRUtil
    {
        static Material _outline;
        static bool _outlineTried;

        public static Transform Cam
        {
            get
            {
                // our own VR camera first: Camera.main can be a leftover camera from the DPI ruler scenes
                if (SMRPlayerCamera.Main != null) return SMRPlayerCamera.Main.transform;
                return Camera.main != null ? Camera.main.transform : null;
            }
        }

        public static GameObject Prim(PrimitiveType type, Transform parent, Material mat, Vector3 localPos, Vector3 localScale, bool keepCollider = false)
        {
            var go = GameObject.CreatePrimitive(type);
            if (!keepCollider) KillColliders(go);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            if (mat != null) go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        /// <summary>Removes colliders so decoration never blocks the gaze raycast of CameraInteract.</summary>
        public static void KillColliders(GameObject go)
        {
            foreach (var c in go.GetComponentsInChildren<Collider>(true))
            {
                if (Application.isPlaying) { c.enabled = false; Object.Destroy(c); }
                else Object.DestroyImmediate(c);
            }
        }

        public static void StripPhysics(GameObject go)
        {
            KillColliders(go);
            foreach (var rb in go.GetComponentsInChildren<Rigidbody>(true))
            {
                if (Application.isPlaying) Object.Destroy(rb);
                else Object.DestroyImmediate(rb);
            }
        }

        /// <summary>Instantiates a model and scales it so its largest side is 'size' metres.</summary>
        public static GameObject Model(GameObject prefab, Transform parent, float size)
        {
            var go = Object.Instantiate(prefab, parent, false);
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            StripPhysics(go);
            var b = Bounds(go);
            float largest = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
            if (largest > 0.0001f)
            {
                go.transform.localScale = go.transform.localScale * (size / largest);
                // re-centre the model on its parent
                var b2 = Bounds(go);
                go.transform.position += parent.position - b2.center;
            }
            return go;
        }

        public static Bounds Bounds(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
            var b = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
            return b;
        }

        /// <summary>
        /// World-space text. height = line height in metres. If boxHeight > 0 the text auto-shrinks to fit a
        /// width x boxHeight box (so long questions never spill over the board).
        /// </summary>
        public static TextMeshPro Text(Transform parent, string text, float height, Color color, Vector3 localPos, float width = 3f, bool outline = true, float boxHeight = 0f)
        {
            var go = new GameObject("Text");
            go.transform.SetParent(parent, false);
            var tmp = go.AddComponent<TextMeshPro>();
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.identity;
            tmp.text = text;
            tmp.fontSize = height * 10f;   // 3D TextMeshPro: fontSize 10 ~ 1 metre
            tmp.color = color;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.fontStyle = FontStyles.Bold;
            tmp.rectTransform.sizeDelta = new Vector2(width, boxHeight > 0f ? boxHeight : height * 4f);
            if (boxHeight > 0f)
            {
                tmp.enableAutoSizing = true;
                tmp.fontSizeMax = height * 10f;
                tmp.fontSizeMin = height * 10f * 0.35f;
                tmp.verticalAlignment = VerticalAlignmentOptions.Middle;
            }
            if (outline)
            {
                var m = OutlineMaterial(tmp);
                if (m != null) tmp.fontSharedMaterial = m;
            }
            return tmp;
        }

        static Material OutlineMaterial(TextMeshPro tmp)
        {
            if (!_outlineTried)
            {
                _outlineTried = true;
                _outline = Resources.Load<Material>("Fonts & Materials/LiberationSans SDF - Outline");
            }
            if (_outline == null || tmp.font == null) return null;
            // only use the preset if it belongs to the same font atlas
            if (_outline.mainTexture != tmp.font.atlasTexture) return null;
            return _outline;
        }

        public static void Face(Transform t)
        {
            var cam = Cam;
            if (cam == null) return;
            Vector3 d = t.position - cam.position;
            if (d.sqrMagnitude > 0.0001f) t.rotation = Quaternion.LookRotation(d, Vector3.up);
        }

        // ------------------------------------------------------------------
        // Space pup (cute alien) and pod
        // ------------------------------------------------------------------

        public static GameObject MakePup(Transform parent, Vector3 localPos, float size, bool alt)
        {
            var art = SMRArt.I;
            var root = new GameObject("SpacePup");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = localPos;
            root.transform.localScale = Vector3.one * size;
            var t = root.transform;
            Prim(PrimitiveType.Sphere, t, alt ? art.pupBody2 : art.pupBody, Vector3.zero, Vector3.one);
            Prim(PrimitiveType.Sphere, t, art.eyeWhite, new Vector3(-0.2f, 0.15f, -0.36f), Vector3.one * 0.32f);
            Prim(PrimitiveType.Sphere, t, art.eyeWhite, new Vector3(0.2f, 0.15f, -0.36f), Vector3.one * 0.32f);
            Prim(PrimitiveType.Sphere, t, art.eyeBlack, new Vector3(-0.2f, 0.15f, -0.5f), Vector3.one * 0.15f);
            Prim(PrimitiveType.Sphere, t, art.eyeBlack, new Vector3(0.2f, 0.15f, -0.5f), Vector3.one * 0.15f);
            Prim(PrimitiveType.Cylinder, t, art.metalDark, new Vector3(0f, 0.6f, 0f), new Vector3(0.06f, 0.14f, 0.06f));
            Prim(PrimitiveType.Sphere, t, art.glowGold, new Vector3(0f, 0.78f, 0f), Vector3.one * 0.16f);
            var bob = root.AddComponent<Bob>();
            bob.amplitude = 0.04f;
            bob.speed = Random.Range(2f, 3.5f);
            return root;
        }

        /// <summary>Pup positions (in pup-spacing units) - dice patterns up to 6, ten-frame rows above that.</summary>
        public static Vector2[] Pattern(int n)
        {
            switch (n)
            {
                case 0: return new Vector2[0];
                case 1: return new[] { Vector2.zero };
                case 2: return new[] { new Vector2(-0.55f, 0f), new Vector2(0.55f, 0f) };
                case 3: return new[] { new Vector2(0f, 0.5f), new Vector2(-0.6f, -0.45f), new Vector2(0.6f, -0.45f) };
                case 4: return new[] { new Vector2(-0.55f, 0.55f), new Vector2(0.55f, 0.55f), new Vector2(-0.55f, -0.55f), new Vector2(0.55f, -0.55f) };
                case 5: return new[] { new Vector2(-0.7f, 0.7f), new Vector2(0.7f, 0.7f), Vector2.zero, new Vector2(-0.7f, -0.7f), new Vector2(0.7f, -0.7f) };
                case 6: return new[] { new Vector2(-1f, 0.55f), new Vector2(0f, 0.55f), new Vector2(1f, 0.55f), new Vector2(-1f, -0.55f), new Vector2(0f, -0.55f), new Vector2(1f, -0.55f) };
                default:
                    {
                        var list = new List<Vector2>();
                        int rows = Mathf.CeilToInt(n / 5f);
                        for (int i = 0; i < n; i++)
                        {
                            int row = i / 5, col = i % 5;
                            list.Add(new Vector2((col - 2) * 0.95f, ((rows - 1) * 0.5f - row) * 1f));
                        }
                        return list.ToArray();
                    }
            }
        }

        // ------------------------------------------------------------------
        // Procedural star (reward)
        // ------------------------------------------------------------------

        static Mesh _star;

        public static Mesh StarMesh()
        {
            if (_star != null) return _star;
            const float outer = 0.5f, inner = 0.21f, h = 0.04f;
            var v = new List<Vector3>();
            var tri = new List<int>();
            // front (faces -Z)
            v.Add(new Vector3(0, 0, -h));
            for (int i = 0; i < 10; i++) v.Add(Point(i, outer, inner, -h));
            for (int i = 0; i < 10; i++) { tri.Add(0); tri.Add(1 + (i + 1) % 10); tri.Add(1 + i); }
            // back (faces +Z)
            int b = v.Count;
            v.Add(new Vector3(0, 0, h));
            for (int i = 0; i < 10; i++) v.Add(Point(i, outer, inner, h));
            for (int i = 0; i < 10; i++) { tri.Add(b); tri.Add(b + 1 + i); tri.Add(b + 1 + (i + 1) % 10); }
            _star = new Mesh { name = "SMR_Star" };
            _star.SetVertices(v);
            _star.SetTriangles(tri, 0);
            _star.RecalculateNormals();
            _star.RecalculateBounds();
            return _star;
        }

        static Vector3 Point(int i, float outer, float inner, float z)
        {
            float ang = (90f + i * 36f) * Mathf.Deg2Rad;
            float r = (i % 2 == 0) ? outer : inner;
            return new Vector3(Mathf.Cos(ang) * r, Mathf.Sin(ang) * r, z);
        }

        public static GameObject MakeStar(Transform parent, Vector3 localPos, float size)
        {
            var go = new GameObject("Star");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = Vector3.one * size;
            go.AddComponent<MeshFilter>().sharedMesh = StarMesh();
            go.AddComponent<MeshRenderer>().sharedMaterial = SMRArt.I.glowGold;
            return go;
        }
    }
}
