using UnityEngine;

// Hace que el pasajero COJA su equipaje de verdad (personajes humanoides de Mixamo):
//  - Maleta con ruedas: la lleva detras, inclinada hacia el, con las ruedas en el suelo
//    y la mano derecha agarrando el asa telescopica (IK de mano).
//  - Bolsa de deporte y maletin: cuelgan de la mano derecha, siguen su balanceo al andar
//    y se mecen un poco como un pendulo.
//  - En los dos casos cierra los dedos de la mano derecha (puno agarrando el asa).
// La mochila no la toca (va pegada al pecho). Si el bulto esta en la bandeja, no hace nada.
[RequireComponent(typeof(Animator))]
public class AgarreMaleta : MonoBehaviour
{
    Animator anim;
    Person person;
    Transform root, hand, knuckle, upperArm;
    HumanPoseHandler poseHandler;
    HumanPose pose;
    int[] fingerMuscles;

    // Puntos del bulto en sus coordenadas (ver BagBuilder)
    static readonly Vector3 GripRolling = new Vector3(0f, 0.68f, -0.09f);   // agarre del asa telescopica
    const float RollingReach = 0.995f;                                       // del agarre al apoyo de las ruedas

    Transform cachedBag;
    Vector3 rollPos; Quaternion rollRot;     // donde va la maleta (local al pasajero)
    Vector3 swing, swingVel;                 // balanceo de la bolsa de mano
    Vector3 lastGrip;
    float ik;                                // peso del IK de la mano (sube y baja suave)

    void Awake()
    {
        anim = GetComponent<Animator>();
        person = GetComponentInParent<Person>();
        root = person != null ? person.transform : transform.parent;
        if (anim.isHuman)
        {
            hand = anim.GetBoneTransform(HumanBodyBones.RightHand);
            knuckle = anim.GetBoneTransform(HumanBodyBones.RightMiddleProximal);
            upperArm = anim.GetBoneTransform(HumanBodyBones.RightUpperArm);
            poseHandler = new HumanPoseHandler(anim.avatar, transform);
            // Musculos de abrir/cerrar los dedos de la mano derecha
            var list = new System.Collections.Generic.List<int>();
            for (int i = 0; i < HumanTrait.MuscleCount; i++)
            {
                string n = HumanTrait.MuscleName[i];
                if (n.StartsWith("Right") && n.EndsWith("Stretched") &&
                    (n.Contains("Thumb") || n.Contains("Index") || n.Contains("Middle") || n.Contains("Ring") || n.Contains("Little")))
                    list.Add(i);
            }
            fingerMuscles = list.ToArray();
        }
    }

    void OnDestroy() { poseHandler?.Dispose(); }

    // El bulto esta "en manos" del pasajero (no en la cinta ni en la bandeja)
    bool Holding(out int variant)
    {
        variant = person != null ? person.BagVariant : -1;
        var bag = person != null ? person.Bag : null;
        return bag != null && bag.parent == root && (variant == 0 || variant >= 2) && hand != null;
    }

    // Calcula una vez por bulto donde va la maleta con ruedas para que el asa caiga justo en la mano
    void PrepareRolling()
    {
        Vector3 sh = root.InverseTransformPoint(upperArm.position);
        var lower = anim.GetBoneTransform(HumanBodyBones.RightLowerArm);
        float arm = Vector3.Distance(upperArm.position, lower.position) + Vector3.Distance(lower.position, hand.position) + 0.06f;
        float reach = arm * 0.94f;                                   // brazo casi estirado, no del todo
        Vector3 g = new Vector3(sh.x + 0.06f, 0f, sh.z - 0.22f);     // un poco hacia fuera y hacia atras
        float horiz = new Vector2(g.x - sh.x, g.z - sh.z).magnitude;
        g.y = sh.y - Mathf.Sqrt(Mathf.Max(0.01f, reach * reach - horiz * horiz));

        // Ruedas en el suelo detras del agarre: la inclinacion sale de la altura de la mano
        float back = Mathf.Sqrt(Mathf.Max(0f, RollingReach * RollingReach - g.y * g.y));
        Vector3 wheels = new Vector3(g.x, 0f, g.z - back);
        Vector3 up = (g - wheels).normalized;
        Vector3 away = Vector3.back - Vector3.Dot(Vector3.back, up) * up;   // la cara del asa mira al pasajero
        rollRot = Quaternion.LookRotation(away.normalized, up);
        rollPos = g - rollRot * GripRolling;
    }

    void OnAnimatorIK(int layer)
    {
        bool rolling = Holding(out int v) && v == 0;
        ik = Mathf.MoveTowards(ik, rolling ? 1f : 0f, Time.deltaTime * 4f);
        if (ik <= 0f) return;
        var bag = person.Bag;
        Vector3 grip = bag.TransformPoint(GripRolling) + root.right * 0.01f;
        anim.SetIKPositionWeight(AvatarIKGoal.RightHand, ik);
        anim.SetIKPosition(AvatarIKGoal.RightHand, grip);
        anim.SetIKHintPositionWeight(AvatarIKHint.RightElbow, ik * 0.6f);
        anim.SetIKHintPosition(AvatarIKHint.RightElbow, root.position + root.up * 1.05f + root.right * 0.35f - root.forward * 0.05f);
    }

    void LateUpdate()
    {
        if (!Holding(out int v)) { cachedBag = null; return; }
        var bag = person.Bag;

        if (v == 0)
        {
            if (cachedBag != bag) { PrepareRolling(); cachedBag = bag; }
            bag.localPosition = rollPos;
            bag.localRotation = rollRot;
        }
        else
        {
            // Punto de agarre: entre la muneca y los nudillos
            Vector3 grip = knuckle != null ? Vector3.Lerp(hand.position, knuckle.position, 0.8f) : hand.position - root.up * 0.08f;
            float handleTop = v == 2 ? 0.27f : 0.2f;
            if (cachedBag != bag) { cachedBag = bag; lastGrip = grip; swing = swingVel = Vector3.zero; }

            // Pendulo: la bolsa se queda un poco atras cuando la mano acelera y luego se recoloca
            float dt = Mathf.Max(Time.deltaTime, 0.0001f);
            Vector3 handVel = (grip - lastGrip) / dt;
            lastGrip = grip;
            Vector3 push = -Vector3.ProjectOnPlane(handVel, Vector3.up) * 3.5f;
            swingVel += (push - swing * 40f - swingVel * 6f) * dt;
            swing += swingVel * dt;
            swing = Vector3.ClampMagnitude(swing, 0.35f);

            Vector3 down = (Vector3.down + swing).normalized;
            Quaternion yaw = root.rotation * Quaternion.Euler(0f, 90f, 0f);
            Quaternion rot = Quaternion.FromToRotation(Vector3.down, down) * yaw;
            bag.rotation = rot;
            bag.position = grip - rot * new Vector3(0f, handleTop, 0f);
        }

        CloseFingers(0.85f);
    }

    // Cierra la mano derecha (puno) sin tocar el resto del cuerpo
    void CloseFingers(float amount)
    {
        if (poseHandler == null || fingerMuscles == null || fingerMuscles.Length == 0) return;
        poseHandler.GetHumanPose(ref pose);
        foreach (int i in fingerMuscles)
        {
            bool thumb = HumanTrait.MuscleName[i].Contains("Thumb");
            pose.muscles[i] = Mathf.Lerp(pose.muscles[i], thumb ? -0.35f : -0.75f, amount);
        }
        poseHandler.SetHumanPose(ref pose);
    }
}
