using System.Collections;
using UnityEngine;

// Pasajero hecho con piezas. Cambia de aspecto (SetLook) y camina por puntos (WalkTo).
public class Person : MonoBehaviour
{
    [Header("Las pone el montaje")]
    public Transform body;              // todo el cuerpo (para la altura y el balanceo)
    public Transform legL, legR, armL, armR;
    public Renderer torso, head, hair, legLR, legRR, armLR, armRR, hatR, beardR;
    public GameObject glasses, hat, beard, suitcase;

    public bool Walking { get; private set; }
    public bool mirar = true;           // gira la cabeza (falso en el personal)
    public bool Seated;                 // sentado en la sala de espera
    MiradaIK gaze;
    AgarreMaleta holder;   // si existe, el equipaje lo coloca el (en la mano)

    // Mientras habla mueve un poco la cabeza
    public void Talk(float seconds) { if (gaze != null) gaze.Talk(seconds); }

    // Personaje de Mixamo (si lo hay): sustituye al muneco de piezas
    GameObject model;
    Animator anim;
    public CharacterModel Current { get; private set; }
    bool walkParams;

    public void SetModel(CharacterModel m, RuntimeAnimatorController ctrl)
    {
        if (m == null || m.prefab == null) return;
        if (Current == m && model != null) return;
        if (model != null) Destroy(model);
        Current = m;
        model = Instantiate(m.prefab, transform);
        model.name = "Modelo " + m.name;
        model.transform.localPosition = Vector3.zero;
        model.transform.localRotation = Quaternion.identity;
        model.transform.localScale = Vector3.one * m.scale;
        anim = model.GetComponent<Animator>();
        if (anim == null) anim = model.AddComponent<Animator>();
        // Cada personaje con su forma de andar (si la tiene); si no, la comun
        anim.runtimeAnimatorController = m.controller != null && ctrl != null && ctrl.name == "Pasajero" ? m.controller : ctrl;
        walkRef = m.controller != null && m.walkSpeed > 0.3f && anim.runtimeAnimatorController == m.controller ? m.walkSpeed : 0f;
        anim.applyRootMotion = false;
        anim.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
        anim.Update(Random.value);   // que no respiren todos a la vez
        walkParams = false;          // el personal sentado no tiene "Andando"
        foreach (var prm in anim.parameters) if (prm.name == "Andando") walkParams = true;
        // Mira a su alrededor (y a ti cuando esta en la ventanilla). El personal no: esta trabajando.
        if (mirar && anim.isHuman) gaze = model.AddComponent<MiradaIK>();
        // Coge el equipaje con la mano (asa en el puno, maleta con ruedas en el suelo)
        if (anim.isHuman) holder = model.AddComponent<AgarreMaleta>();
        if (body) body.gameObject.SetActive(false);
    }
    float phase;
    float walkRef;        // velocidad de su animacion de andar (0 = la comun)
    float breathOffset;   // para que no respiren todos a la vez

    // ---------- Equipaje que lleva ----------
    public Transform Bag { get; private set; }
    public int BagVariant { get; private set; } = -1;

    // Crea su bulto (maleta, mochila, bolsa o maletin) y se lo pone encima
    public void SetBag(int variant, Color color)
    {
        ClearBag();
        if (suitcase) suitcase.SetActive(false);   // la maleta vieja del muneco de piezas
        BagVariant = variant;
        Bag = BagBuilder.Build(variant, color).transform;
        Bag.name = "Equipaje de " + name;
        AttachBag();
    }

    public void ClearBag()
    {
        if (Bag != null) Destroy(Bag.gameObject);
        Bag = null;
        BagVariant = -1;
    }

