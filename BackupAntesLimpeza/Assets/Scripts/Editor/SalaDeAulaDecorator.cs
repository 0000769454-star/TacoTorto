#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;
using TacoTorto.Classroom;

namespace TacoTorto.EditorTools
{
    /// <summary>
    /// Decora a cena Game com a sala de aula brasileira (paredes, teto, janelas, porta, estante, mapa, relogio, etc.).
    /// Idempotente: apaga e recria apenas o objeto raiz "SalaDeAula_Decor". Nao mexe em personagens, bolinhas,
    /// tenis-cacapa, taco, HUD ou GameManager. Troca apenas o material visual do piso e da superficie da mesa.
    /// Menu: Taco Torto > Aplicar Decoracao Sala de Aula (Game)
    /// </summary>
    public static class SalaDeAulaDecorator
    {
        const string MatsDir = "Assets/Materials/Environments/SalaDeAula/";
        const string TexDir = "Assets/Textures/Environments/SalaDeAula/";
        const string RootName = "SalaDeAula_Decor";

        static readonly string[] Dirs =
        {
            "Assets/Scenes/Environments/SalaDeAula",
            "Assets/Models/Environments/SalaDeAula",
            "Assets/Materials/Environments/SalaDeAula",
            "Assets/Textures/Environments/SalaDeAula",
            "Assets/Prefabs/Environments/SalaDeAula",
            "Assets/Audio/Environments/SalaDeAula"
        };

        static readonly Color[] Pop =
        {
            new Color(0.86f, 0.25f, 0.22f), new Color(0.20f, 0.45f, 0.80f), new Color(0.95f, 0.75f, 0.15f),
            new Color(0.25f, 0.62f, 0.38f), new Color(0.90f, 0.50f, 0.15f), new Color(0.55f, 0.30f, 0.70f)
        };

        static Dictionary<string, Material> matCache;
        static System.Random rnd;
        static int propCount;

        [MenuItem("Taco Torto/Aplicar Decoracao Sala de Aula (Game)")]
        public static void ApplyMenu()
        {
            Debug.Log("<color=#FF9900><b>[SALA DE AULA]</b></color> " + Apply());
        }

        public static string Apply()
        {
            foreach (var d in Dirs) Directory.CreateDirectory(d);
            AssetDatabase.Refresh();

            matCache = new Dictionary<string, Material>();
            rnd = new System.Random(11);
            propCount = 0;

            var old = GameObject.Find(RootName);
            if (old != null) Object.DestroyImmediate(old);
            var root = new GameObject(RootName).transform;

            // ---------- Texturas ----------
            Texture2D tileTex = SaveTex(MakeTileTex(), "Piso_Ceramica.png");
            Texture2D chalkTex = SaveTex(MakeChalkTopTex(), "Quadro_Mesa_Giz.png");
            Texture2D brasilTex = SaveTex(MakeBrasilTex(), "Mapa_Brasil.png");
            Texture2D corkTex = SaveTex(MakeCorkTex(), "Cortica.png");

            // ---------- Materiais base ----------
            Material wood = M("Mat_Madeira_Natural", new Color(0.68f, 0.44f, 0.22f), 0.4f);
            Material trim = M("Mat_Rodape_Branco", new Color(0.93f, 0.92f, 0.88f), 0.3f);
            Material wall = M("Mat_Parede_Bege", new Color(0.86f, 0.82f, 0.72f), 0.15f);
            Material band = M("Mat_Parede_BarraVerde", new Color(0.55f, 0.70f, 0.60f), 0.2f);
            Material ceil = M("Mat_Teto_Branco", new Color(0.92f, 0.91f, 0.88f), 0.1f);
            Material glass = M("Mat_Janela_Vidro", new Color(0.75f, 0.90f, 1.0f), 0.8f, 0f, null, Vector2.one, new Color(0.75f, 0.9f, 1f) * 1.3f);
            Material lamp = M("Mat_Luminaria", Color.white, 0.5f, 0f, null, Vector2.one, new Color(1f, 0.97f, 0.9f) * 1.6f);
            Material metal = M("Mat_Metal_Escolar", new Color(0.55f, 0.62f, 0.58f), 0.6f, 0.5f);
            Material dark = M("Mat_Preto_Fosco", new Color(0.10f, 0.10f, 0.11f), 0.3f);

            // ---------- Piso de ceramica e superficie da mesa (so material visual) ----------
            var floorMat = M("Mat_Piso_Ceramica", Color.white, 0.55f, 0f, tileTex, new Vector2(6f, 7f));
            var floor = GameObject.Find("Floor");
            if (floor != null) floor.GetComponent<Renderer>().sharedMaterial = floorMat;

            var chalkTopMat = M("Mat_QuadroNegro_Mesa", Color.white, 0.05f, 0f, chalkTex, Vector2.one);
            var felt = GameObject.Find("DeskPlayingFelt");
            if (felt != null) felt.GetComponent<Renderer>().sharedMaterial = chalkTopMat;

            // ---------- Ambiente ----------
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.46f, 0.44f, 0.41f);

