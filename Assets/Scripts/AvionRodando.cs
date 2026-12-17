using UnityEngine;

// Avion que rueda despacio por la pista de fuera (de un lado a otro) con el ruido de los motores.
// Cuando sale de la vista vuelve a aparecer por el otro lado.
public class AvionRodando : MonoBehaviour
{
    public float fromX = -150f, toX = 150f;   // recorrido en X (mundo)
    public float speed = 9f;                  // m/s (rodando por la pista)
    public float wait = 8f;                   // segundos fuera de la vista antes de volver a pasar

    AudioSource engines;
    float pause;

    void Start()
    {
        var clip = AirportAudio.Load("avion");
        if (clip == null) return;
        engines = gameObject.AddComponent<AudioSource>();
        engines.clip = clip;
        engines.loop = true;
        engines.spatialBlend = 1f;
        engines.rolloffMode = AudioRolloffMode.Linear;
        engines.minDistance = 30f;
        engines.maxDistance = 260f;
        engines.volume = 0.55f;
        engines.dopplerLevel = 0.3f;
        engines.time = Random.value * clip.length;
        engines.Play();
        // Se oye a traves del cristal del ventanal: sin agudos
        var lpf = gameObject.AddComponent<AudioLowPassFilter>();
        lpf.cutoffFrequency = 900f;
    }

    void Update()
    {
        if (pause > 0f) { pause -= Time.deltaTime; return; }
        var p = transform.position;
        p.x += Mathf.Sign(toX - fromX) * speed * Time.deltaTime;
        if ((toX > fromX && p.x > toX) || (toX < fromX && p.x < toX)) { p.x = fromX; pause = wait; }
        transform.position = p;
    }
}
