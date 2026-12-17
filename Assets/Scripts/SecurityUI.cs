using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

// Interfaz del control (UI Toolkit). El diseno esta en Assets/UI/Control.uxml
// y los estilos en Assets/UI/Control.uss. Aqui solo se rellenan textos,
// se ponen/quitan clases (que disparan las animaciones del .uss) y se conectan botones.
[RequireComponent(typeof(UIDocument))]
public partial class SecurityUI : MonoBehaviour
{
    public static SecurityUI Instance { get; private set; }

    VisualElement root, hud, start, cine, dayCard, summary, final, pause, black;
    VisualElement speech, dni, pass, buttons, rulesList, flightsList, dayRules, barcode;
    VisualElement fHairLong, fShoulders, fNeck, fFace, fBeard, fGlasses, fHair;
    VisualElement[] errorDots;
    Label lDay, lDate, lCount, lClock, lSpeech, lToast, lStamp;
    Label dCountry, dSurname, dName, dSex, dBirth, dExpiry, dNum;
    Label tName, tFlight, tDest, tDate, tGate, tSeat, tFlight2;
    Label cineHour, cineTitle, cineSub, dayNum, dayDate, sumTitle, sumGood, sumBad, sumImp, sumText, finTag, finTitle, finText;
    Button bNext;
    bool bound;
    Coroutine typing, toastRoutine;

    // Modo inspeccion: datos que se pueden tocar (clave -> elemento)
    readonly Dictionary<string, VisualElement> fields = new Dictionary<string, VisualElement>();
    public bool Inspecting { get; private set; }
    string selected;
    VisualElement dayTip;
    VisualElement xray, xrayBag, xrayLine, visa, bDetain, accounts;
    Label letterFrom, letterText;
    Label lMoney, xrayState, vHolder, vCountry, vExpiry, sumMoney;

    void Awake() { Instance = this; }