            var arch = Group(root, "Arquitetura");
            P(PrimitiveType.Cube, "ParedeDireita", arch, new Vector3(6f, 2.5f, 0f), new Vector3(0.3f, 5.2f, 14f), wall, default, true);
            P(PrimitiveType.Cube, "ParedeFrente", arch, new Vector3(0f, 2.5f, -6.9f), new Vector3(12f, 5.2f, 0.3f), wall, default, true);
            P(PrimitiveType.Cube, "Teto", arch, new Vector3(0f, 3.75f, -1.2f), new Vector3(11.7f, 0.1f, 11.1f), ceil, default, true);

            // Barras pintadas e rodapes
            P(PrimitiveType.Cube, "BarraEsq", arch, new Vector3(-5.84f, 0.55f, -1.2f), new Vector3(0.02f, 1.1f, 11.1f), band);
            P(PrimitiveType.Cube, "BarraDir", arch, new Vector3(5.84f, 0.55f, -1.2f), new Vector3(0.02f, 1.1f, 11.1f), band);
            P(PrimitiveType.Cube, "BarraFundo", arch, new Vector3(0f, 0.55f, 4.34f), new Vector3(11.7f, 1.1f, 0.02f), band);
            P(PrimitiveType.Cube, "BarraFrente", arch, new Vector3(0f, 0.55f, -6.74f), new Vector3(11.7f, 1.1f, 0.02f), band);
            P(PrimitiveType.Cube, "RodapeEsq", arch, new Vector3(-5.83f, 0.06f, -1.2f), new Vector3(0.04f, 0.12f, 11.1f), trim);
            P(PrimitiveType.Cube, "RodapeDir", arch, new Vector3(5.83f, 0.06f, -1.2f), new Vector3(0.04f, 0.12f, 11.1f), trim);
            P(PrimitiveType.Cube, "RodapeFundo", arch, new Vector3(0f, 0.06f, 4.33f), new Vector3(11.7f, 0.12f, 0.04f), trim);
            P(PrimitiveType.Cube, "RodapeFrente", arch, new Vector3(0f, 0.06f, -6.73f), new Vector3(11.7f, 0.12f, 0.04f), trim);
            P(PrimitiveType.Cube, "FaixaEsq", arch, new Vector3(-5.83f, 1.1f, -1.2f), new Vector3(0.03f, 0.04f, 11.1f), trim);
            P(PrimitiveType.Cube, "FaixaDir", arch, new Vector3(5.83f, 1.1f, -1.2f), new Vector3(0.03f, 0.04f, 11.1f), trim);

            BuildWindows(root, wood, trim, glass);
            BuildDoor(root, wood, trim, metal, glass);
            BuildBackWallDecor(root, wood, brasilTex, corkTex, trim, dark);
            BuildPosters(root, wood);
            BuildBookshelf(root, wood);
            BuildLockerDetails(root, dark, metal);
            BuildCeiling(root, wood, trim, lamp, metal);
            BuildTrashBin(root, dark, metal);
            BuildDeskProps(root);
            BuildFloorProps(root);

            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            AssetDatabase.SaveAssets();
            return "Decoracao aplicada. Objetos de decoracao criados: " + propCount +
                   ". Piso trocado para ceramica: " + (floor != null) +
                   ". Mesa com textura de quadro-negro: " + (felt != null) + ".";
        }

        // =====================================================================
        // PAREDES: JANELAS, PORTA, FUNDO, POSTERS
        // =====================================================================
        static void BuildWindows(Transform root, Material wood, Material trim, Material glass)
        {
            var g = Group(root, "Janelas");
            float[] zs = { -4.5f, -1.5f, 1.5f };
            foreach (float z in zs)
            {
                P(PrimitiveType.Cube, "Vidro", g, new Vector3(-5.83f, 2.35f, z), new Vector3(0.03f, 1.5f, 1.7f), glass);
                P(PrimitiveType.Cube, "MoldTopo", g, new Vector3(-5.80f, 3.13f, z), new Vector3(0.08f, 0.08f, 1.86f), trim);
                P(PrimitiveType.Cube, "MoldBase", g, new Vector3(-5.80f, 1.57f, z), new Vector3(0.08f, 0.08f, 1.86f), trim);
                P(PrimitiveType.Cube, "MoldEsq", g, new Vector3(-5.80f, 2.35f, z - 0.89f), new Vector3(0.08f, 1.6f, 0.08f), trim);
                P(PrimitiveType.Cube, "MoldDir", g, new Vector3(-5.80f, 2.35f, z + 0.89f), new Vector3(0.08f, 1.6f, 0.08f), trim);
                P(PrimitiveType.Cube, "TravessaV", g, new Vector3(-5.80f, 2.35f, z), new Vector3(0.06f, 1.5f, 0.05f), trim);
                P(PrimitiveType.Cube, "TravessaH", g, new Vector3(-5.80f, 2.35f, z), new Vector3(0.06f, 0.05f, 1.7f), trim);
                P(PrimitiveType.Cube, "Peitoril", g, new Vector3(-5.72f, 1.50f, z), new Vector3(0.26f, 0.05f, 1.98f), wood);
                MakeSpot(g, "LuzJanela", new Vector3(-5.2f, 2.8f, z), new Vector3(28f, 90f, 0f), 8f, 85f, new Color(1f, 0.95f, 0.82f), 3.0f);
            }
        }

