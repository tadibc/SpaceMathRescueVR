using System;
using UnityEngine;

namespace SpaceMathRescue
{
    /// <summary>
    /// Nova's voice. Uses the phone's own text-to-speech (Android TextToSpeech), so it can read ANY
    /// sentence - including the maths question - in English or Finnish, with no audio files in the APK.
    /// It prefers a female voice, speaks a little slower and a little higher for a calm, friendly sound.
    ///
    /// In the Unity Editor on Windows it uses the Windows speech voices so you can hear it while testing.
    /// Finnish needs a Finnish voice installed (phone: Settings > Text-to-speech > Google > install Finnish;
    /// Windows: Settings > Time &amp; language > Speech > add Finnish).
    /// </summary>
    public class SMRSpeech : MonoBehaviour
    {
        public static SMRSpeech I;

        [Range(0.5f, 1.5f)] public float speechRate = 0.9f;   // a bit slower = calmer
        [Range(0.5f, 2f)] public float pitch = 1.1f;            // a bit higher = friendlier
        public bool speakInEditor = true;

        [Tooltip("Google TTS voice names that are female (first match wins).")]
        public string[] femaleVoicesEnglish = { "en-us-x-sfg", "en-us-x-tpc", "en-us-x-iog", "en-us-x-iob", "en-gb-x-gba", "en-gb-x-gbg", "en-au-x-afa" };
        public string[] femaleVoicesFinnish = { "fi-fi-x-afi" };

        public bool IsSpeaking { get; private set; }
        public bool LanguageAvailable { get; private set; }

        float _pollTimer;
        readonly System.Collections.Generic.Queue<string> _queue = new System.Collections.Generic.Queue<string>();

        void Awake()
        {
            I = this;
            LanguageAvailable = true;
        }

        void Start()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            InitAndroid();
#endif
            SMRLoc.Changed += OnLanguageChanged;
        }

        void OnDestroy()
        {
            SMRLoc.Changed -= OnLanguageChanged;
#if UNITY_ANDROID && !UNITY_EDITOR
            if (_tts != null) { try { _tts.Call("stop"); _tts.Call("shutdown"); } catch (Exception) { } }
#endif
#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
            StopWindows();
#endif
        }

        void OnLanguageChanged()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            _configured = false;
#endif
        }

        /// <summary>Speak a line. queue = false interrupts whatever is being said; true waits for it to finish.</summary>
        public void Speak(string text, bool queue = false)
        {
            if (string.IsNullOrEmpty(text)) return;
            text = Clean(text);
            if (string.IsNullOrEmpty(text)) return;
            if (queue && (IsSpeaking || _queue.Count > 0)) { _queue.Enqueue(text); return; }
            _queue.Clear();
            SpeakNow(text);
        }

        void SpeakNow(string text)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            SpeakAndroid(text);
#elif UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
            if (speakInEditor) SpeakWindows(text);
