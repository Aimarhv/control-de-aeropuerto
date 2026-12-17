using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEditor;

// =====================================================================
// CONTENIDO DE LA ESCENA: CONTROL DE SEGURIDAD DE UN AEROPUERTO
// Todo lo de la Hierarchy se crea aqui (lo llama AutoBuilder).
// Ejes: la cabina esta en el centro y desde dentro miras hacia +Z (el cristal).
//   - Cola de pasajeros: hacia -X, delante de la cabina.
//   - Los aprobados se van por el arco detector hacia +X (puertas).
//   - Los denegados vuelven por -X, junto al guardia.
// =====================================================================
public static class SceneContent
{
    const int PoolSize = 10;   // como mucho 10 pasajeros al dia

    public static void Build()
    {
        Atmosphere();

        var terminal = Group(null, "Terminal");
        Structure(Group(terminal, "Estructura"));
        Decoration(Group(terminal, "Decoracion"), out TextMesh board);
        Booth(Group(terminal, "Cabina"));
        Queue(Group(terminal, "Cola"));
        Scanner(Group(terminal, "Arco detector"), out var bagProp, out var xrayView, out var xrayScreen, out var xrayBelt, out var xrayPickup, out var xrayMonitors);
        var guard = Guard(terminal, out Transform guardPost);

        // Puntos por donde andan los pasajeros
        var nav = Group(null, "Puntos pasajeros");
        var window = Point(nav, "Ventanilla", new Vector3(0f, 0f, 1.3f), Vector3.back);
        var queue = new Transform[PoolSize];
        for (int i = 0; i < PoolSize; i++)
            queue[i] = Point(nav, "Cola " + (i + 1), new Vector3(-1.6f - i * 0.95f, 0f, 2.4f), Vector3.right);
        var okPath = Path(Group(nav, "Salida aprobados"), new[]
        {
            new Vector3(1.2f, 0f, 1.6f), new Vector3(2.8f, 0f, 1.6f), new Vector3(5.5f, 0f, 2.6f), new Vector3(9f, 0f, 6f), new Vector3(12f, 0f, 11f)
        });
        var noPath = Path(Group(nav, "Salida denegados"), new[]
        {
            new Vector3(-0.9f, 0f, 1.2f), new Vector3(-12.5f, 0f, 1.2f), new Vector3(-13.5f, 0f, 6f), new Vector3(-14.5f, 0f, 11f)
        });

        // Pasajeros (se reutilizan cada dia)
        var people = Group(null, "Pasajeros");
        var pool = new Person[PoolSize];
        for (int i = 0; i < PoolSize; i++)
        {
            pool[i] = MakePerson(people, "Pasajero " + (i + 1), Mats.Get("Persona", Color.white, 0.3f), true);
            pool[i].transform.position = queue[i].position;
            pool[i].transform.rotation = queue[i].rotation;
        }

        var rig = CameraRigObj();

        // Personal: el agente de la cabina (de pie tras la mesa) y el operador del escaner
        var staff = Group(null, "Personal");
        var agent = MakePerson(staff, "Agente cabina", null, false);
        agent.transform.SetPositionAndRotation(new Vector3(0f, 0f, -0.75f), Quaternion.identity);     // en la silla de la cabina
        var op = MakePerson(staff, "Operadora rayos X", null, false);
        op.transform.SetPositionAndRotation(new Vector3(5.9f, 0f, -1.6f), Quaternion.identity);      // en la silla del puesto
        agent.mirar = op.mirar = false;   // estan trabajando: no miran alrededor

        Crowd(Group(null, "Gente de fondo"));

        var game = new GameObject("Partida").AddComponent<SecurityGame>();
        game.pool = pool;
        game.window = window;
        game.queue = queue;
        game.approvedExit = okPath;
        game.deniedExit = noPath;
        game.rig = rig;
        game.board = board;
        game.guard = guard;
        game.guardPost = guardPost;
        game.boothAgent = agent;
        game.xrayOperator = op;
        game.bag = bagProp;
        game.xrayView = xrayView;
        game.xrayScreen = xrayScreen;
        game.xrayBelt = xrayBelt;
        game.xrayPickup = xrayPickup;
        game.xrayMonitors = xrayMonitors;

        // Personajes de Mixamo (Assets/Modelos). Si no hay, se usan los munecos de piezas.
        if (ModelSetup.Prepare(out var passengers, out var guardModel, out var ctrl))
        {
            game.models = passengers.ToArray();
            game.guardModel = guardModel;
            game.modelController = ctrl;
            game.studio = Studio();
            game.walkClipSpeed = ModelSetup.WalkSpeed;
            game.staffAgent = ModelSetup.Agent;
            game.staffOperator = ModelSetup.Operator;
            game.staffAgentCtrl = ModelSetup.AgentController;
            game.staffOperatorCtrl = ModelSetup.OperatorController;
            Debug.Log("[Mi juego] Personajes de Mixamo: " + passengers.Count + " pasajeros" + (guardModel != null ? " + guardia" : ""));
        }

        game.dayNight = DayNightObj();

        Sound();
        Interface();
    }

    // ================= Gente de fondo: sentada esperando y paseando =================
    static void Crowd(Transform p)
    {
        // Asientos de la sala de espera (ver Decoration): filas en x0 = -11 y 4; la fila 0 mira hacia la cabina (-Z),
        // la fila 1 esta girada y mira al ventanal (+Z). Asiento i: x = i * 1.05 + 0.45
        var seats = new (float x0, int row, int i)[] { (-11f, 0, 1), (-11f, 0, 4), (-11f, 1, 2), (-11f, 1, 6), (4f, 0, 0), (4f, 0, 3), (4f, 1, 1), (4f, 1, 5) };
        int k = 0;
        foreach (var s in seats)
        {
            float cx = s.i * 1.05f + 0.45f;
            Vector3 pos; Quaternion rot;
            if (s.row == 0) { pos = new Vector3(s.x0 + cx, -0.03f, 10f + 0.06f); rot = Quaternion.Euler(0f, 180f, 0f); }
            else { pos = new Vector3(s.x0 + 7.4f - cx, -0.03f, 12.2f - 0.06f); rot = Quaternion.identity; }
            var f = MakePerson(p, "Sentado " + (++k), null, false);
            f.transform.SetPositionAndRotation(pos, rot);
            var fig = f.gameObject.AddComponent<Figurante>();
            fig.seated = true;
            fig.pick = k * 3;
        }

        // Paseando por delante del ventanal (sin pasar por los pilares ni las plantas)
        var routes = new[]
        {
            new[] { new Vector3(-15f, 0f, 17.6f), new Vector3(-6f, 0f, 17.2f), new Vector3(3f, 0f, 17.8f), new Vector3(13.5f, 0f, 17.4f) },
            new[] { new Vector3(-15.5f, 0f, 19.8f), new Vector3(-4f, 0f, 20.2f), new Vector3(6f, 0f, 19.6f), new Vector3(14.5f, 0f, 20f) },
            new[] { new Vector3(-12f, 0f, 15.8f), new Vector3(-2f, 0f, 16.2f), new Vector3(10f, 0f, 15.9f) },
        };
        for (int i = 0; i < 6; i++)
        {
            var f = MakePerson(p, "Paseante " + (i + 1), null, false);
            var fig = f.gameObject.AddComponent<Figurante>();
            fig.route = routes[i % routes.Length];
            fig.pick = i * 5 + 1;
            f.transform.position = fig.route[0];
        }
    }

    // ================= Luz y postprocesado =================
    static void Atmosphere()
    {
        RenderSettings.skybox = null;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.62f, 0.66f, 0.75f);
        RenderSettings.ambientEquatorColor = new Color(0.5f, 0.5f, 0.55f);
        RenderSettings.ambientGroundColor = new Color(0.22f, 0.22f, 0.25f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogStartDistance = 40f;    // dentro no hay bruma; fuera, la pista y las colinas se pierden
        RenderSettings.fogEndDistance = 320f;
        RenderSettings.fogColor = new Color(0.58f, 0.62f, 0.7f);

        // Amanecer entrando por los ventanales
        var sunGo = new GameObject("Sol amanecer");
        sunGo.transform.rotation = Quaternion.Euler(28f, 200f, 0f);
        var sun = sunGo.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = new Color(1f, 0.78f, 0.6f);
        sun.intensity = 0.9f;
        sun.shadows = LightShadows.Soft;

        // Reflejos del suelo brillante
        var probeGo = new GameObject("Reflejos");
        probeGo.transform.position = new Vector3(0f, 3f, 5f);
        var probe = probeGo.AddComponent<ReflectionProbe>();
        probe.mode = ReflectionProbeMode.Realtime;
        probe.refreshMode = ReflectionProbeRefreshMode.OnAwake;
        probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.NoTimeSlicing;
        probe.size = new Vector3(40f, 7.2f, 32f);           // justo la terminal: reflejos con perspectiva (box projection)
        probe.center = new Vector3(0f, 0.55f, 1f);
        probe.boxProjection = true;
        probe.resolution = 512;
        probe.hdr = true;

        EnsureFolder("Assets/Settings");
        const string path = "Assets/Settings/ControlVolumen.asset";
        AssetDatabase.DeleteAsset(path);
        var profile = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(profile, path);
        var bloom = profile.Add<Bloom>(true);
        bloom.threshold.Override(0.95f);
        bloom.intensity.Override(0.7f);
        bloom.scatter.Override(0.65f);
        var vig = profile.Add<Vignette>(true);
        vig.intensity.Override(0.28f);
        vig.smoothness.Override(0.4f);
        var ca = profile.Add<ColorAdjustments>(true);
        ca.postExposure.Override(0.45f);
        ca.contrast.Override(8f);
        ca.saturation.Override(4f);
        var tone = profile.Add<Tonemapping>(true);
        tone.mode.Override(TonemappingMode.ACES);   // aspecto de pelicula
        var wb = profile.Add<WhiteBalance>(true);
        wb.temperature.Override(4f);
        var smh = profile.Add<ShadowsMidtonesHighlights>(true);
        smh.shadows.Override(new Vector4(0.97f, 1f, 1.04f, 0f));   // sombras un pelin frias
        var grain = profile.Add<FilmGrain>(true);
        grain.type.Override(FilmGrainLookup.Thin1);
        grain.intensity.Override(0.04f);   // poco grano: las letras se ven mas limpias
        foreach (var comp in profile.components) AssetDatabase.AddObjectToAsset(comp, profile);
        EditorUtility.SetDirty(profile);

        var vol = new GameObject("Postprocesado").AddComponent<Volume>();
        vol.isGlobal = true;
        vol.sharedProfile = profile;
    }