        static void BuildDoor(Transform root, Material wood, Material trim, Material metal, Material glass)
        {
            var g = Group(root, "Porta");
            float z = -3f;
            P(PrimitiveType.Cube, "FolhaPorta", g, new Vector3(5.81f, 1.05f, z), new Vector3(0.06f, 2.1f, 0.95f), wood);
            P(PrimitiveType.Cube, "BatenteTopo", g, new Vector3(5.80f, 2.15f, z), new Vector3(0.10f, 0.08f, 1.12f), trim);
            P(PrimitiveType.Cube, "BatenteEsq", g, new Vector3(5.80f, 1.05f, z - 0.52f), new Vector3(0.10f, 2.1f, 0.08f), trim);
            P(PrimitiveType.Cube, "BatenteDir", g, new Vector3(5.80f, 1.05f, z + 0.52f), new Vector3(0.10f, 2.1f, 0.08f), trim);
            P(PrimitiveType.Cube, "VisorPorta", g, new Vector3(5.77f, 1.6f, z), new Vector3(0.02f, 0.5f, 0.4f), glass);
            P(PrimitiveType.Cylinder, "Macaneta", g, new Vector3(5.75f, 1.0f, z - 0.34f), new Vector3(0.04f, 0.05f, 0.04f), metal, new Vector3(0f, 0f, 90f));
            var plate = P(PrimitiveType.Cube, "PlacaSala", g, new Vector3(5.80f, 2.5f, z), new Vector3(0.03f, 0.22f, 0.7f), M("Mat_Placa_Verde", new Color(0.12f, 0.40f, 0.28f), 0.3f));
            Label(g, "7o ANO B", new Vector3(5.775f, 2.5f, z), new Vector3(0f, 90f, 0f), 0.95f, Color.white, 0.7f, 0.22f);
        }

        static void BuildBackWallDecor(Transform root, Material wood, Texture2D brasilTex, Texture2D corkTex, Material trim, Material dark)
        {
            var g = Group(root, "ParedeFundo");

            // Mapa do Brasil (estilizado)
            P(PrimitiveType.Cube, "MoldMapa", g, new Vector3(-3.9f, 2.4f, 4.335f), new Vector3(1.32f, 1.32f, 0.03f), wood);
            P(PrimitiveType.Quad, "MapaBrasil", g, new Vector3(-3.9f, 2.4f, 4.318f), new Vector3(1.2f, 1.2f, 1f),
                M("Mat_Mapa_Brasil", Color.white, 0.1f, 0f, brasilTex, Vector2.one));
            Label(g, "BRASIL", new Vector3(-3.9f, 1.62f, 4.30f), Vector3.zero, 3f, new Color(0.15f, 0.30f, 0.18f), 1.2f, 0.25f);

            // Giz no lousao da parede (o builder original nao chegou a salvar estes textos)
            Color chalkY = new Color(0.98f, 0.92f, 0.55f), chalkW = new Color(0.93f, 0.94f, 0.90f);
            Label(g, "SINUCA ESCOLAR", new Vector3(0f, 3.15f, 4.245f), Vector3.zero, 5f, chalkY, 4.2f, 0.8f);
            Label(g, "E = mc2        F = m . a", new Vector3(-0.9f, 2.55f, 4.245f), Vector3.zero, 3.2f, chalkW, 3.2f, 0.5f);
            Label(g, "v = d / t", new Vector3(1.8f, 2.55f, 4.245f), Vector3.zero, 3.2f, chalkW, 1.6f, 0.5f);
            Label(g, "Choque elastico: angulo de entrada = angulo de saida", new Vector3(0f, 2.0f, 4.245f), Vector3.zero, 2.2f, chalkW, 5f, 0.4f);
            Label(g, "Hoje: sinuca com bolinhas de papel!", new Vector3(0f, 1.55f, 4.245f), Vector3.zero, 2.4f, chalkY, 5f, 0.4f);

            // Relogio de parede (10:10)
            var clock = Group(g, "RelogioParede");
            clock.localPosition = new Vector3(4.0f, 3.15f, 4.32f);
            P(PrimitiveType.Cylinder, "AroRelogio", clock, Vector3.zero, new Vector3(0.52f, 0.015f, 0.52f), dark, new Vector3(90f, 0f, 0f));
            P(PrimitiveType.Cylinder, "FaceRelogio", clock, new Vector3(0f, 0f, -0.02f), new Vector3(0.46f, 0.012f, 0.46f), M("Mat_Relogio_Face", new Color(0.97f, 0.96f, 0.92f), 0.4f), new Vector3(90f, 0f, 0f));
            for (int i = 0; i < 12; i++)
            {
                float a = i * 30f * Mathf.Deg2Rad;
                P(PrimitiveType.Cube, "Marca", clock, new Vector3(Mathf.Sin(a) * 0.19f, Mathf.Cos(a) * 0.19f, -0.035f), new Vector3(0.012f, 0.035f, 0.005f), dark, new Vector3(0f, 0f, -i * 30f));
            }
            HandOf(clock, 60f, 0.17f, 0.012f, dark);   // minutos: 10
            HandOf(clock, 305f, 0.11f, 0.018f, dark);  // horas: 10:10

            // Quadro de avisos
            var bb = Group(g, "QuadroAvisos");
            bb.localPosition = new Vector3(4.3f, 1.85f, 4.335f);
            P(PrimitiveType.Cube, "MoldAvisos", bb, Vector3.zero, new Vector3(1.5f, 1.0f, 0.03f), wood);
            P(PrimitiveType.Quad, "Cortica", bb, new Vector3(0f, 0f, -0.017f), new Vector3(1.4f, 0.9f, 1f), M("Mat_Cortica", Color.white, 0.05f, 0f, corkTex, Vector2.one));
            Color[] pastel = { new Color(1f, 0.93f, 0.55f), new Color(0.78f, 0.9f, 1f), new Color(1f, 0.78f, 0.82f), new Color(0.82f, 0.95f, 0.8f), Color.white, new Color(1f, 0.85f, 0.6f) };
            for (int i = 0; i < 6; i++)
            {
                int col = i % 3, row = i / 3;
                var note = P(PrimitiveType.Quad, "Aviso" + i, bb, new Vector3(-0.42f + col * 0.42f, 0.2f - row * 0.40f, -0.03f), new Vector3(0.26f, 0.30f, 1f),
                    M("Mat_Aviso_" + i, pastel[i], 0.05f), new Vector3(0f, 0f, (float)(rnd.NextDouble() * 12 - 6)));
                P(PrimitiveType.Sphere, "Tachinha", bb, new Vector3(-0.42f + col * 0.42f, 0.32f - row * 0.40f, -0.04f), Vector3.one * 0.03f, M("Mat_Tachinha", new Color(0.85f, 0.15f, 0.15f), 0.6f));
            }
            Label(bb, "AVISOS", new Vector3(0f, 0.58f, -0.035f), Vector3.zero, 3f, new Color(0.55f, 0.12f, 0.10f), 1.0f, 0.2f);
        }

