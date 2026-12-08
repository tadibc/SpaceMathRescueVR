using System.IO;
using SpaceMathRescue;
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Splash screen, app icon and FPS-counter switch.
///
/// Menu: Space Math Rescue > Splash + Icon > Apply Splash Screen + App Icon
///   - splash screen: one picture (the game's space scene with the "Space Math Rescue" title, the University of Oulu VR
///     credit and the asset credits), no Unity logo, about 4.5 seconds
///   - Android adaptive app icon (background + foreground layer) and the default icon
///   - app name under the icon: "Space Math Rescue"
///   - VR is no longer started at app launch on Android, so the splash shows as a normal full-screen picture.
///     The package's DisableVR still starts VR when the game scene loads (it already switched VR off for the
///     ruler scenes), so nothing else changes.
/// Pictures live in Assets/SpaceMathRescue/Textures/Branding (replace the PNGs and run the menu again to change them).
///
/// Menu: Space Math Rescue > Splash + Icon > Capture Splash Background Candidates
///   renders the game's space scene (without the UI) in 12 directions, so a new background can be picked.
///
/// Menu: Space Math Rescue > FPS Counter (ticked = shown)
/// </summary>
public static class SpaceMathRescueBranding
{
    const string Dir = "Assets/SpaceMathRescue/Textures/Branding";
    const string SplashBackground = Dir + "/SMR_Splash_Background.png";
    // the title + credits are part of the background picture (so they sit exactly where designed on every phone);
    // the "logo" is a small transparent image that only sets how long the splash stays on screen
    const string SplashLogo = Dir + "/SMR_Splash_Timing.png";
    const string OldTitleLayer = Dir + "/SMR_Splash_Title_Credits.png";
    const string SplashVr = Dir + "/SMR_Splash_VR.png";
    const string IconFull = Dir + "/SMR_Icon.png";
    const string IconBack = Dir + "/SMR_Icon_Adaptive_Background.png";
    const string IconFore = Dir + "/SMR_Icon_Adaptive_Foreground.png";
    const string CaptureDir = "Assets/SpaceMathRescue/Generated/SplashShots";
    const string XrSettingsPath = "Assets/XR/XRGeneralSettingsPerBuildTarget.asset";

    public const string AppName = "Space Math Rescue";
    const float SplashSeconds = 4f;

    // ------------------------------------------------------------------ splash + icon

    [MenuItem("Space Math Rescue/Splash + Icon/Apply Splash Screen + App Icon", false, 40)]
    public static void Apply()
    {
        Step("start");
        AssetDatabase.Refresh();
        Step("import pictures");
        if (AssetDatabase.LoadAssetAtPath<Texture2D>(OldTitleLayer) != null) AssetDatabase.DeleteAsset(OldTitleLayer);   // replaced by the background
        ImportAsSprite(SplashBackground, 4096, false);   // keep the full 2400 px so the title text stays sharp
        ImportAsSprite(SplashLogo, 64, true);
        ImportAsTexture(SplashVr, 2048, true, true);   // mipmaps: also shown on a quad in VR (intro splash)
        foreach (var p in new[] { IconFull, IconBack, IconFore }) ImportAsTexture(p, 1024, false);

        var background = AssetDatabase.LoadAssetAtPath<Sprite>(SplashBackground);
        var logo = AssetDatabase.LoadAssetAtPath<Sprite>(SplashLogo);
        if (background == null || logo == null)
        {
            EditorUtility.DisplayDialog(AppName, "The splash pictures are missing from " + Dir + ".", "OK");
            return;
        }

        // ---- splash screen
        Step("splash settings");
        PlayerSettings.SplashScreen.show = true;
        PlayerSettings.SplashScreen.showUnityLogo = false;
        PlayerSettings.SplashScreen.unityLogoStyle = PlayerSettings.SplashScreen.UnityLogoStyle.LightOnDark;
        PlayerSettings.SplashScreen.drawMode = PlayerSettings.SplashScreen.DrawMode.AllSequential;
        PlayerSettings.SplashScreen.animationMode = PlayerSettings.SplashScreen.AnimationMode.Dolly;
        PlayerSettings.SplashScreen.background = background;
        PlayerSettings.SplashScreen.backgroundPortrait = null;
        PlayerSettings.SplashScreen.backgroundColor = new Color(0.03f, 0.02f, 0.10f);
        PlayerSettings.SplashScreen.blurBackgroundImage = false;
        PlayerSettings.SplashScreen.overlayOpacity = 0f;
        Step("splash logo");
        PlayerSettings.SplashScreen.logos = new[] { PlayerSettings.SplashScreenLogo.Create(SplashSeconds, logo) };
        PlayerSettings.virtualRealitySplashScreen = AssetDatabase.LoadAssetAtPath<Texture2D>(SplashVr);

        // ---- app name + icons
        Step("app name + icons");
        PlayerSettings.productName = AppName;
        var full = AssetDatabase.LoadAssetAtPath<Texture2D>(IconFull);
        var back = AssetDatabase.LoadAssetAtPath<Texture2D>(IconBack);
        var fore = AssetDatabase.LoadAssetAtPath<Texture2D>(IconFore);
        if (full != null)
        {
            // default icon (used where no platform icon is set, e.g. older launchers)
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { full }, IconKind.Application);
            // Android adaptive icon (Unity 6.6 only has adaptive icons for Android): background + foreground layer
            if (back != null && fore != null) SetAndroidIcons(AndroidPlatformIconKind.Adaptive, back, fore);
        }

