using System.Collections.Generic;
using System.IO;
using SpaceMathRescue;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Menu: Space Math Rescue > Record Demo Video
/// Plays one full mission automatically (grade 3, the last planet so it ends with the victory party) and records it
/// to &lt;project&gt;/Recordings/Demo_yyyyMMdd_HHmm/gameplay.mp4 plus a sound log (Nova's lines, sound effects).
/// Set the Game view to 1920x1080 first. Your saved progress, stars and language are put back afterwards.
/// </summary>
[InitializeOnLoad]
public static class SpaceMathRescueDemoVideo
{
    const string BackupKey = "SMR_DemoPrefsBackup";
    static readonly string[] Keys = { "SMR_lang", "SMR_stars", "SMR_pups", "SMR_progress_g1", "SMR_progress_g2", "SMR_progress_g3",
                                      "SMR_progress_g4", "SMR_progress_g5", "SMR_progress_g6" };

    static SpaceMathRescueDemoVideo()
    {
        EditorApplication.playModeStateChanged += OnPlayModeChanged;
    }

    [MenuItem("Space Math Rescue/Record Demo Video", false, 60)]
    public static void Record()
    {
        if (EditorApplication.isPlaying) return;
        if (Object.FindAnyObjectByType<SMRGame>() == null)
        {
            EditorUtility.DisplayDialog("Space Math Rescue", "Open the SpaceMathRescue scene first.", "OK");
            return;
        }
        // back up the saved progress, then start fresh: English, grade 3, last planet (ends with the victory party)
        var backup = new List<string>();
        foreach (var k in Keys) if (PlayerPrefs.HasKey(k)) backup.Add(k + "=" + PlayerPrefs.GetInt(k));
        SessionState.SetString(BackupKey, string.Join(";", backup));
        PlayerPrefs.SetInt("SMR_lang", 0);
        PlayerPrefs.SetInt("SMR_stars", 0);
        PlayerPrefs.SetInt("SMR_pups", 0);
        PlayerPrefs.SetInt("SMR_progress_g3", 2);
        PlayerPrefs.Save();

        string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "../Recordings/Demo_" + System.DateTime.Now.ToString("yyyyMMdd_HHmm")));
        Directory.CreateDirectory(folder);
        SessionState.SetString(SMRDemoBootstrap.FolderKey, folder);
        SessionState.SetBool(SMRDemoBootstrap.FlagKey, true);
        EditorSceneManager.SaveOpenScenes();
        EditorApplication.isPlaying = true;
    }

    static void OnPlayModeChanged(PlayModeStateChange change)
    {
        if (change != PlayModeStateChange.EnteredEditMode) return;
        string backup = SessionState.GetString(BackupKey, null);
        if (backup == null) return;
        SessionState.EraseString(BackupKey);
        foreach (var k in Keys) PlayerPrefs.DeleteKey(k);
        foreach (var pair in backup.Split(';'))
        {
            var kv = pair.Split('=');
            if (kv.Length == 2 && int.TryParse(kv[1], out int v)) PlayerPrefs.SetInt(kv[0], v);
        }
        PlayerPrefs.Save();
        Debug.Log("[Space Math Rescue] Demo video: your saved progress, stars and language were restored.");
    }
}
