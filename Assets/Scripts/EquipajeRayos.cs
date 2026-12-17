using System.Collections;
using UnityEngine;

// La bandeja de la cinta del escaner de rayos X.
// El pasajero deja SU bulto en ella (se engancha con Hold), la bandeja entra en la maquina
// y sale por el otro lado, donde el pasajero lo recoge (Release).
public class EquipajeRayos : MonoBehaviour
{
    [Header("Las pone el montaje")]
    public Transform[] rodillos;       // rodillos de la cinta (giran mientras se mueve)
    public float alturaCinta = 0.79f;  // y de la bandeja encima de la cinta
    public float zCinta = 0.1f;

    public bool Moving { get; private set; }
    Transform held;

    void Awake() { gameObject.SetActive(false); }

    // La bandeja vacia aparece al principio de la cinta
    public void Mostrar(float x)
    {
        gameObject.SetActive(true);
        transform.position = new Vector3(x, alturaCinta, zCinta);
        transform.rotation = Quaternion.Euler(0f, Random.Range(-5f, 5f), 0f);
    }

    public void Ocultar()
    {
        if (held != null) Destroy(held.gameObject);
        held = null;
        gameObject.SetActive(false);
    }

    // Como queda el bulto tumbado en la bandeja (posicion y giro en el mundo)
    public void Pose(int variant, out Vector3 pos, out Quaternion rot)
    {
        var size = BagBuilder.Size(variant);
        Quaternion local;
        float h;
        switch (variant)
        {
            case 0: local = Quaternion.Euler(90f, 90f, 0f); h = size.z; break;   // maleta tumbada, a lo largo de la cinta
            case 1: local = Quaternion.Euler(90f, 90f, 0f); h = size.z; break;   // mochila tumbada
            case 2: local = Quaternion.identity; h = size.y; break;              // bolsa tal cual
            default: local = Quaternion.Euler(90f, 0f, 0f); h = size.z; break;  // maletin plano
        }
        rot = transform.rotation * local;
        pos = transform.position + transform.up * (0.02f + h * 0.5f);
    }

    // Engancha el bulto a la bandeja (ya colocado)
    public void Hold(Transform bag, int variant)
    {
        held = bag;
        BagBuilder.SetHandle(bag, false);   // asa recogida en la bandeja
        Pose(variant, out var p, out var r);
        bag.SetParent(transform, true);
        bag.SetPositionAndRotation(p, r);
    }

    // Lo devuelve (el pasajero lo recoge)
    public Transform Release()
    {
        var b = held;
        held = null;
        if (b != null) b.SetParent(null, true);
        return b;
    }

    // Avanza por la cinta hasta x (con arranque y frenada suaves)
    public IEnumerator Rodar(float toX, float speed = 0.8f)
    {
        Moving = true;
        float from = transform.position.x;
        float time = Mathf.Abs(toX - from) / speed;
        for (float t = 0f; t < 1f; t += Time.deltaTime / Mathf.Max(time, 0.01f))
        {
            float k = t * t * (3f - 2f * t);
            var p = transform.position;
            p.x = Mathf.Lerp(from, toX, k);
            transform.position = p;
            yield return null;
        }
        var end = transform.position;
        end.x = toX;
        transform.position = end;
        Moving = false;
    }

    void Update()
    {
        // Los rodillos giran mientras la bandeja se mueve
        if (!Moving || rodillos == null) return;
        foreach (var r in rodillos)
            if (r) r.Rotate(0f, -360f * Time.deltaTime, 0f, Space.Self);   // eje del cilindro
    }
}
