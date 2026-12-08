# Space Math Rescue (Google Cardboard, Unity 6)

A seated, 3-DoF VR math game for kids aged 5-11. A meteor storm has scattered the space pups
across the galaxy. You fuel your rescue rocket with math, warp to each planet and beam the pups home.

## Quick start
1. Unity menu: **Space Math Rescue > Build Game Scene**
   (creates `Assets/SpaceMathRescue/Scenes/SpaceMathRescue.unity` and puts it in Build Settings
   at index 2, right after the two DPI ruler scenes. Hello Cardboard is unticked.)
2. Press **Play**. Editor test controls:
   - hold **right mouse** + move = look around (or WASD / arrow keys)
   - **left click** = tap the Cardboard screen, hold left button = hold the screen
   - **Q / E** = tilt your head (for the WARP button)
3. Build to Android as before (File > Build Profiles > VR).

Re-run the builder whenever you like. It overwrites the scene but keeps the materials.

## One mission (about 4-5 minutes, 3 planets per run)
| Phase | What the kid does | CardboardInteract interaction | Math |
|---|---|---|---|
| Briefing / menus | look at a button | **Dwell** (`InteractMode.Dwell`) | - |
| 1. Asteroid Storm | numbered asteroids fly at the ship. Look at the answer and **tap** to blast it | **Press** | facts: + - x / and missing numbers |
| 2. Crystal Fuel Lab | **grab** number crystals and drop them in the tank to make exactly the target | **Grabbable** (Press = grab / release) | number bonds, composition, "how many more?" |
| 3. Warp Jump | look at WARP and **tilt** your head | **Twist** | - |
| 4. Rescue | pups sit in pods in dice / ten-frame patterns. **Hold** the screen on the answer to charge the tractor beam | **Hold** | counting groups, multiplication as equal groups, division as fair sharing |
| Anywhere | hold the screen ~3 s while looking at nothing | GlobalTriggerHold (recenter) | - |

Pods fly into the rocket one at a time while the board skip-counts out loud ("4... 8... 12").
Division rounds deal the pups into the pods one at a time, like dealing cards.

## Nova, languages, music and the living universe
- **Nova, the robot guide**: a small floating robot who flies to where the action is. She reads every instruction, question, hint and cheer aloud and shows it in a speech bubble. While talking, her mouth moves, she blinks, waves, points at the right asteroid or the fuel tank, and dances at the end.
- **Voice**: the phone's own text-to-speech, so any sentence (including each new math question) can be spoken, with no audio files in the APK. Nova prefers a female voice, at a slightly slower rate and higher pitch for a calm, friendly sound. On the phone: *Settings > Text-to-speech > Google*, install the **Finnish** voice data. In the Editor, Windows voices are used (add Finnish under *Settings > Time & language > Speech* to hear it).
- **English / Suomi**: chosen on first start; the **LANGUAGE / KIELI** button on the title screen switches any time. All text, math hints, stories, planet and constellation names are in `SMRLoc.cs` (add a column to add a language).
- **Music**: "Observing The Star" loops quietly and dips while Nova talks.
- **More planets**: ten extra worlds made for this game (a huge ocean world under the cockpit, candy and toxic ringed giants, lava, ice, desert and crystal planets, plus Mercury, Venus and a sideways-rolling Uranus), with moons in orbit and a slowly turning asteroid belt around everything.
- **Moving scenery**: textured Mars, Jupiter and Saturn (with rings) as destinations; Earth with its orbiting Moon, Neptune, the glowing Sun and Tinniuq as scenery. Around you, a spinning space station with blinking lights, ships flying loops with coloured light trails, rockets blasting off, satellites in orbit, tumbling astronauts and an alien, shooting stars, meteor showers and a comet.
- **Constellations**: the Big Dipper (Otava), Orion and Cassiopeia, drawn from real star positions, twinkling and slowly turning. The first time on the title screen, Nova counts the Big Dipper's 7 stars with you.
- **Galaxy skies**: a 360-degree galaxy sky (NASA star map blended with Kenney nebulae) on the title, and a different part of the galaxy for each planet.
- **Colourful look**: bloom and richer colour (URP volume `Generated/SMR_PostFX`), glowing materials and colourful ambient light.
- **Eclipse**: after the last planet, the Moon slides across the Sun in a total eclipse (and repeats while the victory screen is up).
- Credits for the downloaded assets: `Assets/SpaceMathRescue/Downloaded/CREDITS.md` (the Solar System Scope textures need the credit line).

