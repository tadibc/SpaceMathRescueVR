using System.Collections.Generic;
using System.IO;
using SpaceMathRescue;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

/// <summary>
/// Menu: Space Math Rescue > Build Game Scene
/// Creates Assets/SpaceMathRescue/Scenes/SpaceMathRescue.unity with:
///  - your Cardboard camera rig (copied from the Hello Cardboard scene) + the CardboardInteract Interactor prefab
///  - space environment (star field, sun, warp streaks), destination planets, the escort rocket
///  - all game managers, wired up
/// and puts the scene in Build Settings right after the DPI ruler scenes.
/// Re-run it any time (e.g. after dropping new models into Assets/SpaceMathRescue/MyModels/...).
/// The moving universe (planets, station, ships, skies, music...) comes from SpaceMathRescueCosmos.
/// </summary>
public static class SpaceMathRescueBuilder
{
    const string Root = "Assets/SpaceMathRescue";
    const string MatDir = Root + "/Materials";
    const string TexDir = Root + "/Textures";
    const string SceneDir = Root + "/Scenes";
    const string ScenePath = SceneDir + "/SpaceMathRescue.unity";
    const string MyModels = Root + "/MyModels";
    const string MyPlanets = MyModels + "/Planets";
    const string MyAsteroids = MyModels + "/Asteroids";
    const string MyRockets = MyModels + "/Rockets";

    const string InteractorPath = "Assets/CardboardInteract/Interactor.prefab";
    const string HelloCardboardPath = "Assets/Samples/Cardboard XR Plugin (DPI Calibration Fork)/1.32.0-dpi.1/Hello Cardboard/Scenes/HelloCardboard.unity";
    const string SciFiPlanet = "Assets/FreeSciFi/Prefabs/PlanetAsteroids/Tinniuq Planet.prefab";
    const string SciFiAsteroidBlue = "Assets/FreeSciFi/Prefabs/PlanetAsteroids/Asteroid Lava Blue.prefab";
    const string SciFiAsteroidRed = "Assets/FreeSciFi/Prefabs/PlanetAsteroids/Asteroid Lava Red.prefab";
    const string SciFiShip = "Assets/FreeSciFi/Prefabs/PolygonSpaceship/StarSparrow_1_LP_Red.prefab";

    class Mats
    {
        public Material rock, crystal, metal, metalDark, pupBody, pupBody2, eyeWhite, eyeBlack;
        public Material glowBlue, glowGreen, glowGold, glowRed;
        public Material panel, beam, halo, fade, particle;
        public Material planetBlue, planetPurple, planetMoon, planetRing, rocketWhite, rocketRed;
    }

    [MenuItem("Space Math Rescue/Build Game Scene", false, 0)]
    public static void Build()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        EnsureFolder(Root);
        EnsureFolder(MatDir);
        EnsureFolder(TexDir);
        EnsureFolder(SceneDir);
        EnsureFolder(MyModels);
        EnsureFolder(MyPlanets);
        EnsureFolder(MyAsteroids);
        EnsureFolder(MyRockets);

        var mats = MakeMaterials();
        AssetDatabase.SaveAssets();

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        SetupRenderSettings();

        var player = BuildRig(scene);
        SpaceMathRescueCosmos.Result cosmos = null;
        if (SpaceMathRescueCosmos.HasDownloads)
            cosmos = SpaceMathRescueCosmos.Build(mats.glowBlue, mats.glowGold, mats.glowRed, mats.glowGreen, mats.particle, mats.beam, mats.metalDark);
        BuildSun(cosmos != null ? cosmos.sunDirection : Quaternion.Euler(30f, -50f, 0f) * Vector3.back);
        var starMat = SpriteMat("SMR_StarDot", Color.white, SoftDotTexture());
        starMat.renderQueue = 2900;   // background: drawn before the see-through panels
        var stars = BuildStarField(starMat);
        var streaks = BuildWarpStreaks(mats.particle);
        string[] planetNames;
        string[] planetKeys = new string[0];
        Transform[] planets;
        if (cosmos != null && cosmos.destinations != null && cosmos.destinations.Length >= 3)
        {
            planets = cosmos.destinations;
            planetNames = cosmos.destinationNames;
            planetKeys = cosmos.destinationKeys;
        }
        else planets = BuildPlanets(mats, out planetNames);
        var escort = BuildEscort(mats);
        BuildGame(mats, planets, planetNames, planetKeys, escort, streaks, stars, cosmos);
        var cam = player.GetComponentInChildren<Camera>(true);
        if (cosmos != null && cosmos.titleSky != null)
        {
            RenderSettings.skybox = cosmos.titleSky;
            cam.clearFlags = CameraClearFlags.Skybox;
        }
        SpaceMathRescueCosmos.PostFX(cam);

