using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SpaceMathRescue
{
    /// <summary>
    /// Shows the splash picture (title + University of Oulu VR credit) in VR when the game scene opens,
    /// before the language / grade screen. It floats straight ahead, fades in, stays a few seconds and fades out.
    /// A tap (Cardboard button) skips it.
    ///
    /// To turn it off: untick "Show When Scene Opens" on the "Intro Splash" object,
    /// or use the menu Space Math Rescue > Intro Splash In Game (ticked = shown).
    /// </summary>
    public class SMRIntroSplash : MonoBehaviour
    {
        public static SMRIntroSplash I;

        [Tooltip("Show the splash picture in front of the player when the scene opens. Untick to start straight at the menu.")]
        public bool showWhenSceneOpens = true;
        [Tooltip("Sprites/Default material with the splash picture (Textures/Branding/SMR_Splash_VR).")]
        public Material material;
        [Tooltip("Seconds the picture stays fully visible.")]
        public float seconds = 4f;
        public float fadeSeconds = 0.7f;
        [Tooltip("Distance from the eyes in metres (comfortable reading distance in a headset: 2-4 m).")]
        public float distance = 3.6f;
        [Tooltip("Width of the picture in metres (4.6 m at 3.6 m fills most of the view without reaching the edges).")]
        public float width = 4.6f;
        [Tooltip("Colour of the thin glowing frame around the picture.")]
        public Color frameColor = new Color(0.55f, 0.95f, 1f, 1f);
        [Tooltip("Degrees above eye level.")]
        public float pitch = 3f;
        [Tooltip("A tap / Cardboard button press skips the splash.")]
        public bool tapToSkip = true;

        /// <summary>True while the splash picture is on screen.</summary>
        public static bool Playing { get; private set; }

        void Awake() { I = this; }

        /// <summary>Plays the splash if it is switched on; returns at once if not.</summary>
        public static IEnumerator PlayIfEnabled()
        {
            if (I == null || !I.isActiveAndEnabled || !I.showWhenSceneOpens || I.material == null) yield break;
            yield return I.StartCoroutine(I.Run());
        }

        IEnumerator Run()
        {
            // hide the mission board and Nova while the picture is up
            Transform hud = SMRHud.I != null ? SMRHud.I.Pivot : null;
            Transform nova = SMRGuide.I != null ? SMRGuide.I.transform.Find("Nova") : null;
            bool hudWasOn = hud != null && hud.gameObject.activeSelf;
            bool novaWasOn = nova != null && nova.gameObject.activeSelf;
            if (hud != null) hud.gameObject.SetActive(false);
            if (nova != null) nova.gameObject.SetActive(false);

            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "Intro Splash (picture)";
            Destroy(quad.GetComponent<Collider>());
            quad.transform.SetParent(transform, false);
            var mat = new Material(material);   // own copy so fading never changes the asset
            var rend = quad.GetComponent<Renderer>();
            rend.sharedMaterial = mat;
            rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            rend.receiveShadows = false;
            Texture tex = mat.mainTexture;
            float aspect = tex != null && tex.height > 0 ? (float)tex.width / tex.height : 2.22f;
            quad.transform.localScale = new Vector3(width, width / aspect, 1f);

            // a dark backplate with a thin glowing edge, so the picture reads as a screen in front of the busy space scene
            var frameMat = new Material(material) { mainTexture = null };
            var backMat = new Material(material) { mainTexture = null };
            MakePlate("Intro Splash (frame)", frameMat, quad.transform, 1.018f, 1.04f, 0.04f);
            MakePlate("Intro Splash (backplate)", backMat, quad.transform, 1.06f, 1.12f, 0.08f);

            Playing = true;
            try
            {
                float alpha = 0f, holdUntil = -1f;
                bool fadingOut = false;
                float start = Time.time;
                while (true)
                {
                    float now = Time.time;
                    // straight ahead in the world, at eye height (follows head position, not head rotation)
                    Transform cam = SMRUtil.Cam;
                    Vector3 eye = cam != null ? cam.position : new Vector3(0f, 1.6f, 0f);
                    Vector3 dir = Quaternion.Euler(-pitch, 0f, 0f) * Vector3.forward;
                    quad.transform.SetPositionAndRotation(eye + dir * distance, Quaternion.LookRotation(dir));

                    if (!fadingOut)
                    {
                        alpha = Mathf.MoveTowards(alpha, 1f, Time.deltaTime / Mathf.Max(0.05f, fadeSeconds));
                        if (alpha >= 1f && holdUntil < 0f) holdUntil = now + seconds;
                        bool skip = tapToSkip && now - start > 0.6f && Pressed();
                        if (skip || (holdUntil > 0f && now >= holdUntil)) fadingOut = true;
                    }
                    else
                    {
                        alpha = Mathf.MoveTowards(alpha, 0f, Time.deltaTime / Mathf.Max(0.05f, fadeSeconds));
                        if (alpha <= 0f) break;
                    }
                    var c = mat.color; c.a = alpha; mat.color = c;
                    frameMat.color = new Color(frameColor.r, frameColor.g, frameColor.b, frameColor.a * alpha * 0.9f);
                    backMat.color = new Color(0.03f, 0.02f, 0.1f, 0.82f * alpha);
                    yield return null;
                }
            }
            finally
            {
                Playing = false;
                if (quad != null) Destroy(quad);
                if (mat != null) Destroy(mat);
                if (frameMat != null) Destroy(frameMat);
                if (backMat != null) Destroy(backMat);
                if (hud != null && hudWasOn) hud.gameObject.SetActive(true);
                if (nova != null && novaWasOn) nova.gameObject.SetActive(true);
            }
        }

        /// <summary>A plain quad just behind the picture (child of it, so it follows), scaled relative to the picture.</summary>
        static GameObject MakePlate(string name, Material m, Transform picture, float sx, float sy, float behind)
        {
            var p = GameObject.CreatePrimitive(PrimitiveType.Quad);
            p.name = name;
            Destroy(p.GetComponent<Collider>());
            p.transform.SetParent(picture, false);
            p.transform.localScale = new Vector3(sx, sy, 1f);
            p.transform.localPosition = new Vector3(0f, 0f, behind / Mathf.Max(0.01f, picture.localScale.z));
            var r = p.GetComponent<Renderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return p;
        }

        static bool Pressed()
        {
            var touch = Touchscreen.current;
            if (touch != null && touch.primaryTouch.press.wasPressedThisFrame) return true;
            var mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame) return true;
            var keys = Keyboard.current;
            return keys != null && (keys.spaceKey.wasPressedThisFrame || keys.enterKey.wasPressedThisFrame);
        }
    }
}
