#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using TacoTorto.Game;

/// <summary>
/// Troca os bonecos de primitivas (StylizedHumanoid) por modelos humanos realistas Humanoid: converte os materiais
/// Standard para URP/Lit, instancia o modelo como filho do personagem, esconde as primitivas (o esqueleto-guia
/// continua ativo e é ele que dirige o modelo via RealisticHumanoidRig) e religa o que o gameplay usa.
/// Pode ser executado de novo sem duplicar nada.
/// </summary>
public static class TTRealisticSwap
{
    const string ManPrefab = "Assets/Agarkova_CG/Beard_man/Prefab/Beard_man.prefab";
    const string GirlPrefab = "Assets/civilian_girl/Prefabs/civilian_girl.prefab";
    const string MatDir = "Assets/Materials/Characters";
    public const string ModelName = "Modelo_Realista";

    [MenuItem("Taco Torto/Personagens/Trocar bonecos por humanos realistas")]
    public static void ApplyMenu() { Debug.Log(Apply()); }

    public static string Apply()
    {
        var log = new System.Text.StringBuilder();
        var man = AssetDatabase.LoadAssetAtPath<GameObject>(ManPrefab);
        var girl = AssetDatabase.LoadAssetAtPath<GameObject>(GirlPrefab);
        if (man == null || girl == null) return "Prefabs dos modelos não encontrados.";
        ConvertPrefabMaterials(man); ConvertPrefabMaterials(girl);

        Swap("Jogador", man, "player", log);
        Swap("ZeDoTaco", man, "ze", log);
        Swap("Dama", girl, "dama", log);

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();
        return log.ToString();
    }

    // ------------------------------------------------------------------ troca
    static void Swap(string rootName, GameObject prefab, string variant, System.Text.StringBuilder log)
    {
        var go = GameObject.Find(rootName);
        if (go == null) { log.AppendLine("Não achei " + rootName); return; }
        var hum = go.GetComponentInChildren<StylizedHumanoid>(true);
        if (hum == null) { log.AppendLine(rootName + ": sem StylizedHumanoid"); return; }

        // idempotência
        var old = hum.transform.Find(ModelName);
        if (old != null) Object.DestroyImmediate(old.gameObject);
        var oldRig = hum.GetComponent<RealisticHumanoidRig>();
        if (oldRig != null) Object.DestroyImmediate(oldRig);

        var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, hum.transform);
        inst.name = ModelName;
        inst.transform.localPosition = Vector3.zero;
        inst.transform.localRotation = Quaternion.identity;
        inst.transform.localScale = Vector3.one;

        var smrs = inst.GetComponentsInChildren<SkinnedMeshRenderer>(true);
        foreach (var r in smrs) { r.updateWhenOffscreen = true; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On; r.receiveShadows = true; }

        if (variant == "ze")
        {
            foreach (var r in smrs) if (r.name == "Jacket" || r.name == "Button_jacket") r.gameObject.SetActive(false);
            var hair = FindSmr(smrs, "Hair");
            if (hair != null)
            {
                var m = CloneMat(hair.sharedMaterial, "Beard_man_hair_Ze");
                m.SetColor("_BaseColor", new Color(0.78f, 0.78f, 0.8f, 1f));
                hair.sharedMaterial = m;
            }
        }
        else if (variant == "dama")
        {
            Material red = null;
            foreach (var r in smrs)
                if (r.name == "pant" || r.name == "shirt_t")
                {
                    if (red == null)
                    {
                        red = CloneMat(r.sharedMaterial, "civilian_girl_vermelho");
                        red.SetColor("_BaseColor", new Color(0.72f, 0.04f, 0.08f, 1f));
                    }
                    r.sharedMaterial = red;
                }
        }

        // esconde as primitivas do guia (o chapéu do Zé e a taça da dama ficam)
        int hidden = 0;
        foreach (var arr in new[] { hum.bodyRenderers, hum.armRenderers })
            if (arr != null)
                foreach (var r in arr)
                {
                    if (r == null) continue;
                    if (variant == "ze" && r.name.Contains("Chapeu")) continue;
                    r.enabled = false; hidden++;
                }

        // primeira pessoa: só cabelo e olhos somem da vista (o resto do corpo e as mãos continuam aparecendo)
        var visibleSet = new List<Renderer>();
        foreach (var r in smrs)
        {
            if (variant == "player") { if (r.name == "Hair" || r.name == "Eyes") visibleSet.Add(r); }
            else visibleSet.Add(r);
        }
        hum.bodyRenderers = visibleSet.ToArray();
        hum.armRenderers = new Renderer[0];