    // ================= Suelo, paredes, techo, pilares =================
    // La terminal mide 40 x 32 m (x -20..20, z -10..22). El ventanal esta en z = 22.
    static void Structure(Transform p)
    {
        Texturas.Terrazo(out var tFloor, out var nFloor);
        Texturas.Paneles(out var tWall, out var nWall);
        Texturas.Lamas(out var tCeil, out var nCeil);

        // Suelo de terrazo pulido (baldosas de 80 cm: la textura cubre 3,2 m)
        var floor = Mats.Tex("SueloTerrazo", tFloor, nFloor, new Vector2(40f / 3.2f, 32f / 3.2f), Color.white, 1f, 0.35f);
        var wallSide = Mats.Tex("ParedLateral", tWall, nWall, new Vector2(32f / 2.4f, 7f / 2.4f), Color.white, 1f, 0.6f);
        var wallBack = Mats.Tex("ParedFondo", tWall, nWall, new Vector2(40f / 2.4f, 7f / 2.4f), Color.white, 1f, 0.6f);
        var pillar = Mats.Tex("PilarPaneles", tWall, nWall, new Vector2(1f, 7f / 2.4f), Color.white, 1f, 0.6f);
        var ceiling = Mats.Tex("TechoLamas", tCeil, nCeil, new Vector2(40f / 2.4f, 32f / 2.4f), Color.white, 1f, 0.8f);
        var steel = Mats.Get("Acero", new Color(0.55f, 0.58f, 0.62f), 0.75f, 0.8f);
        var beamMat = Mats.Get("VigaBlanca", new Color(0.88f, 0.89f, 0.9f), 0.45f, 0.2f);
        var kick = Mats.Get("Rodapie", new Color(0.16f, 0.17f, 0.19f), 0.6f, 0.6f);
        var stripe = Mats.Glow("TiraLuz", new Color(1f, 0.97f, 0.9f), 2.2f);
        var housing = Mats.Get("CarcasaLuz", new Color(0.2f, 0.21f, 0.23f), 0.5f, 0.6f);
        var down = Mats.Glow("Downlight", new Color(1f, 0.95f, 0.86f), 1.1f);   // poco brillo: no deslumbra encima del pasajero
        var glass = Mats.Glass("CristalVentanal", new Color(0.72f, 0.84f, 0.9f, 0.08f));
        var frame = Mats.Get("MarcoVentanal", new Color(0.22f, 0.24f, 0.27f), 0.6f, 0.7f);

        Box(p, "Suelo", new Vector3(0f, -0.1f, 6f), new Vector3(40f, 0.2f, 32f), floor, true);

        // Techo de lamas + vigas + lineas de luz colgadas
        Box(p, "Techo", new Vector3(0f, 7.1f, 6f), new Vector3(40f, 0.2f, 32f), ceiling, false);
        for (float z = -6f; z <= 20f; z += 6.5f)
            Box(p, "Viga", new Vector3(0f, 6.75f, z), new Vector3(40f, 0.5f, 0.35f), beamMat, false);
        for (int z = -8; z <= 20; z += 4)
        {
            Box(p, "Carcasa luz", new Vector3(0f, 6.62f, z + 1.6f), new Vector3(34.2f, 0.12f, 0.3f), housing, false);
            Box(p, "Tira de luz", new Vector3(0f, 6.555f, z + 1.6f), new Vector3(34f, 0.02f, 0.18f), stripe, false);
            foreach (float x in new[] { -12f, 0f, 12f })
                Cyl(p, "Cable", new Vector3(x, 6.85f, z + 1.6f), 0.008f, 0.4f, steel);
        }

        // Focos empotrados que dejan circulos de luz en el suelo (Forward+ aguanta muchas luces)
        var lights = Group(p, "Focos techo");
        for (float x = -14f; x <= 14f; x += 7f)
            for (float z = -5f; z <= 19f; z += 8f)
            {
                if (Mathf.Abs(x) < 1f) continue;   // en el centro no: atravesaria la cabina y deslumbra encima del pasajero
                Cyl(lights, "Downlight", new Vector3(x, 6.99f, z), 0.18f, 0.02f, down);
                var l = new GameObject("Foco techo").AddComponent<Light>();
                l.transform.SetParent(lights, false);
                l.transform.position = new Vector3(x, 6.9f, z);
                l.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                l.type = LightType.Spot;
                l.range = 11f;
                l.spotAngle = 95f;
                l.innerSpotAngle = 30f;
                l.intensity = 2.2f;
                l.color = new Color(1f, 0.93f, 0.84f);
                // Los focos que caen sobre la cola, la ventanilla y el escaner dan sombra (la gente no "flota")
                bool near = Mathf.Abs(Mathf.Abs(x) - 7f) < 0.1f && (Mathf.Abs(z - 3f) < 0.1f || Mathf.Abs(z - 11f) < 0.1f);
                l.shadows = near ? LightShadows.Soft : LightShadows.None;
                l.shadowStrength = 0.65f;
            }

        // Paredes con paneles y rodapie oscuro
        Box(p, "Pared fondo", new Vector3(0f, 3.5f, -10f), new Vector3(40f, 7f, 0.3f), wallBack, true);
        // La pared izquierda tiene el hueco de la salida (z 6,9 - 11,1; alto 2,8): tres trozos
        // con su propia escala de textura para que los paneles midan lo mismo que en el resto
        Box(p, "Pared izquierda", new Vector3(-20f, 3.5f, -1.55f), new Vector3(0.3f, 7f, 16.9f),
            Mats.Tex("ParedLateralA", tWall, nWall, new Vector2(16.9f / 2.4f, 7f / 2.4f), Color.white, 1f, 0.6f), true);
        Box(p, "Pared izquierda", new Vector3(-20f, 3.5f, 16.55f), new Vector3(0.3f, 7f, 10.9f),
            Mats.Tex("ParedLateralB", tWall, nWall, new Vector2(10.9f / 2.4f, 7f / 2.4f), Color.white, 1f, 0.6f), true);
        Box(p, "Pared izquierda", new Vector3(-20f, 4.9f, 9f), new Vector3(0.3f, 4.2f, 4.2f),
            Mats.Tex("ParedLateralC", tWall, nWall, new Vector2(4.2f / 2.4f, 4.2f / 2.4f), Color.white, 1f, 0.6f), true);
        Box(p, "Pared derecha", new Vector3(20f, 3.5f, 6f), new Vector3(0.3f, 7f, 32f), wallSide, true);
        Box(p, "Rodapie", new Vector3(-19.83f, 0.08f, -1.55f), new Vector3(0.04f, 0.16f, 16.9f), kick, false);
        Box(p, "Rodapie", new Vector3(-19.83f, 0.08f, 16.55f), new Vector3(0.04f, 0.16f, 10.9f), kick, false);
        Vestibulo(p, tFloor, nFloor, tWall, nWall, tCeil, nCeil, frame, kick);
        Box(p, "Rodapie", new Vector3(19.83f, 0.08f, 6f), new Vector3(0.04f, 0.16f, 32f), kick, false);

        // Muro cortina de cristal (de suelo a techo) con montantes y travesanos
        var win = Group(p, "Ventanal");
        Box(win, "Zocalo", new Vector3(0f, 0.12f, 22f), new Vector3(40f, 0.24f, 0.3f), frame, true);
        Box(win, "Remate superior", new Vector3(0f, 6.9f, 22f), new Vector3(40f, 0.4f, 0.4f), frame, false);
        for (float x = -20f; x <= 20f; x += 2.5f)
            Box(win, "Montante", new Vector3(x, 3.5f, 22f), new Vector3(0.09f, 7f, 0.28f), frame, false);
        foreach (float y in new[] { 2.6f, 5.0f })
            Box(win, "Travesano", new Vector3(0f, y, 22f), new Vector3(40f, 0.07f, 0.22f), frame, false);
        var pane = Box(win, "Cristal", new Vector3(0f, 3.5f, 22.02f), new Vector3(40f, 6.8f, 0.02f), glass, false);
        pane.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;

        // Pilares: revestidos, con base y capitel de acero
        for (int x = -16; x <= 16; x += 8)
        {
            if (x == 0) continue;
            for (int z = 6; z <= 14; z += 8)
            {
                Cyl(p, "Pilar", new Vector3(x, 3.5f, z), 0.45f, 7f, pillar);
                Cyl(p, "Pilar base", new Vector3(x, 0.15f, z), 0.48f, 0.3f, steel);
                Cyl(p, "Pilar capitel", new Vector3(x, 6.4f, z), 0.48f, 0.2f, steel);
            }
        }

        Exterior(Group(p, "Exterior"));
    }

    // ================= Fuera: cielo, pista, aviones, pasarela, torre =================
    static void Exterior(Transform p)
    {
        Texturas.Hormigon(out var tCon, out var nCon);
        var apron = Mats.Tex("PistaHormigon", tCon, nCon, new Vector2(240f / 10f, 140f / 10f), Color.white, 1f, 0.5f);
        var paint = Mats.Get("PinturaAmarilla", new Color(0.95f, 0.72f, 0.1f), 0.3f);
        var white = Mats.Get("PinturaBlanca", new Color(0.9f, 0.9f, 0.88f), 0.3f);
        var grass = Mats.Get("Cesped", new Color(0.32f, 0.4f, 0.24f), 0.1f);
        var far = Mats.Get("Lejos", new Color(0.42f, 0.46f, 0.52f), 0.1f);
        var building = Mats.Get("EdificioLejos", new Color(0.62f, 0.64f, 0.67f), 0.4f);
        var darkGlass = Mats.Get("CristalOscuro", new Color(0.12f, 0.16f, 0.2f), 0.9f, 0.3f);
        var steel = Mats.Get("Acero", new Color(0.55f, 0.58f, 0.62f), 0.75f, 0.8f);

        // Cielo de fondo (degradado) + resplandor del horizonte (lo tinta DiaNoche)
        var skyTex = Texturas.Cielo();
        var sky = Mats.Glow("CieloAzul", new Color(0.25f, 0.38f, 0.7f), 1f);
        sky.SetTexture("_BaseMap", skyTex);
        sky.SetTexture("_EmissionMap", skyTex);
        Box(p, "Cielo alto", new Vector3(0f, 50f, 150f), new Vector3(460f, 140f, 1f), sky, false).GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        var glowTex = Texturas.Horizonte();
        var glow = Mats.Glass("CieloAmanecer", new Color(0.95f, 0.55f, 0.35f, 1f));
        glow.SetFloat("_Smoothness", 0f);
        glow.SetTexture("_BaseMap", glowTex);
        glow.SetTexture("_EmissionMap", glowTex);
        glow.EnableKeyword("_EMISSION");
        glow.SetColor("_EmissionColor", new Color(0.95f, 0.55f, 0.35f) * 1.1f);
        Box(p, "Cielo bajo", new Vector3(0f, 14f, 148f), new Vector3(460f, 50f, 0.5f), glow, false).GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;

        // Plataforma de hormigon y lineas pintadas
        Box(p, "Plataforma", new Vector3(0f, -0.12f, 92f), new Vector3(240f, 0.2f, 140f), apron, false);
        Box(p, "Cesped", new Vector3(0f, -0.13f, 175f), new Vector3(460f, 0.2f, 60f), grass, false);
        Box(p, "Linea rodaje", new Vector3(0f, 0.005f, 62f), new Vector3(240f, 0.01f, 0.25f), paint, false);
        Box(p, "Linea rodaje", new Vector3(0f, 0.005f, 118f), new Vector3(240f, 0.01f, 0.25f), paint, false);
        Box(p, "Linea entrada", new Vector3(-14f, 0.005f, 42f), new Vector3(0.25f, 0.01f, 40f), paint, false);
        Box(p, "Linea entrada", new Vector3(14f, 0.005f, 42f), new Vector3(0.25f, 0.01f, 40f), paint, false);
        Box(p, "Linea parada", new Vector3(-14f, 0.005f, 28f), new Vector3(4f, 0.01f, 0.3f), white, false);
        Box(p, "Pista", new Vector3(0f, -0.11f, 132f), new Vector3(240f, 0.2f, 22f), Mats.Get("Asfalto", new Color(0.2f, 0.2f, 0.21f), 0.25f), false);
        for (float x = -110f; x <= 110f; x += 12f)
            Box(p, "Marca pista", new Vector3(x, 0.005f, 132f), new Vector3(6f, 0.01f, 0.4f), white, false);

        // Luces de pista (se ven sobre todo de noche)
        var edgeWhite = Mats.Glow("LuzPistaBlanca", new Color(1f, 0.95f, 0.8f), 4f);
        var edgeBlue = Mats.Glow("LuzRodajeAzul", new Color(0.2f, 0.45f, 1f), 4f);
        for (float x = -110f; x <= 110f; x += 8f)
        {
            Sphere(p, "Luz pista", new Vector3(x, 0.2f, 121f), 0.25f, edgeWhite);
            Sphere(p, "Luz pista", new Vector3(x, 0.2f, 143f), 0.25f, edgeWhite);
            Sphere(p, "Luz rodaje", new Vector3(x + 4f, 0.15f, 64f), 0.18f, edgeBlue);
        }

        // Aviones: uno de lado en la plataforma y otro aparcado en la pasarela
        Airplane(p, "Avion Skyline", new Vector3(6f, 0f, 50f), 90f, new Color(0.08f, 0.42f, 0.52f));
        Airplane(p, "Avion pasarela", new Vector3(-14f, 0f, 52f), 180f, new Color(0.72f, 0.12f, 0.16f));
        Airplane(p, "Avion lejos", new Vector3(-60f, 0f, 132f), 90f, new Color(0.15f, 0.2f, 0.45f));
        p.Find("Avion lejos").gameObject.AddComponent<AvionRodando>();   // va rodando por la pista

        // Pasarela de embarque (finger) hasta la puerta delantera del avion
        var bridge = Group(p, "Pasarela");
        var bMat = Mats.Get("Pasarela", new Color(0.7f, 0.72f, 0.74f), 0.5f, 0.3f);
        Box(bridge, "Tunel", new Vector3(-17.6f, 4.2f, 29f), new Vector3(2.8f, 2.8f, 14f), bMat, false);
        Box(bridge, "Cristales", new Vector3(-16.18f, 4.5f, 29f), new Vector3(0.05f, 1.0f, 13f), darkGlass, false);
        Box(bridge, "Cabezal", new Vector3(-17.2f, 4.2f, 36.6f), new Vector3(3.6f, 3f, 2.2f), bMat, false);
        Cyl(bridge, "Pata", new Vector3(-17.6f, 1.4f, 33f), 0.25f, 2.8f, steel);
        Box(bridge, "Ruedas", new Vector3(-17.6f, 0.4f, 33f), new Vector3(2.2f, 0.8f, 1f), Mats.Get("Negro", new Color(0.04f, 0.04f, 0.05f), 0.6f), false);

        // Vehiculos de pista: tractor con carros de maletas y camion de combustible
        var veh = Group(p, "Vehiculos");
        var yellowV = Mats.Get("VehiculoAmarillo", new Color(0.95f, 0.7f, 0.1f), 0.45f);
        var whiteV = Mats.Get("VehiculoBlanco", new Color(0.92f, 0.92f, 0.9f), 0.5f);
        var black = Mats.Get("Negro", new Color(0.04f, 0.04f, 0.05f), 0.6f);
        Box(veh, "Tractor", new Vector3(-2f, 0.7f, 40f), new Vector3(2.4f, 1.2f, 1.6f), yellowV, false);
        Box(veh, "Cabina tractor", new Vector3(-2.5f, 1.6f, 40f), new Vector3(1.1f, 0.8f, 1.4f), darkGlass, false);
        for (int i = 0; i < 3; i++)
        {
            float x = 0.8f + i * 3f;
            Box(veh, "Carro", new Vector3(x, 0.6f, 40f), new Vector3(2.4f, 0.15f, 1.5f), Mats.Get("CarroGris", new Color(0.4f, 0.42f, 0.45f), 0.4f), false);
            Box(veh, "Maletas", new Vector3(x, 1.05f, 40f), new Vector3(2f, 0.75f, 1.3f), Mats.Get("Maletas", new Color(0.18f, 0.2f, 0.26f), 0.4f), false);
            Box(veh, "Ruedas", new Vector3(x, 0.25f, 40f), new Vector3(1.8f, 0.5f, 1.6f), black, false);
        }
        Box(veh, "Camion", new Vector3(22f, 1.4f, 38f), new Vector3(3f, 2.2f, 2.4f), whiteV, false);
        Cyl(veh, "Cisterna", new Vector3(27f, 1.8f, 38f), 1.2f, 7f, whiteV).transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
        Box(veh, "Ruedas", new Vector3(25f, 0.45f, 38f), new Vector3(9f, 0.9f, 2.2f), black, false);

        // Torres de focos de la plataforma (con luz real de noche)
        var lamp = Mats.Glow("FocoPista", new Color(1f, 0.85f, 0.6f), 5f);
        foreach (var x in new[] { -34f, 32f })
        {
            Cyl(p, "Mastil", new Vector3(x, 12f, 72f), 0.3f, 24f, steel);
            Box(p, "Focos mastil", new Vector3(x, 24f, 72f), new Vector3(3f, 0.8f, 0.8f), lamp, false);
            var l = new GameObject("Foco pista").AddComponent<Light>();
            l.transform.SetParent(p, false);
            l.transform.position = new Vector3(x, 23.5f, 72f);
            l.transform.rotation = Quaternion.LookRotation(new Vector3(x * 0.2f, 0f, 48f) - l.transform.position);
            l.type = LightType.Spot;
            l.range = 70f;
            l.spotAngle = 75f;
            l.intensity = 6f;
            l.color = new Color(1f, 0.82f, 0.58f);
            l.enabled = false;   // DiaNoche la enciende de noche
        }

        // Torre de control y edificios lejanos
        var tower = Group(p, "Torre de control");
        tower.position = new Vector3(-48f, 0f, 112f);
        Cyl(tower, "Fuste", new Vector3(0f, 17f, 0f), 2.4f, 34f, building);
        Cyl(tower, "Cabina", new Vector3(0f, 36.5f, 0f), 5f, 5f, darkGlass);
        Cyl(tower, "Tejado", new Vector3(0f, 39.3f, 0f), 5.6f, 0.6f, building);
        Cyl(tower, "Antena", new Vector3(0f, 42f, 0f), 0.15f, 5f, steel);
        Sphere(tower, "Baliza", new Vector3(0f, 44.6f, 0f), 0.35f, Mats.Glow("Baliza", new Color(1f, 0.1f, 0.05f), 6f));
        Box(p, "Hangar", new Vector3(55f, 9f, 118f), new Vector3(60f, 18f, 30f), building, false);
        Box(p, "Hangar puerta", new Vector3(55f, 7f, 102.9f), new Vector3(50f, 14f, 0.2f), Mats.Get("PuertaHangar", new Color(0.5f, 0.53f, 0.57f), 0.4f, 0.4f), false);
        Box(p, "Terminal B", new Vector3(-95f, 6f, 70f), new Vector3(40f, 12f, 60f), darkGlass, false);
        Box(p, "Terminal B tejado", new Vector3(-95f, 12.3f, 70f), new Vector3(42f, 0.6f, 62f), building, false);

        // Colinas al fondo (se pierden en la bruma)
        var hills = new[] { new Vector3(-150f, 0f, 145f), new Vector3(-70f, 0f, 146f), new Vector3(10f, 0f, 146f), new Vector3(90f, 0f, 145f), new Vector3(170f, 0f, 146f) };
        for (int i = 0; i < hills.Length; i++)
            Prim(p, PrimitiveType.Sphere, "Colina", hills[i], new Vector3(110f + i * 9f, 18f + (i % 3) * 7f, 10f), far);
    }