    void OnEnable()
    {
        root = GetComponent<UIDocument>().rootVisualElement;
        if (root == null || root.Q("hud") == null) return;
        Loc.ApplyTo(root);          // textos fijos en el idioma elegido (y en arabe, su letra)
        // El titulo grande se encoge un poco si en ese idioma la palabra es mas larga
        root.Query<Label>(className: "inicio-titulo").ForEach(l =>
        {
            int n = l.text.Length;
            bool second = l.ClassListContains("inicio-titulo--2");
            if (second && n > 12) l.style.fontSize = 46f * 12f / n;
            else if (!second && n > 7) l.style.fontSize = 96f * 7f / n;
        });
        SetupLanguages();
        SetupExtra();               // opciones, logros, creditos, continuar (SecurityUI.Extra.cs)

        hud = root.Q("hud"); start = root.Q("inicio"); cine = root.Q("cine");
        dayCard = root.Q("dia"); summary = root.Q("resumen"); final = root.Q("final"); pause = root.Q("pausa");
        black = root.Q("negro");
        speech = root.Q("bocadillo"); dni = root.Q("dni"); pass = root.Q("tarjeta"); buttons = root.Q("botones");
        rulesList = root.Q("lista-normas"); flightsList = root.Q("lista-vuelos"); dayRules = root.Q("dia-normas");
        barcode = root.Q("codigo");
        fHairLong = root.Q("foto-pelo-largo"); fShoulders = root.Q("foto-hombros"); fNeck = root.Q("foto-cuello");
        fFace = root.Q("foto-cara"); fBeard = root.Q("foto-barba"); fGlasses = root.Q("foto-gafas"); fHair = root.Q("foto-pelo");
        errorDots = new[] { root.Q("err0"), root.Q("err1"), root.Q("err2") };

        lDay = L("dia-label"); lDate = L("fecha"); lCount = L("contador"); lClock = L("reloj");
        lSpeech = L("frase"); lToast = L("aviso"); lStamp = L("sello");
        dCountry = L("dni-pais"); dSurname = L("d-apellidos"); dName = L("d-nombre"); dSex = L("d-sexo");
        dBirth = L("d-nacimiento"); dExpiry = L("d-caduca"); dNum = L("d-num");
        tName = L("t-nombre"); tFlight = L("t-vuelo"); tDest = L("t-destino"); tDate = L("t-fecha");
        tGate = L("t-puerta"); tSeat = L("t-asiento"); tFlight2 = L("t-vuelo2");
        cineHour = L("cine-hora"); cineTitle = L("cine-titulo"); cineSub = L("cine-sub");
        dayNum = L("dia-num"); dayDate = L("dia-fecha");
        sumTitle = L("resumen-titulo"); sumGood = L("r-bien"); sumBad = L("r-mal"); sumImp = L("r-imp"); sumText = L("resumen-texto");
        finTag = L("final-etiqueta"); finTitle = L("final-titulo"); finText = L("final-texto");

        // Botones -> la partida
        B("b-jugar", () => SecurityGame.Instance.Play());
        B("b-tutorial", () => SecurityGame.Instance.PlayTutorial());
        B("b-tuto-empezar", () => SecurityGame.Instance.TutorialStartShift());
        B("b-tuto-menu", () => SecurityGame.Instance.Restart());
        B("b-tuto-repetir", () => SecurityGame.Instance.RepeatTutorial());
        B("b-salir-inicio", () => SecurityGame.Instance.Quit());
        B("b-aprobar", () => SecurityGame.Instance.Approve());
        B("b-denegar", () => SecurityGame.Instance.Deny());
        B("b-empezar-dia", () => SecurityGame.Instance.OpenWindow());
        bNext = root.Q<Button>("b-siguiente");
        bNext.clicked += () => SecurityGame.Instance.AfterSummary();
        B("b-reintentar", () => SecurityGame.Instance.Restart());
        B("b-seguir", () => SecurityGame.Instance.ContinueEndless());
        B("b-tuto-sig", () => TutorialStep(tutoStep + 1));
        B("b-tuto-saltar", () => SkipTutorial());
        B("b-salir-final", () => SecurityGame.Instance.Quit());
        B("b-continuar", () => SecurityGame.Instance.SetPaused(false));
        B("b-reiniciar", () => SecurityGame.Instance.Restart());
        B("b-salir-pausa", () => SecurityGame.Instance.Quit());
        // En el navegador no se puede "salir": se esconden los botones de SALIR
        if (Ajustes.Web)
            foreach (var n in new[] { "b-salir-inicio", "b-salir-final", "b-salir-pausa" })
                root.Q(n)?.AddToClassList("oculto");
        B("b-controles", () => PauseView(1));             // en el movil: pantalla de controles
        B("b-controles-atras", () => PauseView(0));
        B("b-opciones-pausa", () => PauseView(2));

        // Datos inspeccionables
        string[,] map =
        {
            { "hoy", "fecha" }, { "foto", "foto" }, { "apellidos", "d-apellidos" }, { "nombre", "d-nombre" },
            { "caduca", "d-caduca" }, { "num", "d-num" }, { "tnombre", "t-nombre" }, { "tvuelo", "t-vuelo" },
            { "tfecha", "t-fecha" }, { "vuelos", "lista-vuelos" },
            { "pais", "dni-pais" }, { "visa", "v-caduca" }, { "rayos", "rayos-pantalla" }, { "cartel", "cartel" },
        };
        for (int i = 0; i < map.GetLength(0); i++)
        {
            string key = map[i, 0];
            var e = root.Q(map[i, 1]);
            fields[key] = e;
            e.RegisterCallback<PointerDownEvent>(_ => FieldClicked(key));
        }
        B("b-inspeccionar", () => SecurityGame.Instance.ToggleInspect());
        dayTip = root.Q("dia-consejo");
        letterFrom = L("carta-de"); letterText = L("carta-texto");
        xray = root.Q("rayos"); xrayBag = root.Q("rayos-maleta"); xrayLine = root.Q("rayos-linea");
        visa = root.Q("visa"); bDetain = root.Q("b-detener"); accounts = root.Q("r-cuentas");
        lMoney = L("ahorros"); xrayState = L("rayos-estado");
        vHolder = L("v-titular"); vCountry = L("v-pais"); vExpiry = L("v-caduca"); sumMoney = L("r-ahorros");
        B("b-detener", () => SecurityGame.Instance.Detain());
        B("b-preguntar", () => SecurityGame.Instance.ToggleQuestions());
        for (int i = 0; i < 3; i++) { int q = i; B("p" + i, () => SecurityGame.Instance.Ask(q)); }

        // Volumen (menu de pausa)
        var vol = root.Q<Slider>("volumen");
        vol.value = PlayerPrefs.GetFloat("volumen", 0.8f) * 100f;
        vol.RegisterValueChangedCallback(e =>
        {
            AudioListener.volume = e.newValue / 100f;
            PlayerPrefs.SetFloat("volumen", e.newValue / 100f);
        });

        // Sonido de click en todos los botones
        root.Query<Button>().ForEach(b =>
        {
            b.focusable = false;   // asi Espacio / Intro no "pulsan" el ultimo boton tocado
            b.clicked += () => { if (AirportAudio.Instance) AirportAudio.Instance.Click(); };
        });

        bound = true;
    }

    // Botones de idioma de la pantalla de inicio: al cambiarlo se vuelve a cargar todo ya traducido
    void SetupLanguages()
    {
        for (int i = 0; i < Loc.Names.Length; i++)
        {
            var b = root.Q<Button>("b-idioma-" + i);
            if (b == null) continue;
            int lang = i;
            b.text = Loc.Names[i];
            if (i == Loc.AR) Loc.ArabicLook(b);
            b.EnableInClassList("boton--idioma-on", i == Loc.Lang);
            b.clicked += () =>
            {
                if (lang == Loc.Lang) return;
                Loc.Lang = lang;
                SecurityGame.Instance.Restart();
            };
        }
    }

    Label L(string n) => root.Q<Label>(n);
    void B(string n, Action a) { root.Q<Button>(n).clicked += a; }

    // ---------- Mostrar / ocultar ----------
    static void Show(VisualElement e, bool on)
    {
        if (on) e.RemoveFromClassList("oculto"); else e.AddToClassList("oculto");
    }