        static void HandOf(Transform clock, float angleDeg, float length, float width, Material m)
        {
            float a = angleDeg * Mathf.Deg2Rad;
            P(PrimitiveType.Cube, "Ponteiro", clock, new Vector3(Mathf.Sin(a) * length * 0.5f, Mathf.Cos(a) * length * 0.5f, -0.04f),
                new Vector3(width, length, 0.006f), m, new Vector3(0f, 0f, -angleDeg));
        }

        static void BuildPosters(Transform root, Material wood)
        {
            var g = Group(root, "Cartazes");
            // Parede direita (yaw 90)
            Poster(g, "Alfabeto", new Vector3(5.84f, 2.0f, 0.2f), 90f, new Vector2(0.8f, 1.0f), new Color(0.98f, 0.85f, 0.35f), "ALFABETO\nA B C D E\nF G H I J", new Color(0.35f, 0.15f, 0.1f), 1.6f, wood);
            Poster(g, "Tabuada", new Vector3(5.84f, 2.0f, -1.1f), 90f, new Vector2(0.8f, 1.0f), new Color(0.65f, 0.85f, 0.98f), "TABUADA\n7 x 8 = 56\n9 x 6 = 54", new Color(0.1f, 0.2f, 0.45f), 1.6f, wood);
            Poster(g, "SistemaSolar", new Vector3(5.84f, 2.1f, 1.45f), 90f, new Vector2(0.9f, 0.7f), new Color(0.08f, 0.10f, 0.30f), "SISTEMA\nSOLAR", Color.white, 1.5f, wood);
            // Parede da frente (yaw 180)
            Poster(g, "LeiaMais", new Vector3(-2.2f, 2.0f, -6.74f), 180f, new Vector2(1.0f, 0.7f), new Color(0.95f, 0.45f, 0.35f), "LEIA MAIS!", Color.white, 2.6f, wood);
            Poster(g, "Calendario", new Vector3(2.2f, 2.0f, -6.74f), 180f, new Vector2(0.8f, 1.0f), new Color(0.97f, 0.96f, 0.9f), "CALENDARIO\nSEG TER QUA\nQUI SEX", new Color(0.2f, 0.2f, 0.25f), 1.5f, wood);
        }

        static void Poster(Transform parent, string name, Vector3 pos, float yaw, Vector2 size, Color bg, string text, Color fg, float fontSize, Material wood)
        {
            var root = Group(parent, "Cartaz_" + name);
            root.localPosition = pos;
            root.localEulerAngles = new Vector3(0f, yaw, 0f);
            P(PrimitiveType.Cube, "Moldura", root, Vector3.zero, new Vector3(size.x + 0.06f, size.y + 0.06f, 0.02f), wood);
            P(PrimitiveType.Quad, "Papel", root, new Vector3(0f, 0f, -0.012f), new Vector3(size.x, size.y, 1f), M("Mat_Cartaz_" + name, bg, 0.08f));
            Label(root, text, new Vector3(0f, 0f, -0.03f), Vector3.zero, fontSize, fg, size.x, size.y);
        }

