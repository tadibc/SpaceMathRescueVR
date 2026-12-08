using System.Collections.Generic;
using System.IO;
using SpaceMathRescue;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Scene-builder part 2: the living universe around the cockpit, built from the downloaded assets in
/// Assets/SpaceMathRescue/Downloaded (see CREDITS.md there).
///  - galaxy skyboxes (one for the title, one per mission)
///  - textured planets: Mars, Jupiter, Saturn (destinations); Earth + Moon, Neptune, Sun, Tinniuq (scenery)
///  - a spinning space station, ships flying loops with light trails, rockets launching, satellites,
///    floating astronauts and an alien, shooting stars, meteor showers and a comet
///  - constellations, Nova the robot guide, background music, and a bloom / colour post-process volume
/// </summary>
public static class SpaceMathRescueCosmos
{
    public const string DL = "Assets/SpaceMathRescue/Downloaded";
    const string SpaceKit = DL + "/KenneySpaceKit";
    const string PlanetDir = DL + "/Planets";
    const string SkyDir = DL + "/Skies";
    const string MusicPath = DL + "/Music/ObservingTheStar.ogg";
    const string GenDir = "Assets/SpaceMathRescue/Generated";
    const string MadePlanetDir = "Assets/SpaceMathRescue/Textures/Planets";   // colourful planets made for this game

    public class Result
    {
        public Transform[] destinations;
        public string[] destinationNames;
        public string[] destinationKeys;
        public Material titleSky;
        public Material[] missionSkies;
        public Transform sun, sunHalo, eclipseMoon;
        public Vector3 sunDirection;
        public AudioClip music;
    }

    public static bool HasDownloads { get { return AssetDatabase.IsValidFolder(DL); } }

    // ======================================================================================= imports

