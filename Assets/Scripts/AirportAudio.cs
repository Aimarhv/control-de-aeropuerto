using UnityEngine;

// Sonidos del juego.
// Grabaciones reales en Assets/Resources/Sonidos (ver CREDITOS.txt): murmullo de la terminal con voces,
// avisos de megafonia (español + inglés), sello, papeles, pasos, bandeja del escaner, tos, teclado...
// Si falta algun archivo se usa el sonido hecho por codigo de siempre.
public class AirportAudio : MonoBehaviour
{
    public static AirportAudio Instance { get; private set; }

    [Header("Las pone el montaje")]
    public AudioSource ambience, fx, pa;
    public AudioSource music;          // musica de fondo (dia / noche)

    const int SR = 22050;
    AudioClip crowd, chime, stamp, paper, ok, bad, whoosh, click;
    AudioClip musicDay, musicNight, beepOk, beepAlarm, notify;
    public static AudioClip StepClip { get; private set; }
    static AudioClip[] steps, papers, stamps, trays, coughs, announcements;
    AudioClip tray, typingClip;
    bool recordedAmbience;
    int lastPa = -1;
    float nextCough;

    // Un sonido grabado de Resources/Sonidos (null si no esta)
    public static AudioClip Load(string name) => Resources.Load<AudioClip>("Sonidos/" + name);

    static AudioClip[] LoadSet(string name, int count)
    {
        var list = new System.Collections.Generic.List<AudioClip>();
        for (int i = 0; i < count; i++) { var c = Load(name + i); if (c != null) list.Add(c); }
        return list.Count > 0 ? list.ToArray() : null;
    }

    static AudioClip Pick(AudioClip[] set, AudioClip fallback) => set != null ? set[Random.Range(0, set.Length)] : fallback;

    // Un paso al azar (los usan las personas al andar)
    public static AudioClip RandomStep() => Pick(steps, StepClip);
    bool nightMusic;
    Coroutine fade;
    float nextPa;

    void Awake()
    {
        Instance = this;
        crowd = MakeLoop("Terminal", 20f, 1.5f, 1, Crowd);
        chime = Make("Megafonia", 2.2f, 2, Chime);
        stamp = Make("Sello", 0.35f, 3, Stamp);
        paper = Make("Papeles", 0.35f, 4, Paper);
        ok = Make("Correcto", 0.5f, 5, (t, r) => (S(784f, t) + (t > 0.12f ? S(1175f, t) : 0f)) * 0.22f * Mathf.Exp(-t * 6f));
        bad = Make("Error", 0.6f, 6, (t, r) => Mathf.Sign(S(140f, t)) * 0.22f * (t < 0.25f || (t > 0.32f && t < 0.55f) ? 1f : 0f));
        whoosh = Make("Golpe", 1.2f, 7, Whoosh);
        click = Make("Click", 0.05f, 8, (t, r) => N(r) * Mathf.Exp(-t * 180f) * 0.6f);
        StepClip = Make("Paso", 0.12f, 9, Step);
        // Aviso del movil: dos notas cortas
        notify = Make("Aviso movil", 0.34f, 13, (t, r) => (t < 0.13f ? S(1046.5f, t) : S(1568f, t)) * 0.18f * Mathf.Min(1f, ((t < 0.13f ? 0.13f : 0.34f) - t) * 25f) * Mathf.Min(1f, (t < 0.13f ? t : t - 0.13f) * 200f));
        beepOk = Make("Arco OK", 0.25f, 10, (t, r) => S(1320f, t) * 0.25f * Mathf.Min(1f, (0.25f - t) * 20f));
        beepAlarm = Make("Arco alarma", 1.2f, 11, (t, r) => (Mathf.Repeat(t, 0.3f) < 0.15f ? S(880f, t) : S(660f, t)) * 0.3f);
        musicDay = MakeMusic("Musica dia", false);
        musicNight = MakeMusic("Musica noche", true);

        // Grabaciones reales (si estan)
        var amb = Load("ambiente_terminal");
        if (amb != null) { crowd = amb; recordedAmbience = true; }
        steps = LoadSet("paso", 5);
        papers = LoadSet("papeles", 4);
        stamps = LoadSet("sello", 2);
        trays = LoadSet("bandeja", 2);
        coughs = LoadSet("tos", 2);
        announcements = LoadSet("megafonia", 6);
        typingClip = Load("teclado");
        var c = Load("clic"); if (c != null) click = c;
    }

    void Start()
    {
        if (music == null) { music = gameObject.AddComponent<AudioSource>(); music.playOnAwake = false; }
        ambience.clip = crowd;
        ambience.loop = true;
        ambience.volume = recordedAmbience ? 0.32f : 0.2f;
        ambience.Play();
        nextCough = Time.time + Random.Range(8f, 20f);

        // La operadora del escaner teclea (se oye cuando estas en su puesto)
        var op = GameObject.Find("Operadora rayos X");
        if (op != null && typingClip != null)
        {
            var t = op.AddComponent<AudioSource>();
            t.clip = typingClip; t.loop = true; t.spatialBlend = 1f;
            t.rolloffMode = AudioRolloffMode.Linear; t.minDistance = 0.8f; t.maxDistance = 6f; t.volume = 0.35f;
            t.Play();
        }
        music.loop = true;
        music.volume = 0f;
        SetMusic(false);
        nextPa = Time.time + Random.Range(15f, 30f);
    }