    // Lo coloca en su sitio: la maleta con ruedas va detras (tirando de ella),
    // la mochila en la espalda y la bolsa o el maletin en la mano derecha
    public void AttachBag()
    {
        if (Bag == null) return;
        BagBuilder.SetHandle(Bag, true);
        var root = transform;
        Transform chest = null;
        if (BagVariant == 1 && anim != null && anim.isHuman && anim.isActiveAndEnabled)
        {
            anim.Update(0f);   // pose actual (de pie) antes de engancharla
            chest = anim.GetBoneTransform(HumanBodyBones.UpperChest);
            if (chest == null) chest = anim.GetBoneTransform(HumanBodyBones.Chest);
        }
        switch (BagVariant)
        {
            case 0:   // maleta con ruedas: detras a la derecha, inclinada (tira de ella)
                Bag.SetParent(root, false);
                Bag.localPosition = new Vector3(0.3f, 0.3f, -0.34f);
                Bag.localRotation = Quaternion.Euler(22f, 0f, 0f);
                break;
            case 1:   // mochila en la espalda (sigue al pecho al andar)
                if (chest != null)
                {
                    Bag.SetParent(chest, true);
                    Bag.SetPositionAndRotation(root.position + root.up * 1.22f - root.forward * 0.2f, root.rotation);
                }
                else
                {
                    Bag.SetParent(root, false);
                    Bag.localPosition = new Vector3(0f, 1.22f, -0.2f);
                    Bag.localRotation = Quaternion.identity;
                }
                break;
            default:  // bolsa de deporte / maletin colgando de la mano derecha (se balancea al andar)
                Bag.SetParent(root, false);
                Bag.localPosition = HandBagPos;
                Bag.localRotation = Quaternion.Euler(0f, 90f, 0f);
                break;
        }
    }

    Vector3 HandBagPos => new Vector3(0.27f, BagVariant == 2 ? 0.56f : 0.62f, 0.02f);

    // Balanceo de la bolsa de mano al andar
    void SwingBag()
    {
        if (Bag == null || BagVariant < 2 || Bag.parent != transform || holder != null) return;
        float swing = Walking ? Mathf.Sin(phase) * 9f : 0f;
        Bag.localRotation = Quaternion.Slerp(Bag.localRotation, Quaternion.Euler(swing, 90f, 0f), Time.deltaTime * 10f);
        Bag.localPosition = HandBagPos + new Vector3(0f, 0f, Walking ? Mathf.Sin(phase) * 0.04f : 0f);
    }

    // Recoge un bulto (el suyo, al salir del escaner)
    public void GiveBag(Transform b)
    {
        Bag = b;
        AttachBag();
    }

    // Lo suelta (para dejarlo en la bandeja del escaner)
    public Transform DetachBag()
    {
        if (Bag != null) Bag.SetParent(null, true);
        return Bag;
    }

    AudioSource steps;
    float stepTimer;

    void Awake()
    {
        breathOffset = Random.value * 10f;
        // Pasos en 3D: se oyen mas cuanto mas cerca de la cabina
        steps = GetComponent<AudioSource>();
        if (steps == null) steps = gameObject.AddComponent<AudioSource>();
        steps.playOnAwake = false;
        steps.spatialBlend = 1f;
        steps.rolloffMode = AudioRolloffMode.Linear;
        steps.minDistance = 1.5f;
        steps.maxDistance = 14f;
    }

    public void SetLook(Look l)
    {
        Paint(torso, l.coat);
        Paint(armLR, l.coat);
        Paint(armRR, l.coat);
        Paint(head, l.skin);
        Paint(legLR, l.pants);
        Paint(legRR, l.pants);
        Paint(hair, l.hair);
        Paint(beardR, l.hair);
        Paint(hatR, new Color(l.coat.r * 0.5f, l.coat.g * 0.5f, l.coat.b * 0.5f));
        hair.gameObject.SetActive(!l.bald || l.female);
        hair.transform.localScale = l.female ? new Vector3(0.3f, 0.33f, 0.27f) : new Vector3(0.28f, 0.15f, 0.28f);
        hair.transform.localPosition = l.female ? new Vector3(0f, 1.665f, -0.07f) : new Vector3(0f, 1.7f, -0.015f);
        glasses.SetActive(l.glasses);
        hat.SetActive(l.hat);
        beard.SetActive(l.beard);
        body.localScale = Vector3.one * l.height;
    }

    static void Paint(Renderer r, Color c)
    {
        if (r != null) r.material.SetColor("_BaseColor", c);
    }

    public void Place(Vector3 p, Vector3 lookDir)
    {
        transform.position = p;
        if (lookDir != Vector3.zero) transform.rotation = Quaternion.LookRotation(lookDir);
    }

    // Velocidad de referencia de la animacion de andar (la pone la partida)
    public static float WalkRef = 1.35f;
    public float Speed { get; private set; }   // velocidad actual (con arranque y frenada)

