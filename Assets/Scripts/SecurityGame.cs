using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// Logica de la partida: dias, cola de pasajeros, decisiones, errores y final.
public class SecurityGame : MonoBehaviour
{
    public static SecurityGame Instance { get; private set; }

    [Header("Las pone el montaje")]
    public Person[] pool;              // pasajeros reutilizables (uno por hueco de la cola)
    public Transform window;           // donde se pone el pasajero, frente al cristal
    public Transform[] queue;          // huecos de la cola (0 = el primero)
    public Transform[] approvedExit;   // camino de los que pasan (hacia las puertas)
    public Transform[] deniedExit;     // camino de los que no pasan (vuelven atras)
    public CameraRig rig;
    public TextMesh board;             // panel de salidas de la terminal
    public Person guard;               // guardia que se lleva a los detenidos
    public Transform guardPost;        // su sitio junto a la cabina

    [Header("Personal (se ven en las cinematicas)")]
    public Person boothAgent;          // el agente de la cabina (tu, visto desde fuera)
    public Person xrayOperator;        // el operador del escaner
    public float walkClipSpeed;        // m/s que avanza la animacion de andar
    public CharacterModel staffAgent, staffOperator;                 // personajes del personal (Mixamo)
    public RuntimeAnimatorController staffAgentCtrl, staffOperatorCtrl;   // sentado / sentada tecleando

    [Header("Escaner de equipaje (rayos X)")]
    public EquipajeRayos bag;          // bandeja con la maleta que va por la cinta
    public Transform xrayView;         // camara: vista del puesto (maquina y cinta)
    public Transform xrayScreen;       // camara: pegada al monitor
    public Transform xrayBelt;         // camara: cinematica de dejar la maleta en la cinta
    public Transform xrayPickup;       // camara: al final de la cinta, cuando recoge su equipaje
    public Renderer[] xrayMonitors;    // pantallas 3D del puesto (muestran la imagen de rayos X)

    [Header("Personajes de Mixamo (vacio = munecos de piezas)")]
    public CharacterModel[] models;
    public CharacterModel guardModel;
    public RuntimeAnimatorController modelController;
    public PhotoStudio studio;
    bool UseModels => models != null && models.Length >= 2 && modelController != null;

    [Header("Partida")]
    public int travelersPerDay = 7;   // (ya no se usa: ver TravelersFor)
    public int days = 5;
    public int maxMistakes = 3;

    [Header("Dinero")]
    public int startMoney = 20;
    const int PayPerTraveler = 10, DetainBonus = 10, StreakBonus = 5;

    // Linea de las cuentas del dia (los gastos opcionales se pueden quitar con un clic)
    public class AccountLine
    {
        public string key, what;
        public int euros;
        public bool optional, on = true;
    }
    List<AccountLine> accountLines;
    Traveler poster;                   // cartel SE BUSCA del dia (null = no hay)
    int ShiftEnd = 10 * 60;            // hora a la que acaba el turno (en minutos)
    int shiftStart = 6 * 60;
    bool night, endless;               // turno de noche / modo infinito (despues del dia 5)
    bool cheated;                      // se usaron los atajos de pruebas: no cuenta para el record
    Coroutine guardRoutine;            // el guardia volviendo a su sitio
    public DayNight dayNight;          // luces de dia o de noche

    // Dificultad: cada dia mas pasajeros y un turno mas corto
    int TravelersFor(int d) => Mathf.Min(5 + d, pool.Length);
    int ShiftLength(int d) => Mathf.Max(170, 250 - d * 12);
    bool NightFor(int d) => d == 3 || d == 5 || (d > 5 && rng.NextDouble() < 0.4);
    float clockAcc;                    // el reloj corre mientras inspeccionas
    int unattended;                    // pasajeros que se quedan sin atender

    static readonly string[] ReactOk = { "¡Gracias! Buen día.", "Perfecto, gracias.", "¡Por fin! Gracias.", "Muy amable." };
    static readonly string[] ReactNo = { "¿¡Qué!? ¡Esto es increíble!", "Voy a poner una queja.", "Vale, vale... ya me voy.", "¡Pero si voy a perder el vuelo!" };
    static readonly string[] ReactArrest = { "¡Suélteme! ¡Soy inocente!", "¡No me toque! ¡Quiero un abogado!", "Esto es un error...", "¡Me las pagarás!" };
    Story.Family family;
    int corruption, dayBribes;

    enum State { Menu, Intro, Briefing, Walking, Inspecting, Deciding, Baggage, Scanning, Summary, Over }
    bool XrayOn => day >= TravelerGen.DiaEscaner;
    int xrayChoice = -1;               // -1 = esperando, 0 = dejar pasar, 1 = registrar
    bool xrayTipShown;
    State state = State.Menu;
    public bool Paused { get; private set; }

    int day, index, mistakes, totalGood, totalDetained, dayGood, dayBad, dayDetained, dayPay, minutes, money;
    int streak, bestStreak;            // aciertos seguidos (racha) y la mejor de la partida
    // Sucesos del dia (desde el dia 2/3, no en el tutorial)
    string cancelledFlight;            // vuelo que se cancela a media manana (null = ninguno)
    int cancelAt = -1;                 // pasajero a partir del cual se cancela
    int inspectAt = -1, inspectLeft, inspectGood;   // inspeccion sorpresa: 3 pasajeros que cuentan doble
    const int InspectBonus = 5, InspectPenalty = 10;
    bool forceEvents;                  // (pruebas) los sucesos salen seguro y pronto
    List<Traveler> travelers;
    List<(string code, string dest)> flights;
    DateTime today;
    System.Random rng;
    SecurityUI ui;

    // El dia 1 del juego es la fecha real de hoy (la del ordenador); el dia 2, manana, etc.
    // Se guarda al empezar, asi no cambia a mitad de partida si pasa la medianoche.
    DateTime FirstDay;