    // Avion de pasajeros hecho con piezas (fuselaje de unos 38 m, como un A320)
    static void Airplane(Transform parent, string name, Vector3 pos, float yaw, Color livery)
    {
        var body = Mats.Get("AvionBlanco", new Color(0.92f, 0.93f, 0.94f), 0.7f, 0.1f);
        var belly = Mats.Get("AvionGris", new Color(0.62f, 0.64f, 0.68f), 0.6f, 0.2f);
        var paint = Mats.Get("Librea " + name, livery, 0.6f);
        var dark = Mats.Get("VentanasAvion", new Color(0.05f, 0.06f, 0.08f), 0.9f);
        var engine = Mats.Get("Motor", new Color(0.85f, 0.86f, 0.88f), 0.7f, 0.5f);
        var black = Mats.Get("Negro", new Color(0.04f, 0.04f, 0.05f), 0.6f);

        var a = Group(parent, name);
        a.position = pos;
        a.rotation = Quaternion.Euler(0f, yaw, 0f);
        const float H = 3.6f;   // altura del eje del fuselaje

        Cyl(a, "Fuselaje", new Vector3(0f, H, 0f), 2f, 30f, body).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        Prim(a, PrimitiveType.Sphere, "Morro", new Vector3(0f, H - 0.1f, 15f), new Vector3(4f, 3.9f, 7f), body);
        Prim(a, PrimitiveType.Sphere, "Cola", new Vector3(0f, H + 0.4f, -15.5f), new Vector3(3.6f, 3.4f, 11f), body);
        Box(a, "Barriga", new Vector3(0f, H - 1.55f, 0f), new Vector3(3f, 0.9f, 28f), belly, false);
        Box(a, "Cabina pilotos", new Vector3(0f, H + 0.75f, 17.4f), new Vector3(2.2f, 0.45f, 0.6f), dark, false).transform.localRotation = Quaternion.Euler(-30f, 0f, 0f);
        foreach (float sx in new[] { -1f, 1f })
        {
            Box(a, "Ventanillas", new Vector3(sx * 1.98f, H + 0.45f, 0f), new Vector3(0.04f, 0.28f, 26f), dark, false);
            Box(a, "Franja", new Vector3(sx * 1.92f, H - 0.55f, -1f), new Vector3(0.12f, 0.5f, 30f), paint, false);
            Box(a, "Puerta", new Vector3(sx * 1.99f, H + 0.1f, 12.5f), new Vector3(0.03f, 1.9f, 0.9f), belly, false);

            // Ala en flecha con diedro
            var wing = Group(a, "Ala");
            wing.localPosition = new Vector3(sx * 1.6f, H - 1.1f, 1f);
            wing.localRotation = Quaternion.Euler(0f, sx * 28f, sx * -5f);
            Box(wing, "Ala", new Vector3(sx * 8.5f, 0f, 0f), new Vector3(17f, 0.35f, 4.2f), body, false);
            Box(wing, "Winglet", new Vector3(sx * 17f, 1f, -0.8f), new Vector3(0.2f, 2.2f, 1.4f), paint, false);

            // Motor bajo el ala
            var eng = Group(a, "Motor");
            eng.localPosition = new Vector3(sx * 5.8f, H - 2.4f, 4.2f);
            Cyl(eng, "Gondola", Vector3.zero, 1.1f, 4.2f, engine).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Cyl(eng, "Toma", new Vector3(0f, 0f, 2.1f), 0.95f, 0.05f, black).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Box(eng, "Pilon", new Vector3(0f, 1f, -0.3f), new Vector3(0.3f, 1f, 3f), body, false);

            // Estabilizador horizontal
            var st = Group(a, "Estabilizador");
            st.localPosition = new Vector3(sx * 1.2f, H + 0.6f, -16.5f);
            st.localRotation = Quaternion.Euler(0f, sx * 32f, 0f);
            Box(st, "Plano", new Vector3(sx * 3.2f, 0f, 0f), new Vector3(6.4f, 0.22f, 2.4f), body, false);
        }
        // Deriva (cola vertical) con los colores de la aerolinea
        var fin = Group(a, "Deriva");
        fin.localPosition = new Vector3(0f, H + 1.6f, -16f);
        fin.localRotation = Quaternion.Euler(-38f, 0f, 0f);
        Box(fin, "Deriva", new Vector3(0f, 3f, 0f), new Vector3(0.35f, 6.5f, 3.6f), paint, false);
        // Tren de aterrizaje
        foreach (var w in new[] { new Vector3(0f, 0.55f, 12.5f), new Vector3(-2.6f, 0.6f, -0.5f), new Vector3(2.6f, 0.6f, -0.5f) })
        {
            Cyl(a, "Pata tren", w + Vector3.up * 0.9f, 0.12f, 1.8f, belly);
            Cyl(a, "Rueda", w, 0.55f, 0.5f, black).transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
        }
    }

    // ================= Salida: puertas automaticas, vestibulo y calle =================
    // Antes era un cristal pegado a la pared con un panel luminoso detras (parecia una puerta
    // contra un muro). Ahora hay hueco de verdad: doble puerta corredera, un vestibulo de 3,4 m
    // y al fondo la acera, la calzada, un taxi y el cielo, asi se ve profundidad al mirar.
    static void Vestibulo(Transform p, Texture2D tFloor, Texture2D nFloor, Texture2D tWall, Texture2D nWall,
                          Texture2D tCeil, Texture2D nCeil, Material frame, Material kick)
    {
        var v = Group(p, "Salida");
        const float xa = -20.15f, xb = -23.5f, zc = 9f, w = 4.2f;   // de la pared interior a la exterior
        float len = xa - xb, xm = (xa + xb) * 0.5f;

        var suelo = Mats.Tex("SueloVestibulo", tFloor, nFloor, new Vector2(len / 3.2f, w / 3.2f), Color.white, 1f, 0.35f);
        var pared = Mats.Tex("ParedVestibulo", tWall, nWall, new Vector2(len / 2.4f, 2.9f / 2.4f), Color.white, 1f, 0.6f);
        var techo = Mats.Tex("TechoVestibulo", tCeil, nCeil, new Vector2(len / 2.4f, w / 2.4f), Color.white, 1f, 0.8f);
        var felpudo = Mats.Get("Felpudo", new Color(0.07f, 0.075f, 0.08f), 0.05f);
        var cristal = Mats.Glass("CristalPuerta", new Color(0.72f, 0.86f, 0.92f, 0.12f));
        var acero = Mats.Get("Acero", new Color(0.55f, 0.58f, 0.62f), 0.75f, 0.8f);
        var verde = Mats.Glow("LuzSalida", new Color(0.1f, 0.75f, 0.35f), 1.6f);
        var luz = Mats.Glow("Downlight", new Color(1f, 0.95f, 0.86f), 1.1f);

        // Caja del vestibulo
        Box(v, "Suelo vestibulo", new Vector3(xm, -0.1f, zc), new Vector3(len + 0.3f, 0.2f, w + 0.2f), suelo, true);
        Box(v, "Felpudo", new Vector3(xm, 0.006f, zc), new Vector3(len - 0.6f, 0.012f, w - 0.6f), felpudo, false);
        Box(v, "Techo vestibulo", new Vector3(xm, 2.85f, zc), new Vector3(len + 0.3f, 0.1f, w + 0.2f), techo, false);
        foreach (float z in new[] { zc - w * 0.5f - 0.05f, zc + w * 0.5f + 0.05f })
        {
            Box(v, "Pared vestibulo", new Vector3(xm, 1.4f, z), new Vector3(len + 0.3f, 2.9f, 0.1f), pared, true);
            Box(v, "Rodapie", new Vector3(xm, 0.08f, z + (z < zc ? 0.06f : -0.06f)), new Vector3(len, 0.16f, 0.02f), kick, false);
        }
        Box(v, "Luz vestibulo", new Vector3(xm, 2.79f, zc), new Vector3(1.4f, 0.02f, 1.4f), luz, false);
        var lgo = new GameObject("Luz vestibulo");
        lgo.transform.SetParent(v, false);
        lgo.transform.position = new Vector3(xm, 2.5f, zc);
        var l = lgo.AddComponent<Light>();
        l.type = LightType.Point; l.range = 5f; l.intensity = 1.4f; l.color = new Color(1f, 0.95f, 0.88f);
        l.shadows = LightShadows.None;

        // Dos juegos de puertas correderas (dentro y fuera): marco perimetral + 4 hojas con tirador
        foreach (float x in new[] { -19.86f, xb })
        {
            Box(v, "Marco salida", new Vector3(x, 2.72f, zc), new Vector3(0.14f, 0.16f, w), frame, false);
            Box(v, "Marco salida", new Vector3(x, 1.4f, zc - w * 0.5f + 0.05f), new Vector3(0.14f, 2.8f, 0.1f), frame, false);
            Box(v, "Marco salida", new Vector3(x, 1.4f, zc + w * 0.5f - 0.05f), new Vector3(0.14f, 2.8f, 0.1f), frame, false);
            Box(v, "Montante central", new Vector3(x, 1.4f, zc), new Vector3(0.12f, 2.8f, 0.08f), frame, true);
            Box(v, "Guia", new Vector3(x, 0.01f, zc), new Vector3(0.1f, 0.02f, w), acero, false);
            for (int i = 0; i < 4; i++)
            {
                float z0 = zc - w * 0.5f + 0.1f + i * 1.0f + (i >= 2 ? 0f : 0f);
                float zm = z0 + 0.5f;
                var hoja = Box(v, "Hoja puerta", new Vector3(x, 1.32f, zm), new Vector3(0.03f, 2.6f, 0.96f), cristal, false);
                hoja.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                // perfil de aluminio de la hoja
                Box(v, "Perfil", new Vector3(x, 2.6f, zm), new Vector3(0.05f, 0.05f, 0.96f), acero, false);
                Box(v, "Perfil", new Vector3(x, 0.05f, zm), new Vector3(0.05f, 0.08f, 0.96f), acero, false);
                Box(v, "Perfil", new Vector3(x, 1.32f, z0 + 0.02f), new Vector3(0.05f, 2.6f, 0.04f), acero, false);
                Box(v, "Perfil", new Vector3(x, 1.32f, z0 + 0.98f), new Vector3(0.05f, 2.6f, 0.04f), acero, false);
                // franja de seguridad (para no chocar contra el cristal)
                Box(v, "Franja", new Vector3(x, 1.05f, zm), new Vector3(0.035f, 0.06f, 0.9f), Mats.Get("FranjaPuerta", new Color(0.85f, 0.87f, 0.9f), 0.4f), false);
                // tirador vertical junto al borde que se abre
                float zt = (i % 2 == 0) ? z0 + 0.88f : z0 + 0.12f;
                foreach (float dx in new[] { -0.05f, 0.05f })
                    Box(v, "Tirador", new Vector3(x + dx, 1.05f, zt), new Vector3(0.02f, 0.6f, 0.025f), acero, false);
            }
            // Sensor de apertura encima de cada puerta
            Box(v, "Sensor", new Vector3(x + (x > -21f ? 0.09f : -0.09f), 2.62f, zc), new Vector3(0.06f, 0.06f, 0.3f), Mats.Get("PanelOscuro", new Color(0.05f, 0.06f, 0.08f), 0.6f), false);
        }

        // Cartel verde de SALIDA encima del hueco, mirando a la terminal
        var cartel = Group(v, "Cartel salida");
        cartel.position = new Vector3(-19.78f, 3.15f, zc);
        cartel.rotation = Quaternion.Euler(0f, 90f, 0f);
        Box(cartel, "Caja", Vector3.zero, new Vector3(1.6f, 0.45f, 0.08f), Mats.Get("VerdeSalida", new Color(0.02f, 0.42f, 0.18f), 0.5f), false);
        Box(cartel, "Borde", new Vector3(0f, 0f, -0.01f), new Vector3(1.7f, 0.55f, 0.06f), verde, false);
        var t = Text(cartel, "Texto", new Vector3(0f, 0f, 0.05f), "SALIDA", 0.055f, Color.white, TextAnchor.MiddleCenter);
        t.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);