    // Anda por los puntos: arranca y frena suave, gira hacia donde va
    public IEnumerator WalkTo(Vector3[] points, float speed = 1.4f)
    {
        Walking = true;
        for (int i = 0; i < points.Length; i++)
        {
            var target = points[i];
            bool last = i == points.Length - 1;
            while ((transform.position - target).sqrMagnitude > 0.0004f)
            {
                Vector3 to = target - transform.position;
                to.y = 0f;
                float dist = to.magnitude;
                // frena al llegar al ultimo punto
                float want = last ? Mathf.Min(speed, Mathf.Max(0.35f, dist * 2.2f)) : speed;
                Speed = Mathf.MoveTowards(Speed, want, Time.deltaTime * 2.5f);
                if (to.sqrMagnitude > 0.0001f)
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(to), Time.deltaTime * 7f);
                transform.position = Vector3.MoveTowards(transform.position, target, Mathf.Max(Speed, 0.2f) * Time.deltaTime);
                yield return null;
            }
        }
        Speed = 0f;
        Walking = false;
    }

    // Sigue a otra persona por DETRAS, pisando su mismo camino (asi nunca la atraviesa)
    public IEnumerator FollowTrail(Person leader, float gap, float maxTime)
    {
        var trail = new System.Collections.Generic.List<Vector3> { leader.transform.position };
        float t = 0f;
        while (leader != null && leader.gameObject.activeInHierarchy && t < maxTime)
        {
            t += Time.deltaTime;
            Vector3 lp = leader.transform.position;
            if ((lp - trail[trail.Count - 1]).sqrMagnitude > 0.01f) trail.Add(lp);
            // Punto del camino que esta "gap" metros por detras de quien sigue
            Vector3 target = trail[0];
            float acc = 0f;
            for (int i = trail.Count - 1; i > 0; i--)
            {
                acc += Vector3.Distance(trail[i], trail[i - 1]);
                if (acc >= gap) { target = trail[i - 1]; break; }
            }
            Vector3 to = target - transform.position;
            to.y = 0f;
            float dist = to.magnitude;
            float want = dist > 0.05f ? Mathf.Clamp(dist * 2f, 0f, 1.9f) : 0f;
            Speed = Mathf.MoveTowards(Speed, want, Time.deltaTime * 3f);
            Walking = Speed > 0.08f;
            if (dist > 0.05f)
            {
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(to), Time.deltaTime * 7f);
                transform.position = Vector3.MoveTowards(transform.position, target, Speed * Time.deltaTime);
            }
            yield return null;
        }
        Speed = 0f;
        Walking = false;
    }

    public IEnumerator TurnTo(Vector3 dir, float time = 0.4f)
    {
        Quaternion a = transform.rotation, b = Quaternion.LookRotation(dir);
        for (float t = 0f; t < 1f; t += Time.deltaTime / time)
        {
            transform.rotation = Quaternion.Slerp(a, b, t);
            yield return null;
        }
        transform.rotation = b;
    }

    // Piernas y brazos al andar; respiracion parado
    void Update()
    {
        if (anim != null && walkParams)
        {
            anim.SetBool("Andando", Walking);
            // las piernas van al ritmo de la velocidad real (sin patinar)
            anim.SetFloat("Ritmo", Walking ? Mathf.Clamp(Mathf.Max(Speed, 0.3f) / (walkRef > 0f ? walkRef : WalkRef), 0.55f, 1.6f) : 1f);
        }
        if (Walking && AirportAudio.StepClip != null)
        {
            stepTimer -= Time.deltaTime;
            if (stepTimer <= 0f)
            {
                stepTimer = 0.48f + Random.value * 0.06f;
                steps.pitch = 0.9f + Random.value * 0.2f;
                steps.PlayOneShot(AirportAudio.RandomStep(), 0.22f);
            }
        }
        if (Walking) phase += Time.deltaTime * 7f;
        else phase = Mathf.MoveTowards(phase, Mathf.Round(phase / Mathf.PI) * Mathf.PI, Time.deltaTime * 6f);
        float s = Mathf.Sin(phase) * 28f;
        if (legL) legL.localRotation = Quaternion.Euler(s, 0f, 0f);
        if (legR) legR.localRotation = Quaternion.Euler(-s, 0f, 0f);
        if (armL) armL.localRotation = Quaternion.Euler(-s * 0.7f, 0f, 0f);
        if (armR) armR.localRotation = Quaternion.Euler(s * 0.7f, 0f, 0f);
        float bob = Walking ? Mathf.Abs(Mathf.Sin(phase)) * 0.03f : Mathf.Sin(Time.time * 1.6f + breathOffset) * 0.006f;
        if (body) body.localPosition = new Vector3(0f, bob, 0f);
        SwingBag();
    }
}
