using UnityEngine;

// =====================================================================
// OPCIONES del juego (se guardan en el ordenador):
// pantalla completa, calidad grafica, sincronizacion vertical, volumen general y musica.
// =====================================================================
public static class Ajustes
{
    // Version para navegador (CrazyGames, itch.io web)
#if UNITY_WEBGL && !UNITY_EDITOR
    public const bool Web = true;
#else
    public const bool Web = false;
#endif

    public static bool FullScreen
    {
        get => PlayerPrefs.GetInt("op_pantalla", Web ? 0 : 1) == 1;
        set { PlayerPrefs.SetInt("op_pantalla", value ? 1 : 0); ApplyScreen(); }
    }

    // true = graficos altos (sombras, oclusion, reflejos); false = bajos (para portatiles)
    public static bool HighQuality
    {
        get => PlayerPrefs.GetInt("op_calidad", Web ? 0 : 1) == 1;   // en el navegador, por defecto ligero
        set { PlayerPrefs.SetInt("op_calidad", value ? 1 : 0); ApplyQuality(); }
    }

    public static bool VSync
    {
        get => PlayerPrefs.GetInt("op_vsync", 1) == 1;
        set { PlayerPrefs.SetInt("op_vsync", value ? 1 : 0); ApplyQuality(); }
    }

    public static float Master
    {
        get => PlayerPrefs.GetFloat("volumen", 0.8f);
        set { PlayerPrefs.SetFloat("volumen", value); AudioListener.volume = value; }
    }

    public static float Music
    {
        get => PlayerPrefs.GetFloat("op_musica", 0.8f);
        set { PlayerPrefs.SetFloat("op_musica", value); if (AirportAudio.Instance) AirportAudio.Instance.UpdateMusicVolume(); }
    }

    // Al arrancar: todo como lo dejo el jugador
    public static void ApplyAll()
    {
        ApplyQuality();
        AudioListener.volume = Master;
#if !UNITY_EDITOR && !UNITY_WEBGL
        ApplyScreen();
#endif
    }

    static void ApplyScreen()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        Screen.fullScreen = FullScreen;   // en el navegador solo se puede pedir pantalla completa (tras un clic)
        return;
#endif
#if !UNITY_EDITOR
        if (FullScreen)
            Screen.SetResolution(Display.main.systemWidth, Display.main.systemHeight, FullScreenMode.FullScreenWindow);
        else
            Screen.SetResolution(Mathf.RoundToInt(Display.main.systemWidth * 0.75f), Mathf.RoundToInt(Display.main.systemHeight * 0.75f), FullScreenMode.Windowed);
#endif
    }

    static void ApplyQuality()
    {
        // Niveles del proyecto: 0 = Mobile (ligero), 1 = PC (completo)
        int level = HighQuality ? QualitySettings.names.Length - 1 : 0;
        if (QualitySettings.GetQualityLevel() != level) QualitySettings.SetQualityLevel(level, true);
        QualitySettings.vSyncCount = VSync ? 1 : 0;
        Application.targetFrameRate = Web ? -1 : (VSync ? -1 : 120);   // en el navegador manda el navegador
    }
}