        // Fuera: acera, bordillo, calzada, taxi esperando y cielo
        Texturas.Hormigon(out var tCon, out var nCon);
        var acera = Mats.Tex("Acera", tCon, nCon, new Vector2(4f, 12f), new Color(0.78f, 0.78f, 0.76f), 0.6f, 0.4f);
        var asfalto = Mats.Get("Asfalto", new Color(0.12f, 0.125f, 0.13f), 0.25f);
        var linea = Mats.Get("PinturaBlanca", new Color(0.9f, 0.9f, 0.88f), 0.3f);
        Box(v, "Acera", new Vector3(-27f, -0.05f, zc), new Vector3(7f, 0.2f, 40f), acera, false);
        Box(v, "Bordillo", new Vector3(-30.55f, 0.02f, zc), new Vector3(0.2f, 0.24f, 40f), Mats.Get("Bordillo", new Color(0.6f, 0.6f, 0.58f), 0.3f), false);
        Box(v, "Calzada", new Vector3(-37f, -0.1f, zc), new Vector3(13f, 0.2f, 40f), asfalto, false);
        for (float z = -10f; z <= 28f; z += 4f)
            Box(v, "Linea calzada", new Vector3(-37f, 0.005f, z), new Vector3(0.15f, 0.01f, 2f), linea, false);
        // Marquesina exterior sobre la puerta
        Box(v, "Marquesina", new Vector3(-25.2f, 3.1f, zc), new Vector3(3.6f, 0.15f, 7f), frame, false);
        foreach (float z in new[] { zc - 3.2f, zc + 3.2f })
            Cyl(v, "Poste", new Vector3(-26.8f, 1.5f, z), 0.06f, 3.05f, acero);
        // Taxi aparcado (formas simples)
        var taxi = Group(v, "Taxi");
        taxi.position = new Vector3(-32.2f, 0f, zc + 1.2f);
        var carroceria = Mats.Get("TaxiBlanco", new Color(0.88f, 0.88f, 0.86f), 0.8f, 0.3f);
        var lunas = Mats.Get("CristalOscuro", new Color(0.12f, 0.16f, 0.2f), 0.9f, 0.3f);
        var rueda = Mats.Get("Neumatico", new Color(0.05f, 0.05f, 0.05f), 0.2f);
        Box(taxi, "Carroceria", new Vector3(0f, 0.6f, 0f), new Vector3(1.8f, 0.6f, 4.5f), carroceria, false);
        Box(taxi, "Cabina", new Vector3(0f, 1.15f, -0.2f), new Vector3(1.6f, 0.5f, 2.4f), lunas, false);
        Box(taxi, "Techo", new Vector3(0f, 1.42f, -0.2f), new Vector3(1.55f, 0.05f, 2.2f), carroceria, false);
        Box(taxi, "Luz taxi", new Vector3(0f, 1.52f, -0.2f), new Vector3(0.35f, 0.14f, 0.12f), Mats.Glow("LuzTaxi", new Color(0.3f, 0.95f, 0.4f), 1.5f), false);
        foreach (var r in new[] { new Vector3(0.85f, 0.32f, 1.45f), new Vector3(-0.85f, 0.32f, 1.45f), new Vector3(0.85f, 0.32f, -1.45f), new Vector3(-0.85f, 0.32f, -1.45f) })
            Cyl(taxi, "Rueda", r, 0.32f, 0.25f, rueda).transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
        // Edificios bajos al otro lado de la calle y cielo detras
        var edif = Mats.Get("EdificioLejos", new Color(0.62f, 0.64f, 0.67f), 0.4f);
        Box(v, "Parking", new Vector3(-48f, 6f, zc - 6f), new Vector3(8f, 12f, 30f), edif, false);
        for (int i = 0; i < 4; i++)
            Box(v, "Planta parking", new Vector3(-43.9f, 1.6f + i * 3f, zc - 6f), new Vector3(0.1f, 0.9f, 30f), lunas, false);
        var cieloTex = Texturas.Cielo();
        var cielo = Mats.Glow("CieloSalida", new Color(0.25f, 0.38f, 0.7f), 1f);
        cielo.SetTexture("_BaseMap", cieloTex);
        cielo.SetTexture("_EmissionMap", cieloTex);
        Box(v, "Cielo salida", new Vector3(-60f, 15f, zc), new Vector3(1f, 50f, 140f), cielo, false).GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
    }

    // ================= Panel de salidas, asientos, carteles, tiendas =================
    static void Decoration(Transform p, out TextMesh board)
    {
        var dark = Mats.Get("PanelOscuro", new Color(0.05f, 0.06f, 0.08f), 0.6f);
        var frame = Mats.Get("Acero", new Color(0.55f, 0.58f, 0.62f), 0.75f, 0.8f);
        var chrome = Mats.Get("Cromado", new Color(0.8f, 0.82f, 0.85f), 0.9f, 1f);
        var seat = Mats.Get("Asiento", new Color(0.09f, 0.1f, 0.12f), 0.55f);
        var plant = Mats.Get("Planta", new Color(0.16f, 0.36f, 0.18f), 0.25f);
        var pot = Mats.Get("Maceta", new Color(0.2f, 0.21f, 0.23f), 0.5f, 0.3f);
        var signBg = Mats.Get("CartelGrisOscuro", new Color(0.09f, 0.1f, 0.12f), 0.5f);
        var yellow = new Color(1f, 0.78f, 0.08f);

        // Panel de salidas (se rellena cada dia)
        var b = Group(p, "Panel de salidas");
        b.position = new Vector3(0f, 4.3f, 15f);
        Box(b, "Marco", Vector3.zero, new Vector3(8.4f, 3f, 0.25f), frame, false);
        Box(b, "Pantalla", new Vector3(0f, 0f, -0.13f), new Vector3(8f, 2.7f, 0.02f), dark, false);
        board = Text(b, "Texto", new Vector3(-3.75f, 1.2f, -0.16f), "SALIDAS", 0.05f, new Color(1f, 0.75f, 0.2f), TextAnchor.UpperLeft);
        Cyl(b, "Cable", new Vector3(-3f, 2.3f, 0f), 0.03f, 1.6f, frame);
        Cyl(b, "Cable", new Vector3(3f, 2.3f, 0f), 0.03f, 1.6f, frame);

        // Carteles colgados como los de AENA: fondo gris oscuro, texto amarillo y traduccion en blanco
        HangingSign(p, "Cartel puertas", new Vector3(6.5f, 3.9f, 6f), 4.4f, "Puertas A1 - A20  >", "Gates", signBg, yellow);
        HangingSign(p, "Cartel salida", new Vector3(-7f, 3.9f, 6f), 3.8f, "<  Salida", "Exit", signBg, new Color(0.35f, 0.85f, 0.45f));
        HangingSign(p, "Cartel aseos", new Vector3(-13f, 3.9f, 13f), 3.2f, "Aseos  >", "Toilets", signBg, yellow);
        HangingSign(p, "Cartel tiendas", new Vector3(12f, 3.9f, 13f), 3.6f, "<  Tiendas", "Shops", signBg, yellow);
        Props(p);

        // Asientos de puerta de embarque: viga cromada, asientos negros y reposabrazos
        foreach (float x0 in new[] { -11f, 4f })
            for (int row = 0; row < 2; row++)
            {
                var r = Group(p, "Asientos");
                r.position = new Vector3(x0, 0f, 10f + row * 2.2f);
                if (row == 1) { r.rotation = Quaternion.Euler(0f, 180f, 0f); r.position += new Vector3(7.4f, 0f, 0f); }
                Box(r, "Viga", new Vector3(3.6f, 0.32f, 0f), new Vector3(7.6f, 0.08f, 0.12f), chrome, false);
                for (int i = 0; i < 7; i++)
                {
                    float cx = i * 1.05f + 0.45f;
                    Box(r, "Asiento", new Vector3(cx, 0.46f, 0.02f), new Vector3(0.86f, 0.08f, 0.58f), seat, false);
                    var back = Box(r, "Respaldo", new Vector3(cx, 0.82f, 0.32f), new Vector3(0.86f, 0.62f, 0.07f), seat, false);
                    back.transform.localRotation = Quaternion.Euler(-8f, 0f, 0f);
                    Box(r, "Reposabrazos", new Vector3(cx - 0.5f, 0.66f, 0.05f), new Vector3(0.05f, 0.04f, 0.5f), chrome, false);
                    Box(r, "Soporte brazo", new Vector3(cx - 0.5f, 0.55f, 0.22f), new Vector3(0.04f, 0.22f, 0.04f), chrome, false);
                }
                Box(r, "Reposabrazos", new Vector3(7.3f, 0.66f, 0.05f), new Vector3(0.05f, 0.04f, 0.5f), chrome, false);
                for (int i = 0; i < 3; i++)
                {
                    Box(r, "Pata", new Vector3(i * 3.4f + 0.2f, 0.16f, 0f), new Vector3(0.07f, 0.32f, 0.07f), chrome, false);
                    Box(r, "Pie", new Vector3(i * 3.4f + 0.2f, 0.015f, 0f), new Vector3(0.12f, 0.03f, 0.6f), chrome, false);
                }
            }

        // Plantas (macetas grandes de las terminales)
        foreach (var pos in new[] { new Vector3(-14f, 0f, 3f), new Vector3(14f, 0f, 3f), new Vector3(-3f, 0f, 9f), new Vector3(16f, 0f, 16f), new Vector3(-17.5f, 0f, 19f) })
        {
            var pl = Group(p, "Planta");
            pl.position = pos;
            Box(pl, "Maceta", new Vector3(0f, 0.4f, 0f), new Vector3(0.75f, 0.8f, 0.75f), pot, false);
            Box(pl, "Tierra", new Vector3(0f, 0.79f, 0f), new Vector3(0.68f, 0.02f, 0.68f), Mats.Get("Tierra", new Color(0.15f, 0.11f, 0.08f), 0.1f), false);
            Cyl(pl, "Tronco", new Vector3(0f, 1.3f, 0f), 0.04f, 1.1f, Mats.Get("Tronco", new Color(0.3f, 0.22f, 0.15f), 0.2f));
            for (int i = 0; i < 6; i++)
            {
                float ang = i * 60f * Mathf.Deg2Rad;
                var lp = new Vector3(Mathf.Cos(ang) * 0.3f, 1.55f + (i % 3) * 0.25f, Mathf.Sin(ang) * 0.3f);
                Prim(pl, PrimitiveType.Sphere, "Hojas", lp, new Vector3(0.6f, 0.45f, 0.6f), plant);
            }
            Sphere(pl, "Hojas", new Vector3(0f, 2.15f, 0f), 0.35f, plant);
        }

        // Papeleras de reciclaje junto a los asientos
        foreach (var pos in new[] { new Vector3(-12.2f, 0f, 11.1f), new Vector3(12.2f, 0f, 11.1f), new Vector3(-4.5f, 0f, 4.5f) })
        {
            var bin = Group(p, "Papelera");
            bin.position = pos;
            Box(bin, "Cuerpo", new Vector3(0f, 0.45f, 0f), new Vector3(0.9f, 0.9f, 0.4f), frame, false);
            Box(bin, "Boca", new Vector3(-0.3f, 0.75f, -0.205f), new Vector3(0.18f, 0.12f, 0.01f), Mats.Get("Negro", new Color(0.04f, 0.04f, 0.05f), 0.6f), false);
            Box(bin, "Boca", new Vector3(0f, 0.75f, -0.205f), new Vector3(0.18f, 0.12f, 0.01f), Mats.Get("Reciclar amarillo", new Color(0.95f, 0.75f, 0.1f), 0.4f), false);
            Box(bin, "Boca", new Vector3(0.3f, 0.75f, -0.205f), new Vector3(0.18f, 0.12f, 0.01f), Mats.Get("Reciclar azul", new Color(0.1f, 0.35f, 0.75f), 0.4f), false);
        }

        // Pantallas de informacion en los pilares de delante
        var info = Mats.Glow("PantallaInfo", new Color(0.05f, 0.1f, 0.25f), 1.2f);
        foreach (int x in new[] { -16, -8, 8, 16 })
        {
            var sc = Group(p, "Pantalla info");
            sc.position = new Vector3(x, 2.6f, 6f - 0.5f);
            Box(sc, "Marco", Vector3.zero, new Vector3(1.1f, 0.68f, 0.06f), dark, false);
            Box(sc, "Pantalla", new Vector3(0f, 0f, -0.032f), new Vector3(1.0f, 0.58f, 0.005f), info, false);
            Text(sc, "Texto", new Vector3(-0.45f, 0.22f, -0.04f), "SALIDAS  Departures\nPuertas A1 - A20\nTiempo a puerta: 10 min", 0.0065f, new Color(0.9f, 0.93f, 1f), TextAnchor.UpperLeft);
        }

        // Rotulos en el suelo
        var floorTxt = Text(p, "Rotulo suelo", new Vector3(-1.45f, 0.004f, 2.4f), "ESPERE AQUI", 0.012f, new Color(1f, 0.8f, 0.1f), TextAnchor.MiddleCenter);
        floorTxt.transform.rotation = Quaternion.Euler(90f, -90f, 0f);

        // Anuncios retroiluminados con marco (marca ficticia del juego)
        Ad(p, new Vector3(-19.8f, 3f, 4f), -90f, new Color(0.1f, 0.45f, 0.55f), "SKYLINE AIRWAYS\nVuela mas lejos");
        Ad(p, new Vector3(19.8f, 3f, 10f), 90f, new Color(0.75f, 0.2f, 0.32f), "DUTY FREE\n-20% en perfumes");
        Ad(p, new Vector3(-19.8f, 3f, 14f), -90f, new Color(0.85f, 0.55f, 0.12f), "BIENVENIDOS\nWelcome");

        // (Las puertas de salida y el vestibulo se construyen en Structure -> Vestibulo)

        // Tiendas en la pared del fondo (detras de la cabina)
        Shop(p, -14f, "DUTY FREE", new Color(0.65f, 0.15f, 0.3f));
        Shop(p, -5.5f, "CAFE & BAR", new Color(0.55f, 0.35f, 0.18f));
        Shop(p, 5.5f, "PRENSA  LIBROS", new Color(0.15f, 0.35f, 0.6f));
        Shop(p, 14f, "FARMACIA", new Color(0.15f, 0.55f, 0.3f));
    }

    // Cartel colgado del techo con texto principal (color) y traduccion (blanco)
    // ================= Detalles de la terminal (vida en los huecos vacios) =================
    // Mostrador de informacion, maquinas expendedoras, papeleras de reciclaje, carros de
    // equipaje junto a la salida, mesas delante de la cafeteria y un cartel de suelo mojado.
    // (Fuera de los caminos de los pasajeros: salida por x 9-12 / z 6-11, paseantes z > 15.5)
    static void Props(Transform p)
    {
        var g = Group(p, "Detalles");
        var steel = Mats.Get("Acero", new Color(0.55f, 0.58f, 0.62f), 0.75f, 0.8f);
        var chrome = Mats.Get("Cromado", new Color(0.8f, 0.82f, 0.85f), 0.9f, 1f);
        var dark = Mats.Get("PanelOscuro", new Color(0.05f, 0.06f, 0.08f), 0.6f);
        var white = Mats.Get("MostradorBlanco", new Color(0.9f, 0.91f, 0.92f), 0.55f, 0.1f);
        var wood = Mats.Get("MaderaClara", new Color(0.62f, 0.46f, 0.3f), 0.45f);
        var signBg = Mats.Get("CartelGrisOscuro", new Color(0.09f, 0.1f, 0.12f), 0.5f);
        var blue = new Color(0.35f, 0.7f, 1f);

        // --- Mostrador de informacion (mira hacia la sala, -X) ---
        var info = Group(g, "Informacion");
        info.position = new Vector3(15.6f, 0f, 1.5f);
        info.rotation = Quaternion.Euler(0f, -90f, 0f);
        Box(info, "Mostrador", new Vector3(0f, 0.55f, 0f), new Vector3(3.2f, 1.1f, 0.7f), white, true);
        Box(info, "Encimera", new Vector3(0f, 1.12f, 0.05f), new Vector3(3.3f, 0.05f, 0.85f), wood, false);
        Box(info, "Franja", new Vector3(0f, 0.75f, 0.36f), new Vector3(3.2f, 0.08f, 0.01f), Mats.Glow("FranjaInfo", blue, 1.6f), false);
        Box(info, "Zocalo", new Vector3(0f, 0.05f, 0.33f), new Vector3(3.2f, 0.1f, 0.05f), dark, false);
        foreach (float x in new[] { -0.8f, 0.8f })
        {
            Box(info, "Monitor", new Vector3(x, 1.38f, -0.15f), new Vector3(0.5f, 0.32f, 0.03f), dark, false);
            Box(info, "Pantalla", new Vector3(x, 1.38f, -0.135f), new Vector3(0.46f, 0.28f, 0.01f), Mats.Glow("PantallaInfo", new Color(0.5f, 0.75f, 1f), 0.9f), false);
            Box(info, "Pie", new Vector3(x, 1.2f, -0.15f), new Vector3(0.06f, 0.14f, 0.06f), dark, false);
        }
        HangingSign(g, "Cartel informacion", info.position + Vector3.up * 3.4f, 2.6f, "INFORMACIÓN", "Information", signBg, blue);
        g.Find("Cartel informacion").rotation = Quaternion.Euler(0f, 90f, 0f);   // se lee desde la sala
        var ic = Cyl(info, "Icono i", new Vector3(0f, 0.75f, 0.37f), 0.17f, 0.02f, Mats.Glow("IconoInfo", blue, 2f));
        ic.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        ic.transform.localPosition = new Vector3(-1.25f, 0.75f, 0.37f);
        var it = Text(info, "i", new Vector3(-1.25f, 0.75f, 0.39f), "i", 0.04f, Color.white, TextAnchor.MiddleCenter);
        it.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);

        // --- Maquinas expendedoras en la pared derecha (miran a -X) ---
        var vendCols = new[] { (new Color(0.75f, 0.1f, 0.12f), "BEBIDAS"), (new Color(0.1f, 0.35f, 0.75f), "SNACKS") };
        for (int i = 0; i < 2; i++)
        {
            var v = Group(g, "Maquina " + vendCols[i].Item2);
            v.position = new Vector3(19.4f, 0f, -3.8f + i * 1.05f);
            v.rotation = Quaternion.Euler(0f, -90f, 0f);
            Box(v, "Cuerpo", new Vector3(0f, 0.95f, 0f), new Vector3(0.95f, 1.9f, 0.75f), Mats.Get("Maquina" + i, vendCols[i].Item1, 0.6f, 0.2f), true);
            Box(v, "Escaparate", new Vector3(-0.1f, 1.15f, 0.38f), new Vector3(0.6f, 1.2f, 0.02f), Mats.Glow("EscaparateMaquina", new Color(0.95f, 0.95f, 0.9f), 1.2f), false);
            for (int k = 0; k < 4; k++)
                Box(v, "Fila", new Vector3(-0.1f, 0.65f + k * 0.3f, 0.395f), new Vector3(0.56f, 0.12f, 0.01f),
                    Mats.Get("ProductoMaquina" + ((i * 4 + k) % 5), Color.HSVToRGB(((i * 4 + k) * 0.19f) % 1f, 0.6f, 0.85f), 0.5f), false);
            Box(v, "Teclado", new Vector3(0.33f, 1.2f, 0.385f), new Vector3(0.14f, 0.3f, 0.01f), dark, false);
            Box(v, "Cajetin", new Vector3(-0.1f, 0.3f, 0.385f), new Vector3(0.55f, 0.16f, 0.01f), dark, false);
            var vt = Text(v, "Marca", new Vector3(0f, 1.97f - 0.12f, 0.39f), vendCols[i].Item2, 0.016f, Color.white, TextAnchor.MiddleCenter);
            vt.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
        }

        // --- Papeleras de reciclaje junto a los pilares (amarillo, azul, verde) ---
        var binCols = new[] { new Color(0.95f, 0.78f, 0.1f), new Color(0.15f, 0.4f, 0.85f), new Color(0.2f, 0.6f, 0.3f) };
        foreach (var at in new[] { new Vector3(-16f, 0f, 6.75f), new Vector3(16f, 0f, 6.75f), new Vector3(-8f, 0f, 14.75f), new Vector3(8f, 0f, 14.75f) })
            for (int i = 0; i < 3; i++)
            {
                var b = Group(g, "Papelera");
                b.position = at + new Vector3((i - 1) * 0.42f, 0f, 0f);
                Cyl(b, "Cubo", new Vector3(0f, 0.42f, 0f), 0.18f, 0.84f, steel);
                Cyl(b, "Tapa", new Vector3(0f, 0.86f, 0f), 0.19f, 0.05f, Mats.Get("Reciclaje" + i, binCols[i], 0.4f));
                Cyl(b, "Boca", new Vector3(0f, 0.89f, 0f), 0.09f, 0.012f, dark);
            }

        // --- Carros de equipaje junto a la salida ---
        for (int i = 0; i < 4; i++)
        {
            var c = Group(g, "Carro equipaje");
            c.position = new Vector3(-18.7f, 0f, 13.2f + i * 0.32f);
            c.rotation = Quaternion.Euler(0f, 90f, 0f);
            Box(c, "Base", new Vector3(0f, 0.18f, 0f), new Vector3(0.9f, 0.04f, 0.55f), steel, false);
            Box(c, "Respaldo", new Vector3(-0.42f, 0.55f, 0f), new Vector3(0.04f, 0.75f, 0.55f), steel, false);
            Cyl(c, "Asa", new Vector3(-0.47f, 1.0f, 0f), 0.02f, 0.6f, Mats.Get("AsaCarro", new Color(0.85f, 0.15f, 0.15f), 0.5f)).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            foreach (var w in new[] { new Vector3(0.35f, 0.07f, 0.24f), new Vector3(0.35f, 0.07f, -0.24f), new Vector3(-0.35f, 0.07f, 0.24f), new Vector3(-0.35f, 0.07f, -0.24f) })
                Cyl(c, "Rueda", w, 0.07f, 0.04f, dark).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        }

        // --- Mesas delante de la cafeteria ---
        for (int i = 0; i < 3; i++)
        {
            var t = Group(g, "Mesa cafe");
            t.position = new Vector3(-7.6f + i * 2.1f, 0f, -7.3f);
            Cyl(t, "Tablero", new Vector3(0f, 0.74f, 0f), 0.38f, 0.03f, wood);
            Cyl(t, "Pata", new Vector3(0f, 0.37f, 0f), 0.04f, 0.72f, chrome);
            Cyl(t, "Pie", new Vector3(0f, 0.015f, 0f), 0.24f, 0.03f, chrome);
            Cyl(t, "Taza", new Vector3(0.12f, 0.8f, 0.05f), 0.04f, 0.08f, white);
            foreach (float sx in new[] { -0.62f, 0.62f })
            {
                Box(t, "Silla", new Vector3(sx, 0.45f, 0f), new Vector3(0.42f, 0.04f, 0.42f), wood, false);
                Box(t, "Respaldo silla", new Vector3(sx + Mathf.Sign(sx) * 0.2f, 0.72f, 0f), new Vector3(0.03f, 0.5f, 0.4f), wood, false);
                foreach (var l in new[] { new Vector2(0.17f, 0.17f), new Vector2(-0.17f, 0.17f), new Vector2(0.17f, -0.17f), new Vector2(-0.17f, -0.17f) })
                    Cyl(t, "Pata silla", new Vector3(sx + l.x, 0.22f, l.y), 0.015f, 0.44f, chrome);
            }
        }

        // --- Cartel de suelo mojado (cerca de los aseos) ---
        var wet = Group(g, "Suelo mojado");
        wet.position = new Vector3(-13.2f, 0f, 9.0f);
        wet.rotation = Quaternion.Euler(0f, 35f, 0f);
        var yellow = Mats.Get("AmarilloAviso", new Color(1f, 0.78f, 0.05f), 0.5f);
        foreach (float sgn in new[] { -1f, 1f })
        {
            var leaf = Box(wet, "Hoja", new Vector3(0f, 0.32f, sgn * 0.09f), new Vector3(0.3f, 0.62f, 0.015f), yellow, false);
            leaf.transform.localRotation = Quaternion.Euler(sgn * -9f, 0f, 0f);
            var wt = Text(wet, "Aviso", new Vector3(0f, 0.36f, sgn * 0.105f), "PISO\nMOJADO", 0.011f, new Color(0.1f, 0.1f, 0.1f), TextAnchor.MiddleCenter);
            wt.transform.localRotation = Quaternion.Euler(sgn * -9f, sgn > 0 ? 180f : 0f, 0f);
        }
    }

    static void HangingSign(Transform p, string name, Vector3 pos, float width, string main, string english, Material bg, Color color)
    {
        var g = Group(p, name);
        g.position = pos;
        var steel = Mats.Get("Acero", new Color(0.55f, 0.58f, 0.62f), 0.75f, 0.8f);
        Box(g, "Fondo", Vector3.zero, new Vector3(width, 0.95f, 0.14f), bg, false);
        Box(g, "Borde", new Vector3(0f, -0.49f, 0f), new Vector3(width, 0.03f, 0.15f), steel, false);
        Cyl(g, "Cable", new Vector3(-width * 0.35f, 1.6f, 0f), 0.012f, 2.3f, steel);
        Cyl(g, "Cable", new Vector3(width * 0.35f, 1.6f, 0f), 0.012f, 2.3f, steel);
        foreach (float side in new[] { -1f, 1f })   // por las dos caras
        {
            var t1 = Text(g, "Texto", new Vector3(0f, 0.12f, side * 0.075f), main, 0.03f, color, TextAnchor.MiddleCenter);
            var t2 = Text(g, "Ingles", new Vector3(0f, -0.25f, side * 0.075f), english, 0.018f, new Color(0.92f, 0.92f, 0.92f), TextAnchor.MiddleCenter);
            if (side > 0) { t1.transform.localRotation = Quaternion.Euler(0f, 180f, 0f); t2.transform.localRotation = Quaternion.Euler(0f, 180f, 0f); }
        }
    }

    // Caja de luz publicitaria en una pared
    static void Ad(Transform p, Vector3 pos, float yaw, Color color, string text)
    {
        var g = Group(p, "Anuncio");
        g.position = pos;
        g.rotation = Quaternion.Euler(0f, yaw, 0f);
        Box(g, "Marco", Vector3.zero, new Vector3(4.2f, 2.6f, 0.14f), Mats.Get("MarcoAnuncio", new Color(0.15f, 0.16f, 0.18f), 0.7f, 0.7f), false);
        string key = text.Split('\n')[0];
        // Fondo con degradado: arriba el color de la marca, abajo una franja mas oscura
        Box(g, "Luz", new Vector3(0f, 0.25f, -0.075f), new Vector3(4f, 1.9f, 0.01f), Mats.Glow("Anuncio " + key, color, 0.85f), false);
        Box(g, "Franja", new Vector3(0f, -0.95f, -0.075f), new Vector3(4f, 0.5f, 0.01f), Mats.Glow("Anuncio franja " + key, color * 0.35f, 0.7f), false);
        Box(g, "Linea", new Vector3(0f, -0.69f, -0.08f), new Vector3(4f, 0.03f, 0.01f), Mats.Glow("Anuncio linea", Color.white, 1.4f), false);
        // Dibujo sencillo segun el anuncio (blanco, a la izquierda)
        var ink = Mats.Glow("Anuncio dibujo", new Color(1f, 1f, 1f), 1.3f);
        var icon = Group(g, "Dibujo");
        icon.localPosition = new Vector3(1.3f, 0.25f, -0.085f);   // (el cartel mira hacia -Z local: la X va al reves)
        if (key.StartsWith("SKYLINE"))
        {
            Box(icon, "Fuselaje", Vector3.zero, new Vector3(1.1f, 0.14f, 0.01f), ink, false).transform.localRotation = Quaternion.Euler(0f, 0f, 18f);
            Box(icon, "Ala", new Vector3(0.05f, 0.02f, 0f), new Vector3(0.18f, 0.75f, 0.01f), ink, false).transform.localRotation = Quaternion.Euler(0f, 0f, 30f);
            Box(icon, "Cola", new Vector3(0.48f, 0.2f, 0f), new Vector3(0.08f, 0.3f, 0.01f), ink, false).transform.localRotation = Quaternion.Euler(0f, 0f, 30f);
        }
        else if (key.StartsWith("DUTY"))
        {
            Box(icon, "Frasco", new Vector3(0f, -0.12f, 0f), new Vector3(0.5f, 0.6f, 0.01f), ink, false);
            Box(icon, "Cuello", new Vector3(0f, 0.25f, 0f), new Vector3(0.14f, 0.14f, 0.01f), ink, false);
            Box(icon, "Tapon", new Vector3(0f, 0.4f, 0f), new Vector3(0.3f, 0.16f, 0.01f), ink, false);
            Box(icon, "Etiqueta", new Vector3(0f, -0.12f, -0.005f), new Vector3(0.34f, 0.16f, 0.01f), Mats.Glow("Anuncio franja " + key, color * 0.35f, 0.7f), false);
        }
        else
        {
            var sun = Cyl(icon, "Sol", Vector3.zero, 0.3f, 0.01f, ink);
            sun.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            for (int i = 0; i < 8; i++)
            {
                var ray = Box(icon, "Rayo", Vector3.zero, new Vector3(0.06f, 0.22f, 0.01f), ink, false);
                float a = i * 45f * Mathf.Deg2Rad;
                ray.transform.localPosition = new Vector3(Mathf.Sin(a) * 0.45f, Mathf.Cos(a) * 0.45f, 0f);
                ray.transform.localRotation = Quaternion.Euler(0f, 0f, -i * 45f);
            }
        }
        var t = Text(g, "Texto", new Vector3(-0.45f, 0.25f, -0.09f), text, 0.045f, Color.white, TextAnchor.MiddleCenter);
        t.fontStyle = FontStyle.Bold;
    }

    // Tienda empotrada en la pared del fondo: hueco iluminado, escaparate, estanterias y rotulo
    static void Shop(Transform p, float x, string name, Color color)
    {
        var g = Group(p, "Tienda " + name);
        g.position = new Vector3(x, 0f, -9.85f);
        var inside = Mats.Get("InteriorTienda", new Color(0.85f, 0.82f, 0.78f), 0.3f);
        var shelf = Mats.Get("Estanteria", new Color(0.35f, 0.25f, 0.18f), 0.4f);
        var frame = Mats.Get("MarcoVentanal", new Color(0.22f, 0.24f, 0.27f), 0.6f, 0.7f);
        var warm = Mats.Glow("LuzTienda", new Color(1f, 0.85f, 0.65f), 2.2f);
        var glass = Mats.Glass("CristalTienda", new Color(0.8f, 0.9f, 0.95f, 0.1f));

        Box(g, "Fondo", new Vector3(0f, 1.6f, 0.06f), new Vector3(7f, 3.2f, 0.02f), inside, false);
        Box(g, "Techo tienda", new Vector3(0f, 3.25f, 0.6f), new Vector3(7f, 0.1f, 1.2f), warm, false);
        Box(g, "Rotulo fondo", new Vector3(0f, 3.75f, 0.12f), new Vector3(7.2f, 0.8f, 0.2f), Mats.Get("CartelGrisOscuro", new Color(0.09f, 0.1f, 0.12f), 0.5f), false);
        var t = Text(g, "Rotulo", new Vector3(0f, 3.75f, 0.23f), name, 0.03f, Color.Lerp(color, Color.white, 0.6f), TextAnchor.MiddleCenter);
        t.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);   // se lee desde la terminal
        // Estanterias con productos de colores
        for (int i = 0; i < 3; i++)
        {
            float sx = -2.2f + i * 2.2f;
            Box(g, "Estanteria", new Vector3(sx, 1.1f, 0.35f), new Vector3(1.8f, 2.2f, 0.5f), shelf, false);
            for (int k = 0; k < 4; k++)
                Box(g, "Productos", new Vector3(sx, 0.4f + k * 0.5f, 0.62f), new Vector3(1.6f, 0.28f, 0.05f),
                    Mats.Get("Producto " + ((i + k) % 4), Color.HSVToRGB(((i * 4 + k) * 0.13f + color.r) % 1f, 0.5f, 0.8f), 0.5f), false);
        }
        // Escaparate de cristal con marco y entrada en el centro
        Box(g, "Cristal", new Vector3(-2.3f, 1.5f, 1.25f), new Vector3(2.4f, 3f, 0.03f), glass, false);
        Box(g, "Cristal", new Vector3(2.3f, 1.5f, 1.25f), new Vector3(2.4f, 3f, 0.03f), glass, false);
        foreach (float fx in new[] { -3.5f, -1.1f, 1.1f, 3.5f })
            Box(g, "Marco", new Vector3(fx, 1.5f, 1.25f), new Vector3(0.08f, 3f, 0.08f), frame, false);
        Box(g, "Marco", new Vector3(0f, 3.02f, 1.25f), new Vector3(7f, 0.08f, 0.08f), frame, false);
        foreach (float fx in new[] { -3.5f, 3.5f })
            Box(g, "Lateral", new Vector3(fx, 1.6f, 0.65f), new Vector3(0.06f, 3.2f, 1.25f), inside, false);
        var l = new GameObject("Luz tienda").AddComponent<Light>();
        l.transform.SetParent(g, false);
        l.transform.localPosition = new Vector3(0f, 2.8f, 1.6f);
        l.type = LightType.Point;
        l.range = 6f;
        l.intensity = 1.5f;
        l.color = new Color(1f, 0.85f, 0.65f);
    }

    // ================= La cabina =================
    static void Booth(Transform p)
    {
        var panel = Mats.Get("CabinaPanel", new Color(0.12f, 0.16f, 0.24f), 0.45f);
        var trim = Mats.Get("CabinaRemate", new Color(0.75f, 0.78f, 0.82f), 0.8f, 0.7f);
        var glass = Mats.Glass("Cristal", new Color(0.75f, 0.9f, 1f, 0.1f));
        // Sin brillo de la luz de la ventanilla (hacia un "sol" blanco encima del pasajero)
        glass.SetFloat("_SpecularHighlights", 0f);
        glass.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
        var desk = Mats.Get("Mesa", new Color(0.2f, 0.21f, 0.24f), 0.5f);
        var deskTop = Mats.Get("MesaTablero", new Color(0.55f, 0.5f, 0.44f), 0.35f);
        var screen = Mats.Glow("Monitor", new Color(0.25f, 0.7f, 0.95f), 1.2f);
        var cyan = Mats.Glow("LuzCian", new Color(0.3f, 0.85f, 1f), 2.5f);
        var signBg = Mats.Glow("CartelCabina", new Color(0.12f, 0.5f, 0.75f), 1.2f);
        var red = Mats.Get("SelloRojo", new Color(0.7f, 0.12f, 0.12f), 0.4f);
        var wood = Mats.Get("Madera", new Color(0.45f, 0.3f, 0.18f), 0.4f);

        const float x0 = -1.3f, x1 = 1.3f, zb = -1.6f, zf = 0.6f;
        float w = x1 - x0, d = zf - zb, zc = (zf + zb) / 2f;

        Box(p, "Suelo cabina", new Vector3(0f, 0.01f, zc), new Vector3(w, 0.02f, d), Mats.Get("SueloCabina", new Color(0.18f, 0.18f, 0.2f), 0.3f), false);
        Box(p, "Techo cabina", new Vector3(0f, 2.68f, zc), new Vector3(w + 0.1f, 0.16f, d + 0.1f), panel, true);
        Box(p, "Luz interior", new Vector3(0f, 2.59f, zc), new Vector3(1.2f, 0.02f, 0.5f), Mats.Glow("LuzCabina", new Color(1f, 0.9f, 0.75f), 1.6f), false);

        // Pared trasera con puerta
        Box(p, "Pared trasera izq", new Vector3(-0.875f, 1.3f, zb), new Vector3(0.85f, 2.6f, 0.08f), panel, true);
        Box(p, "Pared trasera der", new Vector3(0.875f, 1.3f, zb), new Vector3(0.85f, 2.6f, 0.08f), panel, true);
        Box(p, "Dintel", new Vector3(0f, 2.4f, zb), new Vector3(0.9f, 0.4f, 0.08f), panel, true);

        // Laterales: abajo panel, arriba cristal
        foreach (float x in new[] { x0, x1 })
        {
            Box(p, "Lateral bajo", new Vector3(x, 0.5f, zc), new Vector3(0.08f, 1f, d), panel, true);
            Box(p, "Lateral cristal", new Vector3(x, 1.7f, zc), new Vector3(0.03f, 1.4f, d), glass, true);
            Box(p, "Lateral alto", new Vector3(x, 2.5f, zc), new Vector3(0.08f, 0.2f, d), panel, true);
            Box(p, "Esquina", new Vector3(x, 1.3f, zf), new Vector3(0.1f, 2.6f, 0.1f), trim, false);
            Box(p, "Esquina", new Vector3(x, 1.3f, zb), new Vector3(0.1f, 2.6f, 0.1f), trim, false);
        }

        // Frente: mostrador y cristal grande
        Box(p, "Frente bajo", new Vector3(0f, 0.5f, zf), new Vector3(w, 1f, 0.1f), panel, true);
        Box(p, "Tira luz frente", new Vector3(0f, 0.95f, zf + 0.06f), new Vector3(w, 0.03f, 0.02f), cyan, false);
        Box(p, "Mostrador fuera", new Vector3(0f, 1.02f, zf + 0.17f), new Vector3(w, 0.05f, 0.34f), trim, true);
        Box(p, "Cristal", new Vector3(0f, 1.75f, zf), new Vector3(w, 1.4f, 0.03f), glass, true);
        Box(p, "Frente alto", new Vector3(0f, 2.5f, zf), new Vector3(w, 0.2f, 0.1f), panel, true);
        Box(p, "Ranura", new Vector3(0f, 1.06f, zf), new Vector3(0.6f, 0.06f, 0.12f), Mats.Get("Ranura", new Color(0.03f, 0.03f, 0.04f)), false);
        Box(p, "Rejilla voz", new Vector3(0.75f, 1.45f, zf - 0.02f), new Vector3(0.22f, 0.22f, 0.01f), trim, false);

        // Cartel encima (lo leen los pasajeros)
        var sign = Group(p, "Cartel control");
        sign.position = new Vector3(0f, 3.05f, zf + 0.05f);
        Box(sign, "Fondo", Vector3.zero, new Vector3(2.6f, 0.55f, 0.08f), signBg, false);
        var tm = Text(sign, "Texto", new Vector3(0f, 0f, 0.05f), "CONTROL DE SEGURIDAD", 0.022f, Color.white, TextAnchor.MiddleCenter);
        tm.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);

        // Mesa de dentro y cosas encima
        Box(p, "Mesa", new Vector3(0f, 0.42f, 0.25f), new Vector3(2.4f, 0.84f, 0.55f), desk, true);
        Box(p, "Tablero", new Vector3(0f, 0.86f, 0.22f), new Vector3(2.45f, 0.04f, 0.62f), deskTop, false);
        var mon = Group(p, "Monitor");
        mon.position = new Vector3(-1.05f, 0.88f, 0.35f);
        mon.rotation = Quaternion.Euler(0f, -45f, 0f);
        Box(mon, "Pie", new Vector3(0f, 0.1f, 0f), new Vector3(0.06f, 0.2f, 0.06f), desk, false);
        Box(mon, "Marco", new Vector3(0f, 0.36f, 0f), new Vector3(0.55f, 0.36f, 0.04f), desk, false);
        Box(mon, "Pantalla", new Vector3(0f, 0.36f, -0.022f), new Vector3(0.5f, 0.31f, 0.005f), screen, false);
        Box(p, "Teclado", new Vector3(-0.55f, 0.89f, 0.08f), new Vector3(0.42f, 0.02f, 0.14f), desk, false);
        var stamp = Group(p, "Sello");
        stamp.position = new Vector3(0.85f, 0.88f, 0.15f);
        Cyl(stamp, "Base", new Vector3(0f, 0.02f, 0f), 0.05f, 0.04f, red);
        Cyl(stamp, "Mango", new Vector3(0f, 0.1f, 0f), 0.02f, 0.12f, wood);
        Sphere(stamp, "Pomo", new Vector3(0f, 0.17f, 0f), 0.035f, wood);
        Box(p, "Almohadilla", new Vector3(1.05f, 0.885f, 0.25f), new Vector3(0.14f, 0.015f, 0.1f), red, false);
        Box(p, "Bandeja papeles", new Vector3(0.5f, 0.89f, 0.35f), new Vector3(0.32f, 0.02f, 0.24f), Mats.Get("Papel", new Color(0.92f, 0.92f, 0.88f), 0.1f), false);
        Cyl(p, "Taza", new Vector3(1.0f, 0.93f, 0.42f), 0.04f, 0.1f, Mats.Get("Taza", new Color(0.9f, 0.9f, 0.9f), 0.6f));

        // Silla
        var chair = Group(p, "Silla");
        chair.position = new Vector3(0f, 0f, -0.75f);
        Cyl(chair, "Pie", new Vector3(0f, 0.25f, 0f), 0.04f, 0.5f, trim);
        Box(chair, "Asiento", new Vector3(0f, 0.52f, 0f), new Vector3(0.5f, 0.08f, 0.5f), desk, false);
        Box(chair, "Respaldo", new Vector3(0f, 0.9f, -0.26f), new Vector3(0.48f, 0.6f, 0.06f), desk, false);

        // Foco que ilumina la cara del pasajero en la ventanilla
        var face = new GameObject("Foco ventanilla").AddComponent<Light>();
        face.transform.SetParent(p, false);
        face.transform.position = new Vector3(0f, 2.6f, 0.4f);
        face.transform.rotation = Quaternion.LookRotation(new Vector3(0f, 1.55f, 1.35f) - face.transform.position);
        face.type = LightType.Spot;
        face.range = 5f;
        face.spotAngle = 75f;
        face.innerSpotAngle = 35f;
        face.intensity = 4f;
        face.color = new Color(1f, 0.95f, 0.88f);

        // (Sin luz puntual dentro de la cabina: se reflejaba en el cristal como un sol encima del pasajero)
    }

    // ================= Cola con postes y cintas =================
    static void Queue(Transform p)
    {
        var post = Mats.Get("Poste", new Color(0.7f, 0.72f, 0.75f), 0.85f, 0.9f);
        var belt = Mats.Get("Cinta", new Color(0.12f, 0.2f, 0.55f), 0.3f);
        var yellow = Mats.Glow("LineaAmarilla", new Color(1f, 0.8f, 0.1f), 0.6f);
        foreach (float z in new[] { 1.85f, 2.95f })
        {
            for (int i = 0; i <= 7; i++)
            {
                float x = -1.2f - i * 1.4f;
                Cyl(p, "Poste", new Vector3(x, 0.47f, z), 0.03f, 0.94f, post);
                Cyl(p, "Base", new Vector3(x, 0.02f, z), 0.16f, 0.04f, post);
                if (i < 7) Box(p, "Cinta", new Vector3(x - 0.7f, 0.86f, z), new Vector3(1.4f, 0.06f, 0.01f), belt, false);
            }
        }
        Box(p, "Linea espere aqui", new Vector3(-1.05f, 0.003f, 2.4f), new Vector3(0.08f, 0.004f, 1.0f), yellow, false);
    }

    // ================= Arco detector y puesto del escaner de rayos X =================
    // La cinta va a lo largo de X (z = 0.1): entrada en x 2.0-3.8, maquina en 3.8-5.4, salida en 5.4-7.0.
    // El operador se sienta detras (z negativo) con los monitores en una mesa a la derecha.
    static void Scanner(Transform p, out EquipajeRayos bagProp, out Transform view, out Transform screenView, out Transform beltView, out Transform pickupView, out Renderer[] monitors)
    {
        var grey = Mats.Get("ArcoGris", new Color(0.82f, 0.83f, 0.85f), 0.5f);
        var dark = Mats.Get("MaquinaOscura", new Color(0.18f, 0.2f, 0.24f), 0.5f);
        var cream = Mats.Get("MaquinaCrema", new Color(0.86f, 0.85f, 0.8f), 0.45f);
        var belt = Mats.Get("CintaRodante", new Color(0.05f, 0.05f, 0.06f), 0.3f);
        var roller = Mats.Get("Rodillo", new Color(0.6f, 0.62f, 0.65f), 0.8f, 0.9f);
        var rubber = Mats.Get("Cortinilla", new Color(0.08f, 0.08f, 0.09f), 0.2f);
        var led = Mats.Glow("LedVerde", new Color(0.2f, 1f, 0.45f), 3f);
        var warn = Mats.Glow("LedAmbar", new Color(1f, 0.6f, 0.1f), 3f);
        var black = Mats.Get("Negro", new Color(0.04f, 0.04f, 0.05f), 0.6f);
        var trayMat = Mats.Get("BandejaGris", new Color(0.55f, 0.58f, 0.62f), 0.4f);

        // Arco detector
        var arch = Group(p, "Arco");
        arch.position = new Vector3(2.8f, 0f, 1.6f);
        Box(arch, "Poste izq", new Vector3(0f, 1.1f, -0.55f), new Vector3(0.35f, 2.2f, 0.15f), grey, true);
        Box(arch, "Poste der", new Vector3(0f, 1.1f, 0.55f), new Vector3(0.35f, 2.2f, 0.15f), grey, true);
        Box(arch, "Arriba", new Vector3(0f, 2.28f, 0f), new Vector3(0.4f, 0.18f, 1.3f), grey, false);
        Box(arch, "Led", new Vector3(-0.19f, 2.28f, 0f), new Vector3(0.02f, 0.05f, 0.5f), led, false);

        // Maquina de rayos X con tunel y cortinillas de goma
        var xr = Group(p, "Rayos X");
        xr.position = new Vector3(4.6f, 0f, 0.1f);
        Box(xr, "Base", new Vector3(0f, 0.36f, 0f), new Vector3(1.6f, 0.72f, 1.0f), cream, true);
        Box(xr, "Techo tunel", new Vector3(0f, 1.25f, 0f), new Vector3(1.6f, 0.5f, 1.0f), cream, false);
        Box(xr, "Lado tunel", new Vector3(0f, 0.98f, 0.45f), new Vector3(1.6f, 0.55f, 0.1f), cream, false);
        Box(xr, "Lado tunel", new Vector3(0f, 0.98f, -0.45f), new Vector3(1.6f, 0.55f, 0.1f), cream, false);
        Box(xr, "Interior", new Vector3(0f, 0.98f, 0f), new Vector3(1.4f, 0.5f, 0.78f), dark, false);
        Box(xr, "Franja", new Vector3(0f, 1.42f, -0.505f), new Vector3(1.6f, 0.08f, 0.01f), Mats.Get("FranjaAzul", new Color(0.1f, 0.35f, 0.6f), 0.5f), false);
        Box(xr, "Rotulo", new Vector3(0f, 1.25f, -0.505f), new Vector3(0.5f, 0.14f, 0.01f), dark, false);
        Box(xr, "Luz aviso", new Vector3(0.6f, 1.53f, 0f), new Vector3(0.12f, 0.08f, 0.12f), warn, false);
        foreach (float ex in new[] { -0.8f, 0.8f })
            for (int i = 0; i < 6; i++)
                Box(xr, "Cortinilla", new Vector3(ex, 0.98f, -0.32f + i * 0.128f), new Vector3(0.01f, 0.48f, 0.12f), rubber, false);

        // Cintas de entrada y salida con rodillos
        var rollers = new List<Transform>();
        foreach (var (cx, len, name) in new[] { (2.9f, 1.8f, "Cinta entrada"), (6.2f, 1.6f, "Cinta salida") })
        {
            var c = Group(p, name);
            c.position = new Vector3(cx, 0f, 0.1f);
            Box(c, "Banda", new Vector3(0f, 0.72f, 0f), new Vector3(len, 0.04f, 0.72f), belt, false);
            Box(c, "Borde", new Vector3(0f, 0.74f, 0.39f), new Vector3(len, 0.08f, 0.04f), grey, false);
            Box(c, "Borde", new Vector3(0f, 0.74f, -0.39f), new Vector3(len, 0.08f, 0.04f), grey, false);
            Box(c, "Bastidor", new Vector3(0f, 0.6f, 0f), new Vector3(len, 0.18f, 0.7f), dark, false);
            foreach (float lx in new[] { -len / 2f + 0.1f, len / 2f - 0.1f })
                foreach (float lz in new[] { -0.3f, 0.3f })
                    Box(c, "Pata", new Vector3(lx, 0.26f, lz), new Vector3(0.05f, 0.52f, 0.05f), grey, false);
            for (float rx = -len / 2f + 0.15f; rx < len / 2f; rx += 0.3f)
            {
                var r = Cyl(c, "Rodillo", new Vector3(rx, 0.69f, 0f), 0.03f, 0.74f, roller);
                r.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                rollers.Add(r.transform);
            }
        }
        // Pila de bandejas al principio
        for (int i = 0; i < 6; i++)
            Box(p, "Bandeja pila", new Vector3(1.75f, 0.55f + i * 0.07f, -0.2f), new Vector3(0.55f, 0.06f, 0.42f), trayMat, false);
        Box(p, "Mesita bandejas", new Vector3(1.75f, 0.26f, -0.2f), new Vector3(0.6f, 0.52f, 0.5f), dark, false);

        // Cartel de liquidos
        var stand = Group(p, "Cartel liquidos");
        stand.position = new Vector3(1.9f, 0f, 4.2f);     // a la entrada de la fila (no tapa la camara de la cinta)
        // El pie va detras de la placa y llega justo hasta abajo (no tapa las letras)
        Cyl(stand, "Pie", new Vector3(0f, 0.6f, 0.045f), 0.03f, 1.2f, grey);
        Box(stand, "Placa", new Vector3(0f, 1.45f, 0f), new Vector3(0.7f, 0.5f, 0.03f), Mats.Get("CartelBlanco", new Color(0.95f, 0.95f, 0.93f), 0.3f), false);
        var lt = Text(stand, "Texto", new Vector3(0f, 1.45f, -0.025f), "LIQUIDOS\nmax. 100 ml\nSin armas", 0.009f, new Color(0.7f, 0.1f, 0.12f), TextAnchor.MiddleCenter);

        // Puesto del operador: mesa, monitores y silla
        var desk = Group(p, "Puesto operador");
        desk.position = new Vector3(5.9f, 0f, -0.95f);
        Box(desk, "Mesa", new Vector3(0f, 0.74f, 0f), new Vector3(1.3f, 0.05f, 0.6f), Mats.Get("Mesa", new Color(0.2f, 0.21f, 0.24f), 0.5f), false);
        Box(desk, "Faldon", new Vector3(0f, 0.38f, 0.25f), new Vector3(1.3f, 0.7f, 0.05f), dark, false);
        Box(desk, "Pata", new Vector3(-0.6f, 0.37f, 0f), new Vector3(0.05f, 0.74f, 0.55f), dark, false);
        Box(desk, "Pata", new Vector3(0.6f, 0.37f, 0f), new Vector3(0.05f, 0.74f, 0.55f), dark, false);
        var screenMat = Mats.Glow("PantallaRX", new Color(0.82f, 0.88f, 0.86f), 1.1f);
        var mons = new List<Renderer>();
        foreach (float mx in new[] { -0.3f, 0.32f })
        {
            Box(desk, "Pie monitor", new Vector3(mx, 0.86f, 0.12f), new Vector3(0.06f, 0.2f, 0.06f), dark, false);
            Box(desk, "Monitor", new Vector3(mx, 1.12f, 0.12f), new Vector3(0.58f, 0.36f, 0.04f), black, false);
            var scr = Box(desk, "Pantalla", new Vector3(mx, 1.12f, 0.098f), new Vector3(0.54f, 0.32f, 0.005f), screenMat, false);
            scr.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);   // la cara con la imagen hacia el operador (sin espejo)
            mons.Add(scr.GetComponent<Renderer>());
        }
        monitors = mons.ToArray();
        Box(desk, "Teclado", new Vector3(0f, 0.775f, -0.12f), new Vector3(0.45f, 0.02f, 0.15f), black, false);
        Box(desk, "Botonera", new Vector3(0.45f, 0.78f, -0.12f), new Vector3(0.2f, 0.03f, 0.14f), dark, false);
        Box(desk, "Boton rojo", new Vector3(0.5f, 0.8f, -0.12f), new Vector3(0.05f, 0.02f, 0.05f), Mats.Glow("BotonRojo", new Color(1f, 0.15f, 0.1f), 2f), false);
        Box(desk, "Boton verde", new Vector3(0.4f, 0.8f, -0.12f), new Vector3(0.05f, 0.02f, 0.05f), led, false);
        var chair = Group(desk, "Silla");
        chair.localPosition = new Vector3(0f, 0f, -0.65f);
        Cyl(chair, "Pie", new Vector3(0f, 0.25f, 0f), 0.04f, 0.5f, grey);
        Box(chair, "Asiento", new Vector3(0f, 0.52f, 0f), new Vector3(0.5f, 0.08f, 0.5f), dark, false);
        Box(chair, "Respaldo", new Vector3(0f, 0.9f, -0.26f), new Vector3(0.48f, 0.6f, 0.06f), dark, false);
        var deskLight = new GameObject("Luz puesto").AddComponent<Light>();
        deskLight.transform.SetParent(desk, false);
        deskLight.transform.localPosition = new Vector3(0f, 2.2f, -0.6f);
        deskLight.type = LightType.Point;
        deskLight.range = 3.5f;
        deskLight.intensity = 1f;
        deskLight.color = new Color(1f, 0.92f, 0.8f);

        // Bandeja con el equipaje (la mueve la partida)
        var tray = Group(p, "Equipaje rayos");
        tray.position = new Vector3(2.25f, 0.79f, 0.1f);
        Box(tray, "Bandeja", new Vector3(0f, 0f, 0f), new Vector3(0.62f, 0.04f, 0.46f), trayMat, false);
        Box(tray, "Borde", new Vector3(0f, 0.04f, 0.22f), new Vector3(0.62f, 0.08f, 0.02f), trayMat, false);
        Box(tray, "Borde", new Vector3(0f, 0.04f, -0.22f), new Vector3(0.62f, 0.08f, 0.02f), trayMat, false);
        bagProp = tray.gameObject.AddComponent<EquipajeRayos>();
        bagProp.rodillos = rollers.ToArray();
        bagProp.alturaCinta = 0.79f;
        bagProp.zCinta = 0.1f;

        // Puntos de camara: vista del puesto (se ve la maquina y la cinta) y pegada al monitor izquierdo
        pickupView = LookAt(p, "Camara recogida rayos X", new Vector3(7.5f, 1.55f, -1.1f), new Vector3(6.4f, 0.95f, 0.7f));   // al final de la cinta, recogiendo
        beltView = LookAt(p, "Camara cinta rayos X", new Vector3(2.1f, 1.55f, -1.35f), new Vector3(2.3f, 0.95f, 0.6f));   // ves al pasajero dejar la maleta
        view = LookAt(p, "Camara puesto rayos X", new Vector3(2.6f, 2.5f, -3.1f), new Vector3(4.1f, 0.8f, 0.3f));   // se ve la cinta, la maquina y el puesto
        screenView = LookAt(p, "Camara monitor rayos X", new Vector3(5.6f, 1.2f, -1.55f), new Vector3(5.6f, 1.12f, -0.8f));
    }

    // ================= Guardia (decorado, respira) =================
    static Person Guard(Transform parent, out Transform post)
    {
        post = Group(parent, "Sitio del guardia");
        post.position = new Vector3(-2.1f, 0f, 0.2f);
        post.rotation = Quaternion.Euler(0f, 30f, 0f);
        var g = MakePerson(parent, "Guardia", null, false);
        g.transform.SetPositionAndRotation(post.position, post.rotation);
        var uniform = Mats.Get("Uniforme", new Color(0.08f, 0.12f, 0.22f), 0.35f);
        var skin = Mats.Get("PielGuardia", new Color(0.78f, 0.58f, 0.42f), 0.3f);
        var trousers = Mats.Get("PantalonGuardia", new Color(0.05f, 0.06f, 0.1f), 0.3f);
        var hair = Mats.Get("PeloGuardia", new Color(0.08f, 0.06f, 0.05f), 0.3f);
        foreach (var r in new[] { g.torso, g.armLR, g.armRR, g.hatR }) r.sharedMaterial = uniform;
        g.head.sharedMaterial = skin;
        foreach (var r in new[] { g.legLR, g.legRR }) r.sharedMaterial = trousers;
        g.hair.sharedMaterial = hair;
        g.beardR.sharedMaterial = hair;
        g.hat.SetActive(true);
        g.glasses.SetActive(false);
        g.beard.SetActive(false);
        g.suitcase.SetActive(false);
        g.body.localScale = Vector3.one * 1.05f;
        // Placa
        Box(g.body, "Placa", new Vector3(-0.1f, 1.3f, 0.15f), new Vector3(0.07f, 0.08f, 0.01f), Mats.Glow("Placa", new Color(1f, 0.8f, 0.3f), 1f), false);
        return g;
    }

    // ================= Persona hecha con piezas =================
    static Person MakePerson(Transform parent, string name, Material m, bool suitcase)
    {
        if (m == null) m = Mats.Get("Persona", Color.white, 0.3f);
        var dark = Mats.Get("Negro", new Color(0.04f, 0.04f, 0.05f), 0.6f);
        var root = Group(parent, name);
        var person = root.gameObject.AddComponent<Person>();
        var body = Group(root, "Cuerpo");
        person.body = body;

        person.torso = Prim(body, PrimitiveType.Capsule, "Torso", new Vector3(0f, 1.15f, 0f), new Vector3(0.44f, 0.34f, 0.28f), m).GetComponent<Renderer>();
        person.head = Sphere(body, "Cabeza", new Vector3(0f, 1.62f, 0f), 0.13f, m).GetComponent<Renderer>();
        person.hair = Prim(body, PrimitiveType.Sphere, "Pelo", new Vector3(0f, 1.7f, -0.015f), new Vector3(0.28f, 0.15f, 0.28f), m).GetComponent<Renderer>();
        Sphere(body, "Ojo", new Vector3(-0.045f, 1.645f, 0.115f), 0.018f, dark);
        Sphere(body, "Ojo", new Vector3(0.045f, 1.645f, 0.115f), 0.018f, dark);
        Cyl(body, "Cuello", new Vector3(0f, 1.47f, 0f), 0.06f, 0.1f, m);

        person.glasses = Box(body, "Gafas", new Vector3(0f, 1.645f, 0.125f), new Vector3(0.21f, 0.05f, 0.02f), dark, false);
        var beard = Prim(body, PrimitiveType.Sphere, "Barba", new Vector3(0f, 1.53f, 0.055f), new Vector3(0.2f, 0.1f, 0.13f), m);
        person.beard = beard;
        person.beardR = beard.GetComponent<Renderer>();
        var hat = Group(body, "Gorro");
        person.hat = hat.gameObject;
        person.hatR = Cyl(hat, "Copa", new Vector3(0f, 1.78f, 0f), 0.14f, 0.1f, m).GetComponent<Renderer>();
        Cyl(hat, "Visera", new Vector3(0f, 1.74f, 0.08f), 0.15f, 0.015f, dark);

        // Piernas y brazos con pivote arriba (para balancearlos)
        person.legL = Group(body, "Pierna izq"); person.legL.localPosition = new Vector3(-0.1f, 0.86f, 0f);
        person.legR = Group(body, "Pierna der"); person.legR.localPosition = new Vector3(0.1f, 0.86f, 0f);
        person.legLR = Prim(person.legL, PrimitiveType.Capsule, "Pierna", new Vector3(0f, -0.43f, 0f), new Vector3(0.16f, 0.43f, 0.16f), m).GetComponent<Renderer>();
        person.legRR = Prim(person.legR, PrimitiveType.Capsule, "Pierna", new Vector3(0f, -0.43f, 0f), new Vector3(0.16f, 0.43f, 0.16f), m).GetComponent<Renderer>();
        Box(person.legL, "Zapato", new Vector3(0f, -0.83f, 0.04f), new Vector3(0.12f, 0.07f, 0.24f), dark, false);
        Box(person.legR, "Zapato", new Vector3(0f, -0.83f, 0.04f), new Vector3(0.12f, 0.07f, 0.24f), dark, false);
        person.armL = Group(body, "Brazo izq"); person.armL.localPosition = new Vector3(-0.27f, 1.4f, 0f);
        person.armR = Group(body, "Brazo der"); person.armR.localPosition = new Vector3(0.27f, 1.4f, 0f);
        person.armLR = Prim(person.armL, PrimitiveType.Capsule, "Brazo", new Vector3(0f, -0.3f, 0f), new Vector3(0.11f, 0.31f, 0.11f), m).GetComponent<Renderer>();
        person.armRR = Prim(person.armR, PrimitiveType.Capsule, "Brazo", new Vector3(0f, -0.3f, 0f), new Vector3(0.11f, 0.31f, 0.11f), m).GetComponent<Renderer>();

        var bag = Group(root, "Maleta");
        bag.localPosition = new Vector3(0.34f, 0f, -0.15f);
        Box(bag, "Cuerpo", new Vector3(0f, 0.3f, 0f), new Vector3(0.24f, 0.46f, 0.36f), Mats.Get("Maleta", new Color(0.15f, 0.15f, 0.18f), 0.5f), false);
        Box(bag, "Asa", new Vector3(0f, 0.62f, -0.12f), new Vector3(0.03f, 0.2f, 0.03f), dark, false);
        person.suitcase = bag.gameObject;
        bag.gameObject.SetActive(suitcase);

        return person;
    }

    // ================= Camara y su recorrido de entrada =================
    static CameraRig CameraRigObj()
    {
        var path = Group(null, "Recorrido camara");
        var p1 = LookAt(path, "Punto 1", new Vector3(9f, 4.5f, 9f), new Vector3(0f, 1.2f, 1.5f));
        var p2 = LookAt(path, "Punto 2", new Vector3(4.5f, 2.4f, 3.4f), new Vector3(-0.5f, 1.4f, 1.2f));
        var p3 = LookAt(path, "Punto 3", new Vector3(3f, 2.1f, -2.8f), new Vector3(0f, 1.5f, -1f));
        var p4 = LookAt(path, "Punto 4", new Vector3(0f, 1.6f, -3.4f), new Vector3(0f, 1.5f, 0f));
        var seat = Group(path, "Asiento");
        seat.position = new Vector3(0f, 1.45f, -0.55f);
        seat.rotation = Quaternion.Euler(-2f, 0f, 0f);
        var center = Group(path, "Centro vuelta");
        center.position = new Vector3(0f, 0f, 3f);

        var camGo = new GameObject("Camara");
        camGo.tag = "MainCamera";
        camGo.transform.SetPositionAndRotation(new Vector3(-4f, 5f, -7f), Quaternion.LookRotation(new Vector3(4f, -4f, 10f)));
        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.2f, 0.24f, 0.32f);
        cam.nearClipPlane = 0.03f;
        cam.farClipPlane = 260f;   // hasta el cielo del fondo (z = 150)
        cam.fieldOfView = 55f;
        camGo.AddComponent<AudioListener>();
        var data = cam.GetUniversalAdditionalCameraData();
        data.renderPostProcessing = true;
        data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;

        var rig = camGo.AddComponent<CameraRig>();
        rig.introPath = new[] { p1, p2, p3, p4, seat };
        rig.seat = seat;
        rig.orbitCenter = center;
        return rig;
    }

    // ================= Estudio de fotos para el DNI (lejos, fuera de la terminal) =================
    static PhotoStudio Studio()
    {
        var root = Group(null, "Estudio de fotos");
        root.position = new Vector3(200f, 0f, 200f);
        var spot = Group(root, "Sitio del modelo");
        spot.localPosition = Vector3.zero;
        spot.localRotation = Quaternion.identity;

        var camGo = new GameObject("Camara de fotos");
        camGo.transform.SetParent(root, false);
        var cam = camGo.AddComponent<Camera>();
        cam.enabled = false;                       // solo hace fotos cuando se le pide
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.72f, 0.8f, 0.87f);
        cam.fieldOfView = 24f;
        cam.nearClipPlane = 0.05f;
        cam.farClipPlane = 10f;
        var data = cam.GetUniversalAdditionalCameraData();
        data.renderPostProcessing = false;

        // Luz de estudio de frente
        var l = new GameObject("Luz de estudio").AddComponent<Light>();
        l.transform.SetParent(root, false);
        l.transform.localPosition = new Vector3(0.4f, 2.2f, 1.4f);
        l.type = LightType.Point;
        l.range = 5f;
        l.intensity = 2.5f;
        l.color = new Color(1f, 0.96f, 0.9f);

        var st = root.gameObject.AddComponent<PhotoStudio>();
        st.cam = cam;
        st.spot = spot;
        return st;
    }

    // ================= Dia / noche =================
    static DayNight DayNightObj()
    {
        var dn = new GameObject("Dia y noche").AddComponent<DayNight>();
        dn.sun = GameObject.Find("Sol amanecer").GetComponent<Light>();
        dn.skyLow = GameObject.Find("Cielo bajo").GetComponent<Renderer>();
        dn.skyHigh = GameObject.Find("Cielo alto").GetComponent<Renderer>();
        var booth = GameObject.Find("Luz cabina");
        dn.boothLight = booth != null ? booth.GetComponent<Light>() : null;
        dn.probe = GameObject.Find("Reflejos").GetComponent<ReflectionProbe>();
        var strips = new List<Renderer>();
        foreach (var r in GameObject.Find("Terminal").GetComponentsInChildren<Renderer>())
            if (r.name == "Tira de luz") strips.Add(r);
        dn.ceilingStrips = strips.ToArray();
        var night = new List<Light>();
        foreach (var l in GameObject.Find("Terminal").GetComponentsInChildren<Light>(true))
            if (l.name == "Foco pista") night.Add(l);
        dn.nightLights = night.ToArray();
        return dn;
    }

    // ================= Sonido =================
    static void Sound()
    {
        var root = new GameObject("Sonido");
        var a = root.AddComponent<AirportAudio>();
        a.ambience = Source(root.transform, "Ambiente terminal");
        a.fx = Source(root.transform, "Efectos");
        a.pa = Source(root.transform, "Megafonia");
        a.music = Source(root.transform, "Musica");
    }

    static AudioSource Source(Transform parent, string name)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var s = go.AddComponent<AudioSource>();
        s.playOnAwake = false;
        return s;
    }

    // ================= Interfaz (UI Toolkit: Assets/UI/Control.uxml + Control.uss) =================
    static void Interface()
    {
        const string uxmlPath = "Assets/UI/Control.uxml";
        const string themePath = "Assets/UI/Tema.tss";
        const string panelPath = "Assets/UI/PanelControl.asset";
        var uxml = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(uxmlPath);
        var theme = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(themePath);
        if (uxml == null || theme == null) Debug.LogError("[Mi juego] Falta " + uxmlPath + " o " + themePath);

        var panel = AssetDatabase.LoadAssetAtPath<PanelSettings>(panelPath);
        if (panel == null)
        {
            panel = ScriptableObject.CreateInstance<PanelSettings>();
            AssetDatabase.CreateAsset(panel, panelPath);
        }
        panel.themeStyleSheet = theme;
        panel.scaleMode = PanelScaleMode.ScaleWithScreenSize;
        panel.referenceResolution = new Vector2Int(1920, 1080);
        panel.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
        panel.match = 0.5f;
        EditorUtility.SetDirty(panel);

        var go = new GameObject("Interfaz");
        var doc = go.AddComponent<UIDocument>();
        doc.panelSettings = panel;
        doc.visualTreeAsset = uxml;
        go.AddComponent<SecurityUI>();
        go.AddComponent<EscanerUI>();   // pantalla grande del escaner de equipaje

        var es = new GameObject("EventSystem", typeof(EventSystem));
        es.AddComponent<InputSystemUIInputModule>();
    }

    // ================= Ayudas =================
    static void EnsureFolder(string path)
    {
        if (!AssetDatabase.IsValidFolder(path)) System.IO.Directory.CreateDirectory(path);
    }

    static Transform Point(Transform parent, string name, Vector3 pos, Vector3 forward)
    {
        var t = Group(parent, name);
        t.position = pos;
        t.rotation = Quaternion.LookRotation(forward);
        return t;
    }

    static Transform LookAt(Transform parent, string name, Vector3 pos, Vector3 target)
    {
        var t = Group(parent, name);
        t.position = pos;
        t.rotation = Quaternion.LookRotation(target - pos);
        return t;
    }

    static Transform[] Path(Transform parent, Vector3[] pts)
    {
        var list = new List<Transform>();
        for (int i = 0; i < pts.Length; i++) list.Add(Point(parent, "Punto " + (i + 1), pts[i], Vector3.forward));
        return list.ToArray();
    }

    static TextMesh Text(Transform parent, string name, Vector3 pos, string text, float size, Color color, TextAnchor anchor)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        var tm = go.AddComponent<TextMesh>();
        var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        tm.font = font;
        tm.fontSize = 160;                 // letra grande en la textura = texto nitido
        tm.characterSize = size * 64f / 160f;
        tm.anchor = anchor;
        tm.alignment = anchor == TextAnchor.MiddleCenter ? TextAlignment.Center : TextAlignment.Left;
        tm.color = color;
        tm.text = text;
        tm.lineSpacing = 1.1f;
        // Material propio: el de la fuente se dibuja encima de todo (atravesaba a los pasajeros)
        var mat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/TextoMundo.mat");
        if (mat == null)
        {
            mat = new Material(Shader.Find("MiJuego/TextoMundo"));
            AssetDatabase.CreateAsset(mat, "Assets/Materials/TextoMundo.mat");
        }
        mat.mainTexture = font.material.mainTexture;
        go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        go.AddComponent<WorldText>();
        return tm;
    }

    static Transform Group(Transform parent, string name)
    {
        var t = new GameObject(name).transform;
        if (parent != null) t.SetParent(parent, false);
        return t;
    }

    static GameObject Prim(Transform parent, PrimitiveType type, string name, Vector3 pos, Vector3 scale, Material m)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = m;
        return go;
    }

    static GameObject Box(Transform parent, string name, Vector3 pos, Vector3 size, Material m, bool collider)
    {
        var go = Prim(parent, PrimitiveType.Cube, name, pos, size, m);
        if (collider) go.AddComponent<BoxCollider>();
        return go;
    }

    static GameObject Cyl(Transform parent, string name, Vector3 pos, float radius, float h, Material m)
        => Prim(parent, PrimitiveType.Cylinder, name, pos, new Vector3(radius * 2f, h / 2f, radius * 2f), m);

    static GameObject Sphere(Transform parent, string name, Vector3 pos, float radius, Material m)
        => Prim(parent, PrimitiveType.Sphere, name, pos, Vector3.one * radius * 2f, m);
}

