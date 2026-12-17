using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;

// =====================================================================
// PREPARA LOS PERSONAJES DE MIXAMO (Assets/Modelos)
//   Personajes/*.fbx  -> humanoides, texturas fuera del FBX (max 1024),
//                        materiales URP con sus texturas puestas a mano
//   Animaciones/Idle.fbx y Walk.fbx -> en bucle y "en el sitio"
//   Pasajero.controller -> Idle <-> Andar (parametro bool "Andando")
// Lo llama SceneContent al montar la escena. Si no hay modelos, no hace nada
// y el juego usa los munecos hechos con piezas.
// =====================================================================
public static class ModelSetup
{
    const string Root = "Assets/Modelos";
    const string CharDir = Root + "/Personajes";
    const string AnimDir = Root + "/Animaciones";
    const string CtrlPath = Root + "/Pasajero.controller";
    const string StaffDir = Root + "/Personal";   // personal sentado (no son pasajeros)

    // Personal: agente de la cabina (sentado) y operadora del escaner (sentada tecleando)
    public static CharacterModel Agent { get; private set; }
    public static CharacterModel Operator { get; private set; }
    public static RuntimeAnimatorController AgentController { get; private set; }
    public static RuntimeAnimatorController OperatorController { get; private set; }
    const float TargetHeight = 1.75f;

    // Que modelos son de mujer (para poner nombres de mujer y los impostores del mismo sexo)
    static readonly string[] Female = { "MujerMaletin", "MujerRubia", "DependienteBates" };
    // Este hace de guardia
    public const string GuardName = "Policia";

    public static bool HasModels => AssetDatabase.IsValidFolder(CharDir) &&
                                    AssetDatabase.FindAssets("t:Model", new[] { CharDir }).Length > 0;

    // Prepara todo y devuelve los pasajeros, el guardia y el controlador
    // Velocidad real de la animacion de andar (para que los pies no patinen)
    public static float WalkSpeed { get; private set; }

