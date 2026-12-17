using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

// =====================================================================
// MONTAJE AUTOMATICO DE LA ESCENA
// No hace falta darle a ningun menu: cada vez que Unity abre el proyecto
// o termina de compilar, mira si la escena esta al dia. Si no lo esta
// (o no existe), la monta entera en la Hierarchy y la guarda.
//
// Cuando se anaden cosas nuevas al juego, se sube "Version" y la escena
// se vuelve a montar sola la proxima vez que vuelvas a Unity.
// Ojo: los objetos que monta este script se rehacen en cada version,
// asi que los cambios a mano en ellos se pierden (pidemelos y los meto aqui).
// =====================================================================
[InitializeOnLoad]
public static class AutoBuilder
{
    public const int Version = 42;  // 39: detalles (informacion, maquinas, papeleras, carros, cafeteria)

    const string ScenePath = "Assets/Scenes/Juego.unity";
    const string VersionFile = "ProjectSettings/MiJuego_Version.txt";

    static AutoBuilder()
    {
        EditorApplication.delayCall += TryBuild;
    }

    static void TryBuild()
    {
        // Esperar a que Unity este libre (sin compilar, importar ni jugando)
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating)
        {
            EditorApplication.delayCall += TryBuild;
            return;
        }

        bool sceneExists = File.Exists(ScenePath);
        if (sceneExists && StoredVersion() == Version)
        {
            // Todo al dia: solo nos aseguramos de que la escena del juego esta abierta
            if (SceneManager.GetActiveScene().path != ScenePath && !SceneManager.GetActiveScene().isDirty)
                EditorSceneManager.OpenScene(ScenePath);
            return;
        }

        // La interfaz (UXML) tiene que estar importada antes de montar
        if ((AssetDatabase.LoadAssetAtPath<UnityEngine.UIElements.VisualTreeAsset>("Assets/UI/Control.uxml") == null || Shader.Find("MiJuego/TextoMundo") == null) && retries++ < 5)
        {
            AssetDatabase.Refresh();
            EditorApplication.delayCall += TryBuild;
            return;
        }

        Build();
    }

    static int retries;

    [MenuItem("Mi juego/Volver a montar la escena")]   // por si algun dia hace falta (no es obligatorio)
    public static void Build()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        Directory.CreateDirectory("Assets/Scenes");
        var scene = File.Exists(ScenePath)
            ? EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single)
            : EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // Borramos lo que monto la version anterior y lo volvemos a crear
        foreach (var root in scene.GetRootGameObjects()) Object.DestroyImmediate(root);

        SceneContent.Build();

        EditorSceneManager.SaveScene(scene, ScenePath);
        AddToBuildSettings();
        File.WriteAllText(VersionFile, Version.ToString());
        AssetDatabase.SaveAssets();
        Debug.Log("[Mi juego] Escena montada (version " + Version + ").");
    }

    static int StoredVersion()
    {
        if (!File.Exists(VersionFile)) return -1;
        int.TryParse(File.ReadAllText(VersionFile).Trim(), out int v);
        return v;
    }

    static void AddToBuildSettings()
    {
        var list = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        if (!list.Exists(s => s.path == ScenePath))
        {
            list.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = list.ToArray();
        }
    }
}