        // =====================================================================
        // MOVEIS E PROPS
        // =====================================================================
        static void BuildBookshelf(Transform root, Material wood)
        {
            var g = Group(root, "EstanteLivros");
            float cx = 5.67f, cz = 3.2f;
            P(PrimitiveType.Cube, "Fundo", g, new Vector3(5.83f, 1.0f, cz), new Vector3(0.03f, 2.0f, 1.5f), wood);
            P(PrimitiveType.Cube, "LateralA", g, new Vector3(cx, 1.0f, cz - 0.75f), new Vector3(0.36f, 2.0f, 0.04f), wood);
            P(PrimitiveType.Cube, "LateralB", g, new Vector3(cx, 1.0f, cz + 0.75f), new Vector3(0.36f, 2.0f, 0.04f), wood);
            float[] ys = { 0.04f, 0.50f, 0.96f, 1.42f, 1.98f };
            foreach (float y in ys) P(PrimitiveType.Cube, "Prateleira", g, new Vector3(cx, y, cz), new Vector3(0.36f, 0.04f, 1.5f), wood);
            for (int s = 0; s < 4; s++)
            {
                float baseY = ys[s] + 0.02f;
                float zc = cz - 0.70f;
                while (zc < cz + 0.62f)
                {
                    float w = 0.03f + (float)rnd.NextDouble() * 0.04f;
                    float h = 0.24f + (float)rnd.NextDouble() * 0.14f;
                    var col = Pop[rnd.Next(Pop.Length)];
                    P(PrimitiveType.Cube, "Livro", g, new Vector3(cx, baseY + h * 0.5f, zc + w * 0.5f), new Vector3(0.22f, h, w), M("Mat_Livro_" + System.Array.IndexOf(Pop, col), col, 0.3f));
                    zc += w + 0.004f;
                }
            }
        }

        static void BuildLockerDetails(Transform root, Material dark, Material metal)
        {
            var g = Group(root, "ArmarioDetalhes");
            // Armario existente: centro (-5.2, 1.4, 3.2), escala (1.1, 2.8, 1.8); face voltada para +X em x = -4.65
            P(PrimitiveType.Cube, "Divisoria", g, new Vector3(-4.645f, 1.4f, 3.2f), new Vector3(0.01f, 2.7f, 0.02f), dark);
            P(PrimitiveType.Cube, "PuxadorA", g, new Vector3(-4.62f, 1.4f, 3.05f), new Vector3(0.03f, 0.18f, 0.03f), metal);
            P(PrimitiveType.Cube, "PuxadorB", g, new Vector3(-4.62f, 1.4f, 3.35f), new Vector3(0.03f, 0.18f, 0.03f), metal);
            for (int i = 0; i < 5; i++)
                P(PrimitiveType.Cube, "Ventilacao", g, new Vector3(-4.645f, 2.35f - i * 0.05f, 2.7f), new Vector3(0.01f, 0.015f, 0.3f), dark);
            for (int i = 0; i < 5; i++)
                P(PrimitiveType.Cube, "Ventilacao", g, new Vector3(-4.645f, 2.35f - i * 0.05f, 3.7f), new Vector3(0.01f, 0.015f, 0.3f), dark);
        }

        static void BuildCeiling(Transform root, Material wood, Material trim, Material lamp, Material metal)
        {
            var g = Group(root, "TetoDetalhes");
            float[] px = { -2.6f, 2.6f };
            float[] pz = { 1.6f, -3.6f };
            foreach (float x in px)
                foreach (float z in pz)
                    P(PrimitiveType.Cube, "PlafonLED", g, new Vector3(x, 3.69f, z), new Vector3(1.4f, 0.03f, 0.3f), lamp);

            foreach (float x in px)
            {
                var fan = Group(g, "Ventilador");
                fan.localPosition = new Vector3(x, 3.45f, -1.0f);
                P(PrimitiveType.Cylinder, "Haste", fan, new Vector3(0f, 0.15f, 0f), new Vector3(0.03f, 0.12f, 0.03f), metal);
                P(PrimitiveType.Cylinder, "Cubo", fan, Vector3.zero, new Vector3(0.16f, 0.035f, 0.16f), metal);
                var blades = Group(fan, "Pas");
                for (int i = 0; i < 4; i++)
                {
                    var rot = Quaternion.Euler(0f, i * 90f, 0f);
                    P(PrimitiveType.Cube, "Pa", blades, rot * new Vector3(0.40f, -0.01f, 0f), new Vector3(0.62f, 0.012f, 0.13f), wood, new Vector3(0f, i * 90f, 6f));
                }
                blades.gameObject.AddComponent<ClassroomFan>();
            }
        }

        static void BuildTrashBin(Transform root, Material dark, Material metal)
        {
            var g = Group(root, "Lixeira");
            P(PrimitiveType.Cylinder, "Corpo", g, new Vector3(5.3f, 0.28f, -1.9f), new Vector3(0.34f, 0.28f, 0.34f), M("Mat_Lixeira", new Color(0.22f, 0.40f, 0.55f), 0.4f));
            P(PrimitiveType.Cylinder, "Boca", g, new Vector3(5.3f, 0.565f, -1.9f), new Vector3(0.30f, 0.004f, 0.30f), dark);
            P(PrimitiveType.Cylinder, "Aro", g, new Vector3(5.3f, 0.55f, -1.9f), new Vector3(0.36f, 0.012f, 0.36f), metal);
        }