    // Aparece con la transicion de .capa--visible (hay que esperar un frame tras quitar "oculto")
    void FadeIn(VisualElement e)
    {
        e.RemoveFromClassList("oculto");
        bool phone = e.ClassListContains("capa--movil");
        if (phone) Phone(e, true);
        StartCoroutine(Later(phone ? 0.2f : 0.03f, () => e.AddToClassList("capa--visible")));
    }

    // Se desvanece y luego se quita del todo (display: none) para que no tape los clics
    void FadeOut(VisualElement e)
    {
        bool phone = e.ClassListContains("capa--movil");
        if (phone) Phone(e, false);
        e.RemoveFromClassList("capa--visible");
        StartCoroutine(Later(phone ? 0.7f : 0.32f, () => { if (!e.ClassListContains("capa--visible")) e.AddToClassList("oculto"); }));
    }

    // Cinematica del movil: el agente lo saca (la camara mira un poco hacia las manos) y suena un aviso
    void Phone(VisualElement layer, bool on)
    {
        var rig = Camera.main != null ? Camera.main.GetComponent<CameraRig>() : null;
        if (rig != null) rig.SetPhone(on);
        if (!on) return;
        string hour = lClock != null ? lClock.text : "";
        layer.Query<Label>(className: "movil-hora").ForEach(l => l.text = hour);
        if (AirportAudio.Instance) AirportAudio.Instance.Notify();
    }

    static IEnumerator Later(float seconds, Action a)
    {
        yield return new WaitForSecondsRealtime(seconds);
        a();
    }

    public void ShowStart(bool on)
    {
        if (!bound) return;
        if (on) { Show(start, true); start.RemoveFromClassList("inicio--fuera"); }
        else
        {
            start.AddToClassList("inicio--fuera");
            StartCoroutine(Later(0.62f, () => Show(start, false)));
        }
    }

    public void ShowHud(bool on) { Show(hud, on); }

    // En las cinematicas se esconden el portapapeles, los botones y la barra
    public void CinemaHud(bool on) { hud.EnableInClassList("hud--cine", on); }

    public void Black(bool on)
    {
        if (on) black.AddToClassList("negro--on"); else black.RemoveFromClassList("negro--on");
    }

    // ---------- Animacion de entrada ----------
    public void Cinema(bool on, string hour = "", string title = "", string sub = "")
    {
        if (on)
        {
            cineHour.text = hour; cineTitle.text = title; cineSub.text = sub;
            Show(cine, true);
            StartCoroutine(Later(0.03f, () => cine.AddToClassList("cine--on")));
        }
        else
        {
            cine.RemoveFromClassList("cine--on");
            StartCoroutine(Later(0.9f, () => Show(cine, false)));
        }
    }

    // ---------- Barra superior ----------
    public void SetTop(int day, DateTime today, int index, int total, int mistakes, int minutes, int shiftEnd = 600)
    {
        // El reloj se pone rojo cuando queda menos de media hora de turno
        lClock.EnableInClassList("barra-reloj--prisa", minutes >= shiftEnd - 30);
        lDay.text = Loc.F("DÍA {0}", day);
        lDate.text = Loc.F("HOY {0}", today.ToString("dd/MM/yyyy"));
        lCount.text = Loc.F("PASAJERO {0} / {1}", Mathf.Min(index + 1, total), total);
        lClock.text = (minutes / 60 % 24).ToString("00") + ":" + (minutes % 60).ToString("00");
        for (int i = 0; i < errorDots.Length; i++)
        {
            if (i < mistakes) errorDots[i].AddToClassList("error-punto--on");
            else errorDots[i].RemoveFromClassList("error-punto--on");
        }
    }

    // ---------- Normas y vuelos ----------
    public void SetRules(List<string> rules, List<string> newRules, List<(string code, string dest)> flights, string cancelled = null)
    {
        rulesList.Clear();
        foreach (var r in rules)
        {
            var l = new Label("• " + Loc.T(r));
            l.AddToClassList("norma");
            foreach (var n in newRules) if (n.EndsWith(r)) l.AddToClassList("norma--nueva");
            rulesList.Add(l);
        }
        flightsList.Clear();
        foreach (var f in flights)
        {
            var row = new VisualElement();
            row.AddToClassList("vuelo");
            var a = new Label(f.code); a.AddToClassList("vuelo-codigo");
            var b = new Label(f.code == cancelled ? Loc.T("CANCELADO") : Loc.T(f.dest)); b.AddToClassList("vuelo-destino");
            if (f.code == cancelled) row.AddToClassList("vuelo--cancelado");
            row.Add(a); row.Add(b);
            flightsList.Add(row);
        }
    }

    // ---------- Tarjeta del dia ----------
    public void ShowDayCard(int day, DateTime today, List<string> newRules, string from, string letter)
    {
        letterFrom.text = Loc.T(from).ToUpper();
        letterText.text = Loc.T(letter);
        dayNum.text = Loc.F("DÍA {0}", day);
        dayDate.text = Loc.Weekday(today.DayOfWeek) + " " + today.ToString("dd/MM/yyyy");
        dayRules.Clear();
        foreach (var r in newRules)
        {
            var l = new Label(Loc.T(r));
            l.AddToClassList("dia-norma");
            dayRules.Add(l);
        }
        Show(dayTip, day == 1);
        FadeIn(dayCard);
    }

