using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace SpaceMathRescue
{
    /// <summary>
    /// SPACE MATH RESCUE - game flow.
    ///
    /// Title (Dwell) -> for each planet:
    ///   1. Asteroid Storm   (Press)  - answer questions by blasting numbered asteroids  -> fuel
    ///   2. Crystal Fuel Lab (Grab)   - make the target number with number crystals      -> fuel
    ///   3. Warp Jump        (Twist)  - tilt your head to launch to the planet
    ///   4. Rescue           (Hold)   - count / multiply / share the space pups, tractor-beam them home
    ///   -> stars, then "Next planet" or "Take a break" (Dwell)
    /// -> Victory (with a solar eclipse).
    /// Nova the robot guide speaks every step; English or Finnish is chosen on the first start
    /// (and any time with the LANGUAGE button on the title screen).
    ///
    /// Difficulty adapts: 3 first-try answers in a row = a bit harder, 2 misses in a row = a bit easier.
    /// </summary>
    public class SMRGame : MonoBehaviour
    {
        public static SMRGame I;

        [Header("Mission length (keep VR sessions short for kids)")]
        public int asteroidQuestions = 4;
        public int crystalRounds = 2;

        [Header("State (read-only at runtime)")]
        [Range(1, 6)] public int grade = 1;          // Finnish school grade (1.-6. luokka)
        /// <summary>Speed tier for the asteroid storm, from the grade.</summary>
        public Band band { get { return grade <= 2 ? Band.Cadet : grade <= 4 ? Band.Pilot : Band.Commander; } }
        public int planetIndex;
        [Range(-1, 1)] public int skill;
        public int missionMistakes;
        public int pupsSaved;
        public int stars;

        AsteroidStorm _storm;
        CrystalLab _lab;
        WarpDrive _warp;
        RescueMission _rescue;
        float _fuel;
        int _streak, _missStreak;
        readonly List<GameObject> _party = new List<GameObject>();

        public int Level { get { return Mathf.Clamp(planetIndex + skill, 0, 3); } }

        int PlanetCount { get { return Mathf.Max(1, SMRWorld.I != null ? SMRWorld.I.PlanetCount : 3); } }
        string ProgressKey { get { return "SMR_progress_g" + grade; } }

        static readonly Color[] GradeColors =
        {
            new Color(0.15f, 0.62f, 0.35f, 0.92f), new Color(0.1f, 0.55f, 0.65f, 0.92f), new Color(0.15f, 0.4f, 0.85f, 0.92f),
            new Color(0.45f, 0.25f, 0.85f, 0.92f), new Color(0.75f, 0.2f, 0.6f, 0.92f), new Color(0.85f, 0.4f, 0.15f, 0.92f)
        };

        void Awake()
        {
            I = this;
            _storm = GetComponentInChildren<AsteroidStorm>();
            _lab = GetComponentInChildren<CrystalLab>();
            _warp = GetComponentInChildren<WarpDrive>();
            _rescue = GetComponentInChildren<RescueMission>();
        }

        IEnumerator Start()
        {
            yield return null; // let the HUD build itself first
            stars = PlayerPrefs.GetInt("SMR_stars", 0);
            pupsSaved = PlayerPrefs.GetInt("SMR_pups", 0);
            SMRHud.I.SetStars(stars);
            SMRHud.I.SetPups(pupsSaved);
            yield return new WaitForSeconds(0.5f);
            yield return SMRIntroSplash.PlayIfEnabled();   // the splash picture in VR (untick it on "Intro Splash" to skip)
            if (!SMRLoc.HasSavedChoice) yield return StartCoroutine(LanguageScreen());
            StartCoroutine(Title());
        }

        // ------------------------------------------------------------------ screens

        IEnumerator LanguageScreen()
        {
            var hud = SMRHud.I;
            hud.ShowBoard(true);
            hud.ClearStars();
            hud.ClearButtons();
            if (SMRWorld.I) { SMRWorld.I.ShowPlanet(-1, false); SMRWorld.I.SetSky(-1); }
            hud.SetTitle(SMRLoc.Get("lang_title"));
            hud.SetQuestion(SMRLoc.Get("lang_q"));
            hud.SetFeedback("", hud.good);
            hud.SetInfo(SMRLoc.Get("lang_info"));
            SMRGuide.GoTo(NovaSpot.Board);
            SMRGuide.Wave();
            SMRGuide.SayKey("nova_lang");

            bool chosen = false;
            var size = new Vector2(1.0f, 0.42f);
            hud.AddButton("ENGLISH", -0.6f, -0.36f, size, new Color(0.2f, 0.45f, 0.9f, 0.92f), InteractMode.Dwell,
                b => { SMRLoc.Set(Lang.English); chosen = true; }, 0.15f);
            hud.AddButton("SUOMI", 0.6f, -0.36f, size, new Color(0.15f, 0.55f, 0.85f, 0.92f), InteractMode.Dwell,
                b => { SMRLoc.Set(Lang.Finnish); chosen = true; }, 0.15f);
            while (!chosen) yield return null;
            SMRAudio.Correct();
            hud.ClearButtons();
        }

        IEnumerator Title()
        {
            var hud = SMRHud.I;
            hud.ShowBoard(true);
            hud.SetBoardSeeThrough(false, true);   // in case a mission was left half-way
            hud.ClearStars();
            hud.ClearButtons();
            SMRHud.I.SetFuel(0f, true);
            if (SMRWorld.I) { SMRWorld.I.ShowPlanet(-1, false); SMRWorld.I.SetSky(-1); }

            hud.SetTitle(SMRLoc.Get("title"));
            hud.SetQuestion(SMRLoc.Get("title_q"));
            hud.SetFeedback(SMRLoc.Get("title_info"), hud.good);
            hud.SetInfo("");
            SMRGuide.GoTo(NovaSpot.Board);
            SMRGuide.Wave();
            SMRGuide.SayKey("nova_hello");
            _onTitle = true;
            if (!_starsCounted) StartCoroutine(StarCounting());

            bool chosen = false, language = false;
            // grades 1-6 in two rows of three
            var size = new Vector2(0.86f, 0.29f);
            for (int g = 1; g <= 6; g++)
            {
                int chosenGrade = g;
                float x = ((g - 1) % 3 - 1) * 0.92f;
                float y = g <= 3 ? -0.3f : -0.63f;
                hud.AddButton(SMRLoc.F("grade_btn", g, SMRLoc.Get("gt_" + g)), x, y, size, GradeColors[g - 1], InteractMode.Dwell,
                    b => { grade = chosenGrade; chosen = true; }, 0.085f);
            }
            hud.AddButton(SMRLoc.Get("btn_language"), 0f, -0.98f, new Vector2(0.85f, 0.28f), new Color(0.35f, 0.3f, 0.55f, 0.92f), InteractMode.Dwell,
                b => { language = true; }, 0.075f);

            while (!chosen && !language) yield return null;
            _onTitle = false;
            hud.ClearButtons();
            if (language)
            {
                yield return StartCoroutine(LanguageScreen());
                StartCoroutine(Title());
                yield break;
            }
            SMRGuide.Quiet();
            StartCoroutine(Campaign());
        }

        bool _starsCounted, _onTitle;

        /// <summary>First visit: Nova shows the Big Dipper and counts its seven stars with you.</summary>
        IEnumerator StarCounting()
        {
            _starsCounted = true;
            var sky = FindAnyObjectByType<SMRConstellations>();
            if (sky == null) yield break;
            yield return SMRGuide.WaitUntilQuiet(12f);
            yield return new WaitForSeconds(1f);
            if (!_onTitle) { _starsCounted = false; yield break; }   // the child already started - try next time
            SMRGuide.Point(sky.FigureCenter(0), 4f);
            SMRGuide.SayKey("nova_constellation");
            yield return SMRGuide.WaitUntilQuiet(8f);
            if (!_onTitle) { _starsCounted = false; yield break; }
            yield return sky.CountStars(0);
        }

        IEnumerator Campaign()
        {
            var hud = SMRHud.I;
            int saved = PlayerPrefs.GetInt(ProgressKey, 0);
            planetIndex = (saved > 0 && saved < PlanetCount) ? saved : 0;
            skill = 0;
            _streak = _missStreak = 0;

            while (planetIndex < PlanetCount)
            {
                yield return StartCoroutine(Mission());
                planetIndex++;
                PlayerPrefs.SetInt(ProgressKey, planetIndex < PlanetCount ? planetIndex : 0);
                PlayerPrefs.Save();
                if (planetIndex >= PlanetCount) break;

                bool next = false, rest = false;
                hud.SetInfo(SMRLoc.Get("break_info"));
                SMRGuide.SayKey("nova_break");
                hud.AddButton(SMRLoc.Get("next_planet"), -0.55f, -0.36f, new Vector2(0.95f, 0.36f), new Color(0.15f, 0.6f, 0.35f, 0.92f), InteractMode.Dwell, b => next = true);
                hud.AddButton(SMRLoc.Get("take_break"), 0.55f, -0.36f, new Vector2(0.95f, 0.36f), new Color(0.35f, 0.35f, 0.45f, 0.92f), InteractMode.Dwell, b => rest = true);
                while (!next && !rest) yield return null;
                hud.ClearButtons();
                hud.ClearStars();
                if (rest)
                {
                    StartCoroutine(Title());
                    yield break;
                }
            }

            yield return StartCoroutine(Victory());
        }

        IEnumerator Mission()
        {
            var hud = SMRHud.I;
            var world = SMRWorld.I;
            missionMistakes = 0;
            _fuel = 0f;
            hud.SetFuel(0f, true);
            hud.ShowBoard(true);
            hud.ClearStars();
            string pname = world ? world.PlanetName(planetIndex) : SMRLoc.F("planet_x", planetIndex + 1);
            if (world) world.ShowPlanet(planetIndex, false);

            // --- briefing
            hud.SetTitle(SMRLoc.F("mission_n", planetIndex + 1, PlanetCount));
            hud.SetQuestion(SMRLoc.F("planet_x", pname));
            hud.SetFeedback(SMRLoc.Get("stranded"), hud.warn);
            hud.SetInfo(SMRLoc.Get("briefing"));
            SMRGuide.GoTo(NovaSpot.Board);
            SMRGuide.SayKey("nova_briefing", pname);
            if (world && world.planets != null && planetIndex < world.planets.Length && world.planets[planetIndex])
                SMRGuide.Point(world.planets[planetIndex].position, 4f);
            bool ready = false;
            hud.AddButton(SMRLoc.Get("ready"), 0f, -0.36f, new Vector2(0.8f, 0.34f), new Color(0.15f, 0.6f, 0.35f, 0.92f), InteractMode.Dwell, b => ready = true, 0.14f);
            while (!ready) yield return null;
            hud.ClearButtons();
            SMRGuide.Quiet();

            // --- 1. asteroids
            if (_storm) yield return StartCoroutine(_storm.Run(asteroidQuestions));

            // --- 2. crystals
            if (_lab) yield return StartCoroutine(_lab.Run(crystalRounds));

            // make sure the tank is full even if a phase is disabled
            _fuel = 1f;
            hud.SetFuel(1f);

            // --- 3. warp
            if (_warp) yield return StartCoroutine(_warp.Run(pname));
            else if (world) world.ShowPlanet(planetIndex, true);

            // --- 4. rescue
            if (_rescue) yield return StartCoroutine(_rescue.Run(pname));

            // --- results
            SMRGuide.GoTo(NovaSpot.Board);
            int earned = missionMistakes <= 1 ? 3 : (missionMistakes <= 4 ? 2 : 1);
            stars += earned;
            PlayerPrefs.SetInt("SMR_stars", stars);
            hud.SetStars(stars);
            hud.SetTitle(SMRLoc.Get("mission_complete"));
            hud.SetQuestion(SMRLoc.F("planet_safe", pname));
            hud.SetFeedback(SMRLoc.Get(earned == 3 ? "stars3" : earned == 2 ? "stars2" : "stars1"), hud.good);
            hud.SetInfo("");
            SMRAudio.Fanfare();
            SMRGuide.SayKey("nova_complete", earned);
            SMRGuide.Happy();
            yield return StartCoroutine(hud.ShowStars(earned));
            yield return new WaitForSeconds(1f);
        }

        /// <summary>The eclipse repeats while the victory screen is up, so every child gets to see it.</summary>
        IEnumerator EclipseLoop()
        {
            yield return new WaitForSeconds(2f);
            while (true)
            {
                yield return StartCoroutine(SMRWorld.I.Eclipse(14f));
                yield return new WaitForSeconds(8f);
            }
        }

        IEnumerator Victory()
        {
            var hud = SMRHud.I;
            hud.ClearStars();
            hud.SetTitle(SMRLoc.Get("victory_title"));
            hud.SetQuestion(SMRLoc.Get("victory_q"));
            hud.SetFeedback(SMRLoc.F("victory_stats", pupsSaved, stars), hud.good);
            hud.SetInfo(SMRLoc.Get("victory_info"));
            SMRAudio.Fanfare();
            SMRGuide.GoTo(NovaSpot.Board);
            SMRGuide.Dance(6f);
            SMRGuide.SayKey("nova_victory");
            Coroutine eclipse = null;
            if (SMRWorld.I)
            {
                SMRGuide.Point(SMRWorld.I.SunPosition, 8f);
                eclipse = StartCoroutine(EclipseLoop());
            }

            // a pup party around you
            for (int i = 0; i < 12; i++)
            {
                float side = i < 6 ? -1f : 1f;
                float yaw = side * (32f + (i % 6) * 9f);
                float pitch = 2f + Mathf.Sin(i) * 6f;
                var p = SMRUtil.MakePup(transform, SMRHud.Dir(yaw, pitch) * 4f, 0.5f, i % 2 == 0);
                p.transform.rotation = Quaternion.LookRotation(p.transform.position);
                var spin = p.AddComponent<Spin>();
                spin.degreesPerSecond = new Vector3(0f, 0f, (i % 2 == 0 ? 1f : -1f) * 25f);
                _party.Add(p);
            }
            for (int k = 0; k < 3; k++)
            {
                SMRFx.Confetti(SMRHud.Dir(Random.Range(-40f, 40f), Random.Range(0f, 20f)) * 6f, 1.5f);
                yield return new WaitForSeconds(0.5f);
            }

            bool again = false;
            hud.AddButton(SMRLoc.Get("play_again"), 0f, -0.36f, new Vector2(0.95f, 0.36f), new Color(0.15f, 0.6f, 0.35f, 0.92f), InteractMode.Dwell, b => again = true);
            while (!again) yield return null;
            hud.ClearButtons();
            if (eclipse != null) StopCoroutine(eclipse);
            if (SMRWorld.I) SMRWorld.I.EndEclipse();
            foreach (var p in _party) if (p) Destroy(p);
            _party.Clear();
            StartCoroutine(Title());
        }

        // ------------------------------------------------------------------ scoring / adaptivity

        public void RegisterCorrect(bool firstTry)
        {
            _missStreak = 0;
            if (!firstTry) { _streak = 0; return; }
            _streak++;
            if (_streak >= 3)
            {
                _streak = 0;
                if (skill < 1) skill++;
            }
        }

        public void RegisterMistake()
        {
            missionMistakes++;
            _streak = 0;
            _missStreak++;
            if (_missStreak >= 2)
            {
                _missStreak = 0;
                if (skill > -1) skill--;
            }
        }

        public void AddFuel(float amount)
        {
            _fuel = Mathf.Clamp01(_fuel + amount);
            SMRHud.I.SetFuel(_fuel);
        }

        public void AddPups(int n)
        {
            pupsSaved += n;
            PlayerPrefs.SetInt("SMR_pups", pupsSaved);
            SMRHud.I.SetPups(pupsSaved);
        }

        [ContextMenu("Reset saved progress")]
        public void ResetProgress()
        {
            PlayerPrefs.DeleteKey("SMR_stars");
            PlayerPrefs.DeleteKey("SMR_pups");
            for (int b = 0; b < 3; b++) PlayerPrefs.DeleteKey("SMR_progress_" + b);
            PlayerPrefs.DeleteKey("SMR_lang");
            for (int g = 1; g <= 6; g++) PlayerPrefs.DeleteKey("SMR_progress_g" + g);
            PlayerPrefs.Save();
        }
    }
}
