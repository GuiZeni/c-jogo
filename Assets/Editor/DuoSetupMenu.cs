#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;

public static class DuoSetupMenu
{
    const string ScenePath = "Assets/Scenes/Main.unity";

    public static void ApplyPortraitPlayerSettings()
    {
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
        PlayerSettings.allowedAutorotateToPortrait = true;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.allowedAutorotateToLandscapeLeft = false;
        PlayerSettings.allowedAutorotateToLandscapeRight = false;
    }

    [MenuItem("DuoLearn/1. Criar cena principal + Build Settings")]
    public static void CreateMainScene()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog(
                "DuoLearn",
                "Não é possível criar ou gravar a cena durante o modo Play.\n\n" +
                "Pare o jogo (tecla Play) e volte a usar DuoLearn → 1. Criar cena principal.",
                "OK");
            return;
        }

        if (!AssetDatabase.IsValidFolder("Assets/Scenes"))
            AssetDatabase.CreateFolder("Assets", "Scenes");

        EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

        foreach (var go in Object.FindObjectsOfType<GameObject>())
        {
            if (go.name == "Directional Light")
                Object.DestroyImmediate(go);
        }

        if (Object.FindObjectOfType<EventSystem>() == null)
        {
            var esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<StandaloneInputModule>();
        }

        var cam = Camera.main;
        if (cam != null)
        {
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = DuoTheme.Bg;
            cam.transform.position = new Vector3(0f, 0f, -10f);
        }

        var appGo = new GameObject("DuoLearnApp");
        appGo.AddComponent<DuoLearnApp>();

        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), ScenePath);

        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(ScenePath, true)
        };

        ApplyPortraitPlayerSettings();

        AssetDatabase.Refresh();
        Debug.Log("[DuoLearn] Cena guardada em " + ScenePath + ". Abra Main.unity e pressione Play.");
    }

    [MenuItem("DuoLearn/2. Fase 3 — Identidade da app (nome + package)")]
    public static void Fase3AppIdentity()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog(
                "DuoLearn",
                "Pare o modo Play antes de alterar Player Settings.",
                "OK");
            return;
        }

        PlayerSettings.productName = "DuoLearn";
        if (string.IsNullOrWhiteSpace(PlayerSettings.companyName))
            PlayerSettings.companyName = "DuoLearn";

        const string bundleId = "com.duolearn.app";
        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, bundleId);
        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.iOS, bundleId);

        ApplyPortraitPlayerSettings();

        EditorUtility.DisplayDialog(
            "DuoLearn — Fase 3",
            "Player Settings atualizados:\n\n" +
            "• Nome do produto: DuoLearn\n" +
            "• Package / Bundle ID: " + bundleId + "\n" +
            "• Orientação: retrato\n\n" +
            "Altere o bundle ID (com.oaluno.projetoduolingo) nas definições do Player se o professor pedir um identificador único.\n\n" +
            "Seguinte: DuoLearn → 3. Fase 3 — Abrir Build Settings.",
            "OK");

        Debug.Log("[DuoLearn] Fase 3: identidade da app aplicada. Package: " + bundleId);
    }

    [MenuItem("DuoLearn/3. Fase 3 — Abrir Build Settings")]
    public static void Fase3OpenBuildSettings()
    {
        EditorApplication.ExecuteMenuItem("File/Build Settings...");
    }
}
#endif
