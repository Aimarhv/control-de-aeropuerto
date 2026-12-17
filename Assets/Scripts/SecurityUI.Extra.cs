using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UIElements;

// =====================================================================
// Interfaz extra (parte de SecurityUI):
//  - Pantalla de inicio: CONTINUAR la partida guardada, OPCIONES, LOGROS y CREDITOS
//    (salen en el movil del agente, como la pausa).
//  - Opciones (tambien desde la pausa): pantalla completa, graficos, vsync, volumen y musica.
//  - Aviso de logro conseguido (arriba a la derecha).
//  - Chip de RACHA en la barra de arriba.
// =====================================================================
public partial class SecurityUI
{
    VisualElement extra, extraContent, achievementPopup;
    Coroutine popupRoutine;

    public bool ExtraOpen => extra != null && !extra.ClassListContains("oculto");

    void SetupExtra()
    {
        extra = root.Q("extra");
        extraContent = root.Q("extra-contenido");
        if (extraContent != null) extraContent.style.width = new Length(100, LengthUnit.Percent);

        B("b-continuar-partida", () => SecurityGame.Instance.ContinueGame());
        B("b-opciones", () => OpenExtra(0));
        B("b-logros", () => OpenExtra(1));
        B("b-creditos", () => OpenExtra(2));

        Logros.Unlocked -= OnAchievement;
        Logros.Unlocked += OnAchievement;
    }

    void OnDestroy() { Logros.Unlocked -= OnAchievement; }

    // ---------- Partida guardada ----------
    public void SetContinue(int day)
    {
        var cont = root.Q<Button>("b-continuar-partida");
        var play = root.Q<Button>("b-jugar");
        if (cont == null || play == null) return;
        bool has = day > 1;
        Show(cont, has);
        if (!has) return;
        cont.text = Loc.F("CONTINUAR · DÍA {0}", day);
        play.text = Loc.T("PARTIDA NUEVA");
        play.RemoveFromClassList("boton--principal");
        play.RemoveFromClassList("boton--grande");
    }

    // ---------- Racha ----------
    public void SetStreak(int n)
    {
        var l = L("racha");
        if (l == null) return;
        Show(l, n >= 3);
        l.text = Loc.F("RACHA x{0}", n);
    }

    // Chip rojo de la inspeccion sorpresa (pasajeros que quedan)
    public void SetInspection(int left)
    {
        var l = L("inspeccion");
        if (l == null) return;
        Show(l, left > 0);
        l.text = Loc.F("INSPECCIÓN · {0}", left);
    }

    // ---------- Movil de la pantalla de inicio ----------
    void OpenExtra(int view)
    {
        if (extra == null) return;
        if (AirportAudio.Instance) AirportAudio.Instance.Click();
        extraContent.Clear();
        if (view == 0) BuildOptions(extraContent, CloseExtra);
        else if (view == 1) BuildAchievements(extraContent);
        else BuildCredits(extraContent);
        extra.Q<ScrollView>("extra-pantalla").scrollOffset = Vector2.zero;
        extra.RemoveFromClassList("oculto");
        extra.Query<Label>(className: "movil-hora").ForEach(l => l.text = DateTime.Now.ToString("HH:mm"));
        StartCoroutine(Later(0.03f, () => extra.AddToClassList("capa--visible")));
    }

    public void CloseExtra()
    {
        if (extra == null) return;
        extra.RemoveFromClassList("capa--visible");
        StartCoroutine(Later(0.6f, () => { if (!extra.ClassListContains("capa--visible")) extra.AddToClassList("oculto"); }));
    }

    // Cabecera con flecha para volver
    VisualElement Header(VisualElement parent, string title, Action back)
    {
        var h = new VisualElement(); h.AddToClassList("pc-cabecera"); h.style.alignSelf = Align.Stretch;
        var b = new Button(() => back()) { text = "‹" }; b.AddToClassList("pc-atras");
        var t = new Label(title); t.AddToClassList("pc-titulo");
        h.Add(b); h.Add(t);
        parent.Add(h);
        return h;
    }

    // ---------- Opciones ----------
    void BuildOptions(VisualElement parent, Action back)
    {
        parent.Clear();
        parent.style.alignItems = Align.Stretch;
        Header(parent, Loc.T("Opciones"), () => { if (AirportAudio.Instance) AirportAudio.Instance.Click(); back(); });

        Toggle(parent, Loc.T("Pantalla completa"), () => Ajustes.FullScreen, v => Ajustes.FullScreen = v);
        Choice(parent, Loc.T("Gráficos"), () => Ajustes.HighQuality, v => Ajustes.HighQuality = v, Loc.T("ALTOS"), Loc.T("BAJOS"));
        Toggle(parent, Loc.T("Sincronización vertical"), () => Ajustes.VSync, v => Ajustes.VSync = v);
        SliderRow(parent, Loc.T("Volumen general"), Ajustes.Master, v => Ajustes.Master = v);
        SliderRow(parent, Loc.T("Música"), Ajustes.Music, v => Ajustes.Music = v);

        var note = new Label(Loc.T("Si el juego va lento, pon los gráficos en BAJOS.")); note.AddToClassList("pc-desc");
        note.style.marginTop = 10; note.style.color = new Color(0.6f, 0.66f, 0.75f);
        parent.Add(note);

        var vol = root.Q<Slider>("volumen");                 // el de la pausa, al dia
        if (vol != null) vol.SetValueWithoutNotify(Ajustes.Master * 100f);
    }