    public void HideDayCard() { FadeOut(dayCard); }

    // ---------- Bocadillo (se escribe letra a letra) ----------
    public void Say(string text)
    {
        if (typing != null) StopCoroutine(typing);
        speech.AddToClassList("bocadillo--visible");
        typing = StartCoroutine(Type(text));
    }

    IEnumerator Type(string text)
    {
        for (int i = 0; i <= text.Length; i++)
        {
            lSpeech.text = text.Substring(0, i);
            yield return new WaitForSeconds(0.025f);
        }
    }

    public void HideSpeech() { speech.RemoveFromClassList("bocadillo--visible"); }

    // ---------- Documentos ----------
    public void ShowDocs(Traveler t, int day, Texture2D photo = null)
    {
        // Foto: la de verdad (personaje de Mixamo) o la dibujada con cajas
        var foto = root.Q("foto");
        foto.style.backgroundImage = photo != null ? new StyleBackground(photo) : new StyleBackground(StyleKeyword.None);
        foreach (var part in new[] { fHairLong, fShoulders, fNeck, fFace, fHair }) part.style.visibility = photo != null ? Visibility.Hidden : Visibility.Visible;

        // Visado (dia 4+, solo si lo trae)
        bool showVisa = day >= 4 && t.visado;
        if (showVisa)
        {
            vHolder.text = (t.nombre + " " + t.apellido1).ToUpper();
            vCountry.text = Loc.T(t.nacionalidad);
            vExpiry.text = t.visaCaduca.ToString("dd/MM/yyyy");
        }
        visa.EnableInClassList("panel--fuera", !showVisa);

        // Rayos X (dia 5+)
        bool showXray = false;   // (antes: panel pequeno) ahora hay un puesto de escaner aparte
        xray.EnableInClassList("panel--fuera", !showXray);
        if (showXray) StartCoroutine(Scan(t));

        // DNI
        dCountry.text = Loc.T(t.nacionalidad);
        dSurname.text = t.Apellidos.ToUpper();
        dName.text = t.nombre.ToUpper();
        dSex.text = Loc.T(t.sexo);
        dBirth.text = t.nacimiento.ToString("dd/MM/yyyy");
        dExpiry.text = t.caduca.ToString("dd/MM/yyyy");
        dNum.text = t.docNum;
        Portrait(t.foto);

        // Tarjeta de embarque
        tName.text = t.bpNombre;
        tFlight.text = t.vuelo;
        tFlight2.text = t.vuelo;
        tDest.text = Loc.T(t.destino);
        tDate.text = t.bpFecha.ToString("dd/MM/yyyy");
        tGate.text = t.puerta;
        tSeat.text = t.asiento;
        Barcode(t.docNum.GetHashCode());

        ClearMarks();

        // Quitar el sello anterior y entrar en la mesa
        lStamp.RemoveFromClassList("sello--visible");
        dni.RemoveFromClassList("doc--fuera");
        pass.RemoveFromClassList("doc--fuera");
    }

    public void HideDocs()
    {
        dni.AddToClassList("doc--fuera");
        pass.AddToClassList("doc--fuera");
        visa.AddToClassList("panel--fuera");
        xray.AddToClassList("panel--fuera");
    }

    public void SetDetainAvailable(bool on) { Show(bDetain, on); }

    public bool QuestionsOpen => !root.Q("preguntas").ClassListContains("oculto");
    public void ShowQuestions(bool on) { Show(root.Q("preguntas"), on); }

    public void SetRecord(string text)
    {
        var l = L("record");
        l.text = text;
        Show(l, true);
    }

    // Cartel SE BUSCA en el portapapeles
    public void SetWanted(bool on, string name, Texture2D photo)
    {
        var w = root.Q("cartel");
        Show(w, on);
        if (!on) return;
        L("cartel-nombre").text = name;
        var ph = root.Q("cartel-foto");
        ph.style.backgroundImage = photo != null ? new StyleBackground(photo) : new StyleBackground(StyleKeyword.None);
        L("cartel-sin-foto").style.display = photo != null ? DisplayStyle.None : DisplayStyle.Flex;
    }

    public void SetMoney(int euros)
    {
        lMoney.text = Loc.F("AHORROS {0} €", euros);
        lMoney.EnableInClassList("barra-chip--dinero", euros >= 0);
        lMoney.EnableInClassList("barra-chip--deuda", euros < 0);
    }

    // ---------- Escaner de rayos X ----------
    IEnumerator Scan(Traveler t)
    {
        xrayBag.Clear();
        xrayBag.RemoveFromClassList("rayos-maleta--visible");
        xrayLine.RemoveFromClassList("rayos-linea--barre");
        xrayState.text = Loc.T("ESCANEANDO...");
        xrayState.RemoveFromClassList("rayos-estado--listo");

        // Huecos fijos dentro de la maleta (x, y) para que no se solapen
        Vector2[] slots = { new Vector2(20, 18), new Vector2(150, 14), new Vector2(285, 20), new Vector2(30, 92), new Vector2(165, 90), new Vector2(290, 92) };
        var rng = new System.Random(t.docNum.GetHashCode());
        var order = new List<int> { 0, 1, 2, 3, 4, 5 };
        for (int i = 0; i < order.Count; i++) { int k = rng.Next(order.Count); (order[i], order[k]) = (order[k], order[i]); }
        for (int i = 0; i < t.maleta.Count && i < slots.Length; i++)
            DrawItem(t.maleta[i], slots[order[i]], rng);

        yield return new WaitForSeconds(0.05f);
        xrayLine.AddToClassList("rayos-linea--barre");
        xrayBag.AddToClassList("rayos-maleta--visible");
        yield return new WaitForSeconds(1.5f);
        xrayState.text = Loc.T("LISTO");
        xrayState.AddToClassList("rayos-estado--listo");
    }