    void Awake()
    {
        Instance = this;
        FirstDay = DateTime.Today;
        // Luz ambiente fijada por codigo: asi no se oscurece al reiniciar la partida
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.62f, 0.66f, 0.75f);
        RenderSettings.ambientEquatorColor = new Color(0.5f, 0.5f, 0.55f);
        RenderSettings.ambientGroundColor = new Color(0.22f, 0.22f, 0.25f);
        DynamicGI.UpdateEnvironment();
    }

    void Start()
    {
        ui = SecurityUI.Instance;
        Ajustes.ApplyAll();            // opciones guardadas (pantalla, graficos, volumen)
        Loc.TranslateSigns();          // carteles 3D en el idioma elegido
        Time.timeScale = 1f;
        AudioListener.pause = false;
        UnityEngine.Cursor.lockState = CursorLockMode.None;
        UnityEngine.Cursor.visible = true;
        foreach (var p in pool) p.gameObject.SetActive(false);
        if (guard != null && guardModel != null && guardModel.prefab != null && modelController != null)
            guard.SetModel(guardModel, modelController);
        if (walkClipSpeed > 0.3f) Person.WalkRef = walkClipSpeed;

        // Personal: un agente en la cabina y un operador en el escaner
        if (boothAgent != null && staffAgent != null && staffAgent.prefab != null && staffAgentCtrl != null)
            boothAgent.SetModel(staffAgent, staffAgentCtrl);          // Josh, sentado en la cabina
        if (xrayOperator != null && staffOperator != null && staffOperator.prefab != null && staffOperatorCtrl != null)
            xrayOperator.SetModel(staffOperator, staffOperatorCtrl);  // Martha, sentada tecleando en el escaner

        // La cola ya esta llena en la pantalla de inicio (la terminal se ve viva)
        family = new Story.Family();
        day = 1;
        PrepareDay();
        ui.ShowStart(true);
        if (PlayerPrefs.HasKey("record_dia_v2"))
            ui.SetRecord(Loc.F("Récord: día {0} con {1} €", PlayerPrefs.GetInt("record_dia_v2"), PlayerPrefs.GetInt("record_dinero_v2")));
        ui.ShowHud(false);
        ui.SetContinue(HasSave ? PlayerPrefs.GetInt("partida_dia") : 0);   // boton CONTINUAR si hay partida guardada
        if (autoPlay) { autoPlay = false; Play(); }                     // viene de "Empezar turno" tras el tutorial
        else if (autoTutorial) { autoTutorial = false; PlayTutorial(); } // viene de "Repetir tutorial"
    }

    void Update()
    {
        StaffVisibility();
        var kb = Keyboard.current;
        if (kb == null) return;

        if (state == State.Menu)
        {
#if UNITY_EDITOR
            if (kb.f12Key.wasPressedThisFrame)
            {
                System.IO.Directory.CreateDirectory("Steam/capturas");
                ScreenCapture.CaptureScreenshot("Steam/capturas/captura_menu_" + DateTime.Now.ToString("HHmmss") + ".png", 2);
            }
#endif
            if (kb.escapeKey.wasPressedThisFrame && ui.ExtraOpen) ui.CloseExtra();
            else if (kb.enterKey.wasPressedThisFrame && !ui.ExtraOpen) { if (HasSave) ContinueGame(); else Play(); }
            return;
        }
        if (state == State.Over) return;

        if (kb.escapeKey.wasPressedThisFrame && state != State.Intro) SetPaused(!Paused);
        if (Paused) return;

        // Intro pasa los pasos del tutorial
        if (ui.TutorialActive && kb.enterKey.wasPressedThisFrame) { ui.NextTutorial(); return; }

        if (state == State.Inspecting)
        {
            // Cada 2 segundos mirando papeles pasa 1 minuto
            clockAcc += Time.deltaTime;
            if (clockAcc >= 2.5f)
            {
                clockAcc -= 2.5f;
                minutes++;
                ui.SetTop(day, today, index, travelers.Count, mistakes, minutes, ShiftEnd);
            }
            if (kb.aKey.wasPressedThisFrame) Approve();
            else if (kb.dKey.wasPressedThisFrame) Deny();
            else if (kb.spaceKey.wasPressedThisFrame) ToggleInspect();
            else if (kb.gKey.wasPressedThisFrame) Detain();
            else if (kb.qKey.wasPressedThisFrame) ToggleQuestions();
            else if (ui.QuestionsOpen && kb.digit1Key.wasPressedThisFrame) Ask(0);
            else if (ui.QuestionsOpen && kb.digit2Key.wasPressedThisFrame) Ask(1);
            else if (ui.QuestionsOpen && kb.digit3Key.wasPressedThisFrame) Ask(2);
        }
        else if (state == State.Scanning)
        {
            clockAcc += Time.deltaTime;
            if (clockAcc >= 2.5f)
            {
                clockAcc -= 2.5f;
                minutes++;
                ui.SetTop(day, today, index, travelers.Count, mistakes, minutes, ShiftEnd);
            }
            var esc = EscanerUI.Instance;
            if (kb.aKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame) XrayDecision(0);
            else if (kb.rKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame) XrayDecision(1);
            else if (esc != null && kb.digit1Key.wasPressedThisFrame) esc.SetFilter(0);
            else if (esc != null && kb.digit2Key.wasPressedThisFrame) esc.SetFilter(1);
            else if (esc != null && kb.digit3Key.wasPressedThisFrame) esc.SetFilter(2);
            else if (esc != null && kb.digit4Key.wasPressedThisFrame) esc.SetFilter(3);
        }
        else if (state == State.Briefing && kb.enterKey.wasPressedThisFrame) OpenWindow();

#if UNITY_EDITOR
        // F12 (solo en el editor): captura en alta resolucion para la pagina de Steam (carpeta Steam/capturas)
        if (kb.f12Key.wasPressedThisFrame)
        {
            System.IO.Directory.CreateDirectory("Steam/capturas");
            string file = "Steam/capturas/captura_" + DateTime.Now.ToString("HHmmss") + ".png";
            ScreenCapture.CaptureScreenshot(file, 2);
            Debug.Log("[Aeroportua] Captura guardada: " + file);
        }
        // Atajo de pruebas (solo en el editor): F8 termina el dia de golpe
        if (state == State.Inspecting && kb.f8Key.wasPressedThisFrame)
        {
            cheated = true;
            for (int k = index; k < travelers.Count; k++) pool[k].gameObject.SetActive(false);
            index = travelers.Count;
            ui.HideDocs();
            ui.HideSpeech();
            StartCoroutine(EndDay());
        }
        // Atajo de pruebas (solo en el editor): F7 mete una pistola en la maleta del pasajero actual
        if (state == State.Inspecting && kb.f7Key.wasPressedThisFrame && travelers[index].peligro == null)
        {
            cheated = true;
            travelers[index].peligro = "pistola";
            travelers[index].maleta.Add("pistola");
            ui.Toast("(Prueba) Pistola metida en la maleta.", true, 2f, true);
        }
        // Atajo de pruebas (solo en el editor): en la tarjeta del dia, F1-F5 salta a ese dia
        if (state == State.Briefing)
        {
            // (o con el archivo Temp/saltar_dia.txt: "3" salta al dia 3 con los sucesos forzados)
            if (System.IO.File.Exists("Temp/saltar_dia.txt"))
            {
                int.TryParse(System.IO.File.ReadAllText("Temp/saltar_dia.txt").Trim(), out int jd);
                System.IO.File.Delete("Temp/saltar_dia.txt");
                if (jd >= 1 && jd <= days) { day = jd; cheated = true; tutorialGame = false; forceEvents = true; PrepareDay(); forceEvents = false; ui.HideDayCard(); StartCoroutine(ReBrief()); }
            }
            Key[] fk = { Key.F1, Key.F2, Key.F3, Key.F4, Key.F5 };
            for (int i = 0; i < fk.Length && i < days; i++)
                if (kb[fk[i]].wasPressedThisFrame && day != i + 1)
                {
                    day = i + 1;
                    cheated = true;
                    tutorialGame = false;
                    PrepareDay();
                    ui.HideDayCard();
                    StartCoroutine(ReBrief());
                }
        }
#endif
    }

    // ================= Inicio y animacion de entrada =================
    bool forceTutorial;   // se ha elegido TUTORIAL en el menu
    bool tutorialGame;    // esta partida es el tutorial (3 pasajeros de practica)

    // Boton TUTORIAL del menu: la partida empieza con el tutorial completo (ventanilla + escaner)
    public void PlayTutorial()
    {
        if (state != State.Menu) return;
        forceTutorial = true;
        Play();
    }

    public void Play()
    {
        if (state != State.Menu) return;
        tutorialGame = forceTutorial || PlayerPrefs.GetInt("tutorial_visto_v4", 0) == 0;
        state = State.Intro;
        StartCoroutine(Intro());
    }

    IEnumerator Intro()
    {
        ui.ShowStart(false);
        DeleteSave();                                   // partida nueva
        day = 1;
        mistakes = totalGood = totalDetained = 0;
        streak = bestStreak = 0;
        money = startMoney;
        family = new Story.Family();
        corruption = 0;
        PrepareDay();                                   // la cola ya esta llena durante el vuelo de la camara
        yield return new WaitForSeconds(0.4f);
        ui.Cinema(true, "05:58 · " + Loc.T("TURNO DE MAÑANA"), Loc.T("AEROPUERTO INTERNACIONAL"), Loc.T("Control de seguridad · Terminal A"));
        if (AirportAudio.Instance) AirportAudio.Instance.Whoosh();
        yield return rig.PlayIntro();
        ui.Cinema(false);
        yield return new WaitForSeconds(0.5f);
        ShowBriefing();
    }

    // ================= Dias =================
    void PrepareDay()
    {
        rng = new System.Random(Environment.TickCount + day * 97);
        today = FirstDay.AddDays(day - 1);
        flights = TravelerGen.FlightsForDay(rng);
        travelers = tutorialGame && day == 1
            ? TravelerGen.MakeTutorial(today, flights, rng, UseModels ? models : null)   // tutorial: 3 de practica
            : TravelerGen.MakeDay(day, TravelersFor(day), today, flights, rng, UseModels ? models : null);
        index = 0;
        dayGood = dayBad = dayDetained = dayPay = dayBribes = 0;
        unattended = 0;
        clockAcc = 0f;
        if (day == 3) family.grandpaSick = true;
        night = NightFor(day);
        shiftStart = night ? 22 * 60 : 6 * 60;
        ShiftEnd = shiftStart + ShiftLength(day);
        minutes = shiftStart;
        if (dayNight != null) dayNight.Apply(night);
        if (AirportAudio.Instance) AirportAudio.Instance.SetMusic(night);

        // Cada pasajero a su hueco de la cola, con su aspecto real
        // Paramos lo que quedara del dia anterior (alguien que aun se iba andando
        // y que al llegar a la salida se escondia, aunque ya estuviera en la cola nueva)
        if (guardRoutine != null) { StopCoroutine(guardRoutine); guardRoutine = null; }
        foreach (var p in pool) p.StopAllCoroutines();
        if (guard != null && guardPost != null)
        {
            guard.StopAllCoroutines();
            guard.Place(guardPost.position, guardPost.forward);
        }

        for (int i = 0; i < pool.Length; i++)
        {
            bool used = i < travelers.Count;
            pool[i].gameObject.SetActive(used);
            if (!used) continue;
            pool[i].SetLook(travelers[i].real);
            if (UseModels && travelers[i].modelo >= 0) pool[i].SetModel(models[travelers[i].modelo], modelController);
            pool[i].SetBag(travelers[i].bulto, travelers[i].bultoColor);   // cada uno con su equipaje
            var spot = queue[Mathf.Min(i, queue.Length - 1)];
            pool[i].Place(spot.position, spot.forward);
        }

        PlanEvents();
        UpdateBoard();
        poster = day >= 4 ? TravelerGen.WantedPoster(travelers, rng, UseModels ? models : null, today, flights) : null;
        if (poster != null) ui.SetWanted(true, (poster.nombre + " " + poster.Apellidos).ToUpper(), Portrait(poster));
        else ui.SetWanted(false, "", null);
        ui.SetRules(TravelerGen.RulesForDay(day), TravelerGen.NewRulesForDay(day), flights, null);
        ui.SetInspection(0);
        ui.SetTop(day, today, index, travelers.Count, mistakes, minutes, ShiftEnd);
        ui.SetMoney(money);
        ui.SetDetainAvailable(day >= 3);
        ui.SetShift(night, Hour(shiftStart) + " – " + Hour(ShiftEnd));
    }

    static string Hour(int m) => (m / 60 % 24).ToString("00") + ":" + (m % 60).ToString("00");

    void ShowBriefing()
    {
        state = State.Briefing;
        ui.ShowHud(true);
        ui.SetDecisionEnabled(false);
        var msg = Story.Morning(day, family, corruption);
        ui.ShowDayCard(day, today, TravelerGen.NewRulesForDay(day), msg.from, msg.text);
    }

    IEnumerator ReBrief()
    {
        yield return new WaitForSecondsRealtime(0.4f);
        ShowBriefing();
    }

    public void OpenWindow()
    {
        if (state != State.Briefing || Paused) return;
        ui.HideDayCard();
        StartCoroutine(NextTraveler(0.6f));
    }

    // ---------- Sucesos del dia ----------
    // VUELO CANCELADO (desde el dia 3): a media manana se cancela un vuelo; quien venga
    //   despues con ese vuelo ya no puede pasar (hay que DENEGAR).
    // INSPECCION SORPRESA (desde el dia 2): el supervisor mira los 3 pasajeros siguientes;
    //   cada acierto +5 € y cada error -10 € extra.
    void PlanEvents()
    {
        cancelledFlight = null; cancelAt = inspectAt = -1; inspectLeft = inspectGood = 0;
        if (tutorialGame && day == 1) return;
        int n = travelers.Count;
        if (day >= 3 && (forceEvents || rng.NextDouble() < 0.7))
        {
            int at = forceEvents ? 1 : Mathf.Clamp(n / 3 + rng.Next(2), 2, n - 2);
            // Un vuelo que lleve alguien que todavia no ha pasado (si no, el suceso no se nota)
            var later = new List<int>();
            for (int k = at; k < n; k++)
                if (travelers[k].flaw == Flaw.None && travelers[k].soborno == 0 && flights.Exists(f => f.code == travelers[k].vuelo)) later.Add(k);
            if (later.Count > 0)
            {
                cancelAt = at;
                cancelledFlight = travelers[later[rng.Next(later.Count)]].vuelo;
            }
        }
        if (day >= 2 && (forceEvents || rng.NextDouble() < 0.55))
        {
            int at = forceEvents ? 2 : Mathf.Clamp(n / 2 + rng.Next(-1, 2), 1, n - 3);
            if (at != cancelAt) inspectAt = at;
        }
    }

    // Se dispara al llegar el pasajero indicado (al empezar su turno en la cola)
    void CheckEvents()
    {
        if (index == cancelAt && cancelledFlight != null)
        {
            // Los que quedan con ese vuelo ya no pueden volar
            for (int k = index; k < travelers.Count; k++)
                if (travelers[k].vuelo == cancelledFlight && travelers[k].flaw == Flaw.None)
                {
                    travelers[k].flaw = Flaw.FlightCancelled;
                    travelers[k].frase = Loc.T("Buenas. Voy un poco justo, mi vuelo sale enseguida.");
                }
            UpdateBoard();
            ui.SetRules(TravelerGen.RulesForDay(day), TravelerGen.NewRulesForDay(day), flights, cancelledFlight);
            if (AirportAudio.Instance) AirportAudio.Instance.Notify();
            ui.Toast(Loc.F("ÚLTIMA HORA: el vuelo {0} está CANCELADO. Quien traiga ese vuelo NO puede pasar: DENEGAR.", cancelledFlight), false, 6f, true);
            cancelAt = -1;
        }
        else if (index == inspectAt)
        {
            inspectLeft = 3; inspectGood = 0;
            ui.SetInspection(3);
            if (AirportAudio.Instance) AirportAudio.Instance.Notify();
            ui.Toast(Loc.F("INSPECCIÓN SORPRESA: el supervisor te observa en los próximos 3 pasajeros. Acierto +{0} € extra, error -{1} €.", InspectBonus, InspectPenalty), true, 6f, true);
            inspectAt = -1;
        }
    }

    // Cuenta un pasajero de la inspeccion (lo llama Decide)
    string InspectionResult(bool right)
    {
        if (inspectLeft <= 0) return "";
        inspectLeft--;
        if (right) { inspectGood++; dayPay += InspectBonus; }
        else dayPay -= InspectPenalty;
        ui.SetInspection(inspectLeft);
        string s = "\n" + (right ? Loc.F("Inspección: +{0} €", InspectBonus) : Loc.F("Inspección: -{0} €", InspectPenalty));
        if (inspectLeft == 0)
        {
            s += "\n" + Loc.F("Fin de la inspección: {0} de 3.", inspectGood);
            if (inspectGood == 3) Logros.Unlock("inspeccion");
        }
        return s;
    }

    void UpdateBoard()
    {
        if (board == null) return;
        var s = Loc.World("SALIDAS   DEPARTURES") + "\n";
        int h = shiftStart + 40;
        foreach (var f in flights)
        {
            s += (h / 60 % 24).ToString("00") + ":" + (h % 60).ToString("00") + "  " + f.code + "  " + Loc.World(f.dest).PadRight(11) + Loc.World(f.code == cancelledFlight ? "CANCELADO" : "EMBARCANDO") + "\n";
            h += 25 + rng.Next(0, 30);
        }
        board.text = s;
        var wt = board.GetComponent<WorldText>();
        if (wt) wt.Refresh();
    }

    // ================= Pasajeros =================
    IEnumerator NextTraveler(float delay)
    {
        state = State.Walking;
        yield return new WaitForSeconds(delay);
        if (index >= travelers.Count) { StartCoroutine(EndDay()); yield break; }
        if (minutes >= ShiftEnd)
        {
            // Se acabo el turno: los que quedan en la cola no se atienden
            unattended = travelers.Count - index;
            for (int k = index; k < travelers.Count; k++) pool[k].gameObject.SetActive(false);
            ui.Toast(Loc.F("¡Son las {0}! Se acabó el turno. {1} pasajeros sin atender.", Hour(ShiftEnd), unattended), false, 4f);
            StartCoroutine(EndDay());
            yield break;
        }

        ui.SetTop(day, today, index, travelers.Count, mistakes, minutes, ShiftEnd);
        CheckEvents();

        // El resto de la cola avanza un hueco
        for (int k = index + 1; k < travelers.Count; k++)
        {
            if (!pool[k].gameObject.activeSelf) pool[k].gameObject.SetActive(true);
            var spot = queue[Mathf.Min(k - index - 1, queue.Length - 1)];
            pool[k].StopAllCoroutines();
            pool[k].StartCoroutine(pool[k].WalkTo(new[] { spot.position }, 1.1f));
        }

        // El primero se acerca a la ventanilla
        var p = pool[index];
        if (!p.gameObject.activeSelf) p.gameObject.SetActive(true);
        Vector3 bend = Vector3.Lerp(p.transform.position, window.position, 0.5f) + Vector3.forward * 0.4f;
        yield return p.StartCoroutine(p.WalkTo(new[] { bend, window.position }, 1.3f));
        yield return p.StartCoroutine(p.TurnTo(window.forward));

        var t = travelers[index];
        if (AirportAudio.Instance) AirportAudio.Instance.Paper();
        ui.Say(t.frase);
        p.Talk(1.2f + t.frase.Length * 0.045f);   // mueve la cabeza mientras habla
        ui.ShowDocs(t, day, Portrait(t));
        yield return new WaitForSeconds(0.5f);
        ui.SetDecisionEnabled(true);
        state = State.Inspecting;
        // Tutorial: la primera vez que se juega, o si se ha elegido en el menu
        if (day == 1 && index == 0 && tutorialGame)
        {
            forceTutorial = false;
            ui.StartTutorial();
        }
        // Pistas de los pasajeros de practica
        if (tutorialGame && day == 1 && index == 1)
            ui.Toast(Loc.T("PISTA: a este pasajero le pasa algo. Inspecciona VÁLIDO HASTA en su DNI y decide."), true, 8f, true);
        if (tutorialGame && day == 1 && index == 2)
            ui.Toast(Loc.T("PISTA: sus papeles están en regla... pero fíjate bien en su equipaje en el escáner."), true, 8f, true);
    }

    // Foto del DNI: la del personaje de la foto (que en un impostor no es el que tienes delante)
    Texture2D Portrait(Traveler t)
    {
        if (!UseModels || studio == null || t.fotoModelo < 0) return null;
        return studio.Get(models[t.fotoModelo], modelController);
    }

    public void Approve() { if (state == State.Inspecting && !Paused) StartCoroutine(Decide(0)); }
    public void Deny() { if (state == State.Inspecting && !Paused) StartCoroutine(Decide(1)); }
    public void Detain() { if (state == State.Inspecting && !Paused && day >= 3) StartCoroutine(Decide(2)); }

    // kind: 0 = aprobar, 1 = denegar, 2 = detener (llama al guardia)
    IEnumerator Decide(int kind)
    {
        state = State.Deciding;
        ui.SetInspect(false);
        if (ui.TutorialActive) ui.FinishWindowTutorial();   // pasa a esperar la parte del escaner
        ui.ShowQuestions(false);
        ui.SetDecisionEnabled(false);
        var t = travelers[index];
        var p = pool[index];

        ui.Stamp(kind);
        if (AirportAudio.Instance) AirportAudio.Instance.Stamp();
        yield return new WaitForSeconds(0.55f);

        bool valid = t.flaw == Flaw.None;
        bool right;
        string msg;
        if (kind == 0 && t.soborno > 0)
        {
            // Aceptar el sobre: dinero... si nadie te ve
            corruption++;
            if (rng.NextDouble() < 0.3)
            {
                right = false;
                msg = Loc.T("¡El supervisor te ha visto coger el sobre! Te lo quita y te pone un error.");
            }
            else
            {
                dayBribes += t.soborno;
                Logros.Unlock("tentacion");
                msg = Loc.F("Te guardas el sobre: +{0} €. Nadie te ha visto... de momento.", t.soborno);
                ui.Toast(msg, true, 4f, true);
                yield return Leaving(kind, p);
                yield break;
            }
        }
        else if (kind == 0)
        {
            right = valid;
            msg = right ? Loc.F("Correcto. Todo en regla. +{0} €", PayPerTraveler)
                        : Loc.T("ERROR: has dejado pasar a alguien.") + " " + TravelerGen.Reason(t.flaw);
        }
        else if (kind == 1 && t.flaw == Flaw.Wanted)
        {
            right = false;
            msg = Loc.T("ERROR: era el fugitivo del cartel SE BUSCA y le has dejado irse. ¡Había que DETENERLE!");
        }
        else if (kind == 1)
        {
            right = !valid;
            msg = right ? Loc.T("Bien visto.") + " " + TravelerGen.Reason(t.flaw) + " +" + PayPerTraveler + " €"
                        : Loc.F("ERROR: {0} tenia todo en regla y ha perdido el vuelo.", t.nombre);
            if (right && t.Grave && day >= 3) msg += "\n" + Loc.T("(Podrías haberle detenido.)");   // DETENER existe desde el dia 3
        }
        else
        {
            right = t.Grave;
            string why = t.soborno > 0 ? Loc.T("Intento de soborno.") : TravelerGen.Reason(t.flaw);
            msg = right ? Loc.T("¡Detenido!") + " " + why + " +" + (PayPerTraveler + DetainBonus) + " €"
                        : valid ? Loc.T("ERROR: has detenido a alguien inocente.")
                                : Loc.T("ERROR: no era para detenerle, bastaba con denegar.") + " " + TravelerGen.Reason(t.flaw);
        }

        if (right)
        {
            dayGood++; totalGood++;
            dayPay += PayPerTraveler;
            if (kind == 2) { dayDetained++; totalDetained++; dayPay += DetainBonus; }
            if (kind == 2 && t.flaw == Flaw.Wanted) { dayPay += 20; msg = Loc.T("¡Fugitivo capturado! Recompensa: +40 €"); Logros.Unlock("se_busca"); }
            if (kind == 2 && t.flaw == Flaw.PhotoMismatch) Logros.Unlock("cara_a_cara");
            if (kind == 1 && t.flaw == Flaw.FlightCancelled) Logros.Unlock("al_dia");
            if (kind == 2 && t.soborno > 0) Logros.Unlock("incorruptible");
            // Racha: desde 3 aciertos seguidos, +5 € extra por cada uno
            streak++;
            bestStreak = Mathf.Max(bestStreak, streak);
            if (streak >= 3) { dayPay += StreakBonus; msg += "\n" + Loc.F("¡Racha de {0}! +{1} €", streak, StreakBonus); }
            if (streak >= 5) Logros.Unlock("imparable");
            msg += InspectionResult(true);
            ui.SetStreak(streak);
            ui.Toast(msg, true, 3.5f);
            if (AirportAudio.Instance) AirportAudio.Instance.Right();
        }
        else
        {
            dayBad++; mistakes++;
            if (streak >= 3) msg += "\n" + Loc.T("Se acabó la racha.");
            msg += InspectionResult(false);
            streak = 0;
            ui.SetStreak(0);
            ui.Toast(msg, false, 4.5f);
            if (AirportAudio.Instance) AirportAudio.Instance.Wrong();
        }

        yield return Leaving(kind, p);
    }

    // Cuando el pasajero cruza el arco detector: pitido (o alarma si lleva un arma)
    IEnumerator ArchWatch(Person p, bool weapon)
    {
        float limit = Time.time + 8f;
        while (p != null && p.gameObject.activeInHierarchy && p.transform.position.x < 2.8f && Time.time < limit) yield return null;
        if (AirportAudio.Instance) AirportAudio.Instance.Arch(weapon);
        if (weapon) ui.Toast(Loc.T("¡ALARMA en el arco! Llevaba un arma y le has dejado pasar."), false, 3.5f);
    }

    IEnumerator HideSpeechLater(float t)
    {
        yield return new WaitForSeconds(t);
        if (state != State.Inspecting) ui.HideSpeech();
    }

    // Recoge los papeles, el pasajero se va y entra el siguiente
    IEnumerator Leaving(int kind, Person p)
    {
        // Reaccion del pasajero
        var react = kind == 0 ? ReactOk : kind == 1 ? ReactNo : ReactArrest;
        ui.Say(Loc.T(react[rng.Next(react.Length)]));
        p.Talk(1.6f);
        StartCoroutine(HideSpeechLater(1.6f));
        ui.HideDocs();
        if (AirportAudio.Instance) AirportAudio.Instance.Paper();
        minutes += 4 + rng.Next(0, 6);
        ui.SetTop(day, today, index, travelers.Count, mistakes, minutes, ShiftEnd);

        // Se va: por las puertas, de vuelta, o con el guardia
        var path = kind == 0 ? approvedExit : deniedExit;
        var pts = new Vector3[path.Length];
        for (int i = 0; i < path.Length; i++) pts[i] = path[i].position;
        if (kind == 2 && guard != null)
            yield return StartCoroutine(GuardArrest(p, pts));
        else if (kind == 0 && XrayOn && EscanerUI.Instance != null)
            yield return StartCoroutine(BaggageCheck(p, travelers[index]));   // su equipaje pasa por el escaner
        else
            p.StartCoroutine(Leave(p, pts));
        if (kind == 0 && !XrayOn) StartCoroutine(ArchWatch(p, false));

        if (mistakes >= maxMistakes)
        {
            yield return new WaitForSeconds(1.6f);
            Fired();
            yield break;
        }

        // Fin del tutorial (tras los 3 pasajeros): empezar el turno de verdad, repetir o volver al menu
        ui.ConsumeTutorialEnded();
        if (tutorialGame && index >= travelers.Count - 1)
        {
            PlayerPrefs.SetInt("tutorial_visto_v4", 1);
            PlayerPrefs.Save();
            if (ui.TutorialActive) ui.SkipTutorial();
            yield return new WaitForSeconds(1.2f);
            state = State.Summary;          // nadie mas se mueve ni se puede decidir
            ui.SetDecisionEnabled(false);
            ui.ShowTutorialEnd();
            yield break;
        }

        index++;
        StartCoroutine(NextTraveler(1.2f));
    }

    // "Empezar turno" al acabar el tutorial: partida nueva desde el dia 1, sin tutorial
    static bool autoPlay, autoTutorial;
    public void TutorialStartShift()
    {
        autoPlay = true;
        Restart();
    }

    // "Repetir tutorial": se vuelve a empezar con los 3 pasajeros de practica
    public void RepeatTutorial()
    {
        autoTutorial = true;
        Restart();
    }

    // El guardia viene por detras del pasajero y se lo lleva (va detras de el, sin atravesarle)
    IEnumerator GuardArrest(Person p, Vector3[] exit)
    {
        guard.StopAllCoroutines();
        if (guardRoutine != null) { StopCoroutine(guardRoutine); guardRoutine = null; }
        Vector3 behind = window.position + new Vector3(-0.35f, 0f, 0.8f);
        // rodea la punta de la cola (sin cruzar las cintas)
        yield return guard.StartCoroutine(guard.WalkTo(new[] { new Vector3(-1.9f, 0f, 1.25f), new Vector3(-1.05f, 0f, 1.35f), behind }, 1.8f));
        yield return guard.StartCoroutine(guard.TurnTo(p.transform.position - guard.transform.position, 0.3f));
        yield return new WaitForSeconds(0.4f);
        p.StartCoroutine(Leave(p, exit));
        guardRoutine = StartCoroutine(GuardFollowAndReturn(p));
    }

    // Le acompana pisando su mismo camino (por detras) y luego vuelve a su sitio
    IEnumerator GuardFollowAndReturn(Person p)
    {
        yield return guard.StartCoroutine(guard.FollowTrail(p, 0.9f, 5.5f));
        yield return guard.StartCoroutine(guard.WalkTo(new[] { new Vector3(-2.3f, 0f, 1.2f), guardPost.position }, 1.6f));
        yield return guard.StartCoroutine(guard.TurnTo(guardPost.forward));
    }

    // Quien no debe verse: si la camara esta "en sus ojos" (eres tu), se esconde
    void StaffVisibility()
    {
        var cam = rig != null ? rig.transform.position : Vector3.zero;
        foreach (var st in new[] { boothAgent, xrayOperator })
        {
            if (st == null) continue;
            bool show = Vector3.Distance(cam, st.transform.position + Vector3.up * 1.5f) > 1.1f;
            if (st.gameObject.activeSelf != show) st.gameObject.SetActive(show);
        }
    }

    // ================= Escaner de equipaje (rayos X) =================
    // El pasajero deja la maleta en la cinta, la camara va al puesto del escaner,
    // la maleta entra en la maquina y la imagen sale en el monitor. Tu decides.
    IEnumerator BaggageCheck(Person p, Traveler t)
    {
        state = State.Baggage;
        var esc = EscanerUI.Instance;
        int variant = p.Bag != null ? p.BagVariant : t.bulto;
        Vector3 drop = new Vector3(2.25f, 0f, 0.95f);

        // ===== CINEMATICA 1: va a la cinta y deja su equipaje en una bandeja =====
        ui.CinemaHud(true);
        ui.Cinema(true, Loc.T("CONTROL DE EQUIPAJE · CINTA RX-2"), "", Loc.F("Equipaje de {0}", t.nombre + " " + t.apellido1));
        if (xrayBelt != null) StartCoroutine(rig.MoveTo(xrayBelt, 1.5f));
        yield return p.StartCoroutine(p.WalkTo(new[] { new Vector3(1.1f, 0f, 1.55f), drop }, 1.4f));
        yield return p.StartCoroutine(p.TurnTo(Vector3.back, 0.35f));
        ui.HideSpeech();
        esc.Prepare(t, variant);                 // la imagen se calcula ya (para los monitores)
        if (bag != null) bag.Mostrar(2.25f);
        if (AirportAudio.Instance) AirportAudio.Instance.Paper();
        yield return new WaitForSeconds(0.3f);
        var held = p.DetachBag();
        if (held != null && bag != null)
        {
            // La levanta y la deja tumbada en la bandeja
            bag.Pose(variant, out var tp, out var tr);
            Vector3 from = held.position;
            Quaternion r0 = held.rotation;
            for (float k = 0f; k < 1f; k += Time.deltaTime / 0.8f)
            {
                float e = k * k * (3f - 2f * k);
                held.position = Vector3.Lerp(from, tp, e) + Vector3.up * Mathf.Sin(e * Mathf.PI) * 0.28f;
                held.rotation = Quaternion.Slerp(r0, tr, e);
                yield return null;
            }
            bag.Hold(held, variant);
            if (AirportAudio.Instance) AirportAudio.Instance.Tray();   // golpe en la bandeja
        }
        yield return new WaitForSeconds(0.4f);

        // El pasajero cruza el arco y espera al final de la cinta
        p.StartCoroutine(p.WalkTo(new[] { new Vector3(2.0f, 0f, 1.6f), new Vector3(3.8f, 0f, 1.6f), new Vector3(6.75f, 0f, 1.0f) }, 1.15f));
        StartCoroutine(ArchWatch(p, false));

        // ===== CINEMATICA 2: la bandeja entra en la maquina, vamos al puesto y al monitor =====
        if (xrayView != null) StartCoroutine(rig.MoveTo(xrayView, 1.8f));
        if (bag != null) yield return bag.Rodar(4.6f, 0.7f);
        else yield return new WaitForSeconds(2.5f);
        SetMonitors(esc.Texture);
        if (AirportAudio.Instance) AirportAudio.Instance.Arch(false);   // pitido del escaner
        yield return new WaitForSeconds(0.5f);
        if (xrayScreen != null) yield return rig.MoveTo(xrayScreen, 0.9f);
        ui.Cinema(false);
        ui.CinemaHud(false);

        // ===== Tu turno: revisar la imagen =====
        xrayChoice = -1;
        esc.Show(t, day, variant);
        state = State.Scanning;
        if (ui.ScannerTutorialPending) { ui.StartScannerTutorial(); xrayTipShown = true; }
        if (!xrayTipShown)
        {
            xrayTipShown = true;
            esc.Hint(Loc.T("PRIMER EQUIPAJE: busca ARMAS (azul oscuro / negro) o DROGAS (naranja muy oscuro). Si lo ves, tócalo y pulsa REGISTRAR (R). Si no, DEJAR PASAR (A)."), true);
        }
        while (xrayChoice < 0) yield return null;
        state = State.Baggage;
        bool marked = esc.MarkedDanger(t.peligro);
        esc.Hide();
        ui.CinemaHud(true);   // planos de la salida de la maleta: sin portapapeles ni botones

        // 4) Resultado
        bool danger = t.peligro != null;
        bool grave = danger && TravelerGen.PeligroGrave(t.peligro);
        bool arrest = false;
        if (xrayChoice == 1 && danger)
        {
            int pay = grave ? PayPerTraveler + DetainBonus : 5;
            if (marked) pay += 5;
            dayPay += pay;
            if (grave) { dayDetained++; totalDetained++; arrest = guard != null; }
            Logros.Unlock("rayos_x");
            ui.Toast(Loc.F("¡Bien visto! Llevaba {0}. El guardia se lo lleva detenido.", TravelerGen.NombreObjeto(t.peligro)) +
                     " +" + pay + " €" + (marked ? " " + Loc.T("(incluye +5 € por señalarlo)") : ""), true, 4f);
            if (AirportAudio.Instance) AirportAudio.Instance.Right();
        }
        else if (xrayChoice == 1)
        {
            dayPay -= 5;
            minutes += 8;
            ui.Toast(Loc.T("Registro sin motivo: la maleta estaba limpia. El pasajero pierde tiempo y se queja. -5 €"), false, 4f, true);
        }
        else if (danger)
        {
            dayBad++; mistakes++;
            streak = 0; ui.SetStreak(0);                 // un fallo en el escaner tambien corta la racha
            ui.Toast(Loc.F("ERROR: has dejado pasar {0} por el escáner.", TravelerGen.NombreObjeto(t.peligro)) +
                     (grave ? " " + Loc.T("¡Lo han pillado en la puerta de embarque!") : ""), false, 4.5f);
            if (AirportAudio.Instance) { AirportAudio.Instance.Wrong(); if (grave) AirportAudio.Instance.Arch(true); }
        }
        else ui.Toast(Loc.T("Equipaje limpio. Buen viaje."), true, 2f, true);
        ui.SetTop(day, today, index, travelers.Count, mistakes, minutes, ShiftEnd);

        // 5) La maleta sale de la maquina y la camara vuelve a la cabina
        //    (si hay detencion, antes miramos desde el puesto como se lo lleva el guardia)
        // Desde el monitor vamos a ver la salida de la maleta: si se lo llevan, vista del puesto;
        // si no, de cerca al final de la cinta para ver como recoge su equipaje
        var shot = !arrest && xrayPickup != null ? xrayPickup : xrayView;
        if (shot != null) StartCoroutine(rig.MoveTo(shot, 1.0f));
        if (bag != null) yield return bag.Rodar(6.45f, 0.9f);
        if (arrest)
        {
            yield return StartCoroutine(GuardEscort(p));
            if (bag != null) bag.Ocultar();   // el equipaje se queda requisado
            p.ClearBag();
            yield return new WaitForSeconds(3.5f);   // se ve como se lo lleva (el guardia detras)
            ui.CinemaHud(false);
            yield return rig.BackToSeat(1.2f);
        }
        else
        {
            // Va hasta el final de la cinta, recoge su equipaje de la bandeja y se va a las puertas
            while (p.Walking) yield return null;
            yield return p.StartCoroutine(p.WalkTo(new[] { new Vector3(6.45f, 0f, 0.95f) }, 1.1f));
            yield return p.StartCoroutine(p.TurnTo(Vector3.back, 0.25f));
            yield return new WaitForSeconds(0.2f);
            var back = bag != null ? bag.Release() : null;
            if (back != null)
            {
                // La coge de la bandeja (arco suave hasta donde la lleva)
                Vector3 from = back.position;
                Quaternion r0 = back.rotation;
                p.GiveBag(back);                       // calcula su sitio final...
                Vector3 to = back.position;
                Quaternion r1 = back.rotation;
                var parent = back.parent;
                back.SetParent(null, true);
                for (float k = 0f; k < 1f; k += Time.deltaTime / 0.7f)
                {
                    float e = k * k * (3f - 2f * k);
                    back.position = Vector3.Lerp(from, to, e) + Vector3.up * Mathf.Sin(e * Mathf.PI) * 0.25f;
                    back.rotation = Quaternion.Slerp(r0, r1, e);
                    yield return null;
                }
                back.SetParent(parent, true);          // ...y se queda enganchada
                back.SetPositionAndRotation(to, r1);
            }
            if (bag != null) bag.Ocultar();
            p.StopAllCoroutines();
            p.StartCoroutine(Leave(p, new[] { new Vector3(9f, 0f, 6f), new Vector3(12f, 0f, 11f) }));
            yield return new WaitForSeconds(1.4f);   // se ve como se va con su equipaje
            ui.CinemaHud(false);
            yield return rig.BackToSeat(1.2f);
        }
    }

    // Pone la imagen de rayos X en las pantallas 3D del puesto
    void SetMonitors(Texture2D tex)
    {
        if (xrayMonitors == null || tex == null) return;
        foreach (var r in xrayMonitors)
        {
            if (r == null) continue;
            var m = r.material;
            m.SetTexture("_BaseMap", tex);
            m.SetTexture("_EmissionMap", tex);
            m.SetColor("_BaseColor", Color.white);
            m.SetColor("_EmissionColor", Color.white * 0.9f);
            m.EnableKeyword("_EMISSION");
        }
    }

    public void XrayDecision(int choice)
    {
        if (state != State.Scanning || Paused) return;
        var esc = EscanerUI.Instance;
        if (esc == null || !esc.Ready) return;
        if (ui.TutorialActive) ui.SkipTutorial();   // decidir termina el tutorial
        if (AirportAudio.Instance) AirportAudio.Instance.Stamp();
        xrayChoice = choice;
    }

    // El guardia va hasta el final de la cinta, se pone detras del pasajero y se lo lleva
    IEnumerator GuardEscort(Person p)
    {
        guard.StopAllCoroutines();
        if (guardRoutine != null) { StopCoroutine(guardRoutine); guardRoutine = null; }
        p.StopAllCoroutines();
        Vector3 behind = p.transform.position + new Vector3(-0.1f, 0f, 0.8f);
        yield return guard.StartCoroutine(guard.WalkTo(new[] { new Vector3(-1.9f, 0f, 1.25f), new Vector3(1.0f, 0f, 1.35f), new Vector3(2.0f, 0f, 1.6f), new Vector3(3.8f, 0f, 1.6f), new Vector3(5.8f, 0f, 1.8f), behind }, 1.8f));
        yield return guard.StartCoroutine(guard.TurnTo(p.transform.position - guard.transform.position, 0.25f));
        yield return p.StartCoroutine(p.TurnTo(guard.transform.position - p.transform.position, 0.3f));
        yield return new WaitForSeconds(0.5f);
        var exit = new List<Vector3> { new Vector3(3.8f, 0f, 1.6f), new Vector3(2.0f, 0f, 1.6f), new Vector3(-0.9f, 0f, 1.2f) };
        for (int i = 1; i < deniedExit.Length; i++) exit.Add(deniedExit[i].position);
        p.StartCoroutine(Leave(p, exit.ToArray()));
        guardRoutine = StartCoroutine(GuardFollowAndReturn(p));
    }

    // ================= Preguntas al pasajero =================
    public void ToggleQuestions()
    {
        if (state != State.Inspecting || Paused) return;
        ui.ShowQuestions(!ui.QuestionsOpen);
    }

    public void Ask(int q)
    {
        if (state != State.Inspecting || Paused) return;
        var t = travelers[index];
        ui.ShowQuestions(false);
        ui.Say(q == 0 ? t.respNacimiento : q == 1 ? t.respDestino : t.respMotivo);
        pool[index].Talk(1.8f);
    }

    // ================= Modo inspeccion =================
    public void ToggleInspect()
    {
        if (state != State.Inspecting || Paused) return;
        ui.SetInspect(!ui.Inspecting);
    }

    public struct CheckResult
    {
        public bool valid;          // se pueden comparar esos dos datos
        public bool discrepancy;    // hay algo que no cuadra
        public string message, excuse;
    }

    // Compara dos datos del pasajero actual (b es null para la foto y el numero de DNI)
    public CheckResult Compare(string a, string b)
    {
        var t = travelers[index];
        var r = new CheckResult { valid = true };
        bool Pair(string x, string y) => (a == x && b == y) || (a == y && b == x);

        if (a == "foto")
        {
            bool same = t.modelo >= 0 ? t.modelo == t.fotoModelo
                      : t.real.hair == t.foto.hair && t.real.glasses == t.foto.glasses && t.real.beard == t.foto.beard;
            r.discrepancy = !same;
            r.message = same ? Loc.T("La persona coincide con la foto.") : Loc.T("DISCREPANCIA: la persona no se parece a la foto.");
            r.excuse = Loc.T("¡Soy yo! Es que la foto es de hace años...");
        }
        else if (a == "num")
        {
            bool ok = System.Text.RegularExpressions.Regex.IsMatch(t.docNum, "^[0-9]{8}[A-Z]$");
            r.discrepancy = !ok;
            r.message = ok ? Loc.T("El número de DNI tiene un formato correcto.") : Loc.T("DISCREPANCIA: el número de DNI no tiene 8 cifras y una letra.");
            r.excuse = Loc.T("Es un DNI nuevo, por eso tiene ese número tan raro.");
        }
        else if (a == "pais")
        {
            if (day < 4) { r.discrepancy = false; r.message = Loc.T("Hoy no se piden visados."); }
            else if (!t.Extranjero) { r.discrepancy = false; r.message = Loc.T("Es español: no necesita visado."); }
            else
            {
                r.discrepancy = !t.visado;
                r.message = t.visado ? Loc.T("Es extranjero y trae visado.") : Loc.T("DISCREPANCIA: es extranjero y no trae visado.");
                r.excuse = Loc.T("¿Visado? Vengo solo de turismo, nadie me dijo nada...");
            }
        }
        else if (a == "cartel")
        {
            if (poster == null) { r.discrepancy = false; r.message = Loc.T("Hoy no hay cartel de SE BUSCA."); }
            else
            {
                bool him = t.flaw == Flaw.Wanted;
                r.discrepancy = him;
                r.message = him ? Loc.T("¡ES LA PERSONA DEL CARTEL SE BUSCA!") : Loc.T("No es la persona del cartel.");
                r.excuse = Loc.T("¿Yo? Se equivoca de persona...");
            }
        }
        else if (a == "rayos")
        {
            bool weapon = t.maleta.Contains("pistola") || t.maleta.Contains("cuchillo");
            r.discrepancy = weapon;
            r.message = weapon ? Loc.T("DISCREPANCIA: ¡hay un ARMA en la maleta!") : Loc.T("El equipaje está limpio.");
            r.excuse = Loc.T("Eso... eso no es mío. ¡Me lo han metido!");
        }
        else if (Pair("visa", "hoy"))
        {
            bool ok = t.visaCaduca.Date >= today.Date;
            r.discrepancy = !ok;
            r.message = ok ? Loc.T("El visado está en vigor.") : Loc.T("DISCREPANCIA: el visado está caducado.");
            r.excuse = Loc.T("Lo renové... bueno, iba a renovarlo.");
        }
        else if (Pair("nombre", "tnombre") || Pair("apellidos", "tnombre"))
        {
            bool same = (t.apellido1 + "/" + t.nombre).ToUpper() == t.bpNombre;
            r.discrepancy = !same;
            r.message = same ? Loc.T("El nombre coincide en los dos papeles.") : Loc.T("DISCREPANCIA: el nombre de la tarjeta no es el del DNI.");
            r.excuse = Loc.T("Ah, eso... me sacó el billete un amigo y se equivocó.");
        }
        else if (Pair("caduca", "hoy"))
        {
            bool ok = t.caduca.Date >= today.Date;
            r.discrepancy = !ok;
            r.message = ok ? Loc.T("El documento está en vigor.") : Loc.T("DISCREPANCIA: el documento está caducado.");
            r.excuse = Loc.T("Vaya... no me había dado cuenta de que estaba caducado.");
        }
        else if (Pair("tfecha", "hoy"))
        {
            bool ok = t.bpFecha.Date == today.Date;
            r.discrepancy = !ok;
            r.message = ok ? Loc.T("La tarjeta de embarque es para hoy.") : Loc.T("DISCREPANCIA: la tarjeta no es para hoy.");
            r.excuse = Loc.T("¿Seguro? Juraría que mi vuelo era hoy...");
        }
        else if (Pair("tvuelo", "vuelos"))
        {
            bool cancelled = t.vuelo == cancelledFlight && cancelAt < 0;
            bool ok = flights.Exists(f => f.code == t.vuelo) && !cancelled;
            r.discrepancy = !ok;
            r.message = ok ? Loc.T("Ese vuelo sale hoy.")
                      : cancelled ? Loc.T("DISCREPANCIA: ese vuelo está CANCELADO.")
                      : Loc.T("DISCREPANCIA: ese vuelo no está en las salidas de hoy.");
            r.excuse = Loc.T("Mi vuelo sale... más tarde. Creo.");
        }
        else
        {
            r.valid = false;
            r.message = Loc.T("Esos dos datos no se pueden comparar. Prueba otra pareja.");
        }
        return r;
    }

    public void FoundDiscrepancy(string excuse)
    {
        if (AirportAudio.Instance) AirportAudio.Instance.Wrong();
        ui.Say(excuse);
        if (index < travelers.Count) pool[index].Talk(2f);
        ui.SetInspect(false);
    }

    static IEnumerator Leave(Person p, Vector3[] pts)
    {
        yield return p.WalkTo(pts, 1.5f);
        p.gameObject.SetActive(false);
    }

    // ================= Fin del dia y final =================
    IEnumerator EndDay()
    {
        state = State.Summary;
        yield return new WaitForSeconds(1f);
        ui.SetDecisionEnabled(false);

        // Cuentas: sueldo (+ sobres) menos gastos de casa. Comida, calefaccion y medicinas se pueden dejar sin pagar.
        accountLines = new List<AccountLine>
        {
            new AccountLine { key = "sueldo", what = Loc.F("Sueldo ({0} aciertos{1})", dayGood, dayDetained > 0 ? Loc.F(", {0} detenidos", dayDetained) : ""), euros = dayPay },
        };
        if (dayBribes > 0) accountLines.Add(new AccountLine { key = "sobres", what = Loc.T("Sobres..."), euros = dayBribes });
        accountLines.Add(new AccountLine { key = "alquiler", what = Loc.T("Alquiler"), euros = -25 });
        accountLines.Add(new AccountLine { key = "comida", what = Loc.T("Comida"), euros = -15, optional = true });
        accountLines.Add(new AccountLine { key = "calefaccion", what = Loc.T("Calefacción"), euros = -10, optional = true });
        if (family.grandpaSick && !family.grandpaCured)
            accountLines.Add(new AccountLine { key = "medicinas", what = Loc.T("Medicinas del abuelo"), euros = -20, optional = true });

        string text = unattended > 0 ? Loc.F("Se te acabó el tiempo: {0} pasajeros sin atender (no cobras por ellos).", unattended)
            : dayBad == 0 ? Loc.T("Turno perfecto. El jefe está contento.")
            : Loc.F("Llevas {0} de {1} errores. Con {1} te despiden.", mistakes, maxMistakes);
        text += "\n" + Loc.F("Toca un gasto para dejar de pagarlo. Familia: {0}.", family.Status());
        if (dayBad == 0 && mistakes > 0) text += "\n" + Loc.T("Día perfecto: se te perdona un error.");
        if (bestStreak >= 3) text += "\n" + Loc.F("Mejor racha: {0} aciertos seguidos.", bestStreak);
        if (dayBad == 0 && dayGood >= 4) Logros.Unlock("ojo_halcon");
        Logros.Unlock("primer_dia");
        ui.ShowSummary(day, dayGood, dayBad, dayDetained, text, day >= days && !endless, accountLines, money + DayTotal());
    }

    int DayTotal()
    {
        int t = 0;
        foreach (var l in accountLines) if (l.on) t += l.euros;
        return t;
    }

    public void ToggleExpense(string key)
    {
        if (state != State.Summary) return;
        var l = accountLines.Find(x => x.key == key);
        if (l == null || !l.optional) return;
        l.on = !l.on;
        ui.SetAccounts(accountLines, money + DayTotal());
    }

    bool Paid(string key)
    {
        var l = accountLines.Find(x => x.key == key);
        return l != null && l.on;
    }

    public void AfterSummary()
    {
        if (state != State.Summary || Paused) return;
        ui.HideSummary();

        // Se paga lo elegido y la familia reacciona
        money += DayTotal();
        ui.SetMoney(money);
        family.hungryDays = Paid("comida") ? 0 : family.hungryDays + 1;
        family.coldDays = Paid("calefaccion") ? 0 : family.coldDays + 1;
        if (family.grandpaSick && !family.grandpaCured)
        {
            if (Paid("medicinas")) { family.sickUnpaid = 0; if (day >= 4) { family.grandpaCured = true; Logros.Unlock("abuelo"); } }
            else family.sickUnpaid++;
        }

        // Un dia sin errores te perdona uno
        if (dayBad == 0 && mistakes > 0) mistakes--;

        if (money < 0) { End(false, Loc.T("SIN DINERO"), Loc.F("No pudiste pagar el alquiler y os han echado del piso.\nAguantaste hasta el día {0}.", day)); return; }
        if (family.Gone) { End(false, Loc.T("TU FAMILIA SE HA IDO"), Loc.T("Lucía y el abuelo se han ido a vivir con tu hermana.\nNo podían más con el hambre, el frío y la enfermedad.")); return; }
        if (day >= days && !endless) { Final(); return; }
        StartCoroutine(NextDay());
    }

    IEnumerator NextDay()
    {
        ui.Black(true);
        yield return new WaitForSeconds(0.7f);
        day++;
        PrepareDay();
        if (!tutorialGame || day > 1) SaveGame();          // se puede seguir otro dia desde aqui
        if (endless && day >= 8) Logros.Unlock("adicto");
        if (AirportAudio.Instance) AirportAudio.Instance.Whoosh();
        yield return new WaitForSeconds(0.3f);
        ui.Black(false);
        ShowBriefing();
    }

    void Fired()
    {
        End(false, Loc.T("DESPEDIDO"), Loc.F("Has cometido {0} errores en el control.\nLlegaste al día {1} con {2} aciertos.", mistakes, day, totalGood));
    }

    // Final despues del ultimo dia: depende de lo que hayas hecho
    void Final()
    {
        string stats = "\n" + Loc.F("{0} aciertos · {1} errores · {2} detenidos · {3} € ahorrados", totalGood, mistakes, totalDetained, money)
                     + "\n" + Loc.F("Mejor racha: {0} aciertos seguidos.", bestStreak);
        if (corruption < 2) Logros.Unlock("ascendido");
        if (corruption >= 2) Logros.Unlock("investigado");
        else if (mistakes == 0 && corruption == 0) Logros.Unlock("empleado");
        if (corruption >= 2)
            End(false, Loc.T("INVESTIGADO"), Loc.F("Asuntos Internos encontró {0} sobres en tus cuentas.\nPierdes el trabajo... y tendrás que dar explicaciones a un juez.", corruption) + stats);
        else if (mistakes == 0 && corruption == 0)
            End(true, Loc.T("EMPLEADO DEL MES"), Loc.T("Ni un solo error en todo el mes. Te ascienden a jefe de turno.") + stats, true);
        else
            End(true, Loc.T("ASCENDIDO"), Loc.F("Has completado los {0} días y tu familia está bien.", days) + stats, true);
    }

    // Despues de ganar: seguir trabajando en modo infinito
    public void ContinueEndless()
    {
        if (state != State.Over || endless) return;
        endless = true;
        ui.HideFinal();
        StartCoroutine(NextDay());
    }

    void End(bool win, string title, string text, bool canContinue = false)
    {
        state = State.Over;
        DeleteSave();                                   // se acabo esta partida (el modo infinito guarda de nuevo al dia siguiente)
        // Record (se guarda en el ordenador)
        int bestDay = PlayerPrefs.GetInt("record_dia_v2", 0), bestMoney = PlayerPrefs.GetInt("record_dinero_v2", int.MinValue);
        bool newRecord = !cheated && (day > bestDay || (day == bestDay && money > bestMoney));
        if (newRecord)
        {
            PlayerPrefs.SetInt("record_dia_v2", day);
            PlayerPrefs.SetInt("record_dinero_v2", money);
            PlayerPrefs.Save();
            text += "\n\n" + Loc.T("¡NUEVO RÉCORD!");
        }
        ui.SetDecisionEnabled(false);
        if (endless && !win) text += "\n" + Loc.F("Modo infinito: llegaste al día {0}.", day);
        ui.ShowFinal(win, title, text, canContinue);
    }

    // ================= Partida guardada (al empezar cada dia) =================
    public static bool HasSave => PlayerPrefs.GetInt("partida_dia", 0) > 1;

    void SaveGame()
    {
        PlayerPrefs.SetInt("partida_dia", day);
        PlayerPrefs.SetInt("partida_dinero", money);
        PlayerPrefs.SetInt("partida_errores", mistakes);
        PlayerPrefs.SetInt("partida_aciertos", totalGood);
        PlayerPrefs.SetInt("partida_detenidos", totalDetained);
        PlayerPrefs.SetInt("partida_sobres", corruption);
        PlayerPrefs.SetInt("partida_racha", bestStreak);
        PlayerPrefs.SetInt("partida_infinito", endless ? 1 : 0);
        PlayerPrefs.SetInt("partida_trampa", cheated ? 1 : 0);
        PlayerPrefs.SetString("partida_familia", family.hungryDays + "," + family.coldDays + "," + (family.grandpaSick ? 1 : 0) + "," + family.sickUnpaid + "," + (family.grandpaCured ? 1 : 0));
        PlayerPrefs.Save();
    }

    static void DeleteSave()
    {
        PlayerPrefs.DeleteKey("partida_dia");
        PlayerPrefs.Save();
    }

    // Boton CONTINUAR del menu: sigue la partida guardada al principio de su dia
    public void ContinueGame()
    {
        if (state != State.Menu || !HasSave) return;
        state = State.Intro;
        StartCoroutine(ContinueRoutine());
    }

    IEnumerator ContinueRoutine()
    {
        ui.ShowStart(false);
        tutorialGame = false;
        day = PlayerPrefs.GetInt("partida_dia");
        money = PlayerPrefs.GetInt("partida_dinero");
        mistakes = PlayerPrefs.GetInt("partida_errores");
        totalGood = PlayerPrefs.GetInt("partida_aciertos");
        totalDetained = PlayerPrefs.GetInt("partida_detenidos");
        corruption = PlayerPrefs.GetInt("partida_sobres");
        bestStreak = PlayerPrefs.GetInt("partida_racha");
        endless = PlayerPrefs.GetInt("partida_infinito") == 1;
        cheated = PlayerPrefs.GetInt("partida_trampa") == 1;
        streak = 0;
        family = new Story.Family();
        var f = PlayerPrefs.GetString("partida_familia", "0,0,0,0,0").Split(',');
        if (f.Length == 5)
        {
            int.TryParse(f[0], out family.hungryDays);
            int.TryParse(f[1], out family.coldDays);
            family.grandpaSick = f[2] == "1";
            int.TryParse(f[3], out family.sickUnpaid);
            family.grandpaCured = f[4] == "1";
        }
        ui.Black(true);
        yield return new WaitForSeconds(0.5f);
        PrepareDay();
        ui.SetMoney(money);
        yield return rig.BackToSeat(0.05f);
        ui.Black(false);
        if (AirportAudio.Instance) AirportAudio.Instance.Whoosh();
        yield return new WaitForSeconds(0.4f);
        ShowBriefing();
    }

    // ================= Pausa, reinicio y salir =================
    public void SetPaused(bool on)
    {
        if (state == State.Menu || state == State.Over || state == State.Intro) return;
        Paused = on;
        Time.timeScale = on ? 0f : 1f;
        AudioListener.pause = on;
        ui.ShowPause(on);
    }

    public void Restart()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
