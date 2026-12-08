#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor.Media;
using UnityEngine;

namespace SpaceMathRescue
{
    /// <summary>
    /// Editor-only recorder for the presentation video (menu: Space Math Rescue > Record Demo Video).
    /// Steps the game at exactly 30 frames per second (Time.captureFramerate), so the video is smooth however
    /// slow the encoding is, and writes the Game view straight to an H.264 MP4 with Unity's MediaEncoder.
    /// Sound can't be captured in step mode, so it writes a sound log instead (every sound effect with its
    /// clip as a WAV, every line Nova says as a WAV, and the demo's chapter marks) to rebuild the soundtrack.
    /// Output: &lt;project&gt;/Recordings/Demo_yyyyMMdd_HHmm/
    /// </summary>
    public class SMRDemoRecorder : MonoBehaviour
    {
        public int fps = 30;
        public float maxSeconds = 330f;
        public string folder;

        MediaEncoder _encoder;
        Texture2D _frame;
        int _width, _height, _frames;
        float _t0;
        readonly StringBuilder _log = new StringBuilder();
        readonly HashSet<string> _savedClips = new HashSet<string>();

        IEnumerator Start()
        {
            Directory.CreateDirectory(folder);
            SMRSpeech.RecordFolder = folder;
            SMRSpeech.LineRecorded += OnLine;
            SMRSpeech.LineCut += OnCut;
            SMRAudio.Recorded += OnSound;
            Time.captureFramerate = fps;
            yield return null;

            _width = Screen.width & ~1;
            _height = Screen.height & ~1;
            var h264 = new H264EncoderAttributes { gopSize = (uint)fps, numConsecutiveBFrames = 2, profile = UnityEditor.VideoEncodingProfile.H264High };
            var attr = new VideoTrackEncoderAttributes(h264)
            {
                frameRate = new MediaRational(fps),
                width = (uint)_width,
                height = (uint)_height,
                targetBitRate = 10000000
            };
            _encoder = new MediaEncoder(Path.Combine(folder, "gameplay.mp4"), attr);
            _frame = new Texture2D(_width, _height, TextureFormat.RGBA32, false);
            _t0 = Time.time;
            _log.AppendLine("info\tfps\t" + fps + "\tsize\t" + _width + "x" + _height);
            if (SMRAudio.I != null)
            {
                _log.AppendLine("music\t0\t" + SMRAudio.I.musicVolume + "\t" + SMRAudio.I.musicWhileTalking + "\t" + (SMRAudio.I.music ? SMRAudio.I.music.name : ""));
                if (SMRAudio.I.AmbienceClip != null)
                {
                    SaveClip(SMRAudio.I.AmbienceClip);
                    _log.AppendLine("ambience\t0\t" + SMRAudio.I.AmbienceClip.name + "\t" + (SMRAudio.I.ambienceVolume * 0.5f));
                }
            }
            Debug.Log("[Space Math Rescue] Recording demo video " + _width + "x" + _height + " @ " + fps + " fps to " + folder);

            while (true)
            {
                yield return new WaitForEndOfFrame();
                _frame.ReadPixels(new Rect(0, 0, _width, _height), 0, 0, false);
                _frame.Apply(false);
                _encoder.AddFrame(_frame);
                _frames++;
                bool done = SMRDemoAutopilot.I != null && SMRDemoAutopilot.I.Finished;
                if (done || _frames >= maxSeconds * fps) break;
            }
            Finish();
        }

        float Now { get { return Time.time - _t0; } }

        void OnLine(float time, string file, string text)
        {
            _log.AppendLine("voice\t" + (time - _t0).ToString("0.000") + "\t" + Path.GetFileName(file) + "\t" + text.Replace("\t", " ").Replace("\n", " "));
        }

        void OnCut(float time)
        {
            _log.AppendLine("cut\t" + (time - _t0).ToString("0.000"));
        }

        void OnSound(AudioClip clip, float volume, float pitch)
        {
            SaveClip(clip);
            _log.AppendLine("sfx\t" + Now.ToString("0.000") + "\t" + clip.name + "\t" + volume.ToString("0.000") + "\t" + pitch.ToString("0.000"));
        }

        void SaveClip(AudioClip clip)
        {
            if (clip == null || !_savedClips.Add(clip.name)) return;
            var data = new float[clip.samples * clip.channels];
            if (!clip.GetData(data, 0)) return;
            using (var w = new BinaryWriter(File.Create(Path.Combine(folder, "sfx_" + clip.name + ".wav"))))
            {
                int bytes = data.Length * 2;
                w.Write(Encoding.ASCII.GetBytes("RIFF")); w.Write(36 + bytes); w.Write(Encoding.ASCII.GetBytes("WAVE"));
                w.Write(Encoding.ASCII.GetBytes("fmt ")); w.Write(16); w.Write((short)1); w.Write((short)clip.channels);
                w.Write(clip.frequency); w.Write(clip.frequency * clip.channels * 2); w.Write((short)(clip.channels * 2)); w.Write((short)16);
                w.Write(Encoding.ASCII.GetBytes("data")); w.Write(bytes);
                foreach (var s in data) w.Write((short)Mathf.Clamp(Mathf.RoundToInt(s * 32767f), -32768, 32767));
            }
        }

        void Finish()
        {
            if (_encoder != null) { _encoder.Dispose(); _encoder = null; }
            Time.captureFramerate = 0;
            if (SMRDemoAutopilot.I != null)
                foreach (var m in SMRDemoAutopilot.I.Marks)
                    _log.AppendLine("mark\t" + (m.Key - _t0).ToString("0.000") + "\t" + m.Value);
            _log.AppendLine("end\t" + (_frames / (float)fps).ToString("0.000"));
            File.WriteAllText(Path.Combine(folder, "soundlog.tsv"), _log.ToString());
            SMRSpeech.LineRecorded -= OnLine;
            SMRSpeech.LineCut -= OnCut;
            SMRAudio.Recorded -= OnSound;
            SMRSpeech.RecordFolder = null;
            Debug.Log("[Space Math Rescue] Demo video recorded: " + _frames + " frames (" + (_frames / (float)fps).ToString("0.0") + " s) in " + folder);
            UnityEditor.EditorApplication.ExitPlaymode();
        }

        void OnDestroy()
        {
            if (_encoder != null) Finish();
        }
    }

    /// <summary>Starts the autopilot + recorder when Play mode was entered from the Record Demo Video menu.</summary>
    public static class SMRDemoBootstrap
    {
        public const string FlagKey = "SMR_RecordDemo";
        public const string FolderKey = "SMR_RecordDemoFolder";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void StartDemo()
        {
            if (!UnityEditor.SessionState.GetBool(FlagKey, false)) return;
            UnityEditor.SessionState.SetBool(FlagKey, false);
            var game = SMRGame.I;
            if (game != null)
            {
                game.asteroidQuestions = 2;   // one right answer, one wrong try then right
                game.crystalRounds = 1;
            }
            var go = new GameObject("Demo Video (autopilot + recorder)");
            go.AddComponent<SMRDemoAutopilot>();
            var rec = go.AddComponent<SMRDemoRecorder>();
            rec.folder = UnityEditor.SessionState.GetString(FolderKey, System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "../Recordings/Demo")));
        }
    }
}
#endif