    // Cada objeto se dibuja con una o varias cajas
    void DrawItem(string kind, Vector2 at, System.Random r)
    {
        float rot = r.Next(-20, 21);
        var g = new VisualElement();
        g.style.position = Position.Absolute;
        g.style.left = at.x; g.style.top = at.y;
        g.style.width = 110; g.style.height = 66;
        g.style.rotate = new Rotate(new Angle(rot, AngleUnit.Degree));
        g.pickingMode = PickingMode.Ignore;
        switch (kind)
        {
            case "ropa": Part(g, "organico", 4, 8, 96, 48, 16); Part(g, "organico", 18, 18, 60, 26, 10); break;
            case "portatil": Part(g, "metal", 6, 6, 98, 56, 4); Part(g, "oscuro", 14, 14, 82, 6, 2); break;
            case "libro": Part(g, "organico", 30, 4, 46, 58, 3); break;
            case "botella": Part(g, "plastico", 44, 2, 20, 58, 9); Part(g, "plastico", 49, -6, 10, 10, 3); break;
            case "movil": Part(g, "metal", 44, 10, 24, 44, 5); break;
            case "zapatos": Part(g, "organico", 6, 20, 46, 22, 11); Part(g, "organico", 58, 24, 46, 22, 11); break;
            case "neceser": Part(g, "plastico", 14, 14, 70, 36, 12); Part(g, "metal", 28, 22, 10, 18, 2); break;
            case "pistola":
                Part(g, "oscuro", 10, 14, 72, 16, 3);      // canon
                Part(g, "oscuro", 56, 26, 20, 34, 4);      // empunadura
                Part(g, "metal", 46, 28, 10, 10, 5);       // gatillo
                break;
            case "cuchillo":
                Part(g, "metal", 8, 28, 70, 9, 4);         // hoja
                Part(g, "oscuro", 76, 25, 28, 15, 4);      // mango
                break;
        }
        xrayBag.Add(g);
    }

    static void Part(VisualElement parent, string mat, float x, float y, float w, float h, float radius)
    {
        var e = new VisualElement();
        e.AddToClassList("rx");
        e.AddToClassList("rx--" + mat);
        e.style.left = x; e.style.top = y; e.style.width = w; e.style.height = h;
        e.style.borderTopLeftRadius = radius; e.style.borderTopRightRadius = radius;
        e.style.borderBottomLeftRadius = radius; e.style.borderBottomRightRadius = radius;
        e.pickingMode = PickingMode.Ignore;
        parent.Add(e);
    }

    // 0 = aprobado, 1 = denegado, 2 = detenido
    public void Stamp(int kind)
    {
        lStamp.text = Loc.T(kind == 0 ? "APROBADO" : kind == 1 ? "DENEGADO" : "DETENIDO");
        lStamp.EnableInClassList("sello--si", kind == 0);
        lStamp.EnableInClassList("sello--no", kind == 1);
        lStamp.EnableInClassList("sello--detenido", kind == 2);
        lStamp.AddToClassList("sello--visible");
    }

    public void SetDecisionEnabled(bool on)
    {
        buttons.EnableInClassList("botones--off", !on);
        buttons.SetEnabled(on);
    }

    // Foto del DNI hecha con cajas de colores
    void Portrait(Look l)
    {
        fFace.style.backgroundColor = l.skin;
        fNeck.style.backgroundColor = l.skin * 0.92f;
        fShoulders.style.backgroundColor = l.coat;
        fHair.style.backgroundColor = l.hair;
        fHairLong.style.backgroundColor = l.hair * 0.9f;
        fBeard.style.backgroundColor = l.hair;
        Show(fHair, !l.bald || l.female);
        Show(fHairLong, l.female);
        Show(fBeard, l.beard);
        Show(fGlasses, l.glasses);
    }

    void Barcode(int seed)
    {
        barcode.Clear();
        var r = new System.Random(seed);
        for (int i = 0; i < 30; i++)
        {
            var bar = new VisualElement();
            bar.AddToClassList("barra-codigo");
            bar.style.width = r.Next(1, 4);
            bar.style.marginRight = r.Next(1, 3);
            barcode.Add(bar);
        }
    }

