using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpaceMathRescue
{
    public enum Lang { English = 0, Finnish = 1 }

    /// <summary>
    /// Every text and spoken line in the game, in English and Finnish.
    /// Add a language: add a column to each entry and a value to <see cref="Lang"/>.
    /// </summary>
    public static class SMRLoc
    {
        const string PrefKey = "SMR_lang";
        static bool _loaded;
        static Lang _current;

        public static event Action Changed;

        public static Lang Current
        {
            get { if (!_loaded) Load(); return _current; }
        }

        public static bool HasSavedChoice { get { return PlayerPrefs.HasKey(PrefKey); } }

        public static void Load()
        {
            _loaded = true;
            _current = (Lang)Mathf.Clamp(PlayerPrefs.GetInt(PrefKey, 0), 0, 1);
        }

        public static void Set(Lang lang)
        {
            _loaded = true;
            _current = lang;
            PlayerPrefs.SetInt(PrefKey, (int)lang);
            PlayerPrefs.Save();
            if (Changed != null) Changed();
        }

        /// <summary>BCP-47 tag for text-to-speech.</summary>
        public static string SpeechLocale { get { return Current == Lang.Finnish ? "fi-FI" : "en-US"; } }

        public static string Get(string key)
        {
            string[] v;
            if (T.TryGetValue(key, out v)) return v[Mathf.Min((int)Current, v.Length - 1)];
            Debug.LogWarning("[SMRLoc] missing key " + key);
            return key;
        }

        public static string F(string key, params object[] args)
        {
            try { return string.Format(Get(key), args); }
            catch (FormatException) { return Get(key); }
        }

        /// <summary>Picks one of several variants stored as "a|b|c".</summary>
        public static string Pick(string key)
        {
            var parts = Get(key).Split('|');
            return parts[UnityEngine.Random.Range(0, parts.Length)];
        }

        // ------------------------------------------------------------------
        // key -> { English, Finnish }
        // ------------------------------------------------------------------
        static readonly Dictionary<string, string[]> T = new Dictionary<string, string[]>
        {
            // ---- language / title ----
            { "lang_title", new[] { "CHOOSE LANGUAGE  ·  VALITSE KIELI", "CHOOSE LANGUAGE  ·  VALITSE KIELI" } },
            { "lang_q", new[] { "English or Suomi?", "English vai suomi?" } },
            { "lang_info", new[] { "Look at a button to choose.  ·  Valitse katsomalla nappia.", "Look at a button to choose.  ·  Valitse katsomalla nappia." } },
            { "btn_language", new[] { "LANGUAGE\n<size=70%>English / Suomi</size>", "KIELI\n<size=70%>English / Suomi</size>" } },
            { "title", new[] { "SPACE MATH RESCUE", "AVARUUSMATIKAN PELASTUSTEHTÄVÄ" } },
            { "title_q", new[] { "Save the Space Pups!", "Pelasta avaruuspennut!" } },
            { "title_info", new[] { "Which grade are you in?", "Monennella luokalla olet?" } },
            { "title_pick", new[] { "Look at your grade to choose. The maths follows the Finnish school curriculum.", "Valitse luokkasi katsomalla. Tehtävät seuraavat suomalaista opetussuunnitelmaa." } },
            { "grade_btn", new[] { "GRADE {0}\n<size=62%>{1}</size>", "{0}. LUOKKA\n<size=62%>{1}</size>" } },
            { "gt_1", new[] { "+ and - to 20", "+ ja - 20 asti" } },
            { "gt_2", new[] { "to 100, \u00D7 2-5", "100 asti, \u00B7 2-5" } },
            { "gt_3", new[] { "\u00D7 6-9, to 1000", "\u00B7 6-9, 1000 asti" } },
            { "gt_4", new[] { "fractions, decimals", "murtoluvut, desimaalit" } },
            { "gt_5", new[] { "%, equations", "%, yhtälöt" } },
            { "gt_6", new[] { "%, decimals, negatives", "%, desimaalit, negatiiviset" } },
            { "rank_cadet", new[] { "CADET\n<size=70%>ages 5-7   + and -</size>", "KADETTI\n<size=70%>5–7 v.   + ja -</size>" } },
            { "rank_pilot", new[] { "PILOT\n<size=70%>ages 7-9   + - ×</size>", "LENTÄJÄ\n<size=70%>7–9 v.   + - ×</size>" } },
            { "rank_commander", new[] { "COMMANDER\n<size=70%>ages 9-11   × ÷ 100s</size>", "KOMENTAJA\n<size=70%>9–11 v.   × ÷ 100</size>" } },

            // ---- mission flow ----
            { "mission_n", new[] { "MISSION {0} OF {1}", "TEHTÄVÄ {0}/{1}" } },
            { "planet_x", new[] { "Planet {0}", "Planeetta {0}" } },
            { "stranded", new[] { "Space pups are stranded there!", "Siellä on avaruuspentuja pulassa!" } },
            { "briefing", new[] {
                "See the planet far away? Our rocket needs FUEL to fly there.\nSolve math problems to fill the tank. Look at READY to start!",
                "Näetkö kaukaisen planeetan? Rakettimme tarvitsee POLTTOAINETTA.\nRatkaise laskuja ja täytä tankki. Katso VALMIS-nappia, niin aloitetaan!" } },
            { "ready", new[] { "READY!", "VALMIS!" } },
            { "mission_complete", new[] { "MISSION COMPLETE!", "TEHTÄVÄ SUORITETTU!" } },
            { "planet_safe", new[] { "Planet {0} is safe!", "Planeetta {0} on turvassa!" } },
            { "stars3", new[] { "Perfect flying!", "Täydellistä lentämistä!" } },
            { "stars2", new[] { "Great job, pilot!", "Hienoa työtä, lentäjä!" } },
            { "stars1", new[] { "You did it! Practice makes perfect!", "Onnistuit! Harjoitus tekee mestarin!" } },
            { "break_info", new[] {
                "Great flying! If your eyes feel tired, take a break.\nLook at a button to choose.",
                "Hienoa lentämistä! Jos silmiä väsyttää, pidä tauko.\nValitse katsomalla nappia." } },
            { "next_planet", new[] { "NEXT PLANET", "SEURAAVA PLANEETTA" } },
            { "take_break", new[] { "TAKE A BREAK", "PIDÄ TAUKO" } },
            { "victory_title", new[] { "ALL PLANETS RESCUED!", "KAIKKI PLANEETAT PELASTETTU!" } },
            { "victory_q", new[] { "You are a Math Hero!", "Olet matikkasankari!" } },
            { "victory_stats", new[] { "Pups saved: {0}     Stars: {1}", "Pelastetut pennut: {0}     Tähdet: {1}" } },
            { "victory_info", new[] {
                "The space pups say THANK YOU!\nLook up: a solar eclipse - very rare!",
                "Avaruuspennut sanovat KIITOS!\nKatso ylös: auringonpimennys – tosi harvinainen!" } },
            { "play_again", new[] { "PLAY AGAIN", "PELAA UUDESTAAN" } },

            // ---- dashboard ----
            { "fuel", new[] { "FUEL", "POLTTOAINE" } },
            { "pups_saved", new[] { "PUPS SAVED: {0}", "PENTUJA: {0}" } },
            { "stars_n", new[] { "STARS: {0}", "TÄHDET: {0}" } },

            // ---- asteroids ----
            { "ast_title", new[] { "ASTEROID STORM", "ASTEROIDIMYRSKY" } },
            { "ast_title_n", new[] { "ASTEROID STORM   {0} / {1}", "ASTEROIDIMYRSKY   {0}/{1}" } },
            { "get_ready", new[] { "Get ready!", "Valmiina!" } },
            { "ast_intro", new[] {
                "Each asteroid has a number.\nFind the ANSWER, look at it and TAP to blast it!",
                "Jokaisessa asteroidissa on luku.\nEtsi VASTAUS, katso sitä ja NAPAUTA, niin se räjähtää!" } },
            { "ast_first", new[] { "Look at the right answer and TAP the screen!", "Katso oikeaa vastausta ja NAPAUTA näyttöä!" } },
            { "praise", new[] {
                "Great job!|Awesome!|You got it!|Super pilot!|Bullseye!|Stellar!|Out of this world!",
                "Hienoa!|Mahtavaa!|Oikein!|Superlentäjä!|Napakymppi!|Tähtiluokkaa!|Huikeaa!" } },
            { "not_x", new[] { "Not {0}. Try another one!", "Ei {0}. Kokeile toista!" } },
            { "hint", new[] { "HINT: {0}", "VIHJE: {0}" } },
            { "shields", new[] { "Shields up! Here it comes again...", "Suojakilpi päällä! Se tulee uudestaan..." } },
            { "plus_fuel", new[] { "+ FUEL", "+ POLTTOAINE" } },

            // ---- crystals ----
            { "lab_title", new[] { "CRYSTAL FUEL LAB", "KRISTALLILABRA" } },
            { "lab_title_n", new[] { "CRYSTAL FUEL LAB   {0} / {1}", "KRISTALLILABRA   {0}/{1}" } },
            { "make_number", new[] { "Make the number!", "Kokoa luku!" } },
            { "lab_intro", new[] {
                "TAP a crystal to grab it.\nThen look down at the FUEL TANK to drop it in.",
                "NAPAUTA kristallia, niin tartut siihen.\nKatso sitten alas POLTTOAINETANKKIIN ja pudota se sinne." } },
            { "make_x", new[] { "Make {0}!", "Kokoa {0}!" } },
            { "find_add", new[] { "Find crystals that add up to {0}.", "Etsi kristallit, joiden summa on {0}." } },
            { "made_x", new[] { "You made {0}! Fuel cell charged!", "Kokosit luvun {0}! Polttokenno ladattu!" } },
            { "another_way", new[] { "Could you make {0} another way too?", "Voisitko koota luvun {0} toisellakin tavalla?" } },
            { "too_much", new[] { "Too much! {0} is more than {1}.", "Liikaa! {0} on enemmän kuin {1}." } },
            { "no_crystals", new[] { "Oops! No crystals left make exactly {0} more.", "Hups! Jäljellä olevista kristalleista ei saa tasan {0} lisää." } },
            { "thats_need", new[] { "That's {0}. We need {1} more!", "Nyt {0}. Tarvitaan vielä {1}!" } },
            { "thats_howmany", new[] { "That's {0}. How many more make {1}?", "Nyt {0}. Montako vielä, että saadaan {1}?" } },
            { "try_again", new[] { "Let's try again!", "Yritetään uudestaan!" } },
            { "lab_hint", new[] { "HINT: start with the {0} crystal. {0} + ? = {1}", "VIHJE: aloita kristallista {0}. {0} + ? = {1}" } },
            { "tank_make", new[] { "MAKE {0}", "KOKOA {0}" } },
            { "tank_empty", new[] { "empty", "tyhjä" } },

            // ---- warp ----
            { "warp_title", new[] { "FUEL TANK FULL!", "TANKKI TÄYNNÄ!" } },
            { "warp_q", new[] { "Ready to warp!", "Valmiina hyppyyn!" } },
            { "next_stop", new[] { "Next stop: {0}", "Seuraava kohde: {0}" } },
            { "warp_info", new[] {
                "Look at the red WARP button below\nand TILT your head to the side!",
                "Katso alla olevaa punaista HYPPY-nappia\nja KALLISTA päätäsi sivulle!" } },
            { "warp_hint", new[] {
                "Keep looking at WARP and tilt your head\nlike a curious puppy - left or right!",
                "Katso HYPPY-nappia ja kallista päätäsi\nkuin utelias koiranpentu – vasemmalle tai oikealle!" } },
            { "warp_btn", new[] { "WARP", "HYPPY" } },
            { "warp_go", new[] { "WARP!", "HYPPY!" } },

            // ---- rescue ----
            { "rescue_title", new[] { "RESCUE AT {0}", "PELASTUS: {0}" } },
            { "pups_found", new[] { "Space pups found!", "Avaruuspennut löytyivät!" } },
            { "waiting_pods", new[] { "They are waiting in rescue pods.", "Ne odottavat pelastuskapseleissa." } },
            { "hold_beam", new[] {
                "HOLD the screen on the right answer to fire the tractor beam!",
                "PIDÄ sormi näytöllä oikean vastauksen kohdalla, niin vetosäde käynnistyy!" } },
            { "correct_beam", new[] { "Correct! Tractor beam ON!", "Oikein! Vetosäde päällä!" } },
            { "count_along", new[] { "Count along with the beam!", "Laske mukana!" } },
            { "watch_share", new[] { "Watch the pups share out fairly...", "Katso, miten pennut jaetaan tasan..." } },
            { "not_count", new[] { "Not {0}. Count again!", "Ei {0}. Laske uudestaan!" } },
            { "all_safe", new[] { "All {0} space pups are safe!", "Kaikki {0} avaruuspentua ovat turvassa!" } },
            { "sharing", new[] {
                "Sharing fairly: one pup in each pod, again and again...",
                "Jaetaan tasan: yksi pentu kuhunkin kapseliin, yhä uudelleen..." } },
            { "n_each_progress", new[] { "{0} in each pod...", "{0} kussakin kapselissa..." } },
            { "n_each", new[] { "{0} pups in each pod!", "Jokaisessa kapselissa {0} pentua!" } },
            { "story_add", new[] { "How many space pups need rescuing?", "Montako avaruuspentua pitää pelastaa?" } },
            { "story_mul", new[] { "{0} pods with {1} pups in each.\nHow many pups in all?", "{0} kapselia, joissa kussakin {1} pentua.\nMontako pentua yhteensä?" } },
            { "story_div", new[] { "{0} pups must share {1} pods fairly.\nHow many pups go in each pod?", "{0} pentua jaetaan tasan {1} kapseliin.\nMontako pentua kuhunkin kapseliin?" } },
            { "hint_rescue_add", new[] { "Count the pups in each pod, then add them up!", "Laske jokaisen kapselin pennut ja laske ne yhteen!" } },
            { "hint_rescue_mul", new[] { "Count by {0}s, one jump for each pod:\n{1}", "Laske {0}:n välein, yksi hyppy jokaista kapselia kohti:\n{1}" } },
            { "hint_rescue_div", new[] { "Share them out one at a time, like dealing cards.\nOr ask: {0} {2} ? = {1}", "Jaa yksi kerrallaan, kuin jakaisit kortteja.\nTai mieti: {0} {2} ? = {1}" } },
            { "story_frac", new[] { "{0} pups share {1} pods fairly.\nHow many pups are in {2} of the pods?", "{0} pentua jaetaan tasan {1} kapseliin.\nMontako pentua on {2} kapselissa yhteensä?" } },
            { "story_pct", new[] { "{0} of {1} pups: how many pups?\nTip: {0} = {2}", "{0} luvusta {1}: montako pentua?\nVinkki: {0} = {2}" } },
            { "k_pods", new[] { "{0} pods: {1} pups!", "{0} kapselissa: {1} pentua!" } },

            // ---- math hints ----
            { "hint_dots", new[] { "{0}  +  {1}\nCount all the dots!", "{0}  +  {1}\nLaske kaikki pisteet!" } },
            { "hint_counton", new[] { "Start at {0} and count on {1}:\n{2}", "Aloita luvusta {0} ja laske {1} eteenpäin:\n{2}" } },
            { "hint_tens", new[] { "Tens: {0} + {1} = {2}\nOnes: {3} + {4} = {5}\nNow put them together!", "Kymmenet: {0} + {1} = {2}\nYkköset: {3} + {4} = {5}\nLaske ne yhteen!" } },
            { "hint_countback", new[] { "Start at {0} and count back {1}:\n{2}", "Aloita luvusta {0} ja laske {1} taaksepäin:\n{2}" } },
            { "hint_tens_sub", new[] { "Take away the tens first: {0} - {1} = {2}\nThen take away {3} more.", "Vähennä ensin kymmenet: {0} - {1} = {2}\nVähennä sitten vielä {3}." } },
            { "hint_groups", new[] { "{0} groups of {1}. Count by {1}s:\n{2}", "{0} ryhmää, joissa {1}. Laske {1}:n välein:\n{2}" } },
            { "hint_div", new[] { "How many {0}s make {1}?\nCount by {0}s: {2}", "Montako kertaa {0} mahtuu lukuun {1}?\nLaske {0}:n välein: {2}" } },
            { "hint_missing_add", new[] { "Count up from {0} to {1}:\n{2}\nHow many numbers did you say?", "Laske luvusta {0} lukuun {1}:\n{2}\nMontako lukua sanoit?" } },
            { "hint_missing_mul", new[] { "Count by {0}s until you reach {1}:\n{2}\nHow many jumps?", "Laske {0}:n välein, kunnes pääset lukuun {1}:\n{2}\nMontako hyppyä?" } },

            // ---- grade 1-6 question types ----
            { "of_q", new[] { "{0} of {1}", "{0} luvusta {1}" } },
            { "round_q", new[] { "Round {0}\nto the nearest {1}", "Pyöristä {0}\n{1} tarkkuudella" } },
            { "n_10", new[] { "ten", "kymmenen" } },
            { "n_100", new[] { "hundred", "sadan" } },
            { "n_1000", new[] { "thousand", "tuhannen" } },
            { "n_tenth", new[] { "tenth", "kymmenesosan" } },
            { "disc_q", new[] { "{0}, {1} off\nNew price = ?", "{0}, alennus {1}\nUusi hinta = ?" } },
            { "hint_column", new[] { "Add in columns: ones, then tens, then hundreds.\nRemember to carry!", "Laske allekkain: ensin ykköset, sitten kymmenet ja sadat.\nMuista muistinumero!" } },
            { "hint_column_sub", new[] { "Subtract in columns: ones, tens, hundreds.\nBorrow from the next column if you need to.", "Vähennä allekkain: ykköset, kymmenet, sadat.\nLainaa viereisestä tarvittaessa." } },
            { "hint_missing_tens", new[] { "Count up from {0} to {1}:\nfirst to the next ten, then in tens.", "Laske luvusta {0} lukuun {1}:\nensin seuraavaan tasakymmeneen, sitten kymmenillä." } },
            { "hint_split", new[] { "Split it:\n{0} = {1}\n= {2}", "Jaa osiin:\n{0} = {1}\n= {2}" } },
            { "hint_unitfrac", new[] { "Share {0} into {1} equal parts:\n{0} {2} {1}", "Jaa luku {0} yhtä suuriin osiin, joita on {1}:\n{0} {2} {1}" } },
            { "hint_tens_jumps", new[] { "Jump in tens from {0}:\n{1}", "Hyppää kymmenillä luvusta {0}:\n{1}" } },
            { "hint_fracof", new[] { "One part: {0} {3} {1} = {2}.\nThen take {4} parts.", "Yksi osa: {0} {3} {1} = {2}.\nOta sitten {4} osaa." } },
            { "hint_convert", new[] { "1 {0} = {1} {2}", "1 {0} = {1} {2}" } },
            { "hint_by10", new[] { "Multiplying by {0}: the digits move\n{1} place(s) to the left.", "Kun kerrot luvulla {0}, numerot siirtyvät\n{1} paikkaa vasemmalle." } },
            { "hint_div10", new[] { "Dividing by {0}: the digits move\n{1} place(s) to the right.", "Kun jaat luvulla {0}, numerot siirtyvät\n{1} paikkaa oikealle." } },
            { "hint_frac_same", new[] { "Same denominators: work out the numerators ({0})\nand keep the denominator {1}.", "Nimittäjät ovat samat: laske osoittajat ({0})\nja pidä nimittäjä {1}." } },
            { "hint_frac_diff", new[] { "Make the denominators the same first:\n{0}", "Lavenna ensin samannimisiksi:\n{0}" } },
            { "hint_dec", new[] { "Line up the decimal points:\ntenths under tenths, ones under ones.", "Laske allekkain pilkut kohdakkain:\nkymmenesosat kymmenesosien alle." } },
            { "hint_money", new[] { "Euros with euros, cents with cents.\n100 cents = 1 euro.", "Eurot euroihin ja sentit sentteihin.\n100 senttiä = 1 euro." } },
            { "hint_neg", new[] { "Think of a thermometer: start at {0}\nand move {1} steps {2}.", "Ajattele lämpömittaria: aloita kohdasta {0}\nja liiku {1} askelta {2}." } },
            { "w_up", new[] { "up", "ylöspäin" } },
            { "w_down", new[] { "down", "alaspäin" } },
            { "hint_round", new[] { "Look at the next digit: 5 or more rounds up,\n4 or less rounds down.", "Katso seuraavaa numeroa: 5 tai enemmän pyöristyy\nylöspäin, 4 tai vähemmän alaspäin." } },
            { "hint_pct", new[] { "{0} = {1}. So: {2}", "{0} = {1}. Siis: {2}" } },
            { "hint_pct10", new[] { "10% of {0} is {1}.\n{2} is {3} times as much.", "10 % luvusta {0} on {1}.\n{2} on {3} kertaa niin paljon." } },
            { "hint_topct", new[] { "Percent means hundredths:\n{0} = {1}/100", "Prosentti on sadasosa:\n{0} = {1}/100" } },
            { "hint_simplify", new[] { "Divide the top and the bottom by the same number:\n{0}", "Supista: jaa osoittaja ja nimittäjä samalla luvulla:\n{0}" } },
            { "hint_eq", new[] { "Work backwards:\nx = {0}", "Päättele takaperin:\nx = {0}" } },
            { "hint_dec_mul", new[] { "Calculate without the decimal point: {0}.\nThen put back {1} decimal.", "Laske ilman pilkkua: {0}.\nLisää sitten {1} desimaali." } },
            { "hint_disc", new[] { "First find {0} of {1}: it is {2}.\nThen take it away from the price.", "Laske ensin {0} hinnasta {1}: se on {2}.\nVähennä se sitten hinnasta." } },
            { "hint_fracfrac", new[] { "Multiply tops together and bottoms together:\n{0}", "Kerro osoittajat keskenään ja nimittäjät keskenään:\n{0}" } },
            { "say_convert", new[] { "How many {1} are {0}?", "Montako {1} on {0}?" } },
            { "say_topct", new[] { "How many percent is {0}?", "Montako prosenttia on {0}?" } },
            { "say_simplify", new[] { "Simplify {0}.", "Supista {0}." } },
            { "say_eq", new[] { "{0}. What is x?", "{0}. Mikä on x?" } },
            { "say_discount", new[] { "A toy costs {0} euros. It is {1} percent off. What is the new price?", "Lelu maksaa {0} euroa. Alennus on {1} prosenttia. Mikä on uusi hinta?" } },
            { "w_about", new[] { "is about", "on noin" } },
            { "u_hours", new[] { "hours", "tuntia" } },
            { "u_minutes", new[] { "minutes", "minuuttia" } },
            { "u_seconds", new[] { "seconds", "sekuntia" } },
            { "u_kilograms", new[] { "kilograms", "kilogrammaa" } },
            { "u_grams", new[] { "grams", "grammaa" } },
            { "u_metres", new[] { "metres", "metriä" } },
            { "u_centimetres", new[] { "centimetres", "senttimetriä" } },
            { "u_millimetres", new[] { "millimetres", "millimetriä" } },
            { "u_kilometres", new[] { "kilometres", "kilometriä" } },
            { "u_litres", new[] { "litres", "litraa" } },
            { "u_decilitres", new[] { "decilitres", "desilitraa" } },

            // ---- spoken maths ----
            { "say_q", new[] { "What is {0}?", "Paljonko on {0}?" } },
            { "say_missing_add", new[] { "{0} plus what makes {1}?", "{0} plus mikä luku on {1}?" } },
            { "say_missing_mul", new[] { "What number times {0} makes {1}?", "Mikä luku kertaa {0} on {1}?" } },
            { "w_plus", new[] { "plus", "plus" } },
            { "w_minus", new[] { "minus", "miinus" } },
            { "w_times", new[] { "times", "kertaa" } },
            { "w_div", new[] { "divided by", "jaettuna luvulla" } },
            { "w_equals", new[] { "equals", "on" } },
            { "w_what", new[] { "what", "mikä" } },

            // ---- Nova, the robot guide ----
            { "nova_name", new[] { "NOVA", "NOVA" } },
            { "nova_lang", new[] { "Choose your language. Valitse kieli.", "Choose your language. Valitse kieli." } },
            { "nova_hello", new[] {
                "Hi! I'm Nova, your robot co-pilot. A meteor storm scattered the space pups across the galaxy. Let's rescue them with maths! Look at your grade to start.",
                "Hei! Olen Nova, robottiperämiehesi. Meteorimyrsky hajotti avaruuspennut ympäri galaksia. Pelastetaan ne matikan avulla! Valitse luokkasi katsomalla." } },
            { "nova_constellation", new[] {
                "Look up! Those seven bright stars are the Big Dipper. Can you count them?",
                "Katso ylös! Nuo seitsemän kirkasta tähteä ovat Otava. Osaatko laskea ne?" } },
            { "nova_briefing", new[] {
                "Space pups are stranded on planet {0}! Our rocket needs fuel, so let's solve some math. Look at READY when you are ready.",
                "Planeetalla {0} on avaruuspentuja pulassa! Raketti tarvitsee polttoainetta, joten ratkaistaan laskuja. Katso VALMIS-nappia, kun olet valmis." } },
            { "nova_asteroids", new[] {
                "Asteroids ahead! Find the asteroid with the right answer, look at it and tap.",
                "Asteroideja edessä! Etsi asteroidi, jossa on oikea vastaus, katso sitä ja napauta." } },
            { "nova_crystals", new[] {
                "Now let's make fuel. Tap a crystal to grab it, then look at the fuel tank to drop it in.",
                "Tehdään polttoainetta. Napauta kristallia ja katso sitten tankkia, niin se putoaa sinne." } },
            { "nova_warp", new[] {
                "The tank is full! Look at the warp button and tilt your head to launch.",
                "Tankki on täynnä! Katso hyppynappia ja kallista päätäsi, niin lähdetään." } },
            { "nova_rescue", new[] {
                "We made it! Count the space pups, then hold the screen on the right answer.",
                "Perillä! Laske avaruuspennut ja pidä sitten sormea näytöllä oikean vastauksen kohdalla." } },
            { "nova_complete", new[] { "Mission complete! You earned {0} stars.", "Tehtävä suoritettu! Ansaitsit tähtiä: {0}." } },
            { "nova_break", new[] { "Great flying! Rest your eyes if you need to.", "Hienoa lentämistä! Lepuuta silmiä, jos tarvitset." } },
            { "nova_victory", new[] {
                "You did it! All the space pups are home. You are a real math hero! And look up, a solar eclipse!",
                "Teit sen! Kaikki avaruuspennut ovat kotona. Olet oikea matikkasankari! Ja katso ylös – auringonpimennys!" } },
            { "nova_try", new[] {
                "Almost! Try another one.|Not quite. You can do it!|Hmm, let's look again.",
                "Melkein! Kokeile toista.|Ei ihan. Sinä pystyt siihen!|Hmm, katsotaan uudestaan." } },
            { "nova_hint", new[] { "Here is a hint.", "Tässä vihje." } },
            { "nova_too_much", new[] { "Oops, too much fuel! Let's try again.", "Hups, liikaa polttoainetta! Yritetään uudestaan." } },

            // ---- names ----
            { "p_mars", new[] { "Mars", "Mars" } },
            { "p_jupiter", new[] { "Jupiter", "Jupiter" } },
            { "p_saturn", new[] { "Saturn", "Saturnus" } },
            { "p_earth", new[] { "Earth", "Maa" } },
            { "p_moon", new[] { "Moon", "Kuu" } },
            { "p_neptune", new[] { "Neptune", "Neptunus" } },
            { "p_sun", new[] { "Sun", "Aurinko" } },
            { "c_dipper", new[] { "Big Dipper", "Otava" } },
            { "c_orion", new[] { "Orion", "Orion" } },
            { "c_cassiopeia", new[] { "Cassiopeia", "Kassiopeia" } },
        };
    }
}