#endif
        }

        public void Stop()
        {
            _queue.Clear();
#if UNITY_ANDROID && !UNITY_EDITOR
            if (_tts != null && _ready) { try { _tts.Call<int>("stop"); } catch (Exception) { } }
#elif UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
            StopWindows();
#endif
            IsSpeaking = false;
        }

        void Update()
        {
            if (!IsSpeaking && _queue.Count > 0) SpeakNow(_queue.Dequeue());
#if UNITY_ANDROID && !UNITY_EDITOR
            UpdateAndroid();
#elif UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
#if UNITY_EDITOR
            if (UpdateRecording()) return;
#endif
            _pollTimer -= Time.unscaledDeltaTime;
            if (_pollTimer <= 0f)
            {
                _pollTimer = 0.1f;
                IsSpeaking = _proc != null && !SafeHasExited(_proc);
            }
#endif
        }

        /// <summary>Turns on-screen maths into words the voice can read nicely.</summary>
        public static string Clean(string s)
        {
            // drop picture-only lines (dot patterns), join the rest into sentences
            var lines = s.Split('\n');
            var sb = new System.Text.StringBuilder();
            foreach (var raw in lines)
            {
                var line = raw.Trim();
                if (line.Length == 0 || line.IndexOf('●') >= 0) continue;
                if (sb.Length > 0) sb.Append(". ");
                sb.Append(line);
            }
            s = " " + sb.ToString().Replace("  ", " ") + " ";
            s = System.Text.RegularExpressions.Regex.Replace(s, "<[^>]+>", " ");                      // rich-text tags
            s = System.Text.RegularExpressions.Regex.Replace(s, "(?<=\\d)\u00A0(?=\\d)", "");         // 12 500 -> 12500
            s = s.Replace('\u00A0', ' ');
            // fractions as words: 3/4 -> "3 quarters" / "3 neljäsosaa" (a Finnish voice would read 3/4 as a date)
            s = System.Text.RegularExpressions.Regex.Replace(s, "(?<![\\d/])(\\d+)/(\\d+)(?![\\d/])",
                m => MathProblems.SayFrac(int.Parse(m.Groups[1].Value), int.Parse(m.Groups[2].Value)));
            s = s.Replace("(", "").Replace(")", "");
            s = s.Replace(" × ", " " + SMRLoc.Get("w_times") + " ");
            s = s.Replace(" \u00B7 ", " " + SMRLoc.Get("w_times") + " ");
            s = s.Replace(" ÷ ", " " + SMRLoc.Get("w_div") + " ");
            s = s.Replace(" : ", " " + SMRLoc.Get("w_div") + " ");
            s = s.Replace(" \u2248 ", " " + SMRLoc.Get("w_about") + " ");
            s = s.Replace(" + ", " " + SMRLoc.Get("w_plus") + " ");
            s = s.Replace(" - ", " " + SMRLoc.Get("w_minus") + " ");
            s = s.Replace(" = ", " " + SMRLoc.Get("w_equals") + " ");
            s = s.Replace(" ? ", " " + SMRLoc.Get("w_what") + " ");
            s = s.Replace("?.", "?").Replace("!.", "!").Replace(":.", ":").Replace(". .", ".").Replace("..", ".");
            return s.Trim();
        }

        // ==================================================================== Android
#if UNITY_ANDROID && !UNITY_EDITOR
        AndroidJavaObject _tts;
        volatile int _initStatus = int.MinValue;
        bool _ready, _configured;
        string _pending;
        int _utterance;

        class InitListener : AndroidJavaProxy
        {
            readonly SMRSpeech _owner;
            public InitListener(SMRSpeech owner) : base("android.speech.tts.TextToSpeech$OnInitListener") { _owner = owner; }
            // called on the Android UI thread - only set a flag here
            public void onInit(int status) { _owner._initStatus = status; }
        }

        void InitAndroid()
        {
            try
            {
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                {
                    var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                    _tts = new AndroidJavaObject("android.speech.tts.TextToSpeech", activity, new InitListener(this));
                }
            }
            catch (Exception e) { Debug.LogWarning("[SMRSpeech] TTS init failed: " + e.Message); }
        }

        void UpdateAndroid()
        {
            if (_tts == null) return;
            if (!_ready)
            {
                if (_initStatus == int.MinValue) return;
                if (_initStatus != 0) { Debug.LogWarning("[SMRSpeech] TTS not available, status " + _initStatus); _tts = null; return; }
                _ready = true;
            }
            if (!_configured) Configure();
            if (_pending != null) { var t = _pending; _pending = null; SpeakAndroid(t); }

            _pollTimer -= Time.unscaledDeltaTime;
            if (_pollTimer <= 0f)
            {
                _pollTimer = 0.1f;
                try { IsSpeaking = _tts.Call<bool>("isSpeaking"); } catch (Exception) { IsSpeaking = false; }
            }
        }

        void Configure()
        {
            _configured = true;
            try
            {
                bool fi = SMRLoc.Current == Lang.Finnish;
                using (var locale = new AndroidJavaObject("java.util.Locale", fi ? "fi" : "en", fi ? "FI" : "US"))
                {
                    int res = _tts.Call<int>("setLanguage", locale);
                    LanguageAvailable = res >= 0;
                    if (!LanguageAvailable) Debug.LogWarning("[SMRSpeech] voice language missing on this phone: " + (fi ? "Finnish" : "English"));
                }
                PickVoice(fi ? femaleVoicesFinnish : femaleVoicesEnglish, fi ? "fi" : "en");
                _tts.Call<int>("setSpeechRate", speechRate);
                _tts.Call<int>("setPitch", pitch);
            }
            catch (Exception e) { Debug.LogWarning("[SMRSpeech] configure: " + e.Message); }
        }

        void PickVoice(string[] preferred, string lang)
        {
            AndroidJavaObject voices = null;
            try { voices = _tts.Call<AndroidJavaObject>("getVoices"); } catch (Exception) { }
            if (voices == null) return;
            AndroidJavaObject best = null;
            int bestScore = -1;
            using (var it = voices.Call<AndroidJavaObject>("iterator"))
            {
                while (it.Call<bool>("hasNext"))
                {
                    var v = it.Call<AndroidJavaObject>("next");
                    string name = v.Call<string>("getName") ?? "";
                    string tag = "";
                    using (var loc = v.Call<AndroidJavaObject>("getLocale")) tag = loc.Call<string>("getLanguage") ?? "";
                    if (tag != lang) { v.Dispose(); continue; }
                    bool needsNet = v.Call<bool>("isNetworkConnectionRequired");
                    bool notInstalled = false;
                    using (var feats = v.Call<AndroidJavaObject>("getFeatures"))
                        if (feats != null) notInstalled = feats.Call<bool>("contains", "notInstalled");
                    if (notInstalled) { v.Dispose(); continue; }
                    int score = 1;
                    for (int i = 0; i < preferred.Length; i++)
                        if (name.StartsWith(preferred[i])) { score = 100 - i; break; }
                    if (!needsNet) score += 5;
                    if (score > bestScore) { if (best != null) best.Dispose(); best = v; bestScore = score; }
                    else v.Dispose();
                }
            }
            if (best != null) { try { _tts.Call<int>("setVoice", best); } catch (Exception) { } best.Dispose(); }
            voices.Dispose();
        }

        void SpeakAndroid(string text)
        {
            if (_tts == null) return;
            if (!_ready || !_configured) { _pending = text; return; }
            try
            {
                using (var bundle = new AndroidJavaObject("android.os.Bundle"))
                {
                    _utterance++;
                    _tts.Call<int>("speak", text, 0 /*QUEUE_FLUSH*/, bundle, "smr" + _utterance);
                }
                IsSpeaking = true;
                _pollTimer = 0.3f;
            }
            catch (Exception e) { Debug.LogWarning("[SMRSpeech] speak: " + e.Message); }
        }