    public static void ConfigureImports()
    {
        if (!HasDownloads) return;
        foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { SkyDir }))
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            var ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti == null) continue;
            bool changed = false;
            if (ti.mipmapEnabled) { ti.mipmapEnabled = false; changed = true; }          // no seam at the wrap
            if (ti.wrapModeU != TextureWrapMode.Repeat) { ti.wrapModeU = TextureWrapMode.Repeat; ti.wrapModeV = TextureWrapMode.Clamp; changed = true; }
            if (ti.maxTextureSize != 4096) { ti.maxTextureSize = 4096; changed = true; }
            if (ti.npotScale != TextureImporterNPOTScale.None) { ti.npotScale = TextureImporterNPOTScale.None; changed = true; }
            var android = ti.GetPlatformTextureSettings("Android");
            if (!android.overridden || android.format != TextureImporterFormat.ASTC_8x8)
            {
                android.overridden = true;
                android.maxTextureSize = 4096;
                android.format = TextureImporterFormat.ASTC_8x8;   // 2 bits per pixel - frugal
                ti.SetPlatformTextureSettings(android);
                changed = true;
            }
            if (changed) ti.SaveAndReimport();
        }
        foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { PlanetDir }))
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            var ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti == null) continue;
            bool ring = path.Contains("ring");
            bool changed = false;
            if (ti.maxTextureSize != (ring ? 1024 : 2048)) { ti.maxTextureSize = ring ? 1024 : 2048; changed = true; }
            if (ring && !ti.alphaIsTransparency) { ti.alphaIsTransparency = true; ti.wrapMode = TextureWrapMode.Clamp; changed = true; }
            if (changed) ti.SaveAndReimport();
        }
        foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { MadePlanetDir }))
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            var ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti == null) continue;
            bool ring = path.Contains("Ring");
            bool changed = false;
            if (ti.maxTextureSize != 1024) { ti.maxTextureSize = 1024; changed = true; }
            if (ring && (!ti.alphaIsTransparency || ti.wrapMode != TextureWrapMode.Clamp)) { ti.alphaIsTransparency = true; ti.wrapMode = TextureWrapMode.Clamp; changed = true; }
            if (!ring && ti.wrapModeU != TextureWrapMode.Repeat) { ti.wrapModeU = TextureWrapMode.Repeat; ti.wrapModeV = TextureWrapMode.Clamp; changed = true; }
            if (changed) ti.SaveAndReimport();
        }
        var ai = AssetImporter.GetAtPath(MusicPath) as AudioImporter;
        if (ai != null)
        {
            var s = ai.defaultSampleSettings;
            if (s.loadType != AudioClipLoadType.Streaming)
            {
                s.loadType = AudioClipLoadType.Streaming;    // tiny memory use on phones
                s.compressionFormat = AudioCompressionFormat.Vorbis;
                s.quality = 0.6f;
                ai.defaultSampleSettings = s;
                ai.loadInBackground = true;
                ai.SaveAndReimport();
            }
        }
    }

    // ======================================================================================= materials

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }

    static Material Mat(string name, string shaderName)
    {
        EnsureFolder(GenDir);
        string path = GenDir + "/" + name + ".mat";
        var shader = Shader.Find(shaderName);
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(shader); AssetDatabase.CreateAsset(m, path); }
        else if (m.shader != shader) m.shader = shader;
        return m;
    }

    static Texture2D Tex(string file) { return AssetDatabase.LoadAssetAtPath<Texture2D>(PlanetDir + "/" + file); }

    static Material PlanetMat(string name, string file, float glow)
    {
        return PlanetMatTex(name, Tex(file), glow, null);
    }

    static Material PlanetMatTex(string name, Texture2D tex, float glow, Texture2D glowTex)
    {
        if (tex == null) return null;
        var m = Mat("SMR_" + name, "Universal Render Pipeline/Lit");
        m.SetTexture("_BaseMap", tex);
        m.SetColor("_BaseColor", Color.white);
        m.SetFloat("_Smoothness", 0.15f);
        m.SetFloat("_Metallic", 0f);
        // a little self-glow keeps the night side colourful (cartoon look) instead of black
        m.EnableKeyword("_EMISSION");
        m.SetTexture("_EmissionMap", glowTex != null ? glowTex : tex);
        m.SetColor("_EmissionColor", glowTex != null ? Color.white * 1.6f : Color.white * glow);
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        m.enableInstancing = true;
        EditorUtility.SetDirty(m);
        return m;
    }

    static Material UnlitTex(string name, Texture2D tex, Color color)
    {
        var m = Mat("SMR_" + name, "Universal Render Pipeline/Unlit");
        if (tex) m.SetTexture("_BaseMap", tex);
        m.SetColor("_BaseColor", color);
        EditorUtility.SetDirty(m);
        return m;
    }

    /// <summary>See-through sprite material. Background queue so it never paints over the mission board.</summary>
    static Material Sprite(string name, Texture tex, Color color, int queue = 2950)
    {
        var m = Mat("SMR_" + name, "Sprites/Default");
        if (tex) m.mainTexture = tex;
        m.color = color;
        m.renderQueue = queue;
        EditorUtility.SetDirty(m);
        return m;
    }

    static Material Sky(string file, float exposure)
    {
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(SkyDir + "/" + file);
        if (tex == null) return null;
        var m = Mat(Path.GetFileNameWithoutExtension(file), "Skybox/Panoramic");
        m.SetTexture("_MainTex", tex);
        m.SetFloat("_Mapping", 1f);      // latitude-longitude layout
        m.SetFloat("_ImageType", 0f);    // 360 degrees
        m.SetFloat("_Exposure", exposure);
        m.SetFloat("_Rotation", 0f);
        EditorUtility.SetDirty(m);
        return m;
    }

    // ======================================================================================= build

    public static Result Build(Material glowBlue, Material glowGold, Material glowRed, Material glowGreen, Material particle, Material beam, Material metalDark)
    {
        var r = new Result();
        ConfigureImports();

        // skies
        r.titleSky = Sky("SMR_Sky_galaxy.jpg", 1.05f);
        var skies = new List<Material>();
        foreach (var f in new[] { "SMR_Sky_nebula.jpg", "SMR_Sky_band.jpg", "SMR_Sky_dark.jpg" })
        {
            var m = Sky(f, 1.05f);
            if (m) skies.Add(m);
        }
        r.missionSkies = skies.ToArray();
        r.music = AssetDatabase.LoadAssetAtPath<AudioClip>(MusicPath);

        var cosmos = new GameObject("Cosmos (moving scenery)").transform;

        // ---------------- destination planets
        var dest = new GameObject("Planets (destinations)").transform;
        var list = new List<Transform>();
        var names = new List<string>();
        var keys = new List<string>();
        AddPlanet(dest, list, names, keys, "Mars", "p_mars", PlanetMat("Mars", "2k_mars.jpg", 0.35f), 6f, null);
        AddPlanet(dest, list, names, keys, "Jupiter", "p_jupiter", PlanetMat("Jupiter", "2k_jupiter.jpg", 0.35f), 9f, null);
        var ringTex = Tex("2k_saturn_ring_alpha.png");
        var ringMat = ringTex ? Sprite("SaturnRing", ringTex, new Color(1f, 0.93f, 0.8f, 1f)) : null;
        AddPlanet(dest, list, names, keys, "Saturn", "p_saturn", PlanetMat("Saturn", "2k_saturn.jpg", 0.35f), 7f, ringMat);
        Vector3 far = new Vector3(-0.8f, 0.35f, 1f).normalized * 320f;
        for (int i = 0; i < list.Count; i++)
        {
            list[i].position = far;
            list[i].localScale = Vector3.one * 28f;
            list[i].gameObject.SetActive(i == 0);
        }
        r.destinations = list.ToArray();
        r.destinationNames = names.ToArray();
        r.destinationKeys = keys.ToArray();

        // ---------------- sun (+ the eclipse moon)
        r.sunDirection = SMRHud.Dir(58f, 30f);
        var sunTex = Tex("2k_sun.jpg");
        var sun = Sphere(cosmos, "Sun", UnlitTex("Sun", sunTex, new Color(2.2f, 1.7f, 1.2f, 1f)), r.sunDirection * 260f, 30f);
        Spinner(sun, new Vector3(0f, 2f, 0f));
        var halo = Quad(cosmos, "SunGlow", Sprite("SunGlow", particle.mainTexture, new Color(1.6f, 1.15f, 0.55f, 0.6f)), r.sunDirection * 262f, 95f);
        halo.gameObject.AddComponent<Billboard>();
        var eclipseMoon = Sphere(cosmos, "EclipseMoon", UnlitTex("EclipseMoon", null, new Color(0.02f, 0.02f, 0.04f, 1f)), r.sunDirection * 220f, 26f);
        eclipseMoon.gameObject.SetActive(false);
        r.sun = sun;
        r.sunHalo = halo;
        r.eclipseMoon = eclipseMoon;

        // ---------------- scenery planets
        var earthMat = PlanetMat("Earth", "2k_earth_daymap.jpg", 0.3f);
        Transform earth = null;
        if (earthMat)
        {
            earth = Sphere(cosmos, "Earth", earthMat, SMRHud.Dir(-62f, -20f) * 75f, 18f);
            earth.rotation = Quaternion.Euler(0f, 0f, 23.4f);
            Spinner(earth, new Vector3(0f, 6f, 0f));
            var moonMat = PlanetMat("Moon", "2k_moon.jpg", 0.25f);
            if (moonMat)
            {
                var moon = Sphere(cosmos, "Moon", moonMat, earth.position + Vector3.right * 16f, 4.5f);
                var o = moon.gameObject.AddComponent<Orbit>();
                o.around = earth; o.radius = 17f; o.degreesPerSecond = 6f; o.axisTilt = new Vector3(12f, 0f, 0f); o.faceTravel = false;
                o.Snap();
            }
        }
        var neptuneMat = PlanetMat("Neptune", "2k_neptune.jpg", 0.4f);
        if (neptuneMat) Spinner(Sphere(cosmos, "Neptune", neptuneMat, SMRHud.Dir(-125f, 22f) * 150f, 20f), new Vector3(0f, 5f, 0f));
        var tinniuq = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/FreeSciFi/Prefabs/PlanetAsteroids/Tinniuq Planet.prefab");
        if (tinniuq)
        {
            var t = Model(tinniuq, cosmos, 26f);
            t.name = "Tinniuq";
            t.position = SMRHud.Dir(128f, -14f) * 125f;
            Spinner(t, new Vector3(0f, 3f, 0f));
        }

        // ---------------- space station (Kenney Space Kit pieces)
        var station = BuildStation(cosmos, glowRed, glowGreen, glowBlue);

        // ---------------- ships flying loops, with light trails
        beam = Sprite("Trail", null, Color.white);
        Ship(cosmos, "craft_speederA", 4f, new Color(0.3f, 0.9f, 1f), beam, glowBlue, fp => { fp.center = new Vector3(0f, 9f, 0f); fp.radiusX = 38f; fp.radiusZ = 30f; fp.speed = 9f; fp.heightWave = 3f; fp.phase = 30f; });
        Ship(cosmos, "craft_racer", 3f, new Color(1f, 0.4f, 0.85f), beam, glowRed, fp => { fp.center = new Vector3(0f, -7f, 6f); fp.radiusX = 28f; fp.radiusZ = 44f; fp.speed = -14f; fp.heightWave = 5f; fp.phase = 200f; fp.loopTilt = new Vector2(-6f, 8f); });
        Ship(cosmos, "craft_cargoA", 7f, new Color(1f, 0.8f, 0.3f), beam, glowGold, fp => { fp.center = new Vector3(0f, 24f, 0f); fp.radiusX = 75f; fp.radiusZ = 62f; fp.speed = 4f; fp.heightWave = 6f; fp.phase = 120f; fp.bank = 10f; });
        if (station)
        {
            var miner = Ship(cosmos, "craft_miner", 3.5f, new Color(0.4f, 1f, 0.5f), beam, glowGreen, null);
            if (miner)
            {
                var o = miner.gameObject.AddComponent<Orbit>();
                o.around = station; o.radius = 16f; o.degreesPerSecond = 16f; o.axisTilt = new Vector3(20f, 0f, 10f); o.modelYaw = 180f;
                o.Snap();
            }
        }

        // ---------------- satellites
        var dish = KitModel("satelliteDish_large", cosmos, 2.5f);
        if (dish)
        {
            var o = dish.gameObject.AddComponent<Orbit>();
            o.radius = 24f; o.degreesPerSecond = 4f; o.startAngle = 40f; o.axisTilt = new Vector3(28f, 0f, 0f); o.centerOffset = new Vector3(0f, 4f, 0f);
            o.Snap();
            Light(dish, glowRed, new Vector3(0f, 0.55f, 0f), 0.18f, 1.2f);
        }
        if (earth)
        {
            var sat = KitModel("machine_wireless", cosmos, 2f);
            if (sat)
            {
                var o = sat.gameObject.AddComponent<Orbit>();
                o.around = earth; o.radius = 12.5f; o.degreesPerSecond = 14f; o.axisTilt = new Vector3(-20f, 0f, 0f);
                o.Snap();
                Light(sat, glowGreen, new Vector3(0f, 0.7f, 0f), 0.15f, 0.9f);
            }
        }

        // ---------------- astronauts and an alien floating about
        Floater(cosmos, "astronautA", 1.6f, SMRHud.Dir(-74f, 14f) * 9f, 0.35f, new Vector3(4f, 9f, 6f));
        Floater(cosmos, "astronautB", 1.4f, SMRHud.Dir(96f, 6f) * 10f, 0.3f, new Vector3(-6f, 7f, -5f));
        Floater(cosmos, "alien", 1.5f, SMRHud.Dir(-118f, -8f) * 11f, 0.4f, new Vector3(5f, -8f, 8f));
        if (station)
        {
            var a = Floater(cosmos, "astronautA", 2.4f, station.position + new Vector3(-9f, 5f, -7f), 0.8f, new Vector3(10f, 12f, 4f));
            if (a) a.name = "SpacewalkAstronaut";
        }

        // ---------------- rockets launching in the distance
        Rocket(cosmos, new[] { "rocket_finsA", "rocket_fuelA", "rocket_sidesA", "rocket_topA" }, 9f, glowGold, particle,
            SMRHud.Dir(-100f, -32f) * 95f, new Vector3(0.2f, 1f, -0.1f));
        Rocket(cosmos, new[] { "rocket_finsB", "rocket_fuelB", "rocket_topB" }, 8f, glowGold, particle,
            SMRHud.Dir(118f, -36f) * 110f, new Vector3(-0.25f, 1f, 0.15f));

        // ---------------- more planets (colourful ones made for this game + Mercury, Venus, Uranus) and an asteroid belt
        MorePlanets(cosmos, PlanetMat("Moon", "2k_moon.jpg", 0.25f));
        AsteroidBelt(cosmos);

        // ---------------- shooting stars, meteor showers, the comet; constellations
        new GameObject("ShootingStars + Comet").AddComponent<ShootingStars>().transform.SetParent(cosmos, false);
        new GameObject("Constellations").AddComponent<SMRConstellations>().transform.SetParent(cosmos, false);

        AssetDatabase.SaveAssets();
        return r;
    }

    // ------------------------------------------------------------------------------- planets

    static void AddPlanet(Transform parent, List<Transform> list, List<string> names, List<string> keys, string name, string key, Material mat, float spinSpeed, Material ring)
    {
        if (mat == null) return;
        var container = new GameObject("Planet_" + name).transform;
        container.SetParent(parent, false);
        var spinner = new GameObject("Spin").transform;
        spinner.SetParent(container, false);
        var s = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Object.DestroyImmediate(s.GetComponent<Collider>());
        s.name = "Body";
        s.transform.SetParent(spinner, false);
        s.GetComponent<Renderer>().sharedMaterial = mat;
        var spin = spinner.gameObject.AddComponent<Spin>();
        spin.degreesPerSecond = new Vector3(0f, spinSpeed, 0f);
        if (ring != null)
        {
            var go = new GameObject("Ring");
            go.transform.SetParent(container, false);
            go.transform.localRotation = Quaternion.Euler(22f, 0f, 14f);
            go.AddComponent<MeshFilter>().sharedMesh = RingMesh("SMR_SaturnRing", 0.5f * 1.24f, 0.5f * 2.27f);
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = ring;
            mr.shadowCastingMode = ShadowCastingMode.Off;
        }
        list.Add(container);
        names.Add(name);
        keys.Add(key);
    }

    /// <summary>Flat ring (annulus); U runs from the inner edge to the outer edge so the ring texture lines up.</summary>
    static Mesh RingMesh(string name, float inner, float outer)
    {
        EnsureFolder(GenDir);
        string path = GenDir + "/" + name + ".asset";
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (mesh != null) return mesh;
        const int seg = 128;
        var v = new Vector3[(seg + 1) * 2];
        var uv = new Vector2[v.Length];
        var tri = new int[seg * 6];
        for (int i = 0; i <= seg; i++)
        {
            float a = i / (float)seg * Mathf.PI * 2f;
            var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
            v[i * 2] = d * inner;
            v[i * 2 + 1] = d * outer;
            uv[i * 2] = new Vector2(0f, 0.5f);
            uv[i * 2 + 1] = new Vector2(1f, 0.5f);
            if (i < seg)
            {
                int k = i * 6, b = i * 2;
                tri[k] = b; tri[k + 1] = b + 2; tri[k + 2] = b + 1;
                tri[k + 3] = b + 1; tri[k + 4] = b + 2; tri[k + 5] = b + 3;
            }
        }
        mesh = new Mesh { name = name, vertices = v, uv = uv, triangles = tri };
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        AssetDatabase.CreateAsset(mesh, path);
        return mesh;
    }

    // ------------------------------------------------------------------------------- more planets

    static Texture2D MadeTex(string file) { return AssetDatabase.LoadAssetAtPath<Texture2D>(MadePlanetDir + "/" + file); }

    static void MorePlanets(Transform cosmos, Material moonMat)
    {
        if (!AssetDatabase.IsValidFolder(MadePlanetDir)) return;
        var root = new GameObject("More planets").transform;
        root.SetParent(cosmos, false);
        //       name       texture                   yaw    pitch  dist  size  spin  tilt  ring                 moons glow
        Planet(root, "Aqua", "SMR_Planet_Aqua.jpg", 0f, -90f, 150f, 270f, 1.5f, 0f, null, 0, 0.25f, null, moonMat);     // a huge world right under the cockpit
        Planet(root, "Candy", "SMR_Planet_Candy.jpg", -95f, 30f, 170f, 55f, 6f, 12f, "SMR_Ring_Candy.png", 2, 0.35f, null, moonMat);
        Planet(root, "Lava", "SMR_Planet_Lava.jpg", 165f, -12f, 110f, 22f, 4f, 5f, null, 0, 0.15f, "SMR_Planet_Lava_Glow.jpg", moonMat);
        Planet(root, "Ice", "SMR_Planet_Ice.jpg", 100f, 32f, 140f, 18f, 5f, 0f, null, 1, 0.35f, null, moonMat);
        Planet(root, "Toxic", "SMR_Planet_Toxic.jpg", -165f, -28f, 200f, 48f, 7f, -18f, "SMR_Ring_Toxic.png", 1, 0.35f, null, moonMat);
        Planet(root, "Desert", "SMR_Planet_Desert.jpg", 92f, -32f, 150f, 20f, 3f, 8f, null, 0, 0.3f, null, moonMat);
        Planet(root, "Crystal", "SMR_Planet_Crystal.jpg", -45f, 62f, 150f, 14f, 8f, 0f, null, 0, 0.5f, null, moonMat);
        Planet(root, "Mercury", "SMR_Planet_Mercury.jpg", 40f, 52f, 200f, 7f, 2f, 0f, null, 0, 0.25f, null, moonMat);
        Planet(root, "Venus", "SMR_Planet_Venus.jpg", 25f, 30f, 190f, 12f, -1.5f, 0f, null, 0, 0.35f, null, moonMat);
        Planet(root, "Uranus", "SMR_Planet_Uranus.jpg", -72f, 8f, 180f, 26f, 4f, 98f, "SMR_Ring_Uranus.png", 0, 0.35f, null, moonMat);   // rolls on its side
    }

    static Transform Planet(Transform parent, string name, string file, float yaw, float pitch, float dist, float size,
        float spin, float tilt, string ringFile, int moons, float glow, string glowFile, Material moonMat)
    {
        var tex = MadeTex(file);
        if (tex == null) return null;
        var mat = PlanetMatTex("Planet_" + name, tex, glow, glowFile != null ? MadeTex(glowFile) : null);
        var holder = new GameObject("Planet_" + name).transform;
        holder.SetParent(parent, false);
        holder.position = SMRHud.Dir(yaw, pitch) * dist;
        holder.rotation = Quaternion.Euler(0f, yaw * 3.7f, tilt);
        var body = Sphere(holder, "Body", mat, holder.position, size);
        Spinner(body, new Vector3(0f, spin, 0f));
        if (ringFile != null)
        {
            var ringTex = MadeTex(ringFile);
            if (ringTex != null)
            {
                var go = new GameObject("Ring");
                go.transform.SetParent(holder, false);
                go.transform.localScale = Vector3.one * size;
                go.transform.localRotation = Quaternion.Euler(18f, 0f, 0f);
                go.AddComponent<MeshFilter>().sharedMesh = RingMesh("SMR_Ring_Wide", 0.5f * 1.35f, 0.5f * 2.3f);
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = Sprite("Ring_" + name, ringTex, Color.white);
                mr.shadowCastingMode = ShadowCastingMode.Off;
            }
        }
        for (int i = 0; i < moons && moonMat != null; i++)
        {
            var moon = Sphere(holder, "Moon", moonMat, holder.position + Vector3.right * size, size * (0.12f + 0.06f * i));
            var o = moon.gameObject.AddComponent<Orbit>();
            o.around = holder; o.radius = size * (0.95f + 0.35f * i); o.degreesPerSecond = 12f - 4f * i; o.startAngle = 70f * i;
            o.axisTilt = new Vector3(10f + 15f * i, 0f, tilt * 0.5f); o.faceTravel = false;
            o.Snap();
        }
        return holder;
    }

    /// <summary>Low-poly rock: a subdivided icosahedron with bumpy, flat-shaded faces (80 triangles).</summary>
    static Mesh RockMesh()
    {
        EnsureFolder(GenDir);
        string path = GenDir + "/SMR_RockMesh.asset";
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (mesh != null) return mesh;
        float t = (1f + Mathf.Sqrt(5f)) / 2f;
        var p = new List<Vector3>
        {
            new Vector3(-1, t, 0), new Vector3(1, t, 0), new Vector3(-1, -t, 0), new Vector3(1, -t, 0),
            new Vector3(0, -1, t), new Vector3(0, 1, t), new Vector3(0, -1, -t), new Vector3(0, 1, -t),
            new Vector3(t, 0, -1), new Vector3(t, 0, 1), new Vector3(-t, 0, -1), new Vector3(-t, 0, 1)
        };
        int[] f = { 0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11, 1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8,
                    3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9, 4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1 };
        var tris = new List<Vector3>();
        System.Func<Vector3, Vector3> bump = v =>
        {
            v.Normalize();
            float n = Mathf.PerlinNoise(v.x * 1.7f + 3.1f, v.y * 1.7f + v.z * 1.3f + 7.7f);
            return v * (0.72f + 0.55f * n) * 0.5f;
        };
        for (int i = 0; i < f.Length; i += 3)
        {
            Vector3 a = p[f[i]], b = p[f[i + 1]], c = p[f[i + 2]];
            Vector3 ab = (a + b) * 0.5f, bc = (b + c) * 0.5f, ca = (c + a) * 0.5f;
            Vector3[][] sub = { new[] { a, ab, ca }, new[] { b, bc, ab }, new[] { c, ca, bc }, new[] { ab, bc, ca } };
            foreach (var s3 in sub) { tris.Add(bump(s3[0])); tris.Add(bump(s3[1])); tris.Add(bump(s3[2])); }
        }
        var idx = new int[tris.Count];
        for (int i = 0; i < idx.Length; i++) idx[i] = i;
        mesh = new Mesh { name = "SMR_Rock", vertices = tris.ToArray(), triangles = idx };
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        AssetDatabase.CreateAsset(mesh, path);
        return mesh;
    }

    static void AsteroidBelt(Transform parent)
    {
        var go = new GameObject("Asteroid belt");
        go.transform.SetParent(parent, false);
        go.transform.rotation = Quaternion.Euler(12f, 0f, -9f);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.playOnAwake = false;
        main.loop = false;
        main.maxParticles = 400;
        var em = ps.emission;
        em.enabled = false;
        var shape = ps.shape;
        shape.enabled = false;
        var pr = go.GetComponent<ParticleSystemRenderer>();
        pr.renderMode = ParticleSystemRenderMode.Mesh;
        pr.mesh = RockMesh();
        var mat = Mat("SMR_BeltRock", "Universal Render Pipeline/Particles/Simple Lit");
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
        EditorUtility.SetDirty(mat);
        pr.sharedMaterial = mat;
        pr.shadowCastingMode = ShadowCastingMode.Off;
        pr.receiveShadows = false;
        go.AddComponent<AsteroidBelt>();
    }

    // ------------------------------------------------------------------------------- station

    static Transform BuildStation(Transform parent, Material red, Material green, Material white)
    {
        var probe = LoadKit("corridor");
        if (probe == null) return null;
        var root = new GameObject("SpaceStation").transform;
        root.SetParent(parent, false);
        root.position = SMRHud.Dir(72f, 10f) * 50f;
        var spin = new GameObject("Spin").transform;
        spin.SetParent(root, false);
        spin.gameObject.AddComponent<Spin>().degreesPerSecond = new Vector3(0f, 5f, 0f);
        var kit = new GameObject("Kit").transform;
        kit.SetParent(spin, false);

        // measure one kit tile so every piece lines up whatever the FBX unit scale is
        var test = Inst(probe, kit);
        var tb = SMRUtil.Bounds(test);
        float unit = Mathf.Max(tb.size.x, Mathf.Max(tb.size.y, tb.size.z));
        Object.DestroyImmediate(test);
        if (unit < 1e-4f) unit = 1f;
        kit.localScale = Vector3.one * (1f / unit);

        Piece(kit, "hangar_roundGlass", Vector3.zero, 0f);
        Piece(kit, "machine_wireless", new Vector3(0f, 1.4f, 0f), 0f);
        // four arms: 2 corridors + an end cap + a dish
        for (int s = -1; s <= 1; s += 2)
        {
            Piece(kit, "corridor", new Vector3(s * 2.14f, 0f, 0f), 90f);
            Piece(kit, "corridor_window", new Vector3(s * 3.14f, 0f, 0f), 90f);
            Piece(kit, "corridor_end", new Vector3(s * 4.14f, 0f, 0f), s > 0 ? 90f : -90f);
            Piece(kit, "satelliteDish_detailed", new Vector3(s * 3.9f, 1f, 0f), s * 90f);
            Piece(kit, "corridor_window", new Vector3(0f, 0f, s * 1.92f), 0f);
            Piece(kit, "corridor", new Vector3(0f, 0f, s * 2.92f), 0f);
            Piece(kit, "corridor_end", new Vector3(0f, 0f, s * 3.92f), s > 0 ? 0f : 180f);
            Piece(kit, "structure_detailed", new Vector3(0f, 1f, s * 2.92f), 0f);
        }
        root.localScale = Vector3.one * 3f;
        root.rotation = Quaternion.Euler(16f, -30f, 8f);   // tilt AFTER measuring, so the tile size is exact

        // navigation lights: red on the left, green on the right, white at the front and back
        Light(spin, red, new Vector3(-4.2f, 1.1f, 0f), 0.35f, 1.3f);
        Light(spin, green, new Vector3(4.2f, 1.1f, 0f), 0.35f, 1.3f);
        Light(spin, white, new Vector3(0f, 1.1f, 4f), 0.3f, 0.9f);
        Light(spin, white, new Vector3(0f, 1.1f, -4f), 0.3f, 0.9f);
        Light(spin, white, new Vector3(0f, 2.3f, 0f), 0.4f, 2f);
        return root;
    }

    static void Piece(Transform kit, string name, Vector3 kitPos, float yaw)
    {
        var prefab = LoadKit(name);
        if (prefab == null) return;
        var go = Inst(prefab, kit);
        go.transform.localPosition = kitPos * KitUnitScale(kit);
        go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f) * go.transform.localRotation;
    }

    // kit pieces live under 'kit' (scaled 1/unit) - positions in kit tiles must be scaled back up
    static float KitUnitScale(Transform kit) { return kit.localScale.x > 1e-6f ? 1f / kit.localScale.x : 1f; }

    // ------------------------------------------------------------------------------- props

    static Transform Ship(Transform parent, string model, float size, Color trail, Material trailMat, Material engine, System.Action<FlyPath> setup)
    {
        var t = KitModel(model, parent, size);
        if (t == null) return null;
        var root = new GameObject("Ship_" + model).transform;
        root.SetParent(parent, false);
        t.SetParent(root, false);
        t.localPosition = Vector3.zero;
        var tr = root.gameObject.AddComponent<TrailRenderer>();
        tr.sharedMaterial = trailMat;
        tr.time = 2.2f;
        tr.widthMultiplier = size * 0.22f;
        tr.widthCurve = AnimationCurve.Linear(0f, 1f, 1f, 0f);
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(trail, 0.25f), new GradientColorKey(trail, 1f) },
                  new[] { new GradientAlphaKey(0.9f, 0f), new GradientAlphaKey(0.5f, 0.4f), new GradientAlphaKey(0f, 1f) });
        tr.colorGradient = g;
        tr.minVertexDistance = 0.5f;
        tr.shadowCastingMode = ShadowCastingMode.Off;
        tr.receiveShadows = false;
        if (setup != null)
        {
            var fp = root.gameObject.AddComponent<FlyPath>();
            setup(fp);
            fp.Snap();   // start on its loop, not inside the cockpit
        }
        return root;
    }

    static Transform Floater(Transform parent, string model, float size, Vector3 pos, float bob, Vector3 tumble)
    {
        var t = KitModel(model, parent, size);
        if (t == null) return null;
        var root = new GameObject("Floating_" + model).transform;
        root.SetParent(parent, false);
        root.position = pos;
        root.rotation = Quaternion.LookRotation(-pos.normalized, Vector3.up);
        t.SetParent(root, false);
        t.localPosition = Vector3.zero;
        var b = root.gameObject.AddComponent<Bob>();
        b.amplitude = bob;
        b.speed = 0.6f;
        t.gameObject.AddComponent<Spin>().degreesPerSecond = tumble;
        return root;
    }

    static void Rocket(Transform parent, string[] parts, float height, Material flameMat, Material particle, Vector3 start, Vector3 dir)
    {
        var root = new GameObject("LaunchingRocket").transform;
        root.SetParent(parent, false);
        var body = new GameObject("Body").transform;
        body.SetParent(root, false);
        float y = 0f;
        foreach (var p in parts)
        {
            var prefab = LoadKit(p);
            if (prefab == null) continue;
            var go = Inst(prefab, body);
            go.transform.localPosition = Vector3.zero;
            var b = SMRUtil.Bounds(go);
            go.transform.position += new Vector3(-b.center.x, y - b.min.y, -b.center.z);
            y += b.size.y;
        }
        if (y <= 0f) { Object.DestroyImmediate(root.gameObject); return; }
        float k = height / y;
        body.localScale = Vector3.one * k;
        body.localPosition = new Vector3(0f, -height * 0.5f, 0f);

        // flame: a glowing cone of particles under the rocket
        var flame = new GameObject("Flame");
        flame.transform.SetParent(root, false);
        flame.transform.localPosition = new Vector3(0f, -height * 0.5f - 0.3f, 0f);
        var core = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Object.DestroyImmediate(core.GetComponent<Collider>());
        core.transform.SetParent(flame.transform, false);
        core.transform.localScale = new Vector3(height * 0.16f, height * 0.3f, height * 0.16f);
        core.transform.localPosition = new Vector3(0f, -height * 0.12f, 0f);
        core.GetComponent<Renderer>().sharedMaterial = flameMat;
        var ps = flame.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.startLifetime = 1.2f;
        main.startSpeed = height * 1.2f;
        main.startSize = new ParticleSystem.MinMaxCurve(height * 0.15f, height * 0.35f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.85f, 0.3f), new Color(1f, 0.4f, 0.2f));
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 120;
        var em = ps.emission; em.rateOverTime = 60f;
        var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Cone; shape.angle = 8f; shape.radius = height * 0.05f;
        flame.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        var col = ps.colorOverLifetime; col.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(1f, 0.5f, 0.2f), 1f) },
                  new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
        col.color = g;
        var pr = flame.GetComponent<ParticleSystemRenderer>();
        pr.sharedMaterial = particle;
        pr.shadowCastingMode = ShadowCastingMode.Off;
        core.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
        core.transform.localPosition = new Vector3(0f, 0f, height * 0.12f);

        var launch = root.gameObject.AddComponent<RocketLaunch>();
        launch.start = start;
        launch.direction = dir;
        launch.flame = flame;
        launch.acceleration = 3.5f;
        launch.maxDistance = 170f;
        root.position = start;
    }

    static void Light(Transform parent, Material mat, Vector3 localPos, float size, float period)
    {
        var s = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Object.DestroyImmediate(s.GetComponent<Collider>());
        s.name = "BlinkLight";
        s.transform.SetParent(parent, false);
        s.transform.localPosition = localPos;
        s.transform.localScale = Vector3.one * size;
        s.GetComponent<Renderer>().sharedMaterial = mat;
        s.AddComponent<Blink>().period = period;
    }

    // ------------------------------------------------------------------------------- helpers

    static GameObject LoadKit(string name) { return AssetDatabase.LoadAssetAtPath<GameObject>(SpaceKit + "/" + name + ".fbx"); }

    static GameObject Inst(GameObject prefab, Transform parent)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        if (PrefabUtility.IsPartOfPrefabInstance(go))
            PrefabUtility.UnpackPrefabInstance(PrefabUtility.GetOutermostPrefabInstanceRoot(go), PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        SMRUtil.StripPhysics(go);
        foreach (var r in go.GetComponentsInChildren<Renderer>()) { r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; }
        return go;
    }

    static Transform KitModel(string name, Transform parent, float size)
    {
        var prefab = LoadKit(name);
        return prefab ? Model(prefab, parent, size) : null;
    }

    /// <summary>Instantiates a model inside a pivot, scaled so its largest side is 'size' and centred on the pivot.</summary>
    static Transform Model(GameObject prefab, Transform parent, float size)
    {
        var pivot = new GameObject(prefab.name).transform;
        pivot.SetParent(parent, false);
        var go = Inst(prefab, pivot);
        go.transform.localPosition = Vector3.zero;
        var b = SMRUtil.Bounds(go);
        float largest = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
        if (largest > 1e-4f) go.transform.localScale *= size / largest;
        b = SMRUtil.Bounds(go);
        go.transform.position += pivot.position - b.center;
        return pivot;
    }

    static Transform Sphere(Transform parent, string name, Material mat, Vector3 pos, float size)
    {
        var s = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Object.DestroyImmediate(s.GetComponent<Collider>());
        s.name = name;
        s.transform.SetParent(parent, false);
        s.transform.position = pos;
        s.transform.localScale = Vector3.one * size;
        var r = s.GetComponent<Renderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = ShadowCastingMode.Off;
        return s.transform;
    }

    static Transform Quad(Transform parent, string name, Material mat, Vector3 pos, float size)
    {
        var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
        Object.DestroyImmediate(q.GetComponent<Collider>());
        q.name = name;
        q.transform.SetParent(parent, false);
        q.transform.position = pos;
        q.transform.localScale = Vector3.one * size;
        q.GetComponent<Renderer>().sharedMaterial = mat;
        return q.transform;
    }

    static void Spinner(Transform t, Vector3 dps)
    {
        if (t == null) return;
        t.gameObject.AddComponent<Spin>().degreesPerSecond = dps;
    }

    // ======================================================================================= look

    /// <summary>Bloom + richer colours (the colourful cartoon-space look). Cheap settings for phones.</summary>
    public static void PostFX(Camera cam)
    {
        EnsureFolder(GenDir);
        string path = GenDir + "/SMR_PostFX.asset";
        var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
        if (profile == null)
        {
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);
        }
        var bloom = Get<Bloom>(profile);
        bloom.threshold.Override(0.95f);
        bloom.intensity.Override(1.1f);
        bloom.scatter.Override(0.65f);
        bloom.tint.Override(new Color(0.95f, 0.9f, 1f));
        bloom.highQualityFiltering.Override(false);
        bloom.downscale.Override(BloomDownscaleMode.Quarter);
        bloom.maxIterations.Override(5);
        var color = Get<ColorAdjustments>(profile);
        color.saturation.Override(22f);
        color.contrast.Override(8f);
        color.postExposure.Override(0.15f);
        var vignette = Get<Vignette>(profile);
        vignette.intensity.Override(0.18f);
        vignette.color.Override(new Color(0.08f, 0.02f, 0.2f));
        EditorUtility.SetDirty(profile);
        AssetDatabase.SaveAssets();

        var vol = new GameObject("PostFX (bloom + colour)").AddComponent<Volume>();
        vol.isGlobal = true;
        vol.sharedProfile = profile;

        if (cam != null)
        {
            var data = cam.GetUniversalAdditionalCameraData();
            if (data != null) data.renderPostProcessing = true;
        }
    }

    static T Get<T>(VolumeProfile profile) where T : VolumeComponent
    {
        T c;
        if (profile.TryGet(out c)) return c;
        c = profile.Add<T>(true);
        c.name = typeof(T).Name;
        c.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
        AssetDatabase.AddObjectToAsset(c, profile);
        return c;
    }
}