    // ---------- Tutorial ----------
    // Parte 1 (pasos 1-5): en la ventanilla, con el primer pasajero.
    // Parte 2 (pasos 6-10): en el escaner, la primera vez que sale una maleta.
    static readonly (string text, string[] targets)[] Tutorial =
    {
        ("¡Bienvenido al control! Cada pasajero te da su DNI y su tarjeta de embarque. Tú decides si puede pasar.", new[] { "dni", "tarjeta" }),
        ("Mira VÁLIDO HASTA en el DNI y compárala con la fecha de HOY, arriba. Si ya ha pasado, el documento está caducado.", new[] { "d-caduca", "fecha" }),
        ("En la tarjeta, el nombre (APELLIDO/NOMBRE) tiene que ser el del DNI y la FECHA tiene que ser la de hoy.", new[] { "t-nombre", "d-nombre", "d-apellidos", "t-fecha" }),
        ("PRUÉBALO TÚ: pulsa INSPECCIONAR (Espacio) y toca VÁLIDO HASTA en el DNI. Se marcará en VERDE si está bien o en ROJO si no.", new[] { "b-inspeccionar", "d-caduca" }),
        ("¡Así se hace! Puedes inspeccionar cualquier dato: el nombre de la tarjeta, su fecha, el vuelo... Y si dudas, PREGUNTA (Q) al pasajero.", new[] { "b-preguntar", "t-vuelo" }),
        ("Cuando lo tengas claro: APROBAR (A) o DENEGAR (D). Cada acierto son 10 € y con 3 errores te despiden. Si apruebas, su equipaje pasa por el ESCÁNER.", new[] { "b-aprobar", "b-denegar" }),
        // --- Escaner ---
        ("Este es el ESCÁNER DE EQUIPAJE. El pasajero ha dejado su maleta en la cinta y aquí la ves por dentro con rayos X.", new[] { "esc-pantalla" }),
        ("Colores: NARANJA = orgánico (ropa, papel, comida), VERDE = plástico, AZUL = metal. Lo MUY oscuro es sospechoso: casi NEGRO = arma, MARRÓN oscuro = droga.", new[] { "esc-colores" }),
        ("Aquí tienes lo PROHIBIDO hoy: ARMAS y DROGAS. Ojo con lo que despista: un secador parece una pistola, pero es verde (plástico).", new[] { "esc-prohibidos" }),
        ("Usa los FILTROS: METAL (2) deja solo lo metálico (armas) y ORGÁNICO (3) solo lo orgánico (drogas). COLOR (1) vuelve a la imagen normal.", new[] { "esc-f-metal", "esc-f-org", "esc-f-color" }),
        ("Si ves algo prohibido: tócalo (se marca en rojo, +5 €) y pulsa REGISTRAR (R). Si está limpio: DEJAR PASAR (A). Registrar una maleta limpia te cuesta 5 €. ¡A trabajar!", new[] { "esc-registrar", "esc-pasar" }),
    };
    const int PartA = 6;   // pasos de la ventanilla
    const int TryStep = 3; // paso en el que el jugador tiene que inspeccionar el solo
    bool tutorialEnded;

    // ¿Acaba de terminar (o saltarse) el tutorial? Solo devuelve true una vez
    public bool ConsumeTutorialEnded()
    {
        bool e = tutorialEnded;
        tutorialEnded = false;
        return e;
    }

    public void ShowTutorialEnd() { FadeIn(root.Q("fin-tutorial")); }
    int tutoStep = -1;
    bool tutoRun;          // hay un tutorial en marcha (esperando, quiza, a la parte del escaner)
    readonly List<VisualElement> lit = new List<VisualElement>();
    Coroutine pulse;

    public bool TutorialActive => tutoStep >= 0 && tutoStep < Tutorial.Length && !root.Q("tutorial").ClassListContains("oculto");
    public bool ScannerTutorialPending => tutoRun && tutoStep == PartA && root.Q("tutorial").ClassListContains("oculto");

    // Saltar: se acaba todo el tutorial
    public void SkipTutorial()
    {
        if (!tutoRun && !TutorialActive) return;
        tutoRun = false;
        TutorialStep(Tutorial.Length);
    }
    public void NextTutorial() { if (tutoStep != TryStep) TutorialStep(tutoStep + 1); }   // en la practica no vale Intro

    public void StartTutorial()
    {
        tutoRun = true;
        var t = root.Q("tutorial");
        t.RemoveFromClassList("tutorial--escaner");
        Show(t, true);
        TutorialStep(0);
    }

    // Se ha decidido en la ventanilla: termina la parte 1 y espera a la del escaner
    public void FinishWindowTutorial()
    {
        if (tutoRun && tutoStep < PartA) TutorialStep(PartA);
    }

    // Primera maleta en el escaner: parte 2
    public void StartScannerTutorial()
    {
        if (!ScannerTutorialPending) return;
        var t = root.Q("tutorial");
        t.AddToClassList("tutorial--escaner");
        Show(t, true);
        TutorialStep(PartA);
    }