## Why VR? (RIDE)
- **Impossible**: floating in zero-g, grabbing glowing number crystals, tilting your head to warp, beaming aliens with a tractor beam.
- **Dangerous**: an asteroid storm heading straight for you (the shield keeps it friendly).
- **Expensive**: a trip to Mars, Jupiter and Saturn, past a space station, satellites and astronauts on a spacewalk.
- **Rare**: Saturn's rings up close, a total solar eclipse, a comet and meteor showers, counting real constellations.
- On top of that, the numbers are physical things around you: groups of pups you can count, crystals you combine. You can't do that on a worksheet.

## Designed for kids
- **Grades 1-6 (1.-6. luokka)**, chosen on the title screen. The maths follows the Finnish national core curriculum (Perusopetuksen opetussuunnitelman perusteet 2014), split by school year the way municipal curricula do:
  - **1**: + and - within 10, then 20; number bonds to 10; tens up to 100; euros
  - **2**: + and - within 100 with carrying and borrowing; tables 1-5 and 10; sharing (division); 1/2 and 1/4 of a number
  - **3**: tables 6-9; numbers to 10 000; column + and -; 2-digit x 1-digit; division; unit fractions; units (h/min, kg/g, m/cm, l/dl)
  - **4**: numbers to 100 000; x and : by 10/100/1000; fractions (same denominator, fraction of a number); tenths; money; negative numbers
  - **5**: hundredths; rounding; percent; simplifying fractions; different denominators; equations by reasoning
  - **6**: decimal x and :; percentages and discounts; negative numbers; two-step equations; fraction x number, fraction x fraction
  - The crystal lab and the rescue follow the grade too: make 10, 100 or 1000; make 1 whole with fractions; make 5 € with coins; make 1,00 or 100 %; "3/4 of the 12 pups"; "25 % of 16 pups".
  - Notation follows the language: Finnish 3 · 4, 12 : 3, 2,5 and 1 000; English 3 × 4, 12 ÷ 3, 2.5 and 1,000.
  - *Space Math Rescue > Test: Check Maths (all grades)* checks thousands of generated questions and writes examples to `Generated/MathSamples.txt` for a teacher to review.
- **Adapts as they play**: 3 first-try answers in a row makes it a bit harder. 2 misses in a row makes it a bit easier.
- **Mistakes are safe**: no lives and no game over. A wrong asteroid drifts away. After two misses, the right answer glows and the board shows a strategy hint (count on, count back, skip count, tens and ones).
- **Distractors are typical mistakes** (off by one, one group too many, added instead of multiplied), so the errors show what the child is confusing.
- **Comfort**: you sit still in a cockpit (no artificial movement), there's a floor under you, all game text is world-space (only the FPS counter follows your head), and the warp is short and dimmed. Sessions are short, with a "take a break" button after each planet.
- **Small APK**: sound effects are synthesized in code, the voice is the phone's text-to-speech, music streams from a small Ogg file, skies use ASTC 8x8 compression. Models are low-poly Kenney / FreeSciFi pieces or primitives.
- Progress (planet reached, stars, pups saved) is saved per grade. *Space Math Rescue > Reset Saved Progress* clears it.

