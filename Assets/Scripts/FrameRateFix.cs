using UnityEngine;

public static class FrameRateFix
{
    
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Init()
    {
        Debug.developerConsoleEnabled = false;
        Apply();
    }

    /// <summary>No vSync cap; aim for the screen's refresh rate (120 if it can't be read). Also called by SMRFrameRate in the level.</summary>
    public static void Apply()
    {
        QualitySettings.vSyncCount = 0;
        int maxHz = Mathf.RoundToInt((float)Screen.currentResolution.refreshRateRatio.value);
        if (maxHz <= 0) maxHz = 120;
        Application.targetFrameRate = maxHz;
    }
}
