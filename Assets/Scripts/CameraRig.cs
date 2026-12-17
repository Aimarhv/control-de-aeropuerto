using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

// Camara: vuelta lenta por la terminal en la pantalla de inicio,
// animacion de entrada hasta la cabina y, ya sentado, un poco de movimiento con el raton.
public class CameraRig : MonoBehaviour
{
    [Header("Las pone el montaje")]
    public Transform[] introPath;    // puntos del recorrido de entrada (el ultimo es la cabina)
    public Transform seat;           // vista desde la cabina
    public Transform orbitCenter;    // centro de la vuelta de la pantalla de inicio

    public float introTime = 7f;
    public float lookYaw = 3.5f, lookPitch = 2f;   // poco, para que no se mueva al tocar los papeles

    enum Mode { Orbit, Intro, Seated, Fixed }

    // Movil: al sacarlo, la camara baja la mirada hacia las manos
    float phone, phoneTarget;
    public void SetPhone(bool on) { phoneTarget = on ? 1f : 0f; }
    Mode mode = Mode.Orbit;
    float orbitAngle;

    void Start()
    {
        orbitAngle = 200f;
        UpdateOrbit(0f);
    }

    void LateUpdate()
    {
        if (mode == Mode.Orbit) UpdateOrbit(Time.unscaledDeltaTime);
        else if (mode == Mode.Seated) UpdateSeated();
    }

    void UpdateOrbit(float dt)
    {
        orbitAngle += dt * 4f;
        Vector3 c = orbitCenter.position;
        Vector3 p = c + Quaternion.Euler(0f, orbitAngle, 0f) * new Vector3(0f, 0f, -7.5f) + Vector3.up * 5.6f;   // dentro de los pilares y por encima de los carteles
        transform.SetPositionAndRotation(p, Quaternion.LookRotation((c + Vector3.up * 1.2f) - p));
    }

    // Mirar un poco hacia donde esta el raton (el cursor esta libre para usar los papeles)
    void UpdateSeated()
    {
        var m = Mouse.current;
        Vector2 n = Vector2.zero;
        if (m != null)
        {
            Vector2 pos = m.position.ReadValue();
            n = new Vector2(pos.x / Screen.width - 0.5f, pos.y / Screen.height - 0.5f) * 2f;
            n = Vector2.ClampMagnitude(n, 1.2f);
        }
        phone = Mathf.MoveTowards(phone, phoneTarget, Time.unscaledDeltaTime * 1.6f);
        float k = phone * phone * (3f - 2f * phone);
        // con el movil: mira hacia abajo, se echa un pelin atras y el raton casi no mueve la vista
        float breathe = Mathf.Sin(Time.unscaledTime * 1.3f) * 0.6f * k;
        Quaternion target = seat.rotation * Quaternion.Euler(-n.y * lookPitch * (1f - k) + 16f * k + breathe, n.x * lookYaw * (1f - k), -2f * k);
        Vector3 seatPos = seat.position - seat.forward * 0.08f * k - Vector3.up * 0.04f * k;
        transform.position = Vector3.Lerp(transform.position, seatPos, Time.deltaTime * 4f);
        transform.rotation = Quaternion.Slerp(transform.rotation, target, Time.deltaTime * 4f);
    }

    // Vuelo desde donde este la camara, pasando por los puntos, hasta la cabina
    public IEnumerator PlayIntro()
    {
        mode = Mode.Intro;
        var pts = new Vector3[introPath.Length + 1];
        var rots = new Quaternion[introPath.Length + 1];
        pts[0] = transform.position;
        rots[0] = transform.rotation;
        for (int i = 0; i < introPath.Length; i++) { pts[i + 1] = introPath[i].position; rots[i + 1] = introPath[i].rotation; }

        for (float t = 0f; t < 1f; t += Time.deltaTime / introTime)
        {
            float k = t * t * (3f - 2f * t);                 // suave al empezar y al acabar
            float f = k * (pts.Length - 1);
            int i = Mathf.Min(Mathf.FloorToInt(f), pts.Length - 2);
            float u = f - i;
            Vector3 p0 = pts[Mathf.Max(i - 1, 0)], p1 = pts[i], p2 = pts[i + 1], p3 = pts[Mathf.Min(i + 2, pts.Length - 1)];
            transform.position = CatmullRom(p0, p1, p2, p3, u);
            transform.rotation = Quaternion.Slerp(rots[i], rots[i + 1], u * u * (3f - 2f * u));
            yield return null;
        }
        transform.SetPositionAndRotation(seat.position, seat.rotation);
        mode = Mode.Seated;
    }

    // Viaje suave hasta un punto (por ejemplo, al puesto del escaner) y se queda quieta alli
    public IEnumerator MoveTo(Transform target, float time)
    {
        mode = Mode.Fixed;
        Vector3 p0 = transform.position;
        Quaternion r0 = transform.rotation;
        for (float t = 0f; t < 1f; t += Time.deltaTime / Mathf.Max(time, 0.01f))
        {
            float k = t * t * (3f - 2f * t);
            // un pequeno arco hacia arriba para que el viaje se vea natural
            transform.position = Vector3.Lerp(p0, target.position, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 0.25f;
            transform.rotation = Quaternion.Slerp(r0, target.rotation, k);
            yield return null;
        }
        transform.SetPositionAndRotation(target.position, target.rotation);
    }

    // Vuelta a la silla de la cabina
    public IEnumerator BackToSeat(float time)
    {
        yield return MoveTo(seat, time);
        mode = Mode.Seated;
    }

    static Vector3 CatmullRom(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
    {
        float t2 = t * t, t3 = t2 * t;
        return 0.5f * (2f * p1 + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
    }
}
