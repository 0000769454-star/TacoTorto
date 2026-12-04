#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using TacoTorto.Core;
using TacoTorto.Game;

namespace TacoTorto.EditorTools
{
    /// <summary>
    /// Liga os clipes de áudio às cenas: AudioManager (menu e jogo) recebe música ambiente e SFX de power-ups;
    /// a cena de jogo ganha um GameAudioController (taco, bolas, tabela, caçapa, Zé) que antes não existia.
    /// Idempotente: pode ser executado várias vezes.
    /// </summary>
    public static class TTAudioWire
    {
        const string Sfx = "Assets/Audio/SFX/";
        const string Mus = "Assets/Audio/Music/";

        static AudioClip C(string path) => AssetDatabase.LoadAssetAtPath<AudioClip>(path);

        [MenuItem("Taco Torto/Game/Wire Audio")]
        public static string WireAll()
        {
            string log = "";
            log += WireScene("Assets/Scenes/MainMenu.unity", false);
            log += WireScene("Assets/Scenes/Game.unity", true);
            return log;
        }

        static string WireScene(string path, bool game)
        {
            var prev = SceneManager.GetActiveScene().path;
            var sc = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            string log = sc.name + ": ";

            foreach (var am in Object.FindObjectsByType<AudioManager>(FindObjectsInactive.Include))
            {
                var so = new SerializedObject(am);
                Set(so, "gameMusic", C(Mus + "music_bossa_bar.wav"));
                if (so.FindProperty("menuMusic").objectReferenceValue == null) Set(so, "menuMusic", C(Mus + "music_menu_lounge.wav"));
                Set(so, "powerUpCollectClip", C(Sfx + "sfx_powerup_collect.wav"));
                Set(so, "powerUpActivateClip", C(Sfx + "sfx_powerup_activate.wav"));
                Set(so, "blindClip", C(Sfx + "sfx_blind.wav"));
                Set(so, "impactClip", C(Sfx + "sfx_impact.wav"));
                Set(so, "notifyClip", C(Sfx + "sfx_notify.wav"));
                so.ApplyModifiedProperties();
                log += "AudioManager ok; ";
            }

            if (game)
            {
                var gac = Object.FindAnyObjectByType<GameAudioController>(FindObjectsInactive.Include);
                if (gac == null)
                {
                    var go = new GameObject("GameAudio");
                    gac = go.AddComponent<GameAudioController>();
                    log += "GameAudioController criado; ";
                }
                var so = new SerializedObject(gac);
                Set(so, "cueHitClip", C(Sfx + "sfx_cue_hit.wav"));
                Set(so, "ballHitClip", C(Sfx + "sfx_ball_click.wav"));
                Set(so, "cushionHitClip", C(Sfx + "sfx_cushion_hit.wav"));
                Set(so, "pocketClip", C(Sfx + "sfx_pocket_drop.wav"));
                Set(so, "zeBumpClip", C(Sfx + "sfx_ze_bump.wav"));
                so.ApplyModifiedProperties();
            }

            EditorSceneManager.MarkSceneDirty(sc);
            EditorSceneManager.SaveScene(sc);
            if (!string.IsNullOrEmpty(prev) && prev != path) EditorSceneManager.OpenScene(prev, OpenSceneMode.Single);
            return log + "\n";
        }

        static void Set(SerializedObject so, string prop, Object value)
        {
            var p = so.FindProperty(prop);
            if (p == null) { Debug.LogWarning("[TTAudioWire] propriedade ausente: " + prop); return; }
            if (value == null) { Debug.LogWarning("[TTAudioWire] clipe ausente para " + prop); return; }
            p.objectReferenceValue = value;
        }
    }
}
#endif