## Start-up, frame rate and FPS counter
- **Facing the board at start**: the DPI ruler scenes (build 0 and 1) keep their "Main Camera" alive into the game (the package's `DisableVR` uses DontDestroyOnLoad). `SMRPlayerCamera` on the player's camera switches that leftover camera off and takes its MainCamera tag, so the board is placed in front of the player, not behind and mirrored. The scene doesn't draw everything a second time any more. On the phone, `SMRCardboardStartup` also recenters the view 0.6 s after VR starts.
- **FrameRateFix** (`Assets/Scripts/FrameRateFix.cs`) still runs by itself at app start. `SMRFrameRate` (on the *SpaceMathRescue* object) applies it again in the level and once more after VR starts.
- **FPS counter**: `SMRFpsCounter` on the player's camera shows bold FPS in the top-right of the view, in both eyes. It is green at the target frame rate, yellow below 90 % and red below 60 %. Untick `show` to hide it.
- Phones that can't resolve MSAA depth would print "Can't copy depth ... MSAA" every frame. On those phones only, MSAA is switched off at start.
- *Space Math Rescue > Add Camera Fix + FPS Counter + FrameRateFix to Open Scene* adds all of this without rebuilding the scene. *Test: Play With Leftover Ruler Camera* checks the fix in the Editor.

## Intro splash in the game
When the game scene opens, the splash picture (title + University of Oulu VR credit) floats in front of the player for about 5 seconds, then the language / grade screen starts. A tap skips it.
To switch it off: untick **Show When Scene Opens** on *SpaceMathRescue > Intro Splash*, or use *Space Math Rescue > Intro Splash In Game (ticked = shown)*. Size, distance and time are on the same component.

## Splash screen, app icon and FPS counter
- **Splash screen** (about 4.5 s when the app starts): the game's own space scene with the *Space Math Rescue* title, "A VR math adventure for kids / VR-matikkaseikkailu lapsille", a **Credits: University of Oulu VR** card and the asset credits (Solar System Scope, NASA/ESA, Kenney, yd) at the bottom. No Unity logo.
- **App icon**: a rocket with math symbols (Android adaptive icon, so it fits round and rounded-square launchers). The name under the icon is "Space Math Rescue".
- Pictures are in `Textures/Branding`. *Space Math Rescue > Splash + Icon > Apply Splash Screen + App Icon* sets everything again. *Capture Splash Background Candidates* renders new background views. *Open Player Settings* > Splash Image > **Preview** shows the splash in the Game view.
- VR now starts when the game scene loads (the package's `DisableVR` already did this) instead of at app launch, so the splash is a normal full-screen picture before the DPI ruler screens. To undo: *Project Settings > XR Plug-in Management > Android tab > Initialize XR on Startup*.
- **FPS counter on/off**: *Space Math Rescue > FPS Counter (ticked = shown)*, or select *Player > Main Camera* and tick/untick **Show** on *SMR Fps Counter*. In Play mode the change is temporary; outside Play mode it is saved with the scene.

## Make it yours
- **Your own models**: drop prefabs/FBX into `Assets/SpaceMathRescue/MyModels/Planets`, `/Asteroids` or `/Rockets`, then re-run the builder. Planets are used in order, one per mission.
- **Nova's voice**: `SMRSpeech` (speech rate, pitch, preferred voice names). Nova's colours and subtitles: `SMRGuide`.
- **Testing**: *Space Math Rescue > Test: Start At Last Planet* jumps to planet 3 to see the victory and the eclipse.
- **Tuning**: speeds, distances and question counts are public fields on `SMRGame`, `AsteroidStorm`, `CrystalLab`, `RescueMission` and `SMRHud`. All the math rules are in `MathProblems.cs`.

## Code map
- `SMRGame` game flow, scoring, adaptivity
- `MathProblems` question / crystal / rescue generators, hints, distractors
- `AsteroidStorm` + `AnswerAsteroid` (Press), `CrystalLab` + `NumberCrystal` (uses the package `Grabbable`), `WarpDrive` (Twist), `RescueMission` (Hold)
- `SMRButton` a generic `Interactive` panel for any interaction mode
- `SMRHud` mission board, cockpit dashboard, stars. `SMRWorld` planets, escort rocket, warp. `SMRFx`, `SMRAudio`, `SMRArt` (all asset references)
- `SMRIntroSplash` splash picture in VR when the scene opens.
- `SMRDesktopControls` editor play-testing. `SMRCardboardStartup` Cardboard housekeeping + recenter (Editor-safe). `SMRPlayerCamera`, `SMRFrameRate`, `SMRFpsCounter` start-up camera fix, frame rate, FPS readout
- `SMRLoc` English/Finnish text, `SMRSpeech` text-to-speech (Android + Editor), `SMRGuide` Nova
- `SMRConstellations`, `ShootingStars`, `FlyPath`, `Orbit`, `RocketLaunch`, `Blink` the moving universe
- `Editor/SpaceMathRescueBranding` splash screen, app icon, FPS switch. `Editor/SpaceMathRescueBuilder` builds the scene, `Editor/SpaceMathRescueCosmos` adds the planets, station, ships, skies, music and post-processing