    public static bool Prepare(out List<CharacterModel> passengers, out CharacterModel guard, out RuntimeAnimatorController controller)
    {
        passengers = new List<CharacterModel>();
        ownWalk.Clear();
        guard = null;
        controller = null;
        if (!HasModels) return false;

        // Animaciones
        string idle = AnimDir + "/Idle.fbx", walk = AnimDir + "/Walk.fbx";
        PrepareRig(idle, true);
        PrepareRig(walk, true, true);
        controller = BuildController(idle, walk);
        var wclip = FirstClip(walk);
        WalkSpeed = wclip != null ? wclip.averageSpeed.magnitude : 0f;   // metros por segundo que "anda" la animacion

        // Personajes
        foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { CharDir }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (!path.ToLower().EndsWith(".fbx")) continue;
            string name = Path.GetFileNameWithoutExtension(path);

            PrepareRig(path, true, true);   // tambien su propia animacion (si trae andar)
            PrepareTextures(path);
            FixMaterials(path);

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) continue;
            var m = new CharacterModel
            {
                name = name,
                prefab = prefab,
                female = Female.Contains(name) || name.StartsWith("Mujer"),   // MujerKate, MujerMegan...
                scale = MeasureScale(prefab),
            };
            ownWalk[m] = OwnWalk(path);
            if (name == GuardName) guard = m; else passengers.Add(m);
        }
        GiveWalks(passengers, guard, controller);
        // Personal sentado
        string sit = AnimDir + "/Sentado.fbx", typing = AnimDir + "/Tecleando.fbx";
        AgentController = OperatorController = null;
        if (File.Exists(sit)) { PrepareRig(sit, true); AgentController = SingleClip(Root + "/Sentado.controller", sit); }
        if (File.Exists(typing)) { PrepareRig(typing, true); OperatorController = SingleClip(Root + "/Tecleando.controller", typing); }
        Agent = StaffModel(StaffDir + "/Agente.fbx", false);
        Operator = StaffModel(StaffDir + "/Operadora.fbx", true);

        AssetDatabase.SaveAssets();
        return passengers.Count >= 2;
    }

    // Humanoide (avatar propio). Las animaciones, en bucle y sin moverse del sitio.
    static void PrepareRig(string path, bool loopClips, bool walk = false)
    {
        var imp = AssetImporter.GetAtPath(path) as ModelImporter;
        if (imp == null) return;
        bool changed = false;
        if (imp.animationType != ModelImporterAnimationType.Human)
        {
            imp.animationType = ModelImporterAnimationType.Human;
            imp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            changed = true;
        }
        if (imp.importAnimation != loopClips) { imp.importAnimation = loopClips; changed = true; }
        if (changed) imp.SaveAndReimport();

        if (!loopClips) return;
        imp = AssetImporter.GetAtPath(path) as ModelImporter;
        var clips = imp.clipAnimations != null && imp.clipAnimations.Length > 0 ? imp.clipAnimations : imp.defaultClipAnimations;
        if (clips == null || clips.Length == 0) return;
        bool dirty = false;
        foreach (var c in clips)
        {
            // Andar: el avance NO se queda en la pose (si no, el cuerpo avanza y "salta" atras en cada vuelta).
            // Unity saca ese avance como root motion y, como no lo usamos, anda en el sitio sin tirones.
            bool bakeXZ = !walk;
            if (c.loopTime && c.lockRootPositionXZ == bakeXZ && c.lockRootRotation) continue;
            c.loopTime = true;
            c.loopPose = true;
            c.lockRootRotation = true;
            c.lockRootHeightY = true;
            c.lockRootPositionXZ = bakeXZ;
            dirty = true;
        }
        if (dirty) { imp.clipAnimations = clips; imp.SaveAndReimport(); }
    }

    // ---------- Forma de andar de cada personaje ----------
    // Algunos personajes de Mixamo traen su propio andar (HombreTraje, MujerRubia, MujerMaletin, Personaje).
    // Los que no traen nada andan como el de su sexo: los hombres como HombreTraje y las mujeres como MujerRubia
    // (el Walk.fbx comun tenia un andar raro, de pasarela).
    const string WalkDir = Root + "/Andares";
    static readonly Dictionary<CharacterModel, AnimationClip> ownWalk = new Dictionary<CharacterModel, AnimationClip>();

    // Su animacion, si es un andar de verdad (ni quieto, ni una sola pose, ni corriendo)
    static AnimationClip OwnWalk(string fbx)
    {
        var c = FirstClip(fbx);
        if (c == null || c.length < 0.5f) return null;
        float v = c.averageSpeed.magnitude;
        return v > 0.3f && v < 2.5f ? c : null;
    }

    static void GiveWalks(List<CharacterModel> passengers, CharacterModel guard, RuntimeAnimatorController baseCtrl)
    {
        var all = new List<CharacterModel>(passengers);
        if (guard != null) all.Add(guard);
        AnimationClip Of(string n) { var m = all.Find(x => x.name == n); return m != null && ownWalk.TryGetValue(m, out var c) ? c : null; }
        var man = Of("HombreTraje") ?? Of("Personaje");
        var woman = Of("MujerRubia") ?? Of("MujerMaletin") ?? man;
        if (man == null) man = woman;

        var ctrl = baseCtrl as AnimatorController;
        if (ctrl == null) return;
        var baseWalk = ctrl.layers[0].stateMachine.states.Select(s => s.state).First(s => s.name == "Andar").motion as AnimationClip;
        EnsureFolder(WalkDir);
        foreach (var m in all)
        {
            ownWalk.TryGetValue(m, out var clip);
            if (clip == null) clip = m.female ? woman : man;
            if (clip == null) continue;
            string p = WalkDir + "/" + m.name + ".overrideController";
            AssetDatabase.DeleteAsset(p);
            var ov = new AnimatorOverrideController(ctrl);
            ov[baseWalk] = clip;
            AssetDatabase.CreateAsset(ov, p);
            m.controller = ov;
            m.walkSpeed = clip.averageSpeed.magnitude;
        }
    }

    // Importa la animacion que trae el propio personaje (su forma de andar), en bucle y en el sitio
    public static void PrepareOwnWalk(string path) { PrepareRig(path, true, true); }

    // Un personaje del personal (mismo arreglo que los pasajeros)
    static CharacterModel StaffModel(string path, bool female)
    {
        if (!File.Exists(path)) return null;
        PrepareRig(path, false);
        PrepareTextures(path);
        FixMaterials(path);
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (prefab == null) return null;
        return new CharacterModel { name = Path.GetFileNameWithoutExtension(path), prefab = prefab, female = female, scale = MeasureScale(prefab) };
    }

    // Controlador con una sola animacion en bucle (sentado)
    static RuntimeAnimatorController SingleClip(string ctrlPath, string fbx)
    {
        AssetDatabase.DeleteAsset(ctrlPath);
        var ctrl = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
        IkPass(ctrl);
        var st = ctrl.layers[0].stateMachine.AddState("Sentado");
        st.motion = FirstClip(fbx);
        ctrl.layers[0].stateMachine.defaultState = st;
        return ctrl;
    }

    static void IkPass(AnimatorController ctrl)
    {
        var layers = ctrl.layers;
        layers[0].iKPass = true;
        ctrl.layers = layers;
    }

    public static AnimationClip FirstClip(string fbx) =>
        AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview__"));

    // Idle <-> Andar con el bool "Andando"
    static RuntimeAnimatorController BuildController(string idleFbx, string walkFbx)
    {
        AssetDatabase.DeleteAsset(CtrlPath);
        var ctrl = AnimatorController.CreateAnimatorControllerAtPath(CtrlPath);
        ctrl.AddParameter("Andando", AnimatorControllerParameterType.Bool);
        ctrl.AddParameter(new AnimatorControllerParameter { name = "Ritmo", type = AnimatorControllerParameterType.Float, defaultFloat = 1f });
        IkPass(ctrl);   // para que giren la cabeza (MiradaIK)
        var sm = ctrl.layers[0].stateMachine;
        var idle = sm.AddState("Idle");
        idle.motion = FirstClip(idleFbx);
        var walk = sm.AddState("Andar");
        walk.motion = FirstClip(walkFbx);
        walk.speedParameterActive = true;    // el ritmo de las piernas sigue a la velocidad real
        walk.speedParameter = "Ritmo";
        sm.defaultState = idle;

        var toWalk = idle.AddTransition(walk);
        toWalk.AddCondition(AnimatorConditionMode.If, 0f, "Andando");
        toWalk.hasExitTime = false;
        toWalk.duration = 0.25f;
        var toIdle = walk.AddTransition(idle);
        toIdle.AddCondition(AnimatorConditionMode.IfNot, 0f, "Andando");
        toIdle.hasExitTime = false;
        toIdle.duration = 0.3f;
        return ctrl;
    }

    // Las texturas de Mixamo vienen a 4K dentro del FBX: las sacamos y las bajamos a 1024
    static void PrepareTextures(string path)
    {
        string texDir = Root + "/Texturas/" + Path.GetFileNameWithoutExtension(path);
        if (!AssetDatabase.IsValidFolder(texDir))
        {
            EnsureFolder(texDir);
            var imp = AssetImporter.GetAtPath(path) as ModelImporter;
            if (imp != null && imp.ExtractTextures(texDir))
            {
                AssetDatabase.Refresh();
                imp.SaveAndReimport();
            }
        }
        foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { texDir }))
        {
            var ti = AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid)) as TextureImporter;
            if (ti == null) continue;
            bool changed = false;
            if (ti.maxTextureSize > 1024) { ti.maxTextureSize = 1024; changed = true; }
            if (ti.assetPath.Contains("_Normal") && ti.textureType != TextureImporterType.NormalMap)
            {
                ti.textureType = TextureImporterType.NormalMap;
                changed = true;
            }
            if (changed) ti.SaveAndReimport();
        }
    }

    // Los materiales del FBX no encuentran sus texturas (se ven blancos):
    // se sacan a .mat y se les ponen a mano (1001 = cuerpo y ropa, 1002 = pelo, zapatos, equipo)
    static void FixMaterials(string fbxPath)
    {
        string name = Path.GetFileNameWithoutExtension(fbxPath);
        string texDir = Root + "/Texturas/" + name;
        string matDir = Root + "/Materiales/" + name;
        EnsureFolder(matDir);

        bool extracted = false;
        foreach (var m in AssetDatabase.LoadAllAssetsAtPath(fbxPath).OfType<Material>().ToArray())
        {
            string dst = matDir + "/" + m.name + ".mat";
            if (AssetDatabase.LoadAssetAtPath<Material>(dst) != null) continue;
            string err = AssetDatabase.ExtractAsset(m, dst);
            if (string.IsNullOrEmpty(err)) extracted = true;
        }
        if (extracted)
        {
            AssetDatabase.WriteImportSettingsIfDirty(fbxPath);
            AssetDatabase.ImportAsset(fbxPath, ImportAssetOptions.ForceUpdate);
        }

        var lit = Shader.Find("Universal Render Pipeline/Lit");
        foreach (var guid in AssetDatabase.FindAssets("t:Material", new[] { matDir }))
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
            if (mat == null) continue;
            if (lit != null && mat.shader != lit) mat.shader = lit;

            string lower = mat.name.ToLower();
            string tile = (lower.EndsWith("_body") || lower.Contains("eyelash")) ? "1001" : "1002";
            Texture2D diffuse, normal;
            bool hasOpacity = false;

            // Modelos nuevos de Mixamo (Remy...): una textura por pieza -> Bodymat usa X_Body_Diffuse, Topmat X_Top_Diffuse...
            string part = lower.Replace("mat", "").Replace("_", "").Trim();
            if (part == "eyelash") part = "hair";
            var partDiffuse = FindTexCI(texDir, "_" + part + "_diffuse");
            if (partDiffuse != null)
            {
                diffuse = partDiffuse;
                normal = FindTexCI(texDir, "_" + part + "_normal");
                var opacity = FindTexCI(texDir, "_" + part + "_opacity");
                if (opacity != null && part == "hair")
                {
                    // El pelo trae la transparencia aparte: se junta en una sola textura (color + alfa)
                    diffuse = CombineAlpha(partDiffuse, opacity, texDir + "/" + name + "_" + part + "_ColorAlfa.png");
                    hasOpacity = true;
                }
            }
            else
            {
                diffuse = FindTex(texDir, tile + "_Diffuse") ?? FindTex(texDir, "1001_Diffuse");
                normal = FindTex(texDir, tile + "_Normal") ?? FindTex(texDir, "1001_Normal");
            }

            mat.SetColor("_BaseColor", Color.white);
            if (diffuse != null) { mat.SetTexture("_BaseMap", diffuse); mat.SetTexture("_MainTex", diffuse); }
            if (normal != null) { mat.SetTexture("_BumpMap", normal); mat.EnableKeyword("_NORMALMAP"); }
            mat.SetFloat("_Smoothness", 0.25f);

            var emissive = FindTex(texDir, tile + "_Emissive");
            if (emissive != null)
            {
                mat.SetTexture("_EmissionMap", emissive);
                mat.SetColor("_EmissionColor", Color.white);
                mat.EnableKeyword("_EMISSION");
            }
            else
            {
                mat.SetTexture("_EmissionMap", null);
                mat.SetColor("_EmissionColor", Color.black);
                mat.DisableKeyword("_EMISSION");
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
            }

            bool cutout = lower.Contains("hair") || lower.Contains("eyelash") || (hasOpacity && part == "hair");
            mat.SetFloat("_AlphaClip", cutout ? 1f : 0f);
            mat.SetFloat("_Cutoff", 0.5f);
            mat.SetFloat("_Cull", cutout ? 0f : 2f);
            if (cutout) mat.EnableKeyword("_ALPHATEST_ON"); else mat.DisableKeyword("_ALPHATEST_ON");
            mat.renderQueue = cutout ? 2450 : -1;
            EditorUtility.SetDirty(mat);
        }
    }

    // Igual que FindTex pero sin mirar mayusculas ("Remy_Body_Diffuse" con "_body_diffuse")
    static Texture2D FindTexCI(string dir, string ending)
    {
        if (!AssetDatabase.IsValidFolder(dir)) return null;
        foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { dir }))
        {
            string p = AssetDatabase.GUIDToAssetPath(guid);
            if (Path.GetFileNameWithoutExtension(p).ToLower().EndsWith(ending)) return AssetDatabase.LoadAssetAtPath<Texture2D>(p);
        }
        return null;
    }

    // Crea (una vez) una textura con el color del diffuse y el alfa de la de opacidad
    static Texture2D CombineAlpha(Texture2D color, Texture2D opacity, string outPath)
    {
        var done = AssetDatabase.LoadAssetAtPath<Texture2D>(outPath);
        if (done != null) return done;
        MakeReadable(color);
        MakeReadable(opacity);
        int w = color.width, h = color.height;
        var src = color.GetPixels();
        var result = new Texture2D(w, h, TextureFormat.RGBA32, false);
        var px = new Color[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                var c = src[y * w + x];
                c.a = opacity.GetPixelBilinear((x + 0.5f) / w, (y + 0.5f) / h).r;
                px[y * w + x] = c;
            }
        result.SetPixels(px);
        result.Apply();
        File.WriteAllBytes(outPath, result.EncodeToPNG());
        Object.DestroyImmediate(result);
        AssetDatabase.ImportAsset(outPath);
        var ti = AssetImporter.GetAtPath(outPath) as TextureImporter;
        if (ti != null)
        {
            ti.alphaIsTransparency = true;
            ti.maxTextureSize = 1024;
            ti.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(outPath);
    }

    static void MakeReadable(Texture2D t)
    {
        var ti = AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(t)) as TextureImporter;
        if (ti != null && !ti.isReadable) { ti.isReadable = true; ti.SaveAndReimport(); }
    }

    static Texture2D FindTex(string dir, string ending)
    {
        if (!AssetDatabase.IsValidFolder(dir)) return null;
        foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { dir }))
        {
            string p = AssetDatabase.GUIDToAssetPath(guid);
            if (Path.GetFileNameWithoutExtension(p).EndsWith(ending)) return AssetDatabase.LoadAssetAtPath<Texture2D>(p);
        }
        return null;
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        int i = path.LastIndexOf('/');
        EnsureFolder(path.Substring(0, i));
        AssetDatabase.CreateFolder(path.Substring(0, i), path.Substring(i + 1));
    }

    // Escala para que todos midan unos 1,75 m
    static float MeasureScale(GameObject model)
    {
        var temp = (GameObject)PrefabUtility.InstantiatePrefab(model);
        bool has = false;
        var b = new Bounds(temp.transform.position, Vector3.zero);
        foreach (var r in temp.GetComponentsInChildren<Renderer>())
        {
            if (!has) { b = r.bounds; has = true; } else b.Encapsulate(r.bounds);
        }
        Object.DestroyImmediate(temp);
        if (!has || b.size.y < 0.01f) return 1f;
        float s = TargetHeight / b.size.y;
        return (s > 0.9f && s < 1.12f) ? 1f : s;
    }
}