#endif

        // ==================================================================== Windows (Editor preview)
#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
        System.Diagnostics.Process _proc;

        static bool SafeHasExited(System.Diagnostics.Process p)
        {
            try { return p.HasExited; } catch (Exception) { return true; }
        }

        void StopWindows()
        {
#if UNITY_EDITOR
            if (RecordFolder != null)
            {
                if (IsSpeaking && LineCut != null) LineCut(Time.time);
                _recPending = false;
                _recEnd = Time.time;
                IsSpeaking = false;
                return;
            }
#endif
            if (_proc != null)
            {
                try { if (!_proc.HasExited) _proc.Kill(); } catch (Exception) { }
                _proc.Dispose();
                _proc = null;
            }
            IsSpeaking = false;
        }

#if UNITY_EDITOR
        /// <summary>
        /// Demo-video recording: when set, Nova's lines are written to WAV files in this folder (same Windows voice)
        /// instead of being played, and "speaking" lasts exactly as long as the line in game time.
        /// </summary>
        public static string RecordFolder;
        public static System.Action<float, string, string> LineRecorded;   // game time, wav file, text
        public static System.Action<float> LineCut;                       // game time a line was interrupted
        int _recCount;
        bool _recPending;
        float _recEnd;
        string _recPath;
        System.Diagnostics.Process _recProc;

        bool UpdateRecording()
        {
            if (RecordFolder == null) return false;
            if (_recPending && (_recProc == null || SafeHasExited(_recProc)))
            {
                _recPending = false;
                _recEnd = Time.time + Mathf.Max(0f, WavSeconds(_recPath) - (Time.time - _recStartTime));
            }
            IsSpeaking = _recPending || Time.time < _recEnd;
            return true;
        }
        float _recStartTime;

        static float WavSeconds(string path)
        {
            try
            {
                var b = System.IO.File.ReadAllBytes(path);
                int byteRate = 0, pos = 12;
                while (pos + 8 <= b.Length)
                {
                    string id = System.Text.Encoding.ASCII.GetString(b, pos, 4);
                    int size = System.BitConverter.ToInt32(b, pos + 4);
                    if (id == "fmt ") byteRate = System.BitConverter.ToInt32(b, pos + 12);
                    if (id == "data") return byteRate > 0 ? (float)size / byteRate : 0f;
                    pos += 8 + size + (size & 1);
                }
            }
            catch (Exception) { }
            return 0f;
        }

        void RecordWindows(string text)
        {
            if (IsSpeaking && LineCut != null) LineCut(Time.time);
            string culture = SMRLoc.SpeechLocale;
            string safe = text.Replace("'", "''");
            int rate = Mathf.Clamp(Mathf.RoundToInt((speechRate - 1f) * 10f), -10, 10);
            _recPath = System.IO.Path.Combine(RecordFolder, "voice_" + (_recCount++).ToString("000") + ".wav");
            string script =
                "Add-Type -AssemblyName System.Speech; " +
                "$s = New-Object System.Speech.Synthesis.SpeechSynthesizer; " +
                "$all = $s.GetInstalledVoices() | Where-Object { $_.Enabled }; " +
                "$v = $all | Where-Object { $_.VoiceInfo.Culture.Name -eq '" + culture + "' -and $_.VoiceInfo.Gender -eq 'Female' } | Select-Object -First 1; " +
                "if (-not $v) { $v = $all | Where-Object { $_.VoiceInfo.Culture.Name -eq '" + culture + "' } | Select-Object -First 1 }; " +
                "if ($v) { $s.SelectVoice($v.VoiceInfo.Name) } else { $s.SelectVoiceByHints([System.Speech.Synthesis.VoiceGender]::Female) }; " +
                "$s.Rate = " + rate + "; $s.SetOutputToWaveFile('" + _recPath.Replace("'", "''") + "'); $s.Speak('" + safe + "'); $s.Dispose()";
            string encoded = Convert.ToBase64String(System.Text.Encoding.Unicode.GetBytes(script));
            try
            {
                var psi = new System.Diagnostics.ProcessStartInfo("powershell.exe", "-NoProfile -NonInteractive -ExecutionPolicy Bypass -EncodedCommand " + encoded)
                {
                    CreateNoWindow = true,
                    UseShellExecute = false,
                    WindowStyle = System.Diagnostics.ProcessWindowStyle.Hidden
                };
                _recProc = System.Diagnostics.Process.Start(psi);
                _recPending = true;
                _recStartTime = Time.time;
                _recEnd = Time.time;
                IsSpeaking = true;
                if (LineRecorded != null) LineRecorded(Time.time, _recPath, text);
            }
            catch (Exception e) { Debug.LogWarning("[SMRSpeech] could not record a line: " + e.Message); }
        }
