using UnityEngine;

// Hace que las personas giren la cabeza (IK de mirada del Animator humanoide):
//  - En la ventanilla te miran a ti (a la camara).
//  - Andando miran hacia donde van.
//  - Esperando en la cola o sentadas, de vez en cuando miran el panel de salidas,
//    a un lado, al movil o al frente.
//  - Mientras hablan, la cabeza se mueve un poco.
// Necesita que la capa del Animator tenga "IK Pass" (lo pone el montaje).
[RequireComponent(typeof(Animator))]
public class MiradaIK : MonoBehaviour
{
    static readonly Vector3 Board = new Vector3(0f, 4.3f, 15f);   // panel de salidas

    Animator anim;
    Person person;
    Vector3 target, current;
    float weight, wantWeight, nextChange, talkUntil, seed;

    public void Talk(float seconds) { talkUntil = Time.time + seconds; }

    void Awake()
    {
        anim = GetComponent<Animator>();
        person = GetComponentInParent<Person>();
        seed = Random.value * 100f;
        current = target = transform.position + transform.forward * 3f + Vector3.up * 1.6f;
    }

    void Update()
    {
        if (person == null) return;
        Vector3 head = transform.position + Vector3.up * (person.Seated ? 1.15f : 1.6f);
        var cam = Camera.main;
        bool atDesk = cam != null && !person.Walking && !person.Seated &&
                      Vector3.Distance(cam.transform.position, head) < 2.6f &&
                      Vector3.Dot(transform.forward, cam.transform.position - head) > 0f;

        if (atDesk)
        {
            target = cam.transform.position;
            wantWeight = 0.9f;
        }
        else if (person.Walking)
        {
            target = head + transform.forward * 6f + transform.right * Mathf.Sin(Time.time * 0.4f + seed) * 1.2f;
            wantWeight = 0.35f;
        }
        else if (Time.time >= nextChange)
        {
            nextChange = Time.time + Random.Range(2.5f, 6.5f);
            float r = Random.value;
            if (r < 0.35f) { target = head + transform.forward * 4f; wantWeight = 0.25f; }                       // al frente
            else if (r < 0.55f && !person.Seated) { target = Board; wantWeight = 0.75f; }                       // el panel de salidas
            else if (r < 0.8f)                                                                                   // a un lado
            {
                target = head + transform.forward * 3f + transform.right * Random.Range(-3.5f, 3.5f) + Vector3.up * Random.Range(-0.4f, 0.5f);
                wantWeight = 0.7f;
            }
            else { target = head + transform.forward * 0.55f - Vector3.up * 0.75f; wantWeight = 0.8f; }       // al movil
        }

        // Si el punto queda detras, no se tuerce el cuello
        if (Vector3.Dot(transform.forward, (target - head).normalized) < -0.1f) wantWeight = 0f;

        current = Vector3.Lerp(current, target, Time.deltaTime * (atDesk ? 4f : 2.2f));
        weight = Mathf.MoveTowards(weight, wantWeight, Time.deltaTime * 1.2f);
    }

    void OnAnimatorIK(int layer)
    {
        if (anim == null) return;
        Vector3 t = current;
        if (Time.time < talkUntil)
        {
            // asiente y gira un poco al hablar
            t += Vector3.up * Mathf.Sin(Time.time * 8.5f + seed) * 0.05f + transform.right * Mathf.Sin(Time.time * 3.7f + seed) * 0.05f;
        }
        anim.SetLookAtWeight(weight, 0.12f, 0.75f, 1f, 0.55f);
        anim.SetLookAtPosition(t);
    }
}