        static void BuildDeskProps(Transform root)
        {
            var g = Group(root, "MateriaisEscolares");
            float[] xs = { -3.6f, 0f, 3.6f };
            float[] zs = { 2.2f, 3.7f };
            Material pencilMat = M("Mat_Lapis_Amarelo", new Color(0.96f, 0.76f, 0.08f), 0.6f);
            Material eraserMat = M("Mat_Borracha_Branca", new Color(0.95f, 0.95f, 0.93f), 0.2f);
            Material packPocket = M("Mat_Mochila_Bolso", new Color(0.15f, 0.15f, 0.18f), 0.3f);
            foreach (float x in xs)
            {
                foreach (float z in zs)
                {
                    int ci = rnd.Next(Pop.Length);
                    P(PrimitiveType.Cube, "Caderno", g, new Vector3(x - 0.15f, 0.745f, z + 0.02f), new Vector3(0.2f, 0.012f, 0.28f), M("Mat_Caderno_" + ci, Pop[ci], 0.25f), new Vector3(0f, (float)(rnd.NextDouble() * 30 - 15), 0f));
                    P(PrimitiveType.Cylinder, "Lapis", g, new Vector3(x + 0.2f, 0.75f, z + 0.05f), new Vector3(0.008f, 0.09f, 0.008f), pencilMat, new Vector3(0f, (float)(rnd.NextDouble() * 60), 90f));
                    P(PrimitiveType.Cube, "Borracha", g, new Vector3(x + 0.12f, 0.752f, z - 0.1f), new Vector3(0.04f, 0.015f, 0.022f), eraserMat, new Vector3(0f, (float)(rnd.NextDouble() * 40), 0f));
                    int bi = rnd.Next(Pop.Length);
                    P(PrimitiveType.Cube, "Mochila", g, new Vector3(x + 0.40f, 0.21f, z - 0.52f), new Vector3(0.30f, 0.42f, 0.16f), M("Mat_Mochila_" + bi, Pop[bi], 0.3f), new Vector3(0f, (float)(rnd.NextDouble() * 24 - 12), 0f));
                    P(PrimitiveType.Cube, "MochilaBolso", g, new Vector3(x + 0.40f, 0.14f, z - 0.62f), new Vector3(0.22f, 0.16f, 0.05f), packPocket, new Vector3(0f, (float)(rnd.NextDouble() * 24 - 12), 0f));
                }
            }
        }

        static void BuildFloorProps(Transform root)
        {
            var g = Group(root, "ChaoEspalhados");
            Material pencilMat = M("Mat_Lapis_Amarelo", new Color(0.96f, 0.76f, 0.08f), 0.6f);
            Material redPencil = M("Mat_Lapis_Vermelho", new Color(0.85f, 0.15f, 0.15f), 0.6f);
            Material eraserMat = M("Mat_Borracha_Branca", new Color(0.95f, 0.95f, 0.93f), 0.2f);
            P(PrimitiveType.Cylinder, "LapisChao", g, new Vector3(-1.6f, 0.01f, -2.4f), new Vector3(0.008f, 0.09f, 0.008f), pencilMat, new Vector3(0f, 35f, 90f));
            P(PrimitiveType.Cylinder, "LapisChao", g, new Vector3(1.9f, 0.01f, -3.1f), new Vector3(0.008f, 0.09f, 0.008f), redPencil, new Vector3(0f, -20f, 90f));
            P(PrimitiveType.Cube, "BorrachaChao", g, new Vector3(-2.3f, 0.01f, -1.9f), new Vector3(0.04f, 0.02f, 0.025f), eraserMat, new Vector3(0f, 25f, 0f));
            P(PrimitiveType.Cube, "CadernoChao", g, new Vector3(2.4f, 0.008f, -0.2f), new Vector3(0.2f, 0.015f, 0.28f), M("Mat_Caderno_1", Pop[1], 0.25f), new Vector3(0f, 70f, 0f));
            P(PrimitiveType.Cube, "MochilaChao", g, new Vector3(-2.0f, 0.21f, -0.8f), new Vector3(0.32f, 0.42f, 0.17f), M("Mat_Mochila_0", Pop[0], 0.3f), new Vector3(0f, 40f, 0f));
        }

        // =====================================================================
        // HELPERS DE CENA
        // =====================================================================
        static Transform Group(Transform parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go.transform;
        }

        static GameObject P(PrimitiveType t, string name, Transform parent, Vector3 pos, Vector3 scale, Material m, Vector3 euler = default, bool collider = false)
        {
            var go = GameObject.CreatePrimitive(t);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localEulerAngles = euler;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = m;
            if (!collider)
            {
                var c = go.GetComponent<Collider>();
                if (c != null) Object.DestroyImmediate(c);
            }
            propCount++;
            return go;
        }

        static void Label(Transform parent, string text, Vector3 pos, Vector3 euler, float fontSize, Color col, float w, float h)
        {
            var go = new GameObject("Texto");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localEulerAngles = euler;
            var t = go.AddComponent<TextMeshPro>();
            t.text = text;
            t.fontSize = fontSize;
            t.alignment = TextAlignmentOptions.Center;
            t.color = col;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.rectTransform.sizeDelta = new Vector2(w, h);
        }

