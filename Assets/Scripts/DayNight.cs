using UnityEngine;

// Cambia la terminal entre turno de manana (amanecer) y turno de noche.
// Usa copias de los materiales en tiempo de juego, asi no se tocan los .mat del proyecto.
public class DayNight : MonoBehaviour
{
    [Header("Las pone el montaje")]
    public Light sun;
    public Renderer skyLow, skyHigh;     // el cielo que se ve por el ventanal
    public Renderer[] ceilingStrips;     // tiras de luz del techo
    public Light boothLight;
    public ReflectionProbe probe;
    public Light[] nightLights;          // focos de la plataforma (solo de noche)

    Material low, high;
    Material[] strips;

    void Awake()
    {
        if (skyLow) low = skyLow.material;
        if (skyHigh) high = skyHigh.material;
        strips = new Material[ceilingStrips.Length];
        for (int i = 0; i < ceilingStrips.Length; i++) strips[i] = ceilingStrips[i].material;
    }

    public void Apply(bool night)
    {
        if (night)
        {
            // Noche cerrada: cielo casi negro, luces de pista naranjas abajo, techo encendido a tope
            Sky(low, new Color(0.18f, 0.09f, 0.04f), 0.5f);
            Sky(high, new Color(0.01f, 0.012f, 0.03f), 1f);
            sun.color = new Color(0.45f, 0.55f, 0.9f);
            sun.intensity = 0.12f;
            foreach (var m in strips) Sky(m, new Color(1f, 0.95f, 0.85f), 3.2f);
            if (boothLight) boothLight.intensity = 1.8f;
            RenderSettings.ambientSkyColor = new Color(0.13f, 0.15f, 0.24f);
            RenderSettings.ambientEquatorColor = new Color(0.1f, 0.11f, 0.16f);
            RenderSettings.ambientGroundColor = new Color(0.08f, 0.08f, 0.1f);
            RenderSettings.fogColor = new Color(0.025f, 0.03f, 0.06f);
        }
        else
        {
            // Amanecer
            Sky(low, new Color(0.95f, 0.55f, 0.35f), 1.1f);
            Sky(high, new Color(0.25f, 0.38f, 0.7f), 1f);
            sun.color = new Color(1f, 0.78f, 0.6f);
            sun.intensity = 0.9f;
            foreach (var m in strips) Sky(m, new Color(1f, 0.97f, 0.9f), 2.2f);
            if (boothLight) boothLight.intensity = 1.2f;
            RenderSettings.ambientSkyColor = new Color(0.62f, 0.66f, 0.75f);
            RenderSettings.ambientEquatorColor = new Color(0.5f, 0.5f, 0.55f);
            RenderSettings.ambientGroundColor = new Color(0.22f, 0.22f, 0.25f);
            RenderSettings.fogColor = new Color(0.58f, 0.62f, 0.7f);   // bruma clara de la manana
        }
        if (nightLights != null) foreach (var l in nightLights) if (l) l.enabled = night;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        DynamicGI.UpdateEnvironment();
        if (probe) probe.RenderProbe();   // reflejos del suelo con la luz nueva
    }

    static void Sky(Material m, Color c, float intensity)
    {
        if (m == null) return;
        m.SetColor("_BaseColor", c);
        m.SetColor("_EmissionColor", c * intensity);
        m.SetFloat("_Smoothness", 0.1f);   // que no refleje (de noche se veia gris)
    }
}