        Selection.activeGameObject = player;
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        AddToBuildSettings(ScenePath);
        AssetDatabase.SaveAssets();

        Debug.Log("[Space Math Rescue] Scene built at " + ScenePath +
                  ". Press Play: hold RIGHT mouse to look, LEFT click = tap, hold LEFT = hold, Q/E = tilt head.");
        EditorUtility.DisplayDialog("Space Math Rescue",
            "Scene built and added to Build Settings (after the DPI ruler scenes).\n\n" +
            "Play-test in the Editor:\n" +
            "  - hold RIGHT mouse + move = look around (or WASD / arrows)\n" +
            "  - LEFT click = tap the Cardboard screen\n" +
            "  - hold LEFT button = hold the screen\n" +
            "  - Q / E = tilt your head (warp button)\n", "Let's fly!");
    }

    [MenuItem("Space Math Rescue/Open Game Scene", false, 1)]
    public static void Open()
    {
        if (!File.Exists(ScenePath)) { Build(); return; }
        if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
    }

    [MenuItem("Space Math Rescue/Reset Saved Progress (PlayerPrefs)", false, 20)]
    public static void ResetProgress()
    {
        PlayerPrefs.DeleteKey("SMR_stars");
        PlayerPrefs.DeleteKey("SMR_pups");
        for (int b = 0; b < 3; b++) PlayerPrefs.DeleteKey("SMR_progress_" + b);
        for (int g = 1; g <= 6; g++) PlayerPrefs.DeleteKey("SMR_progress_g" + g);
        PlayerPrefs.DeleteKey("SMR_lang");
        PlayerPrefs.Save();
        Debug.Log("[Space Math Rescue] Saved progress cleared.");
    }

    [MenuItem("Space Math Rescue/Test: Start At Last Planet", false, 21)]
    public static void StartAtLastPlanet()
    {
        for (int g = 1; g <= 6; g++) PlayerPrefs.SetInt("SMR_progress_g" + g, 2);
        PlayerPrefs.Save();
        Debug.Log("[Space Math Rescue] Next campaign starts at planet 3 (to test the victory and the eclipse).");
    }

    /// <summary>Camera guard (ignores/switches off the ruler scenes' leftover camera) and the FPS counter.</summary>
    static void AddCameraTools(Camera cam)
    {
        if (cam == null) return;
        if (cam.GetComponent<SMRPlayerCamera>() == null) cam.gameObject.AddComponent<SMRPlayerCamera>();
        var fps = cam.GetComponent<SMRFpsCounter>();
        if (fps == null) fps = cam.gameObject.AddComponent<SMRFpsCounter>();
        fps.localPosition = new Vector3(0.22f, 0.34f, 1f);   // top-right of the view, clear of the board's text
    }

    [MenuItem("Space Math Rescue/Add Camera Fix + FPS Counter + FrameRateFix to Open Scene", false, 2)]
    public static void AddToolsToOpenScene()
    {
        Camera cam = null;
        foreach (var c in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (c.GetComponentInParent<SMRDesktopControls>() != null || c.CompareTag("MainCamera")) { cam = c; break; }
        if (cam == null) { EditorUtility.DisplayDialog("Space Math Rescue", "No player camera found in the open scene.", "OK"); return; }
        AddCameraTools(cam);
        var game = Object.FindAnyObjectByType<SMRGame>(FindObjectsInactive.Include);
        if (game != null && game.GetComponent<SMRFrameRate>() == null) game.gameObject.AddComponent<SMRFrameRate>();
        EditorSceneManager.MarkSceneDirty(cam.gameObject.scene);
        EditorSceneManager.SaveScene(cam.gameObject.scene);
        Debug.Log("[Space Math Rescue] Added SMRPlayerCamera + SMRFpsCounter to '" + cam.name + "' and SMRFrameRate (FrameRateFix) to the game object, and saved the scene.");
    }

    [MenuItem("Space Math Rescue/Test: Play With Leftover Ruler Camera", false, 53)]
    public static void TestLeftoverCamera()
    {
        SessionState.SetBool(SMRLeftoverCameraTest.Key, true);
        EditorApplication.isPlaying = true;
    }

    // ------------------------------------------------------------------ materials

    static Mats MakeMaterials()
    {
        var m = new Mats();
        m.rock = Lit("SMR_Rock", new Color(0.45f, 0.38f, 0.33f), 0.1f, 0f);
        m.crystal = Lit("SMR_Crystal", new Color(0.4f, 0.9f, 1f), 0.9f, 0f, new Color(0.25f, 0.6f, 0.7f));
        m.metal = Lit("SMR_Metal", new Color(0.62f, 0.66f, 0.72f), 0.55f, 0.6f);
        m.metalDark = Lit("SMR_MetalDark", new Color(0.15f, 0.17f, 0.22f), 0.4f, 0.3f);
        m.pupBody = Lit("SMR_PupGreen", new Color(0.45f, 0.92f, 0.5f), 0.6f, 0f, new Color(0.05f, 0.15f, 0.05f));
        m.pupBody2 = Lit("SMR_PupPurple", new Color(0.78f, 0.55f, 1f), 0.6f, 0f, new Color(0.12f, 0.06f, 0.15f));
        m.eyeWhite = Unlit("SMR_EyeWhite", Color.white);
        m.eyeBlack = Unlit("SMR_EyeBlack", new Color(0.04f, 0.04f, 0.07f));
        // glows are brighter than white so the bloom makes them shine
        m.glowBlue = Lit("SMR_GlowBlue", new Color(0.2f, 0.7f, 1f), 0.8f, 0f, new Color(0.3f, 0.8f, 1f) * 2.4f);
        m.glowGreen = Lit("SMR_GlowGreen", new Color(0.3f, 1f, 0.5f), 0.8f, 0f, new Color(0.3f, 1f, 0.5f) * 2f);
        m.glowGold = Lit("SMR_GlowGold", new Color(1f, 0.8f, 0.2f), 0.85f, 0.3f, new Color(1f, 0.72f, 0.12f) * 2f);
        m.glowRed = Lit("SMR_GlowRed", new Color(1f, 0.25f, 0.2f), 0.8f, 0f, new Color(1f, 0.2f, 0.15f) * 2.2f);

        m.panel = SpriteMat("SMR_Panel", Color.white, null);
        m.panel.renderQueue = SMRArt.PanelQueue;   // panels draw before the text that sits on them
        m.beam = SpriteMat("SMR_Beam", Color.white, null);
        m.halo = SpriteMat("SMR_Halo", Color.white, null);
        m.fade = SpriteMat("SMR_Fade", new Color(0f, 0f, 0f, 0f), null);
        m.particle = SpriteMat("SMR_Particle", Color.white, SoftDotTexture());

        m.planetBlue = Lit("SMR_PlanetBluebell", new Color(0.3f, 0.55f, 1f), 0.35f, 0f, new Color(0.02f, 0.05f, 0.12f));
        m.planetPurple = Lit("SMR_PlanetZorbo", new Color(0.72f, 0.35f, 0.92f), 0.3f, 0f, new Color(0.08f, 0.02f, 0.1f));
        m.planetMoon = Lit("SMR_Moon", new Color(0.72f, 0.72f, 0.78f), 0.1f, 0f);
        m.planetRing = SpriteMat("SMR_PlanetRing", new Color(0.85f, 0.92f, 1f, 0.35f), null);
        m.rocketWhite = Lit("SMR_RocketWhite", new Color(0.92f, 0.93f, 0.96f), 0.6f, 0.2f);
        m.rocketRed = Lit("SMR_RocketRed", new Color(0.9f, 0.2f, 0.2f), 0.6f, 0.1f);
        return m;
    }

    static Shader FindShader(params string[] names)
    {
        foreach (var n in names)
        {
            var s = Shader.Find(n);
            if (s != null) return s;
        }
        Debug.LogWarning("[Space Math Rescue] None of these shaders were found: " + string.Join(", ", names));
        return Shader.Find("Hidden/InternalErrorShader");
    }

    static Material GetOrCreate(string name, Shader shader)
    {
        string path = MatDir + "/" + name + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
        }
        else if (mat.shader != shader) mat.shader = shader;
        return mat;
    }

    static Material Lit(string name, Color color, float smoothness, float metallic, Color? emission = null)
    {
        var mat = GetOrCreate(name, FindShader("Universal Render Pipeline/Lit", "Standard"));
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
        if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", smoothness);
        if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
        if (emission.HasValue && mat.HasProperty("_EmissionColor"))
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", emission.Value);
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }
        else
        {
            mat.DisableKeyword("_EMISSION");
        }
        mat.enableInstancing = true;
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static Material Unlit(string name, Color color)
    {
        var mat = GetOrCreate(name, FindShader("Universal Render Pipeline/Unlit", "Unlit/Color"));
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
        mat.enableInstancing = true;
        EditorUtility.SetDirty(mat);
        return mat;
    }

    /// <summary>Simple alpha-blended, double-sided, vertex-coloured material - works in URP and for particles / lines.</summary>
    static Material SpriteMat(string name, Color color, Texture2D tex)
    {
        var mat = GetOrCreate(name, FindShader("Sprites/Default", "Universal Render Pipeline/Unlit"));
        mat.color = color;
        if (tex != null) mat.mainTexture = tex;
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static Texture2D SoftDotTexture()
    {
        string path = TexDir + "/SMR_SoftDot.png";
        if (!File.Exists(path))
        {
            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f) / size * 2f - 1f;
                    float dy = (y + 0.5f) / size * 2f - 1f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(1f - d);
                    a = a * a * (3f - 2f * a);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);
            var ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti != null)
            {
                ti.alphaIsTransparency = true;
                ti.wrapMode = TextureWrapMode.Clamp;
                ti.mipmapEnabled = true;
                ti.SaveAndReimport();
            }
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    // ------------------------------------------------------------------ scene pieces

    static void SetupRenderSettings()
    {
        RenderSettings.skybox = null;
        RenderSettings.fog = false;
        // colourful three-colour ambient: violet from above, blue at the horizon, warm from below
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.42f, 0.36f, 0.62f);
        RenderSettings.ambientEquatorColor = new Color(0.3f, 0.36f, 0.55f);
        RenderSettings.ambientGroundColor = new Color(0.32f, 0.22f, 0.3f);
        RenderSettings.ambientIntensity = 1f;
    }

    static GameObject BuildRig(Scene scene)
    {
        GameObject player = null;

        // 1) copy the working Cardboard camera rig from the Hello Cardboard sample (TrackedPoseDriver etc.)
        if (File.Exists(HelloCardboardPath))
        {
            Scene src = default(Scene);
            try
            {
                src = EditorSceneManager.OpenScene(HelloCardboardPath, OpenSceneMode.Additive);
                GameObject srcPlayer = null;
                foreach (var go in src.GetRootGameObjects())
                    if (go.GetComponentInChildren<Camera>(true) != null) { srcPlayer = go; break; }
                if (srcPlayer != null)
                {
                    SceneManager.SetActiveScene(scene);
                    player = Object.Instantiate(srcPlayer);
                }
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[Space Math Rescue] Could not copy the Hello Cardboard rig, creating one instead. " + e.Message);
            }
            finally
            {
                if (src.IsValid()) EditorSceneManager.CloseScene(src, true);
                SceneManager.SetActiveScene(scene);
            }
        }

        // 2) or build one
        if (player == null) player = CreateRig();

        player.name = "Player";
        player.transform.position = Vector3.zero;
        player.transform.rotation = Quaternion.identity;
        if (player.scene != scene) SceneManager.MoveGameObjectToScene(player, scene);

        var cam = player.GetComponentInChildren<Camera>(true);
        cam.gameObject.tag = "MainCamera";
        cam.transform.localPosition = Vector3.zero;
        cam.transform.localRotation = Quaternion.identity;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.005f, 0.008f, 0.03f, 1f);
        cam.nearClipPlane = 0.05f;
        cam.farClipPlane = 1500f;

        // remove the sample's own reticle - CardboardInteract brings its own
        var kill = new List<GameObject>();
        foreach (Transform child in cam.transform) kill.Add(child.gameObject);
        foreach (var k in kill) Object.DestroyImmediate(k);

        var interactorPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(InteractorPath);
        if (interactorPrefab != null)
        {
            var inter = (GameObject)PrefabUtility.InstantiatePrefab(interactorPrefab, cam.transform);
            inter.transform.localPosition = Vector3.zero;
            inter.transform.localRotation = Quaternion.identity;
        }
        else Debug.LogError("[Space Math Rescue] " + InteractorPath + " not found - import the CardboardInteractor package.");

        if (player.GetComponent<SMRDesktopControls>() == null) player.AddComponent<SMRDesktopControls>();
        AddCameraTools(cam);
        return player;
    }

    static GameObject CreateRig()
    {
        var player = new GameObject("Player");
        var camGo = new GameObject("Main Camera");
        camGo.transform.SetParent(player.transform, false);
        camGo.tag = "MainCamera";
        camGo.AddComponent<Camera>();
        camGo.AddComponent<AudioListener>();
        var tpd = camGo.AddComponent<UnityEngine.InputSystem.XR.TrackedPoseDriver>();
        tpd.trackingType = UnityEngine.InputSystem.XR.TrackedPoseDriver.TrackingType.RotationAndPosition;
        tpd.positionInput = new InputActionProperty(new InputAction("Position Input", InputActionType.Value, "<XRHMD>/centerEyePosition", null, null, "Vector3"));
        tpd.rotationInput = new InputActionProperty(new InputAction("Rotation Input", InputActionType.Value, "<XRHMD>/centerEyeRotation", null, null, "Quaternion"));
        return player;
    }

    static void BuildSun(Vector3 sunDirection)
    {
        var sun = new GameObject("Sun");
        var l = sun.AddComponent<Light>();
        l.type = LightType.Directional;
        l.intensity = 1.35f;
        l.color = new Color(1f, 0.95f, 0.88f);
        l.shadows = LightShadows.None;
        sun.transform.rotation = Quaternion.LookRotation(-sunDirection.normalized, Vector3.up);   // light comes from the visible Sun
    }

    static GameObject BuildStarField(Material mat)
    {
        var go = new GameObject("StarField");
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.loop = false;
        main.duration = 1f;
        main.playOnAwake = true;
        main.startLifetime = 1000000f;
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(1.6f, 4.2f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.7f, 0.82f, 1f), new Color(1f, 0.95f, 0.8f));
        main.maxParticles = 1600;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;

        var em = ps.emission;
        em.rateOverTime = 0f;
        em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)1500) });

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 450f;
        shape.radiusThickness = 0f;

        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = mat;
        r.renderMode = ParticleSystemRenderMode.Billboard;
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.receiveShadows = false;
        return go;
    }

    static ParticleSystem BuildWarpStreaks(Material mat)
    {
        var go = new GameObject("WarpStreaks");
        go.transform.position = new Vector3(0f, 0f, 170f);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.loop = true;
        main.duration = 1f;
        main.playOnAwake = false;
        main.startLifetime = 1.5f;
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.3f, 0.7f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.6f, 0.85f, 1f), Color.white);
        main.maxParticles = 800;
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        var em = ps.emission;
        em.rateOverTime = 350f;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(150f, 100f, 30f);

        var vel = ps.velocityOverLifetime;
        vel.enabled = true;
        vel.space = ParticleSystemSimulationSpace.World;
        vel.x = new ParticleSystem.MinMaxCurve(0f);
        vel.y = new ParticleSystem.MinMaxCurve(0f);
        vel.z = new ParticleSystem.MinMaxCurve(-180f);

        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = mat;
        r.renderMode = ParticleSystemRenderMode.Stretch;
        r.velocityScale = 0.12f;
        r.lengthScale = 2f;
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.receiveShadows = false;
        return ps;
    }

    /// <summary>Planets: your own (MyModels/Planets) first, then the FreeSciFi planet, then two made from spheres.</summary>
    static Transform[] BuildPlanets(Mats m, out string[] names)
    {
        var root = new GameObject("Planets").transform;
        var list = new List<Transform>();
        var nameList = new List<string>();

        foreach (var prefab in FindModels(MyPlanets))
        {
            if (list.Count >= 3) break;
            list.Add(PlanetFromModel(root, prefab, prefab.name));
            nameList.Add(prefab.name);
        }

        if (list.Count < 3)
        {
            var sciFi = AssetDatabase.LoadAssetAtPath<GameObject>(SciFiPlanet);
            if (sciFi != null) { list.Add(PlanetFromModel(root, sciFi, "Tinniuq")); nameList.Add("Tinniuq"); }
        }
        if (list.Count < 3) { list.Add(SpherePlanet(root, "Bluebell", m.planetBlue, m.planetRing, null)); nameList.Add("Bluebell"); }
        if (list.Count < 3) { list.Add(SpherePlanet(root, "Zorbo", m.planetPurple, null, m.planetMoon)); nameList.Add("Zorbo"); }
        if (list.Count < 3) { list.Add(SpherePlanet(root, "Pebble", m.planetMoon, m.planetRing, null)); nameList.Add("Pebble"); }

        // park them where the game shows them (far away), only the first one visible in the editor
        Vector3 far = new Vector3(-0.8f, 0.35f, 1f).normalized * 320f;
        for (int i = 0; i < list.Count; i++)
        {
            list[i].position = far;
            list[i].localScale = Vector3.one * 28f;
            list[i].gameObject.SetActive(i == 0);
        }

        names = nameList.ToArray();
        return list.ToArray();
    }

    static Transform PlanetFromModel(Transform parent, GameObject prefab, string name)
    {
        var container = new GameObject("Planet_" + name).transform;
        container.SetParent(parent, false);
        var spinner = new GameObject("Spin").transform;
        spinner.SetParent(container, false);
        var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, spinner);
        Unpack(inst);
        Normalize(inst, spinner, 1f);
        SMRUtil.StripPhysics(inst);
        var spin = spinner.gameObject.AddComponent<Spin>();
        spin.degreesPerSecond = new Vector3(0f, 4f, 0f);
        return container;
    }

    static Transform SpherePlanet(Transform parent, string name, Material body, Material ring, Material moon)
    {
        var container = new GameObject("Planet_" + name).transform;
        container.SetParent(parent, false);
        var spinner = new GameObject("Spin").transform;
        spinner.SetParent(container, false);
        var s = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        s.name = "Body";
        Object.DestroyImmediate(s.GetComponent<Collider>());
        s.transform.SetParent(spinner, false);
        s.GetComponent<Renderer>().sharedMaterial = body;
        var spin = spinner.gameObject.AddComponent<Spin>();
        spin.degreesPerSecond = new Vector3(0f, 5f, 0f);

        if (ring != null)
        {
            var r = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            r.name = "Ring";
            Object.DestroyImmediate(r.GetComponent<Collider>());
            r.transform.SetParent(container, false);
            r.transform.localScale = new Vector3(2f, 0.002f, 2f);
            r.transform.localRotation = Quaternion.Euler(18f, 0f, 12f);
            r.GetComponent<Renderer>().sharedMaterial = ring;
        }
        if (moon != null)
        {
            var orbit = new GameObject("MoonOrbit").transform;
            orbit.SetParent(container, false);
            var o = orbit.gameObject.AddComponent<Spin>();
            o.degreesPerSecond = new Vector3(0f, 10f, 0f);
            var mm = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            mm.name = "Moon";
            Object.DestroyImmediate(mm.GetComponent<Collider>());
            mm.transform.SetParent(orbit, false);
            mm.transform.localPosition = new Vector3(0.95f, 0.15f, 0f);
            mm.transform.localScale = Vector3.one * 0.22f;
            mm.GetComponent<Renderer>().sharedMaterial = moon;
        }
        return container;
    }

    /// <summary>The escort rescue rocket that flies next to you - pods are beamed into it.</summary>
    static Transform BuildEscort(Mats m)
    {
        var root = new GameObject("EscortRocket").transform;
        root.position = new Vector3(9f, -1.8f, 6.5f);
        var model = new GameObject("Model").transform;
        model.SetParent(root, false);

        GameObject prefab = null;
        foreach (var p in FindModels(MyRockets)) { prefab = p; break; }
        if (prefab == null) prefab = AssetDatabase.LoadAssetAtPath<GameObject>(SciFiShip);

        if (prefab != null)
        {
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, model);
            Unpack(inst);
            Normalize(inst, model, 4.5f);
            SMRUtil.StripPhysics(inst);
        }
        else
        {
            // simple rocket out of primitives
            Part(PrimitiveType.Capsule, model, m.rocketWhite, Vector3.zero, new Vector3(0.9f, 1.6f, 0.9f), new Vector3(90f, 0f, 0f));
            Part(PrimitiveType.Sphere, model, m.rocketRed, new Vector3(0f, 0f, 1.45f), new Vector3(0.7f, 0.7f, 0.9f), Vector3.zero);
            Part(PrimitiveType.Sphere, model, m.glowBlue, new Vector3(0f, 0.3f, 0.7f), Vector3.one * 0.35f, Vector3.zero);
            Part(PrimitiveType.Cube, model, m.rocketRed, new Vector3(0.6f, 0f, -1.1f), new Vector3(0.7f, 0.08f, 0.6f), Vector3.zero);
            Part(PrimitiveType.Cube, model, m.rocketRed, new Vector3(-0.6f, 0f, -1.1f), new Vector3(0.7f, 0.08f, 0.6f), Vector3.zero);
            Part(PrimitiveType.Cube, model, m.rocketRed, new Vector3(0f, 0.6f, -1.1f), new Vector3(0.08f, 0.7f, 0.6f), Vector3.zero);
        }
        // engine glow
        Part(PrimitiveType.Sphere, root, m.glowBlue, new Vector3(0f, 0f, -2.4f), new Vector3(0.6f, 0.6f, 0.3f), Vector3.zero);
        return root;
    }

    static void Part(PrimitiveType t, Transform parent, Material mat, Vector3 pos, Vector3 scale, Vector3 euler)
    {
        var go = GameObject.CreatePrimitive(t);
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        go.transform.localRotation = Quaternion.Euler(euler);
        go.GetComponent<Renderer>().sharedMaterial = mat;
    }

    static void BuildGame(Mats m, Transform[] planets, string[] planetNames, string[] planetKeys, Transform escort, ParticleSystem streaks, GameObject stars, SpaceMathRescueCosmos.Result cosmos)
    {
        var go = new GameObject("SpaceMathRescue");

        var art = go.AddComponent<SMRArt>();
        var asteroids = new List<GameObject>(FindModels(MyAsteroids));
        if (asteroids.Count == 0)
        {
            var a1 = AssetDatabase.LoadAssetAtPath<GameObject>(SciFiAsteroidBlue);
            var a2 = AssetDatabase.LoadAssetAtPath<GameObject>(SciFiAsteroidRed);
            if (a1) asteroids.Add(a1);
            if (a2) asteroids.Add(a2);
        }
        art.asteroidModels = asteroids.ToArray();
        art.rock = m.rock;
        art.crystal = m.crystal;
        art.metal = m.metal;
        art.metalDark = m.metalDark;
        art.pupBody = m.pupBody;
        art.pupBody2 = m.pupBody2;
        art.eyeWhite = m.eyeWhite;
        art.eyeBlack = m.eyeBlack;
        art.glowBlue = m.glowBlue;
        art.glowGreen = m.glowGreen;
        art.glowGold = m.glowGold;
        art.glowRed = m.glowRed;
        art.panel = m.panel;
        art.beam = m.beam;
        art.halo = m.halo;
        art.fade = m.fade;
        art.particle = m.particle;

        go.AddComponent<SMRFrameRate>();
        var audio = go.AddComponent<SMRAudio>();
        if (cosmos != null) audio.music = cosmos.music;
        go.AddComponent<SMRSpeech>();
        go.AddComponent<SMRFx>();
        go.AddComponent<SMRHud>();
        var world = go.AddComponent<SMRWorld>();
        world.planets = planets;
        world.planetNames = planetNames;
        world.planetKeys = planetKeys;
        if (cosmos != null)
        {
            world.titleSky = cosmos.titleSky;
            world.missionSkies = cosmos.missionSkies;
            world.sun = cosmos.sun;
            world.sunHalo = cosmos.sunHalo;
            world.eclipseMoon = cosmos.eclipseMoon;
        }
        world.escortShip = escort;
        world.escortPosition = escort.position;
        world.warpStreaks = streaks;
        world.starField = stars.transform;
        go.AddComponent<SMRCardboardStartup>();

        Child<AsteroidStorm>(go.transform, "1 Asteroid Storm (Press)");
        Child<CrystalLab>(go.transform, "2 Crystal Fuel Lab (Grab)");
        Child<WarpDrive>(go.transform, "3 Warp Jump (Twist)");
        Child<RescueMission>(go.transform, "4 Rescue (Hold)");

        Child<SMRGuide>(go.transform, "Nova (robot guide)");
        SpaceMathRescueBranding.AddIntroSplash(go.transform);   // splash picture in VR when the scene opens (can be switched off)
        go.AddComponent<SMRGame>();
    }

    static T Child<T>(Transform parent, string name) where T : Component
    {
        var c = new GameObject(name);
        c.transform.SetParent(parent, false);
        return c.AddComponent<T>();
    }

    // ------------------------------------------------------------------ helpers

    /// <summary>Unpack so colliders inside the model can be removed (they would block the gaze raycast).</summary>
    static void Unpack(GameObject inst)
    {
        if (PrefabUtility.IsPartOfPrefabInstance(inst))
            PrefabUtility.UnpackPrefabInstance(PrefabUtility.GetOutermostPrefabInstanceRoot(inst), PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
    }

    static void Normalize(GameObject inst, Transform parent, float size)
    {
        inst.transform.localPosition = Vector3.zero;
        var b = SMRUtil.Bounds(inst);
        float largest = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
        if (largest > 0.0001f)
        {
            inst.transform.localScale = inst.transform.localScale * (size / largest);
            var b2 = SMRUtil.Bounds(inst);
            inst.transform.position += parent.position - b2.center;
        }
    }

    static IEnumerable<GameObject> FindModels(string folder)
    {
        if (!AssetDatabase.IsValidFolder(folder)) yield break;
        var seen = new HashSet<string>();
        foreach (var guid in AssetDatabase.FindAssets("t:Prefab t:Model", new[] { folder }))
        {
            if (!seen.Add(guid)) continue;
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
            if (go != null) yield return go;
        }
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        string name = Path.GetFileName(path);
        if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, name);
    }

    static void AddToBuildSettings(string path)
    {
        var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        list.RemoveAll(s => s.path == path);
        foreach (var s in list)
            if (s.path.Contains("HelloCardboard")) s.enabled = false;   // keep it in the list, just not in the build
        int insertAt = 0;
        for (int i = 0; i < list.Count; i++)
            if (list[i].path.Contains("Ruler_Scene")) insertAt = i + 1;   // DPI calibration scenes stay first (index 0, 1)
        list.Insert(insertAt, new EditorBuildSettingsScene(path, true));
        EditorBuildSettings.scenes = list.ToArray();
    }
}