        static Light MakeSpot(Transform parent, string name, Vector3 pos, Vector3 euler, float range, float angle, Color col, float intensity)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localEulerAngles = euler;
            var l = go.AddComponent<Light>();
            l.type = LightType.Spot;
            l.range = range;
            l.spotAngle = angle;
            l.color = col;
            l.intensity = intensity;
            l.shadows = LightShadows.None;
            return l;
        }

        static Material M(string name, Color color, float smooth = 0.25f, float metal = 0f, Texture2D tex = null, Vector2 tile = default, Color? emission = null)
        {
            if (matCache.TryGetValue(name, out var cached)) return cached;
            Shader sh = Shader.Find("Universal Render Pipeline/Lit");
            if (sh == null) sh = Shader.Find("Standard");
            string path = MatsDir + name + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(sh);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.shader = sh;
            mat.color = color;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smooth);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metal);
            if (tex != null)
            {
                if (mat.HasProperty("_BaseMap"))
                {
                    mat.SetTexture("_BaseMap", tex);
                    mat.SetTextureScale("_BaseMap", tile == default ? Vector2.one : tile);
                }
                mat.mainTexture = tex;
                mat.mainTextureScale = tile == default ? Vector2.one : tile;
            }
            if (emission.HasValue)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emission.Value);
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            }
            EditorUtility.SetDirty(mat);
            matCache[name] = mat;
            return mat;
        }

        // =====================================================================
        // TEXTURAS PROCEDURAIS
        // =====================================================================
        static Texture2D SaveTex(Texture2D t, string file)
        {
            string path = TexDir + file;
            File.WriteAllBytes(path, t.EncodeToPNG());
            Object.DestroyImmediate(t);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp != null)
            {
                imp.wrapMode = TextureWrapMode.Repeat;
                imp.mipmapEnabled = true;
                imp.anisoLevel = 4;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static float N(int x, int y)
        {
            unchecked
            {
                int h = x * 374761393 + y * 668265263;
                h = (h ^ (h >> 13)) * 1274126177;
                return ((h ^ (h >> 16)) & 0xFFFF) / 65535f;
            }
        }

        static void Plot(Color[] px, int w, int h, int x, int y, Color c, float a)
        {
            if (x < 0 || y < 0 || x >= w || y >= h) return;
            int i = y * w + x;
            px[i] = Color.Lerp(px[i], c, a);
        }

        static void Line(Color[] px, int w, int h, float x0, float y0, float x1, float y1, Color c, float a, int th)
        {
            int n = (int)Mathf.Max(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0)) + 1;
            for (int i = 0; i <= n; i++)
            {
                float t = (float)i / n;
                int x = (int)Mathf.Lerp(x0, x1, t), y = (int)Mathf.Lerp(y0, y1, t);
                for (int dx = -th / 2; dx <= th / 2; dx++)
                    for (int dy = -th / 2; dy <= th / 2; dy++)
                        Plot(px, w, h, x + dx, y + dy, c, a);
            }
        }

        static void Arc(Color[] px, int w, int h, float cx, float cy, float r, float a0, float a1, Color c, float a, int th)
        {
            int steps = (int)(Mathf.Abs(a1 - a0) * Mathf.Deg2Rad * r) + 8;
            for (int i = 0; i <= steps; i++)
            {
                float ang = Mathf.Lerp(a0, a1, (float)i / steps) * Mathf.Deg2Rad;
                int x = (int)(cx + Mathf.Cos(ang) * r), y = (int)(cy + Mathf.Sin(ang) * r);
                for (int dx = -th / 2; dx <= th / 2; dx++)
                    for (int dy = -th / 2; dy <= th / 2; dy++)
                        Plot(px, w, h, x + dx, y + dy, c, a);
            }
        }

        static void Blotch(Color[] px, int w, int h, int cx, int cy, int r, Color c, float a)
        {
            for (int y = cy - r; y <= cy + r; y++)
                for (int x = cx - r; x <= cx + r; x++)
                {
                    float d = Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) / r;
                    if (d < 1f) Plot(px, w, h, x, y, c, a * (1f - d) * (1f - d));
                }
        }

        static Texture2D Finish(Color[] px, int w, int h)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
            t.SetPixels(px);
            t.Apply();
            return t;
        }

        static Texture2D MakeTileTex()
        {
            const int S = 256;
            var px = new Color[S * S];
            Color a = new Color(0.88f, 0.84f, 0.74f), b = new Color(0.82f, 0.78f, 0.68f), grout = new Color(0.62f, 0.60f, 0.55f);
            int tile = S / 4;
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    int tx = x / tile, ty = y / tile, lx = x % tile, ly = y % tile;
                    Color c = ((tx + ty) % 2 == 0) ? a : b;
                    float n = (N(x / 2, y / 2) - 0.5f) * 0.04f + (N(tx * 7 + 3, ty * 5 + 1) - 0.5f) * 0.05f;
                    float gx = Mathf.Abs(lx - tile * 0.5f) / (tile * 0.5f), gy = Mathf.Abs(ly - tile * 0.5f) / (tile * 0.5f);
                    float edge = Mathf.Max(gx, gy);
                    float k = 1f - 0.05f * edge * edge;
                    c = new Color(c.r * k + n, c.g * k + n, c.b * k + n, 1f);
                    if (lx < 2 || ly < 2) c = grout;
                    px[y * S + x] = c;
                }
            return Finish(px, S, S);
        }

        static Texture2D MakeChalkTopTex()
        {
            const int W = 384, H = 700;
            var px = new Color[W * H];
            Color baseC = new Color(0.085f, 0.21f, 0.16f);
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float n = (N(x, y) - 0.5f) * 0.03f;
                    px[y * W + x] = new Color(baseC.r + n, baseC.g + n, baseC.b + n, 1f);
                }
            var r = new System.Random(5);
            Color dust = new Color(0.75f, 0.80f, 0.78f);
            for (int i = 0; i < 70; i++)
                Blotch(px, W, H, r.Next(W), r.Next(H), 18 + r.Next(52), dust, 0.05f + (float)r.NextDouble() * 0.05f);
            for (int i = 0; i < 10; i++)
            {
                float y = r.Next(H);
                float x0 = r.Next(W / 2);
                Line(px, W, H, x0, y, x0 + 120 + r.Next(200), y + r.Next(40) - 20, dust, 0.035f, 22);
            }
            Color chalk = new Color(0.93f, 0.94f, 0.90f);
            Line(px, W, H, 0, H * 0.25f, W, H * 0.25f, chalk, 0.38f, 3);
            Arc(px, W, H, W * 0.5f, H * 0.25f, 85f, 0f, 180f, chalk, 0.38f, 3);
            Line(px, W, H, W * 0.5f - 9, H * 0.75f, W * 0.5f + 9, H * 0.75f, chalk, 0.4f, 3);
            Line(px, W, H, W * 0.5f, H * 0.75f - 9, W * 0.5f, H * 0.75f + 9, chalk, 0.4f, 3);
            Arc(px, W, H, W * 0.5f, H * 0.5f, 5f, 0f, 360f, chalk, 0.4f, 3);
            for (int i = 0; i < 16; i++)
            {
                bool left = r.Next(2) == 0;
                float x = left ? 28 + r.Next(40) : W - 70 + r.Next(40);
                float y = 60 + r.Next(H - 120);
                for (int s = 0; s < 5; s++)
                {
                    float nx = x + r.Next(24) - 12, ny = y + r.Next(24) - 12;
                    Line(px, W, H, x, y, nx, ny, chalk, 0.28f, 2);
                    x = nx; y = ny;
                }
            }
            float sx = W * 0.78f, sy = H * 0.9f;
            Arc(px, W, H, sx, sy, 22f, 0f, 360f, chalk, 0.35f, 2);
            Arc(px, W, H, sx - 8, sy + 6, 2.5f, 0f, 360f, chalk, 0.45f, 3);
            Arc(px, W, H, sx + 8, sy + 6, 2.5f, 0f, 360f, chalk, 0.45f, 3);
            Arc(px, W, H, sx, sy - 2, 12f, 200f, 340f, chalk, 0.4f, 2);
            return Finish(px, W, H);
        }

        static bool InPoly(float[] p, float x, float y)
        {
            bool inside = false;
            int n = p.Length / 2;
            for (int i = 0, j = n - 1; i < n; j = i++)
            {
                float xi = p[i * 2], yi = p[i * 2 + 1], xj = p[j * 2], yj = p[j * 2 + 1];
                if (((yi > y) != (yj > y)) && (x < (xj - xi) * (y - yi) / (yj - yi) + xi)) inside = !inside;
            }
            return inside;
        }

        static Texture2D MakeBrasilTex()
        {
            const int S = 256;
            var px = new Color[S * S];
            Color ocean = new Color(0.55f, 0.78f, 0.92f), land = new Color(0.20f, 0.60f, 0.30f), yellow = new Color(0.98f, 0.82f, 0.12f);
            // Silhueta estilizada do Brasil (coordenadas normalizadas)
            float[] poly =
            {
                0.42f,0.93f, 0.52f,0.97f, 0.60f,0.92f, 0.70f,0.85f, 0.78f,0.82f, 0.88f,0.78f, 0.95f,0.72f, 0.98f,0.62f,
                0.92f,0.50f, 0.86f,0.40f, 0.80f,0.28f, 0.72f,0.18f, 0.64f,0.10f, 0.58f,0.04f, 0.52f,0.10f, 0.50f,0.20f,
                0.44f,0.26f, 0.40f,0.32f, 0.34f,0.38f, 0.30f,0.46f, 0.22f,0.46f, 0.14f,0.52f, 0.06f,0.58f, 0.10f,0.66f,
                0.16f,0.72f, 0.24f,0.74f, 0.28f,0.82f, 0.36f,0.84f
            };
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float u = (x + 0.5f) / S, v = (y + 0.5f) / S;
                    Color c = InPoly(poly, u, v) ? land : ocean;
                    float n = (N(x, y) - 0.5f) * 0.02f;
                    px[y * S + x] = new Color(c.r + n, c.g + n, c.b + n, 1f);
                }
            int pn = poly.Length / 2;
            for (int i = 0; i < pn; i++)
            {
                int j = (i + 1) % pn;
                Line(px, S, S, poly[i * 2] * S, poly[i * 2 + 1] * S, poly[j * 2] * S, poly[j * 2 + 1] * S, yellow, 1f, 3);
            }
            for (int i = 0; i < S; i++)
                for (int k = 0; k < 6; k++)
                {
                    Plot(px, S, S, i, k, Color.white, 1f); Plot(px, S, S, i, S - 1 - k, Color.white, 1f);
                    Plot(px, S, S, k, i, Color.white, 1f); Plot(px, S, S, S - 1 - k, i, Color.white, 1f);
                }
            return Finish(px, S, S);
        }

        static Texture2D MakeCorkTex()
        {
            const int S = 128;
            var px = new Color[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float n = N(x, y), m = N(x / 3 + 50, y / 3 + 50);
                    float k = 0.80f + n * 0.22f + (m > 0.82f ? -0.2f : 0f);
                    px[y * S + x] = new Color(0.72f * k, 0.52f * k, 0.31f * k, 1f);
                }
            return Finish(px, S, S);
        }
    }
}
#endif