    void TutorialStep(int i)
    {
        foreach (var e in lit) { e.RemoveFromClassList("brillo"); e.RemoveFromClassList("brillo--on"); }
        lit.Clear();
        tutoStep = i;
        var panel = root.Q("tutorial");
        // Fin de la parte 1: se esconde y espera a la primera maleta
        if (i == PartA && tutoRun && !panel.ClassListContains("tutorial--escaner"))
        {
            Show(panel, false);
            if (pulse != null) { StopCoroutine(pulse); pulse = null; }
            return;
        }
        if (i >= Tutorial.Length)
        {
            Show(panel, false);
            panel.RemoveFromClassList("tutorial--escaner");
            tutoRun = false;
            if (pulse != null) { StopCoroutine(pulse); pulse = null; }
            PlayerPrefs.SetInt("tutorial_visto_v4", 1);
            PlayerPrefs.Save();
            tutorialEnded = true;   // la partida enseña "Tutorial terminado" cuando acabe este pasajero
            return;
        }
        L("tuto-paso").text = Loc.F("TUTORIAL · {0}/{1} · {2}", i + 1, Tutorial.Length, Loc.T(i >= PartA ? "ESCÁNER" : "VENTANILLA"));
        L("tuto-texto").text = Loc.T(Tutorial[i].text);
        bool last = i == PartA - 1 || i == Tutorial.Length - 1;
        var next = root.Q<Button>("b-tuto-sig");
        next.text = Loc.T(last ? "¡ENTENDIDO!" : "SIGUIENTE ›");
        // En el paso de practica no se avanza con el boton: hay que inspeccionar de verdad
        Show(next, i != TryStep);
        var hint = root.Q(className: "tuto-pista");
        if (hint != null) Show(hint, i != TryStep);
        foreach (var n in Tutorial[i].targets)
        {
            var e = root.Q(n);
            if (e == null) continue;
            e.AddToClassList("brillo");
            lit.Add(e);
        }
        if (pulse == null) pulse = StartCoroutine(Pulse());
    }

    IEnumerator Pulse()
    {
        bool on = false;
        while (true)
        {
            on = !on;
            foreach (var e in lit) e.EnableInClassList("brillo--on", on);
            yield return new WaitForSecondsRealtime(0.5f);
        }
    }

    // ---------- Modo inspeccion ----------
    public void SetInspect(bool on)
    {
        Inspecting = on;
        root.EnableInClassList("modo-inspeccion", on);
        if (!on) Select(null);
    }

    void FieldClicked(string key)
    {
        if (!Inspecting) return;
        if (AirportAudio.Instance) AirportAudio.Instance.Click();

        // La foto y el numero se revisan solos
        if (key == "foto" || key == "num" || key == "pais" || key == "rayos" || key == "cartel") { Select(null); Check(key, null); return; }

        // Con tocar UN dato basta: se compara con lo que le corresponde
        string partner = null;
        switch (key)
        {
            case "caduca": case "tfecha": case "visa": partner = "hoy"; break;   // fechas -> hoy
            case "tvuelo": partner = "vuelos"; break;                             // vuelo -> salidas de hoy
            case "vuelos": partner = "tvuelo"; break;
            case "tnombre": partner = "nombre"; break;                            // nombre de la tarjeta <-> DNI
            case "nombre": case "apellidos": partner = "tnombre"; break;
        }
        Select(null);
        if (partner != null) { Check(key, partner); return; }
        if (key == "hoy") Toast(Loc.T("Toca una fecha (VÁLIDO HASTA, la FECHA de la tarjeta o el visado) y se compara con hoy."), true, 3.5f, true);
    }

    void Check(string a, string b)
    {
        var r = SecurityGame.Instance.Compare(a, b);
        if (r.valid)
        {
            Mark(a, r.discrepancy);
            if (b != null) Mark(b, r.discrepancy);
            if (a == "tnombre" || b == "tnombre") { Mark("nombre", r.discrepancy); Mark("apellidos", r.discrepancy); }
        }
        Toast(r.message, !r.discrepancy, 3.5f, !r.valid);
        if (r.discrepancy) SecurityGame.Instance.FoundDiscrepancy(r.excuse);
        // Tutorial: ya ha inspeccionado un dato, sigue solo
        if (r.valid && TutorialActive && tutoStep == TryStep) StartCoroutine(TutorialAfter(1.6f, TryStep + 1));
    }

    IEnumerator TutorialAfter(float wait, int step)
    {
        yield return new WaitForSecondsRealtime(wait);
        if (tutoStep == step - 1) TutorialStep(step);
    }

    void Select(string key)
    {
        if (selected != null) fields[selected].RemoveFromClassList("inspeccionable--sel");
        selected = key;
        if (key != null) fields[key].AddToClassList("inspeccionable--sel");
    }

    void Mark(string key, bool bad)
    {
        var e = fields[key];
        e.RemoveFromClassList("inspeccionable--bien");
        e.RemoveFromClassList("inspeccionable--mal");
        e.AddToClassList(bad ? "inspeccionable--mal" : "inspeccionable--bien");
    }

    void ClearMarks()
    {
        foreach (var e in fields.Values)
        {
            e.RemoveFromClassList("inspeccionable--bien");
            e.RemoveFromClassList("inspeccionable--mal");
            e.RemoveFromClassList("inspeccionable--sel");
        }
        selected = null;
    }

    // ---------- Aviso ----------
    public void Toast(string text, bool good, float seconds = 3.2f, bool info = false)
    {
        if (toastRoutine != null) StopCoroutine(toastRoutine);
        toastRoutine = StartCoroutine(ToastRoutine(text, good, seconds, info));
    }