        var rig = hum.gameObject.AddComponent<RealisticHumanoidRig>();
        rig.driver = hum;
        rig.modelAnimator = inst.GetComponent<Animator>();
        EditorUtility.SetDirty(hum);
        log.AppendLine(rootName + ": modelo " + prefab.name + " instalado; primitivas escondidas: " + hidden);
    }

    static SkinnedMeshRenderer FindSmr(SkinnedMeshRenderer[] all, string n)
    {
        foreach (var r in all) if (r.name == n) return r;
        return null;
    }

    static Material CloneMat(Material src, string key)
    {
        if (!AssetDatabase.IsValidFolder("Assets/Materials")) AssetDatabase.CreateFolder("Assets", "Materials");
        if (!AssetDatabase.IsValidFolder(MatDir)) AssetDatabase.CreateFolder("Assets/Materials", "Characters");
        string path = MatDir + "/" + key + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(src);
            AssetDatabase.CreateAsset(m, path);
        }
        return m;
    }

    // ------------------------------------------------------------------ materiais Standard -> URP/Lit
    static void ConvertPrefabMaterials(GameObject prefab)
    {
        foreach (var r in prefab.GetComponentsInChildren<Renderer>(true))
            foreach (var m in r.sharedMaterials) ToUrp(m);
        AssetDatabase.SaveAssets();
    }

    static void ToUrp(Material m)
    {
        if (m == null || m.shader == null || m.shader.name != "Standard") return;
        var lit = Shader.Find("Universal Render Pipeline/Lit");
        if (lit == null) return;

        Texture main = m.GetTexture("_MainTex"), bump = m.GetTexture("_BumpMap"), metal = m.GetTexture("_MetallicGlossMap");
        Texture occ = m.GetTexture("_OcclusionMap"), emis = m.GetTexture("_EmissionMap");
        Color col = m.GetColor("_Color"), em = m.GetColor("_EmissionColor");
        float mode = m.GetFloat("_Mode"), cutoff = m.GetFloat("_Cutoff"), gloss = m.GetFloat("_Glossiness");
        float glossScale = m.HasProperty("_GlossMapScale") ? m.GetFloat("_GlossMapScale") : 1f;
        float metallic = m.GetFloat("_Metallic"), bumpScale = m.GetFloat("_BumpScale"), occStr = m.GetFloat("_OcclusionStrength");
        Vector2 tiling = m.GetTextureScale("_MainTex"), offs = m.GetTextureOffset("_MainTex");
        bool emissive = m.IsKeywordEnabled("_EMISSION");
        string lname = m.name.ToLowerInvariant();

        m.shader = lit;
        m.SetTexture("_BaseMap", main); m.SetTextureScale("_BaseMap", tiling); m.SetTextureOffset("_BaseMap", offs);
        m.SetColor("_BaseColor", col);

        if (bump != null) { m.SetTexture("_BumpMap", bump); m.SetFloat("_BumpScale", bumpScale); m.EnableKeyword("_NORMALMAP"); }
        if (metal != null) { m.SetTexture("_MetallicGlossMap", metal); m.SetFloat("_Smoothness", glossScale); m.EnableKeyword("_METALLICSPECGLOSSMAP"); }
        else { m.SetFloat("_Metallic", metallic); m.SetFloat("_Smoothness", gloss); }
        if (occ != null) { m.SetTexture("_OcclusionMap", occ); m.SetFloat("_OcclusionStrength", occStr); m.EnableKeyword("_OCCLUSIONMAP"); }
        if (emissive) { m.SetTexture("_EmissionMap", emis); m.SetColor("_EmissionColor", em); m.EnableKeyword("_EMISSION"); }

        if (mode == 1f)
        {
            m.SetFloat("_AlphaClip", 1f); m.SetFloat("_Cutoff", cutoff); m.EnableKeyword("_ALPHATEST_ON");
            m.SetOverrideTag("RenderType", "TransparentCutout"); m.renderQueue = 2450;
        }
        else if (mode >= 2f)
        {
            m.SetOverrideTag("RenderType", "Transparent");
            m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", mode == 3f ? 1f : 0f);
            m.SetFloat("_SrcBlend", 5f); m.SetFloat("_DstBlend", 10f); m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.renderQueue = 3000;
        }
        else m.renderQueue = -1;

        if (lname.Contains("hair") || lname.Contains("lash")) m.SetFloat("_Cull", 0f); // dupla face

        EditorUtility.SetDirty(m);
    }
}
#endif
