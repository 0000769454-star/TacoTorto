using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using TacoTorto.Game;

namespace TacoTorto.EditorTools
{
    /// <summary>
    /// Troca a aparência dos modelos humanos do Jogador e do Zé do Taco por personagens de bolha translúcida.
    /// Não mexe nos scripts de lógica: as peças de vidro viram filhas dos ossos-guia do StylizedHumanoid, que continua
    /// sendo a fonte de todo o movimento. O modelo humano antigo e o RealisticHumanoidRig ficam desativados (não apagados).
    /// </summary>
    public static class TTBubbleSwap
    {
        const string MatDir = "Assets/Materials/Bolha";
        const string BackupDir = "Assets/_Backup_Bolha";
        const string Prefix = "Bolha_";

        [MenuItem("Taco Torto/Aplicar personagens de bolha")]
        public static void RunMenu() { Debug.Log(Run()); }

        // ------------------------------------------------------------------ materiais
        static Material Glass(string name, Color tint, float alpha, float backAlpha, float rimStr, float spec, float irid, float minGlow, Color glow)
        {
            string path = MatDir + "/" + name + ".mat";
            var sh = Shader.Find("TacoTorto/BubbleGlass");
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, path); }
            m.shader = sh;
            m.SetColor("_TintColor", tint);
            m.SetFloat("_Alpha", alpha);
            m.SetFloat("_BackAlpha", backAlpha);
            m.SetColor("_RimColor", new Color(0.88f, 1f, 1f, 1f));
            m.SetFloat("_RimPower", 2.4f);
            m.SetFloat("_RimStrength", rimStr);
            m.SetFloat("_SpecStrength", spec);
            m.SetFloat("_Gloss", 96f);
            m.SetFloat("_Irid", irid);
            m.SetFloat("_MinGlow", minGlow);
            m.SetColor("_GlowColor", glow);
            m.renderQueue = 3000;
            EditorUtility.SetDirty(m);
            return m;
        }

        static Material Lit(string name, Color color, float smooth, Color emission)
        {
            string path = MatDir + "/" + name + ".mat";
            var sh = Shader.Find("Universal Render Pipeline/Lit");
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, path); }
            m.shader = sh;
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Smoothness", smooth);
            m.SetFloat("_Metallic", 0f);
            if (emission.maxColorComponent > 0.001f)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emission);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            EditorUtility.SetDirty(m);
            return m;
        }

        // ------------------------------------------------------------------ peças
        static Transform Part(string name, PrimitiveType type, Transform parent, Vector3 pos, Vector3 scale, Vector3 euler, Material mat, List<Renderer> all)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = Prefix + name;
            var col = go.GetComponent<Collider>();
            if (col != null) Object.DestroyImmediate(col);   // sem colisão: o CharacterController e a física não podem ser afetados
            var t = go.transform;
            t.SetParent(parent, false);
            t.localPosition = pos; t.localRotation = Quaternion.Euler(euler); t.localScale = scale;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.On;
            r.receiveShadows = false;
            if (all != null) all.Add(r);
            return t;
        }

        static Transform Sphere(string name, Transform parent, Vector3 pos, Vector3 size, Material mat, List<Renderer> all)
        {
            return Part(name, PrimitiveType.Sphere, parent, pos, size, Vector3.zero, mat, all);
        }

        /// <summary>Cápsula que vai da origem do osso até 'length' ao longo do eixo Z local (direção do membro).</summary>
        static Transform Limb(string name, Transform bone, float length, float diameter, Material mat, List<Renderer> all)
        {
            return Part(name, PrimitiveType.Capsule, bone, new Vector3(0f, 0f, length * 0.5f), new Vector3(diameter, length * 0.5f, diameter), new Vector3(90f, 0f, 0f), mat, all);
        }

        static Vector3 EllipsoidPoint(Vector3 center, Vector3 half, Vector3 dir, out Vector3 normal)
        {
            dir.Normalize();
            float k = 1f / Mathf.Sqrt((dir.x * dir.x) / (half.x * half.x) + (dir.y * dir.y) / (half.y * half.y) + (dir.z * dir.z) / (half.z * half.z));
            Vector3 p = dir * k;
            normal = new Vector3(p.x / (half.x * half.x), p.y / (half.y * half.y), p.z / (half.z * half.z)).normalized;
            return center + p;
        }

        static void Glint(string name, Transform parent, Vector3 center, Vector3 half, Vector3 dir, Vector3 size, float roll, Material mat, List<Renderer> all, List<Renderer> extra)
        {
            Vector3 n;
            Vector3 p = EllipsoidPoint(center, half, dir, out n);
            var t = Sphere(name, parent, p - n * 0.012f, size, mat, null);
            t.localRotation = Quaternion.LookRotation(n) * Quaternion.Euler(0f, 0f, roll);
            var r = t.GetComponent<Renderer>();
            r.shadowCastingMode = ShadowCastingMode.Off;
            all.Add(r);
            if (extra != null) extra.Add(r);
        }

        static void Clean(Transform root)
        {
            var kill = new List<GameObject>();
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (t != root && t.name.StartsWith(Prefix)) kill.Add(t.gameObject);
            // apaga só os "topos" (os filhos vão junto)
            foreach (var g in kill) if (g != null) Object.DestroyImmediate(g);
        }

        // ------------------------------------------------------------------ construção de um personagem
        static string Build(StylizedHumanoid b, bool opponent, Material glass, Material glint, Material eye, Material coreMat, Material scarf, Material mustache, Material wood, Material tipMat)
        {
            var root = b.transform;
            Clean(root);

            // 1) desativa o modelo humano realista (sem apagar: GUIDs e referências ficam intactos)
            var rig = b.GetComponent<RealisticHumanoidRig>();
            if (rig != null) rig.enabled = false;
            var modelo = root.Find("Modelo_Realista");
            if (modelo != null) modelo.gameObject.SetActive(false);

            var all = new List<Renderer>();
            var arms = new List<Renderer>();
            var headParts = new List<Renderer>();
            var fpHide = new List<Renderer>();

            // medidas por personagem (silhuetas diferentes)
            Vector3 bodyCenter = opponent ? new Vector3(0f, 0.10f, 0.02f) : new Vector3(0f, 0.12f, 0f);
            Vector3 bodySize = opponent ? new Vector3(0.68f, 0.96f, 0.62f) : new Vector3(0.54f, 1.02f, 0.48f);
            Vector3 headCenter = new Vector3(0f, 0.12f, 0f);
            Vector3 headSize = opponent ? new Vector3(0.36f, 0.35f, 0.34f) : new Vector3(0.30f, 0.31f, 0.29f);
            float armD = opponent ? 0.14f : 0.12f;
            float legD = opponent ? 0.13f : 0.11f;
            float shinD = opponent ? 0.105f : 0.09f;
            float handD = opponent ? 0.16f : 0.14f;

            // 2) corpo único e contínuo: ovo + cabeça, sem rosto, sem detalhes internos
            var egg = Sphere("Corpo", b.waist, bodyCenter, bodySize, glass, all);
            var eggR = egg.GetComponent<Renderer>();
            fpHide.Add(eggR);
            if (opponent) fpHide.Add(Sphere("Barriga", b.waist, new Vector3(0f, -0.06f, 0.15f), new Vector3(0.46f, 0.40f, 0.36f), glass, all).GetComponent<Renderer>());
            var head = Sphere("Cabeca", b.head, headCenter, headSize, glass, all);
            headParts.Add(head.GetComponent<Renderer>());
            var orbs = new List<Transform>(); var homes = new List<Vector3>(); var phases = new List<float>();

            // 4) braços: duas cápsulas por braço (sem esferas de ombro/cotovelo/mão); a ponta arredondada faz a mão
            for (int side = 0; side < 2; side++)
            {
                Transform ua = side == 0 ? b.upperArmL : b.upperArmR;
                Transform fa = side == 0 ? b.foreArmL : b.foreArmR;
                string s = side == 0 ? "E" : "D";
                var l1 = Limb("Braco" + s, ua, b.upperLen + armD * 0.25f, armD, glass, arms);
                fpHide.Add(l1.GetComponent<Renderer>());
                Limb("Antebraco" + s, fa, b.foreLen + (opponent ? 0.11f : 0.10f), armD * 0.95f, glass, arms);
            }
            all.AddRange(arms);

            // 5) pernas simples + pés arredondados (sem esferas de joelho)
            Renderer modeRef = null;
            for (int side = 0; side < 2; side++)
            {
                Transform th = side == 0 ? b.thighL : b.thighR;
                Transform sh = side == 0 ? b.shinL : b.shinR;
                Transform ft = side == 0 ? b.footL : b.footR;
                string s = side == 0 ? "E" : "D";
                var thighT = Limb("Coxa" + s, th, b.thighLen + legD * 0.25f, legD, glass, all);
                if (side == 0) modeRef = thighT.GetComponent<Renderer>();
                Limb("Canela" + s, sh, b.shinLen, shinD, glass, all);
                Sphere("Pe" + s, ft, new Vector3(0f, -0.035f, 0.075f), new Vector3(opponent ? 0.14f : 0.12f, 0.085f, opponent ? 0.27f : 0.24f), glass, all);
            }

            // 6) Zé: só o taco de sinuca em repouso (a identidade vem da silhueta e do tom)
            Transform idleCue = null;
            if (opponent)
            {
                var cueRoot = new GameObject(Prefix + "TacoZe").transform;
                cueRoot.SetParent(root, false);
                cueRoot.localPosition = new Vector3(0.35f, 0.72f, 0f);
                Part("TacoZeHaste", PrimitiveType.Capsule, cueRoot, Vector3.zero, new Vector3(0.026f, 0.725f, 0.026f), Vector3.zero, wood, null);
                Sphere("TacoZePonta", cueRoot, new Vector3(0f, 0.715f, 0f), Vector3.one * 0.034f, tipMat, null);
                idleCue = cueRoot;
            }

            // 7) liga tudo ao StylizedHumanoid / BubbleCharacter
            b.bodyRenderers = all.ToArray();
            b.armRenderers = arms.ToArray();
            EditorUtility.SetDirty(b);

            var bc = b.GetComponent<BubbleCharacter>();
            if (bc == null) bc = b.gameObject.AddComponent<BubbleCharacter>();
            bc.body = b;
            bc.bodyBlob = egg;
            bc.bodyBlobRenderer = eggR;
            bc.headParts = headParts.ToArray();
            bc.firstPersonHidden = fpHide.ToArray();
            bc.modeReference = modeRef;
            bc.hideDistance = opponent ? 0.30f : 0.60f;
            bc.orbs = orbs.ToArray(); bc.orbHome = homes.ToArray(); bc.orbPhase = phases.ToArray();
            bc.isOpponent = opponent;
            bc.idleCue = idleCue;
            bc.idleCueHand = opponent ? b.handR : null;
            EditorUtility.SetDirty(bc);

            return b.name + ": " + all.Count + " peças de bolha (" + arms.Count + " nos braços), núcleo/bolhinhas=" + orbs.Count + (opponent ? ", taco em repouso criado" : "");
        }

        // ------------------------------------------------------------------ entrada
        public static string Run()
        {
            if (EditorApplication.isPlaying) return "Saia do Play Mode antes de aplicar.";
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.name != "Game") return "A cena ativa não é 'Game': " + scene.name;
            var log = new System.Text.StringBuilder();

            // backup da cena (uma vez)
            if (!AssetDatabase.IsValidFolder(BackupDir)) AssetDatabase.CreateFolder("Assets", "_Backup_Bolha");
            string bk = BackupDir + "/Game_antes_da_bolha.unity";
            if (AssetDatabase.LoadAssetAtPath<Object>(bk) == null)
            {
                EditorSceneManager.SaveScene(scene);   // garante que o backup reflita o estado atual salvo
                log.AppendLine(AssetDatabase.CopyAsset(scene.path, bk) ? "Backup: " + bk : "FALHA no backup da cena");
            }
            else log.AppendLine("Backup já existia: " + bk);

            if (!AssetDatabase.IsValidFolder(MatDir)) AssetDatabase.CreateFolder("Assets/Materials", "Bolha");
            if (Shader.Find("TacoTorto/BubbleGlass") == null) return "Shader TacoTorto/BubbleGlass não encontrado.";

            var glassP = Glass("M_Bolha_Jogador", new Color(0.30f, 0.72f, 1.00f), 0.30f, 0.12f, 1.0f, 1.1f, 0.35f, 0.40f, new Color(0, 0, 0, 0));
            var glassZ = Glass("M_Bolha_Ze", new Color(0.30f, 0.90f, 0.86f), 0.31f, 0.12f, 1.0f, 1.1f, 0.30f, 0.40f, new Color(0, 0, 0, 0));
            glassP.SetFloat("_StencilRef", 41f); glassZ.SetFloat("_StencilRef", 42f);
            var glint = Glass("M_Bolha_Brilho", new Color(0.9f, 1f, 1f), 0.35f, 0.10f, 0.4f, 0.5f, 0.0f, 1.0f, new Color(0.55f, 0.85f, 1f, 0.45f));
            var eye = Lit("M_Bolha_Olho", new Color(0.02f, 0.05f, 0.10f), 0.9f, Color.black);
            var coreP = Lit("M_Bolha_NucleoJogador", new Color(0.4f, 0.9f, 1f), 0.8f, new Color(0.3f, 1.1f, 1.6f));
            var coreZ = Lit("M_Bolha_NucleoZe", new Color(1f, 0.7f, 0.25f), 0.8f, new Color(1.6f, 0.8f, 0.15f));
            var scarf = Lit("M_Bolha_Cachecol", new Color(0.72f, 0.08f, 0.10f), 0.25f, Color.black);
            var mustache = Lit("M_Bolha_Bigode", new Color(0.10f, 0.06f, 0.04f), 0.35f, Color.black);
            var wood = Lit("M_Bolha_TacoZe", new Color(0.62f, 0.36f, 0.14f), 0.55f, Color.black);
            var tip = Lit("M_Bolha_PontaTaco", new Color(0.25f, 0.55f, 0.95f), 0.2f, Color.black);

            var jog = GameObject.Find("Jogador");
            var ze = GameObject.Find("ZeDoTaco");
            if (jog == null || ze == null) return "Jogador ou ZeDoTaco não encontrados na cena.";
            var bj = jog.GetComponentInChildren<StylizedHumanoid>(true);
            var bz = ze.GetComponent<StylizedHumanoid>();
            if (bj == null || bz == null) return "StylizedHumanoid não encontrado.";

            log.AppendLine(Build(bj, false, glassP, glint, eye, coreP, scarf, mustache, wood, tip));
            log.AppendLine(Build(bz, true, glassZ, glint, eye, coreZ, scarf, mustache, wood, tip));

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            log.AppendLine("Cena Game salva.");
            return log.ToString();
        }
    }
}