    IEnumerator ToastRoutine(string text, bool good, float seconds, bool info)
    {
        lToast.text = text;
        lToast.EnableInClassList("aviso--info", info);
        lToast.EnableInClassList("aviso--bien", good && !info);
        lToast.EnableInClassList("aviso--mal", !good && !info);
        lToast.AddToClassList("aviso--visible");
        yield return new WaitForSecondsRealtime(seconds);
        lToast.RemoveFromClassList("aviso--visible");
    }

    // ---------- Resumen y final ----------
    public void ShowSummary(int day, int good, int bad, int detained, string text, bool last, List<SecurityGame.AccountLine> lines, int savings)
    {
        sumTitle.text = Loc.F("DÍA {0} COMPLETADO", day);
        sumGood.text = good.ToString();
        sumBad.text = bad.ToString();
        sumImp.text = detained.ToString();
        sumText.text = text;
        bNext.text = Loc.T(last ? "VER RESULTADO" : "PAGAR Y SEGUIR");
        SetAccounts(lines, savings);
        FadeIn(summary);
    }

    // Cuentas del dia: los gastos opcionales se marcan/desmarcan con un clic
    public void SetAccounts(List<SecurityGame.AccountLine> lines, int savings)
    {
        accounts.Clear();
        foreach (var l in lines)
        {
            var row = new VisualElement();
            row.AddToClassList("cuenta");
            var left = new VisualElement();
            left.AddToClassList("cuenta-izq");
            if (l.optional)
            {
                var mark = new VisualElement();
                mark.AddToClassList("cuenta-marca");
                left.Add(mark);
                row.AddToClassList("cuenta--opcional");
                row.EnableInClassList("cuenta--apagada", !l.on);
                string key = l.key;
                row.RegisterCallback<PointerDownEvent>(_ =>
                {
                    if (AirportAudio.Instance) AirportAudio.Instance.Click();
                    SecurityGame.Instance.ToggleExpense(key);
                });
            }
            var a = new Label(l.what + (l.optional && !l.on ? "  " + Loc.T("(sin pagar)") : ""));
            a.AddToClassList("cuenta-texto");
            left.Add(a);
            var b = new Label((l.euros > 0 ? "+" : "") + l.euros + " €");
            b.AddToClassList("cuenta-num");
            b.AddToClassList(l.euros >= 0 ? "cuenta-num--mas" : "cuenta-num--menos");
            row.Add(left); row.Add(b);
            accounts.Add(row);
        }
        sumMoney.text = savings + " €";
        sumMoney.style.color = savings < 0 ? new Color(0.94f, 0.32f, 0.35f) : new Color(1f, 0.76f, 0.29f);
    }

    public void HideSummary() { FadeOut(summary); }

    public void HideFinal() { FadeOut(final); }

    // Turno de manana o de noche (barra de arriba y tarjeta del dia)
    public void SetShift(bool night, string hours)
    {
        var chip = L("turno");
        chip.text = Loc.T(night ? "NOCHE" : "MAÑANA");
        chip.EnableInClassList("barra-chip--noche", night);
        var card = L("dia-turno");
        card.text = Loc.T(night ? "TURNO DE NOCHE" : "TURNO DE MAÑANA") + " · " + hours;
        card.EnableInClassList("dia-turno--noche", night);
    }

    public void ShowFinal(bool win, string title, string text, bool canContinue)
    {
        Show(root.Q("b-seguir"), canContinue);
        finTag.text = Loc.T(win ? "EVALUACIÓN FINAL" : "CARTA DE DESPIDO");
        finTitle.text = title;
        finText.text = text;
        final.EnableInClassList("final--gana", win);
        final.EnableInClassList("final--pierde", !win);
        FadeIn(final);
    }

    // Pausa: 0 = menu, 1 = controles, 2 = opciones
    void PauseView(int view)
    {
        var menu = root.Q("pausa-menu");
        var keys = root.Q("pausa-controles");
        var opts = root.Q("pausa-opciones");
        // que ocupen todo el ancho de la pantalla del movil
        menu.style.width = keys.style.width = opts.style.width = new Length(100, LengthUnit.Percent);
        menu.style.alignItems = Align.Center;        // titulo y raya centrados, botones a todo lo ancho
        if (view == 2) BuildOptions(opts, () => PauseView(0));
        Show(menu, view == 0);
        Show(keys, view == 1);
        Show(opts, view == 2);
        pause.Q<ScrollView>(className: "movil-pantalla").scrollOffset = Vector2.zero;
    }

    public void ShowPause(bool on)
    {
        if (on) PauseView(0);
        // La pausa sale en el movil del agente (como el dia y el resumen), pero sin mover la camara:
        // el juego esta parado. Las esperas son en tiempo real (Time.timeScale = 0).
        if (on)
        {
            pause.RemoveFromClassList("oculto");
            string hour = lClock != null ? lClock.text : "";
            pause.Query<Label>(className: "movil-hora").ForEach(l => l.text = hour);
            StartCoroutine(Later(0.03f, () => pause.AddToClassList("capa--visible")));
        }
        else
        {
            pause.RemoveFromClassList("capa--visible");
            StartCoroutine(Later(0.6f, () => { if (!pause.ClassListContains("capa--visible")) pause.AddToClassList("oculto"); }));
        }
    }
}