    void Update()
    {
        if (Time.time >= nextPa)
        {
            nextPa = Time.time + Random.Range(40f, 75f);
            pa.PlayOneShot(chime, 0.45f);
            // Despues del ding-dong, un aviso de verdad (sin repetir el anterior)
            if (announcements != null)
            {
                int k = Random.Range(0, announcements.Length);
                if (announcements.Length > 1 && k == lastPa) k = (k + 1) % announcements.Length;
                lastPa = k;
                StartCoroutine(Announce(announcements[k]));
            }
        }
        // Alguien tose por la terminal (de vez en cuando, en un sitio al azar)
        if (coughs != null && Time.time >= nextCough)
        {
            nextCough = Time.time + Random.Range(14f, 35f);
            var pos = new Vector3(Random.Range(-15f, 15f), 1.6f, Random.Range(6f, 19f));
            AudioSource.PlayClipAtPoint(Pick(coughs, null), pos, 0.35f);
        }
    }

    System.Collections.IEnumerator Announce(AudioClip clip)
    {
        yield return new WaitForSeconds(2.3f);
        pa.PlayOneShot(clip, 0.55f);
    }

    public void Stamp() { fx.PlayOneShot(Pick(stamps, stamp), stamps != null ? 0.9f : 1f); }
    public void Paper() { fx.PlayOneShot(Pick(papers, paper), papers != null ? 0.55f : 0.45f); }
    public void Tray() { if (trays != null) fx.PlayOneShot(Pick(trays, null), 0.7f); else Stamp(); }   // bulto en la bandeja
    public void Right() { fx.PlayOneShot(ok, 0.8f); }
    public void Wrong() { fx.PlayOneShot(bad, 0.8f); }
    public void Whoosh() { fx.PlayOneShot(whoosh, 0.7f); }
    public void Click() { fx.PlayOneShot(click, 0.6f); }

    // Arco detector: pitido normal o alarma si lleva un arma
    public void Notify() { fx.PlayOneShot(notify, 0.7f); }
    public void Arch(bool alarm) { fx.PlayOneShot(alarm ? beepAlarm : beepOk, alarm ? 0.9f : 0.5f); }

    // Cambia la musica con un fundido
    public void SetMusic(bool night)
    {
        if (music.clip != null && night == nightMusic && music.isPlaying) return;
        nightMusic = night;
        if (fade != null) StopCoroutine(fade);
        fade = StartCoroutine(FadeTo(night ? musicNight : musicDay));
    }

    const float MusicBase = 0.14f;
    bool musicFading;

    System.Collections.IEnumerator FadeTo(AudioClip clip)
    {
        musicFading = true;
        while (music.isPlaying && music.volume > 0.01f) { music.volume -= Time.unscaledDeltaTime * 0.4f; yield return null; }
        music.clip = clip;
        music.Play();
        float target = MusicBase * Ajustes.Music;
        while (music.volume < target) { music.volume = Mathf.Min(target, music.volume + Time.unscaledDeltaTime * 0.15f); yield return null; }
        musicFading = false;
    }

    // Opciones > Musica
    public void UpdateMusicVolume()
    {
        if (!musicFading && music != null) music.volume = MusicBase * Ajustes.Music;
    }

    // ---------- Generadores ----------
    delegate float Gen(float t, System.Random r);

    static AudioClip Make(string name, float seconds, int seed, Gen g)
    {
        int n = (int)(SR * seconds);
        var d = new float[n];
        var rng = new System.Random(seed);
        for (int i = 0; i < n; i++) d[i] = Mathf.Clamp(g((float)i / SR, rng), -1f, 1f);
        var c = AudioClip.Create(name, n, 1, SR, false);
        c.SetData(d, 0);
        return c;
    }

    // Bucle sin cortes: el final se mezcla con el principio (no se nota donde empieza otra vez)
    static AudioClip MakeLoop(string name, float seconds, float overlap, int seed, Gen g)
    {
        int n = (int)(SR * seconds), o = (int)(SR * overlap);
        var raw = new float[n + o];
        var rng = new System.Random(seed);
        for (int i = 0; i < raw.Length; i++) raw[i] = g((float)i / SR, rng);
        var d = new float[n];
        for (int i = 0; i < n; i++) d[i] = raw[i];
        for (int i = 0; i < o; i++)
        {
            float k = (float)i / o;   // 0 -> 1
            d[i] = Mathf.Clamp(raw[i] * k + raw[n + i] * (1f - k), -1f, 1f);
        }
        var c = AudioClip.Create(name, n, 1, SR, false);
        c.SetData(d, 0);
        return c;
    }

    static float S(float f, float t) => Mathf.Sin(2f * Mathf.PI * f * t);
    static float N(System.Random r) => (float)r.NextDouble() * 2f - 1f;
    static float A(float fc) => 1f - Mathf.Exp(-2f * Mathf.PI * fc / SR);