// Materiales URP guardados en Assets/Materials (se reutilizan entre versiones)
public static class Mats
{
    public static Material Get(string name, Color color, float smoothness = 0.2f, float metallic = 0f)
    {
        if (!AssetDatabase.IsValidFolder("Assets/Materials")) AssetDatabase.CreateFolder("Assets", "Materials");
        string path = "Assets/Materials/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(m, path);
        }
        m.SetColor("_BaseColor", color);
        m.SetFloat("_Smoothness", smoothness);
        m.SetFloat("_Metallic", metallic);
        m.DisableKeyword("_EMISSION");
        EditorUtility.SetDirty(m);
        return m;
    }

    public static Material Glow(string name, Color color, float intensity)
    {
        var m = Get(name, color, 0.5f);
        m.EnableKeyword("_EMISSION");
        m.SetColor("_EmissionColor", color * intensity);
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        return m;
    }

    // Con textura + mapa de normales; el brillo sale del canal alfa de la textura
    public static Material Tex(string name, Texture2D albedo, Texture2D normal, Vector2 tiling, Color tint, float smoothness, float bump)
    {
        var m = Get(name, tint, smoothness);
        m.SetTexture("_BaseMap", albedo);
        m.SetTextureScale("_BaseMap", tiling);
        if (normal != null)
        {
            m.SetTexture("_BumpMap", normal);
            m.SetFloat("_BumpScale", bump);
            m.EnableKeyword("_NORMALMAP");
        }
        m.SetFloat("_SmoothnessTextureChannel", 1f);
        m.EnableKeyword("_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A");
        EditorUtility.SetDirty(m);
        return m;
    }

    // Transparente (cristal)
    public static Material Glass(string name, Color c)
    {
        var m = Get(name, c, 0.95f);
        m.SetFloat("_Surface", 1f);
        m.SetFloat("_Blend", 0f);
        m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_ZWrite", 0f);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.SetOverrideTag("RenderType", "Transparent");
        m.renderQueue = (int)RenderQueue.Transparent;
        return m;
    }
}