    VisualElement Row(VisualElement parent, string name)
    {
        var r = new VisualElement(); r.AddToClassList("op-fila");
        var l = new Label(name); l.AddToClassList("op-nombre");
        r.Add(l);
        parent.Add(r);
        return r;
    }

    void Toggle(VisualElement parent, string name, Func<bool> get, Action<bool> set) =>
        Choice(parent, name, get, set, Loc.T("SÍ"), Loc.T("NO"));

    void Choice(VisualElement parent, string name, Func<bool> get, Action<bool> set, string on, string off)
    {
        var r = Row(parent, name);
        var b = new Button(); b.AddToClassList("op-boton");
        void Refresh() { bool v = get(); b.text = v ? on : off; b.EnableInClassList("op-boton--on", v); }
        b.clicked += () => { set(!get()); Refresh(); if (AirportAudio.Instance) AirportAudio.Instance.Click(); };
        Refresh();
        r.Add(b);
    }

    void SliderRow(VisualElement parent, string name, float value, Action<float> set)
    {
        var r = Row(parent, name);
        var s = new Slider(0f, 100f) { value = value * 100f }; s.AddToClassList("op-slider");
        s.RegisterValueChangedCallback(e => set(e.newValue / 100f));
        r.Add(s);
    }

    // ---------- Logros ----------
    void BuildAchievements(VisualElement parent)
    {
        parent.style.alignItems = Align.Stretch;
        Header(parent, Loc.T("Logros"), CloseExtra);
        var total = new Label(Loc.F("{0} de {1} conseguidos", Logros.Count(), Logros.All.Length)); total.AddToClassList("logro-total");
        parent.Add(total);
        foreach (var lg in Logros.All)
        {
            bool done = Logros.Has(lg.id);
            var r = new VisualElement(); r.AddToClassList("logro"); r.EnableInClassList("logro--hecho", done);
            var icon = new Label(done ? "✓" : "?"); icon.AddToClassList("logro-icono");
            var texts = new VisualElement(); texts.AddToClassList("logro-textos");
            var n = new Label(Loc.T(lg.name)); n.AddToClassList("logro-nombre");
            var d = new Label(Loc.T(lg.desc)); d.AddToClassList("logro-desc");
            texts.Add(n); texts.Add(d);
            r.Add(icon); r.Add(texts);
            parent.Add(r);
        }
    }

    // ---------- Creditos ----------
    void BuildCredits(VisualElement parent)
    {
        parent.style.alignItems = Align.Stretch;
        Header(parent, Loc.T("Créditos"), CloseExtra);
        var game = new Label("AEROPORTUA"); game.AddToClassList("cred-juego"); parent.Add(game);
        void Section(string title, string text)
        {
            var t = new Label(title); t.AddToClassList("cred-titulo"); parent.Add(t);
            var x = new Label(text); x.AddToClassList("cred-texto"); parent.Add(x);
        }
        Section(Loc.T("DISEÑO Y PROGRAMACIÓN"), "Aimar · DAM 2");
        Section(Loc.T("MOTOR"), "Unity 6 · Universal Render Pipeline");
        Section(Loc.T("PERSONAJES Y ANIMACIONES"), "Mixamo (Adobe)");
        Section(Loc.T("SONIDOS"), Loc.T("FilmCow Recorded SFX y Kenney (CC0)."));
        Section(Loc.T("VOCES"), Loc.T("Piper TTS con voces de dominio público, CC0, CC BY 4.0 y CC BY-SA 4.0 (carlfm, MLS, thorsten, siwis, southern_english_female)."));
        Section(Loc.T("LETRA ÁRABE"), "Tajawal · SIL Open Font License");
        Section(Loc.T("GRACIAS"), Loc.T("A todos los que han probado el juego."));
    }

    // ---------- Aviso de logro ----------
    void OnAchievement(Logros.Logro lg)
    {
        if (root == null) return;
        if (achievementPopup == null)
        {
            achievementPopup = new VisualElement(); achievementPopup.AddToClassList("aviso-logro");
            achievementPopup.pickingMode = PickingMode.Ignore;
            var icon = new Label("✓"); icon.AddToClassList("logro-icono");
            var texts = new VisualElement(); texts.AddToClassList("logro-textos");
            var t = new Label(Loc.T("LOGRO CONSEGUIDO")); t.AddToClassList("aviso-titulo");
            var n = new Label { name = "aviso-nombre" }; n.AddToClassList("aviso-nombre");
            texts.Add(t); texts.Add(n);
            achievementPopup.Add(icon); achievementPopup.Add(texts);
            root.Add(achievementPopup);
        }
        achievementPopup.Q<Label>("aviso-nombre").text = Loc.T(lg.name);
        achievementPopup.BringToFront();
        if (popupRoutine != null) StopCoroutine(popupRoutine);
        popupRoutine = StartCoroutine(Popup());
        if (AirportAudio.Instance) AirportAudio.Instance.Notify();
    }

    IEnumerator Popup()
    {
        yield return null;
        achievementPopup.AddToClassList("aviso-logro--visible");
        yield return new WaitForSecondsRealtime(3.6f);
        achievementPopup.RemoveFromClassList("aviso-logro--visible");
    }
}
