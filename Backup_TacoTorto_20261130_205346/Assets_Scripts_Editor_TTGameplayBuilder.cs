using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using TacoTorto.Game;

/// <summary>
/// Integra o gameplay do Bolinho na cena Game: turnos, mira/tacada, IA, câmeras, HUD e falas.
/// Reexecutável: reaproveita componentes que já existem.
/// </summary>
public static class TTGameplayBuilder
{
    [MenuItem("Taco Torto/Game/Build Gameplay")]
    public static string Build()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.name != "Game") return "Abra a cena Game antes.";
        var log = new System.Text.StringBuilder();

        var jogo = GameObject.Find("Jogo");
        if (jogo == null) return "Objeto 'Jogo' não encontrado (rode Build Table Physics).";

        // material da linha de mira
        const string matPath = "Assets/Materials/mat_aimline.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Sprites/Default"));
            AssetDatabase.CreateAsset(mat, matPath);
        }
        mat.color = new Color(1f, 0.95f, 0.8f, 0.6f);
        EditorUtility.SetDirty(mat);

        Add<TurnManager>(jogo);
        var cue = Add<CueStick>(jogo);
        var taco = GameObject.Find("Taco_Mira");
        if (taco != null) Set(cue, "cue", taco.transform);
        else log.AppendLine("AVISO: Taco_Mira não encontrado.");

        var shot = Add<ShotController>(jogo);
        Set(shot, "cueStick", cue);
        Set(shot, "aimMaterial", mat);

        Add<OpponentAI>(jogo);
        Add<OpponentTaunts>(jogo);

        var hud = Add<GameHud>(jogo);
        Set(hud, "displayFont", AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Fonts/TT_Display SDF.asset"));
        Set(hud, "bodyFont", AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Fonts/TT_Body SDF.asset"));

        var camGo = GameObject.Find("Main Camera");
        var dir = Add<CameraDirector>(camGo);
        Set(dir, "cam", camGo.GetComponent<Camera>());

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        log.AppendLine("Gameplay integrado e cena salva.");
        return log.ToString();
    }

    static T Add<T>(GameObject go) where T : Component
    {
        var c = go.GetComponent<T>();
        return c != null ? c : go.AddComponent<T>();
    }

    static void Set(Object target, string field, Object value)
    {
        var so = new SerializedObject(target);
        var p = so.FindProperty(field);
        if (p == null) { Debug.LogWarning("Campo não encontrado: " + target.GetType().Name + "." + field); return; }
        p.objectReferenceValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }
}
