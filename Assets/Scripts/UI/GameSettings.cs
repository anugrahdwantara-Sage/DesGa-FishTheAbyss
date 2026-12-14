using UnityEngine;

/// <summary>
/// Persists and applies global audio, display, and HUD settings via PlayerPrefs.
/// </summary>
public static class GameSettings
{
    const string VolumeKey = "FTAbyss_MasterVolume";
    const string FullscreenKey = "FTAbyss_Fullscreen";
    const string VSyncKey = "FTAbyss_VSync";
    const string ShowMinimapKey = "FTAbyss_ShowMinimap";
    const string LanguageKey = "FTAbyss_Language";

    static bool initialized;

    public static float MasterVolume { get; private set; } = 1f;
    public static bool Fullscreen { get; private set; } = true;
    public static bool VSync { get; private set; } = true;
    public static bool ShowMinimap { get; private set; } = true;
    public static int Language { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Bootstrap()
    {
        LoadAndApply();
    }

    public static void EnsureLoaded()
    {
        if (!initialized)
            LoadAndApply();
    }

    public static void LoadAndApply()
    {
        initialized = true;
        MasterVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(VolumeKey, 1f));
        Fullscreen = PlayerPrefs.GetInt(FullscreenKey, Screen.fullScreen ? 1 : 1) == 1;
        VSync = PlayerPrefs.GetInt(VSyncKey, 1) == 1;
        ShowMinimap = PlayerPrefs.GetInt(ShowMinimapKey, 1) == 1;
        Language = Mathf.Clamp(PlayerPrefs.GetInt(LanguageKey, 0), 0, 2);
        ApplyAll();
    }

    public static void SetMasterVolume(float volume)
    {
        EnsureLoaded();
        MasterVolume = Mathf.Clamp01(volume);
        PlayerPrefs.SetFloat(VolumeKey, MasterVolume);
        PlayerPrefs.Save();
        AudioListener.volume = MasterVolume;
    }

    public static void SetFullscreen(bool enabled)
    {
        EnsureLoaded();
        Fullscreen = enabled;
        PlayerPrefs.SetInt(FullscreenKey, enabled ? 1 : 0);
        PlayerPrefs.Save();
        Screen.fullScreen = Fullscreen;
    }

    public static void SetVSync(bool enabled)
    {
        EnsureLoaded();
        VSync = enabled;
        PlayerPrefs.SetInt(VSyncKey, enabled ? 1 : 0);
        PlayerPrefs.Save();
        QualitySettings.vSyncCount = VSync ? 1 : 0;
    }

    public static void SetShowMinimap(bool enabled)
    {
        EnsureLoaded();
        ShowMinimap = enabled;
        PlayerPrefs.SetInt(ShowMinimapKey, enabled ? 1 : 0);
        PlayerPrefs.Save();
    }

    public static void SetLanguage(int language)
    {
        EnsureLoaded();
        Language = Mathf.Clamp(language, 0, 2);
        PlayerPrefs.SetInt(LanguageKey, Language);
        PlayerPrefs.Save();
    }

    public static void ResetDefaults()
    {
        initialized = true;
        MasterVolume = 1f;
        Fullscreen = true;
        VSync = true;
        ShowMinimap = true;
        Language = 0;
        PlayerPrefs.SetFloat(VolumeKey, MasterVolume);
        PlayerPrefs.SetInt(FullscreenKey, 1);
        PlayerPrefs.SetInt(VSyncKey, 1);
        PlayerPrefs.SetInt(ShowMinimapKey, 1);
        PlayerPrefs.SetInt(LanguageKey, 0);
        PlayerPrefs.Save();
        ApplyAll();
    }

    public static void ApplyAll()
    {
        AudioListener.volume = MasterVolume;
        Screen.fullScreen = Fullscreen;
        QualitySettings.vSyncCount = VSync ? 1 : 0;
    }
}