        // ---- start Android in normal (non-VR) mode so the splash is a normal full-screen picture
        Step("XR start-up");
        bool xrChanged = StopXrOnLaunch("Android Settings");

        Step("save");
        AssetDatabase.SaveAssets();
        Debug.Log("[Space Math Rescue] Splash screen, app icon and app name set." +
                  (xrChanged ? " Android now starts without VR; DisableVR starts VR when the game scene loads." : ""));
    }

    static void Step(string what) { Debug.Log("[Space Math Rescue] Apply splash + icon: " + what); }

    [MenuItem("Space Math Rescue/Splash + Icon/Open Player Settings (preview the splash there)", false, 42)]
    static void OpenPlayerSettings() { SettingsService.OpenProjectSettings("Project/Player"); }

    static void SetAndroidIcons(PlatformIconKind kind, params Texture2D[] layers)
    {
        var icons = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, kind);
        foreach (var icon in icons) icon.SetTextures(layers);   // adaptive: background, foreground
        PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, kind, icons);
    }

    /// <summary>Turns off "Initialize XR on Startup" for one build target (the XR Plug-in Management checkbox).</summary>
    static bool StopXrOnLaunch(string settingsName)
    {
        foreach (var o in AssetDatabase.LoadAllAssetsAtPath(XrSettingsPath))
        {
            if (o == null || o.name != settingsName) continue;
            var so = new SerializedObject(o);
            var p = so.FindProperty("m_InitManagerOnStart");
            if (p == null || !p.boolValue) return false;
            p.boolValue = false;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(o);
            return true;
        }
        return false;
    }

    static void ImportAsSprite(string path, int maxSize, bool sharpText)
    {
        var ti = AssetImporter.GetAtPath(path) as TextureImporter;
        if (ti == null) return;
        ti.textureType = TextureImporterType.Sprite;
        ti.spriteImportMode = SpriteImportMode.Single;
        var s = new TextureImporterSettings();
        ti.ReadTextureSettings(s);
        s.spriteMeshType = SpriteMeshType.FullRect;      // logos must be Full Rect or they get stretched
        s.spriteGenerateFallbackPhysicsShape = false;
        ti.SetTextureSettings(s);
        ti.mipmapEnabled = false;
        ti.alphaIsTransparency = true;
        ti.wrapMode = TextureWrapMode.Clamp;
        ti.maxTextureSize = maxSize;
        ti.textureCompression = sharpText ? TextureImporterCompression.Uncompressed : TextureImporterCompression.CompressedHQ;
        ti.SaveAndReimport();
    }

    static void ImportAsTexture(string path, int maxSize, bool compressed, bool mipmaps = false)
    {
        var ti = AssetImporter.GetAtPath(path) as TextureImporter;
        if (ti == null) return;
        ti.textureType = TextureImporterType.Default;
        ti.npotScale = TextureImporterNPOTScale.None;
        ti.mipmapEnabled = mipmaps;
        if (mipmaps) { ti.filterMode = FilterMode.Trilinear; ti.anisoLevel = 4; }
        ti.alphaIsTransparency = true;
        ti.wrapMode = TextureWrapMode.Clamp;
        ti.maxTextureSize = maxSize;
        ti.textureCompression = compressed ? TextureImporterCompression.CompressedHQ : TextureImporterCompression.Uncompressed;
        ti.SaveAndReimport();
    }

    // ------------------------------------------------------------------ splash background capture

    [MenuItem("Space Math Rescue/Splash + Icon/Capture Splash Background Candidates", false, 41)]
    public static void CaptureCandidates()
    {
        var player = Object.FindAnyObjectByType<SMRPlayerCamera>(FindObjectsInactive.Include);
        Vector3 eye = player != null ? player.transform.position : new Vector3(0f, 1.6f, 0f);
        Directory.CreateDirectory(CaptureDir);

        // optional exact angles: Generated/SplashShots/poses.txt, one "yaw pitch fov width height" per line
        string posesFile = CaptureDir + "/poses.txt";
        if (File.Exists(posesFile))
        {
            int n = 0;
            foreach (var line in File.ReadAllLines(posesFile))
            {
                var v = line.Split(new[] { ' ', '\t' }, System.StringSplitOptions.RemoveEmptyEntries);
                if (v.Length < 5 || line.TrimStart().StartsWith("#")) continue;
                float yawF = float.Parse(v[0], System.Globalization.CultureInfo.InvariantCulture);
                float pitchF = float.Parse(v[1], System.Globalization.CultureInfo.InvariantCulture);
                float fov = float.Parse(v[2], System.Globalization.CultureInfo.InvariantCulture);
                int pw = int.Parse(v[3]), ph = int.Parse(v[4]);
                var shot = Render(eye, yawF, pitchF, pw, ph, fov);
                File.WriteAllBytes(CaptureDir + "/pose_" + n++ + ".png", shot.EncodeToPNG());
                Object.DestroyImmediate(shot);
            }
            AssetDatabase.Refresh();
            Debug.Log("[Space Math Rescue] Saved " + n + " splash background shots from poses.txt to " + CaptureDir + ".");
            return;
        }

        const int cols = 4, rows = 6, w = 1920, h = 1080, tw = 480, th = 270;
        var sheet = new Texture2D(cols * tw, rows * th, TextureFormat.RGB24, false);
        int i = 0;
        foreach (float pitch in new[] { -8f, 12f })
            for (int yaw = 0; yaw < 360; yaw += 30, i++)
            {
                var full = Render(eye, yaw, pitch, w, h);
                File.WriteAllBytes(CaptureDir + "/shot_y" + yaw + "_p" + (int)pitch + ".png", full.EncodeToPNG());
                var small = Render(eye, yaw, pitch, tw, th);
                sheet.SetPixels(i % cols * tw, (rows - 1 - i / cols) * th, tw, th, small.GetPixels());
                Object.DestroyImmediate(full);
                Object.DestroyImmediate(small);
            }
        sheet.Apply();
        File.WriteAllBytes(CaptureDir + "/_contact_sheet.png", sheet.EncodeToPNG());
        Object.DestroyImmediate(sheet);
        AssetDatabase.Refresh();
        Debug.Log("[Space Math Rescue] Saved 24 splash background candidates to " + CaptureDir + " (see _contact_sheet.png).");
    }

    /// <summary>Renders the space scene from the player's eye, with the player rig and the game UI hidden.</summary>
    static Texture2D Render(Vector3 eye, float yaw, float pitch, int w, int h, float fov = 50f)
    {
        var scene = EditorSceneManager.GetActiveScene();
        var hidden = new System.Collections.Generic.List<GameObject>();
        foreach (var root in scene.GetRootGameObjects())
            if (root.activeSelf && (root.name == "Player" || root.name == "SpaceMathRescue")) { root.SetActive(false); hidden.Add(root); }

        var go = new GameObject("SMR Splash Camera") { hideFlags = HideFlags.HideAndDontSave };
        var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        try
        {
            go.transform.SetPositionAndRotation(eye, Quaternion.Euler(-pitch, yaw, 0f));
            var cam = go.AddComponent<Camera>();
            cam.fieldOfView = fov;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 6000f;
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.allowHDR = false;
            var data = go.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            data.antialiasingQuality = AntialiasingQuality.High;
            cam.targetTexture = rt;
            cam.Render();
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            cam.targetTexture = null;
        }
        finally
        {
            Object.DestroyImmediate(go);
            rt.Release();
            Object.DestroyImmediate(rt);
            foreach (var root in hidden) root.SetActive(true);
        }
        return tex;
    }

    // ------------------------------------------------------------------ intro splash in the game scene

    const string IntroMenu = "Space Math Rescue/Intro Splash In Game (ticked = shown)";
    const string IntroMatPath = "Assets/SpaceMathRescue/Materials/SMR_IntroSplash.mat";

    /// <summary>Adds the in-VR intro splash under the game object (used by the scene builder too).</summary>
    public static SMRIntroSplash AddIntroSplash(Transform gameRoot)
    {
        var splash = gameRoot.GetComponentInChildren<SMRIntroSplash>(true);
        if (splash == null)
        {
            var go = new GameObject("Intro Splash (untick Show When Scene Opens to skip)");
            go.transform.SetParent(gameRoot, false);
            splash = go.AddComponent<SMRIntroSplash>();
        }
        splash.material = IntroMaterial();
        if (Mathf.Approximately(splash.width, 3.3f)) splash.width = 4.6f;   // first version was too small in the headset
        EditorUtility.SetDirty(splash);
        return splash;
    }

    static Material IntroMaterial()
    {
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(SplashVr);
        var mat = AssetDatabase.LoadAssetAtPath<Material>(IntroMatPath);
        if (mat == null)
        {
            var shader = Shader.Find("Sprites/Default");
            if (shader == null) return null;
            mat = new Material(shader) { name = "SMR_IntroSplash" };
            AssetDatabase.CreateAsset(mat, IntroMatPath);
        }
        mat.mainTexture = tex;
        mat.color = Color.white;
        mat.renderQueue = 3000;
        EditorUtility.SetDirty(mat);
        return mat;
    }

    [MenuItem(IntroMenu, false, 4)]
    public static void ToggleIntroSplash()
    {
        var game = Object.FindAnyObjectByType<SMRGame>(FindObjectsInactive.Include);
        if (game == null) { EditorUtility.DisplayDialog(AppName, "Open the SpaceMathRescue scene first.", "OK"); return; }
        var splash = game.GetComponentInChildren<SMRIntroSplash>(true);
        if (splash == null) { ImportAsTexture(SplashVr, 2048, true, true); splash = AddIntroSplash(game.transform); splash.showWhenSceneOpens = true; }
        else { Undo.RecordObject(splash, "Intro splash on/off"); splash.showWhenSceneOpens = !splash.showWhenSceneOpens; }
        EditorUtility.SetDirty(splash);
        if (!EditorApplication.isPlaying)
        {
            EditorSceneManager.MarkSceneDirty(splash.gameObject.scene);
            EditorSceneManager.SaveScene(splash.gameObject.scene);
        }
        Debug.Log("[Space Math Rescue] Intro splash in the game scene: " + (splash.showWhenSceneOpens ? "ON" : "OFF") + ".");
    }

    [MenuItem(IntroMenu, true)]
    static bool ToggleIntroSplashValidate()
    {
        var splash = Object.FindAnyObjectByType<SMRIntroSplash>(FindObjectsInactive.Include);
        Menu.SetChecked(IntroMenu, splash != null && splash.showWhenSceneOpens);
        return Object.FindAnyObjectByType<SMRGame>(FindObjectsInactive.Include) != null;
    }

    // ------------------------------------------------------------------ FPS counter switch

    const string FpsMenu = "Space Math Rescue/FPS Counter (ticked = shown)";

    [MenuItem(FpsMenu, false, 3)]
    public static void ToggleFpsCounter()
    {
        var fps = Object.FindAnyObjectByType<SMRFpsCounter>(FindObjectsInactive.Include);
        if (fps == null)
        {
            EditorUtility.DisplayDialog(AppName, "No FPS counter in the open scene. Open the SpaceMathRescue scene first.", "OK");
            return;
        }
        if (!EditorApplication.isPlaying) Undo.RecordObject(fps, "Show or hide FPS counter");
        fps.show = !fps.show;
        if (!EditorApplication.isPlaying)
        {
            EditorUtility.SetDirty(fps);
            EditorSceneManager.MarkSceneDirty(fps.gameObject.scene);
            EditorSceneManager.SaveScene(fps.gameObject.scene);
        }
        Debug.Log("[Space Math Rescue] FPS counter " + (fps.show ? "shown" : "hidden") +
                  (EditorApplication.isPlaying ? " (Play mode only - stop Play and use the menu again to keep it)." : " - scene saved."));
    }

    [MenuItem(FpsMenu, true)]
    static bool ToggleFpsCounterValidate()
    {
        var fps = Object.FindAnyObjectByType<SMRFpsCounter>(FindObjectsInactive.Include);
        Menu.SetChecked(FpsMenu, fps != null && fps.show);
        return fps != null;
    }
}