#endif

        void SpeakWindows(string text)
        {
#if UNITY_EDITOR
            if (RecordFolder != null) { RecordWindows(text); return; }
#endif
            StopWindows();
            string culture = SMRLoc.SpeechLocale;
            string safe = text.Replace("'", "''");
            int rate = Mathf.Clamp(Mathf.RoundToInt((speechRate - 1f) * 10f), -10, 10);
            string script =
                "Add-Type -AssemblyName System.Speech; " +
                "$s = New-Object System.Speech.Synthesis.SpeechSynthesizer; " +
                "$all = $s.GetInstalledVoices() | Where-Object { $_.Enabled }; " +
                "$v = $all | Where-Object { $_.VoiceInfo.Culture.Name -eq '" + culture + "' -and $_.VoiceInfo.Gender -eq 'Female' } | Select-Object -First 1; " +
                "if (-not $v) { $v = $all | Where-Object { $_.VoiceInfo.Culture.Name -eq '" + culture + "' } | Select-Object -First 1 }; " +
                "if ($v) { $s.SelectVoice($v.VoiceInfo.Name) } else { $s.SelectVoiceByHints([System.Speech.Synthesis.VoiceGender]::Female) }; " +
                "$s.Rate = " + rate + "; $s.Speak('" + safe + "')";
            string encoded = Convert.ToBase64String(System.Text.Encoding.Unicode.GetBytes(script));
            try
            {
                var psi = new System.Diagnostics.ProcessStartInfo("powershell.exe", "-NoProfile -NonInteractive -ExecutionPolicy Bypass -EncodedCommand " + encoded)
                {
                    CreateNoWindow = true,
                    UseShellExecute = false,
                    WindowStyle = System.Diagnostics.ProcessWindowStyle.Hidden
                };
                _proc = System.Diagnostics.Process.Start(psi);
                IsSpeaking = true;
                _pollTimer = 0.5f;
            }
            catch (Exception e) { Debug.LogWarning("[SMRSpeech] Windows speech unavailable: " + e.Message); }
        }
#endif
    }
}