    // Paso: golpe sordo corto
    static float lpStep;
    static float Step(float t, System.Random r)
    {
        lpStep += A(350f) * (N(r) - lpStep);
        return (lpStep * 3f + S(90f, t) * 0.4f) * Mathf.Exp(-t * 40f);
    }

    // ---------- Musica: acordes suaves en bucle (16 s) ----------
    // Dia: Do - La menor - Fa - Sol, tranquilo. Noche: La menor - Fa - Re menor - Mi, mas grave y lento.
    static AudioClip MakeMusic(string name, bool night)
    {
        float[][] chords = night
            ? new[] { new[] { 110f, 164.8f, 220f, 261.6f }, new[] { 87.3f, 174.6f, 220f, 261.6f }, new[] { 73.4f, 146.8f, 174.6f, 220f }, new[] { 82.4f, 164.8f, 207.7f, 246.9f } }
            : new[] { new[] { 130.8f, 261.6f, 329.6f, 392f }, new[] { 110f, 220f, 261.6f, 329.6f }, new[] { 87.3f, 261.6f, 349.2f, 440f }, new[] { 98f, 246.9f, 293.7f, 392f } };
        const float seconds = 16f;
        float barLen = seconds / chords.Length;
        int n = (int)(SR * seconds);
        var d = new float[n];
        var rng = new System.Random(night ? 77 : 33);

        for (int i = 0; i < n; i++)
        {
            float t = (float)i / SR;
            int bar = Mathf.Min((int)(t / barLen), chords.Length - 1);
            float tb = t - bar * barLen;
            // Envolvente del acorde: entra y sale suave (para que el bucle no salte)
            float env = Mathf.Min(1f, tb / 0.6f) * Mathf.Min(1f, (barLen - tb) / 0.6f);
            var c = chords[bar];
            float pad = 0f;
            for (int k = 0; k < c.Length; k++)
                pad += Mathf.Sin(2f * Mathf.PI * c[k] * t) * (k == 0 ? 0.5f : 0.22f) * (1f + 0.15f * Mathf.Sin(2f * Mathf.PI * 0.3f * t + k));
            // Arpegio: una nota del acorde cada medio segundo (de dia mas animado)
            float step = night ? 1f : 0.5f;
            int note = (int)(tb / step);
            float tn = tb - note * step;
            float arp = Mathf.Sin(2f * Mathf.PI * c[1 + note % 3] * 2f * t) * Mathf.Exp(-tn * (night ? 2.5f : 4f)) * (night ? 0.08f : 0.11f);
            d[i] = Mathf.Clamp((pad * 0.35f * env + arp * env) * 0.8f, -1f, 1f);
        }
        var clip = AudioClip.Create(name, n, 1, SR, false);
        clip.SetData(d, 0);
        return clip;
    }

    // Murmullo de gente: ruido muy filtrado (grave y apagado) que sube y baja despacio, como voces lejanas
    static float lpC, lpC2, lpC3, envC = 0.7f, envTarget = 0.7f;
    static float Crowd(float t, System.Random r)
    {
        float x = N(r);
        lpC += A(420f) * (x - lpC);
        lpC2 += A(140f) * (lpC - lpC2);
        lpC3 += A(900f) * ((lpC - lpC2) - lpC3);       // quita el siseo agudo
        if (r.NextDouble() < 0.00008) envTarget = 0.55f + (float)r.NextDouble() * 0.35f;
        envC += (envTarget - envC) * 0.00004f;          // cambios de volumen muy lentos
        float swell = 0.85f + 0.15f * Mathf.Sin(2f * Mathf.PI * 0.05f * t);
        return lpC3 * 2.2f * envC * swell;
    }

    // Ding-dong de megafonia
    static float Chime(float t, System.Random r)
    {
        float a = t < 0.9f ? Mathf.Exp(-t * 3f) * S(659f, t) : 0f;
        float b = t >= 0.55f ? Mathf.Exp(-(t - 0.55f) * 2.5f) * S(523f, t) : 0f;
        float c = t >= 1.1f ? Mathf.Exp(-(t - 1.1f) * 2.5f) * S(392f, t) : 0f;
        return (a + b + c) * 0.3f;
    }

    static float lpS;
    static float Stamp(float t, System.Random r)
    {
        lpS += A(500f) * (N(r) - lpS);
        return (lpS * 4f + S(70f, t) * 0.9f) * Mathf.Exp(-t * 22f);
    }

    static float lpP;
    static float Paper(float t, System.Random r)
    {
        float x = N(r);
        lpP += A(2500f) * (x - lpP);
        return (x - lpP) * 0.5f * Mathf.Sin(Mathf.PI * t / 0.35f) * (0.6f + 0.4f * S(30f, t));
    }

    static float lpW;
    static float Whoosh(float t, System.Random r)
    {
        lpW += A(200f + 1500f * Mathf.Sin(Mathf.PI * t / 1.2f)) * (N(r) - lpW);
        return lpW * 1.4f * Mathf.Sin(Mathf.PI * t / 1.2f);
    }
}
