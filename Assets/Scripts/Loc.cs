using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

// =====================================================================
// IDIOMAS: español, euskera, inglés y árabe
// Los textos se escriben en español en el código y aquí se cambian por los
// del idioma elegido (la tabla está en Textos.cs).
//   Loc.T("Texto")              -> el texto traducido
//   Loc.F("Tienes {0} €", 20)   -> traducido y con los datos metidos
// El idioma se elige en la pantalla de inicio y se guarda en el ordenador.
// Al cambiarlo se vuelve a cargar la escena, así todo sale ya traducido.
// =====================================================================
public static class Loc
{
    public const int ES = 0, EU = 1, EN = 2, AR = 3;
    public static readonly string[] Names = { "ESPAÑOL", "EUSKARA", "ENGLISH", "العربية" };

    static int lang = -1;
    public static int Lang
    {
        get { if (lang < 0) lang = Mathf.Clamp(PlayerPrefs.GetInt("idioma", Default()), ES, AR); return lang; }
        set { lang = Mathf.Clamp(value, ES, AR); PlayerPrefs.SetInt("idioma", lang); PlayerPrefs.Save(); }
    }
    public static bool Arabic => Lang == AR;

    // Idioma la primera vez que se abre el juego (antes de elegir ninguno).
    // En PC: español. En la versión web (CrazyGames/itch.io) se usa el idioma
    // del navegador y, si no es uno de los nuestros, inglés (lo pide CrazyGames).
    static int Default()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        switch (Application.systemLanguage)
        {
            case SystemLanguage.Spanish: return ES;
            case SystemLanguage.Basque: return EU;
            case SystemLanguage.Arabic: return AR;
            default: return EN;
        }
#else
        return ES;
#endif
    }

    // El texto en el idioma elegido (si falta en la tabla, sale en español)
    public static string T(string es)
    {
        if (string.IsNullOrEmpty(es) || Lang == ES) return es;
        if (Textos.Table.TryGetValue(es, out var t) && t[Lang - 1] != null) return t[Lang - 1];
#if UNITY_EDITOR
        if (missing.Add(es)) Debug.LogWarning("[Idioma] Falta traducir: \"" + es + "\"");
#endif
        return es;
    }

    // Igual, pero con datos ({0}, {1}...)
    public static string F(string es, params object[] args) => string.Format(T(es), args);

    // Solo si está en la tabla (para los textos de la interfaz que son datos de ejemplo)
    static string TryT(string es)
    {
        if (string.IsNullOrEmpty(es) || Lang == ES) return es;
        return Textos.Table.TryGetValue(es, out var t) && t[Lang - 1] != null ? t[Lang - 1] : es;
    }

#if UNITY_EDITOR
    static readonly HashSet<string> missing = new HashSet<string>();
#endif

    // ---------- Interfaz (UI Toolkit) ----------
    static Font arabicFont;
    public static Font ArabicFont => arabicFont != null ? arabicFont : (arabicFont = Resources.Load<Font>("Fuentes/Tajawal-Medium"));

    // Traduce todos los textos fijos del UXML y, en árabe, pone la fuente árabe
    // y el generador de texto avanzado (letras unidas y de derecha a izquierda)
    public static void ApplyTo(VisualElement root)
    {
        if (root == null) return;
        root.Query<TextElement>().ForEach(e => e.text = TryT(e.text));
        if (Arabic)
        {
            root.AddToClassList("arabe");
            if (ArabicFont != null) root.style.unityFontDefinition = FontDefinition.FromFont(ArabicFont);
            root.style.unityTextGenerator = TextGeneratorType.Advanced;
            root.languageDirection = LanguageDirection.RTL;
        }
    }

    // Un texto suelto que tiene que verse en árabe aunque el juego esté en otro idioma
    public static void ArabicLook(TextElement e)
    {
        if (e == null) return;
        if (ArabicFont != null) e.style.unityFontDefinition = FontDefinition.FromFont(ArabicFont);
        e.style.unityTextGenerator = TextGeneratorType.Advanced;
        e.style.letterSpacing = 0;
    }

    // Días de la semana
    public static string Weekday(System.DayOfWeek d)
    {
        string[] es = { "Domingo", "Lunes", "Martes", "Miércoles", "Jueves", "Viernes", "Sábado" };
        return T(es[(int)d]);
    }

    // Texto para un cartel 3D (TextMesh). El TextMesh no sabe escribir árabe:
    // en árabe se le dan las letras ya unidas y al revés (ArabicShaper).
    public static string World(string es)
    {
        if (!Arabic) return T(es);
        return Textos.Table.TryGetValue(es, out var t) && t[AR - 1] != null ? ArabicShaper.Shape(t[AR - 1]) : es;
    }

    // Traduce todos los carteles 3D de la terminal (puertas, tiendas, anuncios...)
    public static void TranslateSigns()
    {
        if (Lang == ES) return;
        foreach (var tm in Object.FindObjectsByType<TextMesh>())
        {
            if (Textos.Table.ContainsKey(tm.text)) tm.text = World(tm.text);
            if (Arabic && ArabicFont != null) tm.font = ArabicFont;   // la letra de Tajawal tiene las formas árabes
            var wt = tm.GetComponent<WorldText>();
            if (wt != null) wt.Refresh();
        }
    }
}

