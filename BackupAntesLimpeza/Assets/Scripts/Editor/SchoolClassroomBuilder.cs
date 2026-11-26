#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;
using TacoTorto.Classroom;

namespace TacoTorto.EditorTools
{
    /// <summary>
    /// Construtor completo da cena "Sinuca Escolar 3D" (Game.unity).
    /// Gera malhas procedurais temáticas (carteira escolar, tênis-caçapas, lápis-taco, bolinhas de papel amassado,
    /// Menino Maluquinho e Professor Einstein), materiais URP, iluminação cinematográfica e monta a cena jogável.
    /// Menu: Taco Torto > Construir Cena Sinuca Escolar 3D.
    /// </summary>
    public static class SchoolClassroomBuilder
    {
        public const string ScenePath = "Assets/Scenes/Game.unity";
        const string ModelsDir = "Assets/Models/Classroom/";
        const string MatsDir = "Assets/Materials/Classroom/";

        // Dimensões da carteira escolar que funciona como mesa de sinuca
        const float TableWidth = 1.35f;   // Largura (eixo X)
        const float TableLength = 2.45f;  // Comprimento (eixo Z)
        const float TableHeight = 0.82f;  // Altura do chão até o feltro
        const float RailHeight = 0.045f;  // Altura da tabela/borda de proteção
        const float RailWidth = 0.065f;   // Espessura da borda da carteira

        [MenuItem("Taco Torto/Construir Cena Sinuca Escolar 3D")]
        public static void BuildSceneMenuItem()
        {
            string result = Build();
            Debug.Log("<color=#FF9900><b>[SINUCA ESCOLAR 3D]</b></color> " + result);
        }

        public static string Build()
        {
            EnsureDirectories();
            var mats = GenerateMaterials();
            var meshes = GenerateMeshes();

            // Prepara nova cena vazia
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Constrói os elementos
            GameObject envRoot = BuildClassroomEnvironment(mats);
            GameObject deskRoot = BuildSchoolDeskTable(mats, meshes, out List<ShoePocket> shoePockets, out Transform cueSpawn);
            GameObject ballsRoot = BuildPaperBalls(mats, meshes, deskRoot.transform, cueSpawn, out PaperBall cueBall, out PaperBall tb1, out PaperBall tb2);
            GameObject cueRoot = BuildPencilCue(mats, meshes, cueBall, out PencilCueController cueController);
            GameObject charRoot = BuildCharacters(mats, meshes, deskRoot.transform, out MaluquinhoCharacter maluquinho, out EinsteinProfessor einstein);
            Camera mainCam = BuildCinematicLightingAndCamera();
            ClassroomUI ui = BuildClassroomCanvas(mainCam);

            // Configura o GameManager central
            GameObject gmObj = new GameObject("ClassroomGameManager");
            var gm = gmObj.AddComponent<ClassroomGameManager>();
            gmObj.AddComponent<ClassroomAudioManager>();

            gm.cueBall = cueBall;
            gm.targetBall1 = tb1;
            gm.targetBall2 = tb2;
            gm.cueBallSpawnPoint = cueSpawn;
            gm.shoePockets = shoePockets;
            gm.maluquinho = maluquinho;
            gm.einstein = einstein;
            gm.classroomUI = ui;
            gm.pencilCue = cueController;

            // Salva a cena e adiciona aos Build Settings
            EditorSceneManager.SaveScene(scene, ScenePath);
            AddSceneToBuildSettings(ScenePath);

            return "Cena 'Sinuca Escolar 3D' construída e salva com sucesso em " + ScenePath;
        }

        static void EnsureDirectories()
        {
            if (!Directory.Exists(ModelsDir)) Directory.CreateDirectory(ModelsDir);
            if (!Directory.Exists(MatsDir)) Directory.CreateDirectory(MatsDir);
            AssetDatabase.Refresh();
        }

        // =========================================================================
        // MATERIAIS URP
        // =========================================================================
        public class MaterialPalette
        {
            public Material DeskWood;
            public Material DeskFelt;
            public Material MetalFrame;
            public Material Chalkboard;
            public Material Wall;
            public Material Floor;
            public Material PaperWhite;
            public Material PaperLined;
            public Material PaperGrid;
            public Material SneakerCanvas;
            public Material SneakerRubber;
            public Material PencilYellow;
            public Material PencilWood;
            public Material PencilLead;
            public Material PencilEraser;
            public Material MetalFerrule;
            public Material MaluquinhoYellow;
            public Material MaluquinhoBlue;
            public Material MaluquinhoSkin;
            public Material PanelaAluminum;
            public Material EinsteinSuit;
            public Material EinsteinHair;
            public Material RulerWood;
            public Material BlackHair;
            public Material EyeWhite;
            public Material EyePupil;
            public Material ChalkWhite;
            public Material ChalkYellow;
            public Material LampEnamel;
        }

        static MaterialPalette GenerateMaterials()
        {
            Shader litShader = Shader.Find("Universal Render Pipeline/Lit");
            if (litShader == null) litShader = Shader.Find("Standard");

            Material CreateMat(string name, Color color, float smoothness = 0.3f, float metallic = 0f)
            {
                string path = MatsDir + name + ".mat";
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat == null)
                {
                    mat = new Material(litShader);
                    AssetDatabase.CreateAsset(mat, path);
                }
                mat.color = color;
                mat.SetFloat("_Smoothness", smoothness);
                mat.SetFloat("_Metallic", metallic);
                EditorUtility.SetDirty(mat);
                return mat;
            }

            var p = new MaterialPalette();
            // Carteira escolar e ambiente
            p.DeskWood = CreateMat("Mat_DeskWood", new Color(0.68f, 0.44f, 0.22f), 0.45f, 0.05f); // Compensado envernizado clássico
            p.DeskFelt = CreateMat("Mat_DeskFelt", new Color(0.12f, 0.52f, 0.28f), 0.12f, 0.0f);  // Feltro verde escolar
            p.MetalFrame = CreateMat("Mat_MetalFrame", new Color(0.18f, 0.28f, 0.24f), 0.65f, 0.6f); // Aço tubular verde-musgo escolar
            p.Chalkboard = CreateMat("Mat_Chalkboard", new Color(0.12f, 0.20f, 0.16f), 0.18f, 0.0f); // Verde lousa profundo
            p.Wall = CreateMat("Mat_ClassroomWall", new Color(0.82f, 0.78f, 0.70f), 0.2f, 0.0f);     // Parede bege aconchegante
            p.Floor = CreateMat("Mat_ClassroomFloor", new Color(0.35f, 0.24f, 0.16f), 0.4f, 0.05f);  // Assoalho de madeira
            p.LampEnamel = CreateMat("Mat_LampEnamel", new Color(0.10f, 0.28f, 0.22f), 0.85f, 0.3f); // Luminária esmaltada

            // Bolinhas de papel
            p.PaperWhite = CreateMat("Mat_PaperWhite", new Color(0.96f, 0.95f, 0.93f), 0.08f, 0.0f); // Sulfite amassado (branca)
            p.PaperLined = CreateMat("Mat_PaperLined", new Color(0.72f, 0.82f, 0.98f), 0.08f, 0.0f); // Folha pautada de caderno
            p.PaperGrid = CreateMat("Mat_PaperGrid", new Color(0.98f, 0.88f, 0.62f), 0.08f, 0.0f);   // Folha quadriculada amarelada

            // Tênis caçapa
            p.SneakerCanvas = CreateMat("Mat_SneakerCanvas", new Color(0.15f, 0.35f, 0.65f), 0.2f, 0.0f); // Lona azul clássica
            p.SneakerRubber = CreateMat("Mat_SneakerRubber", new Color(0.92f, 0.91f, 0.88f), 0.35f, 0.05f);// Borracha e sola branca

            // Taco Lápis
            p.PencilYellow = CreateMat("Mat_PencilYellow", new Color(0.96f, 0.76f, 0.08f), 0.7f, 0.05f); // Amarelo esmaltado HB
            p.PencilWood = CreateMat("Mat_PencilWood", new Color(0.88f, 0.72f, 0.52f), 0.25f, 0.0f);    // Madeira apontada
            p.PencilLead = CreateMat("Mat_PencilLead", new Color(0.15f, 0.15f, 0.15f), 0.85f, 0.3f);    // Grafite lustroso
            p.PencilEraser = CreateMat("Mat_PencilEraser", new Color(0.88f, 0.38f, 0.42f), 0.15f, 0.0f);// Borracha rosa
            p.MetalFerrule = CreateMat("Mat_MetalFerrule", new Color(0.82f, 0.82f, 0.85f), 0.9f, 0.85f);// Virola de metal prateada

            // Personagens
            p.MaluquinhoYellow = CreateMat("Mat_MaluquinhoYellow", new Color(0.98f, 0.82f, 0.12f), 0.3f, 0.0f);
            p.MaluquinhoBlue = CreateMat("Mat_MaluquinhoBlue", new Color(0.15f, 0.32f, 0.72f), 0.3f, 0.0f);
            p.MaluquinhoSkin = CreateMat("Mat_MaluquinhoSkin", new Color(0.98f, 0.82f, 0.70f), 0.4f, 0.0f);
            p.PanelaAluminum = CreateMat("Mat_PanelaAluminum", new Color(0.88f, 0.89f, 0.91f), 0.85f, 0.85f); // Panela de alumínio
            p.EinsteinSuit = CreateMat("Mat_EinsteinSuit", new Color(0.36f, 0.32f, 0.28f), 0.25f, 0.0f);
            p.EinsteinHair = CreateMat("Mat_EinsteinHair", new Color(0.96f, 0.96f, 0.97f), 0.15f, 0.0f);
            p.RulerWood = CreateMat("Mat_RulerWood", new Color(0.85f, 0.68f, 0.45f), 0.4f, 0.05f);
            p.BlackHair = CreateMat("Mat_BlackHair", new Color(0.08f, 0.08f, 0.08f), 0.2f, 0.0f);
            p.EyeWhite = CreateMat("Mat_EyeWhite", Color.white, 0.6f, 0.0f);
            p.EyePupil = CreateMat("Mat_EyePupil", new Color(0.05f, 0.05f, 0.05f), 0.8f, 0.0f);
            p.ChalkWhite = CreateMat("Mat_ChalkWhite", new Color(0.95f, 0.95f, 0.95f), 0.1f, 0.0f);
            p.ChalkYellow = CreateMat("Mat_ChalkYellow", new Color(0.98f, 0.92f, 0.45f), 0.1f, 0.0f);

            AssetDatabase.SaveAssets();
            return p;
        }

        // =========================================================================
        // MALHAS PROCEDURAIS
        // =========================================================================
        public class MeshPalette
        {
            public Mesh PaperBallMesh;
            public Mesh SneakerMesh;
            public Mesh PencilMesh;
            public Mesh PanelaMesh;
        }

        static MeshPalette GenerateMeshes()
        {
            Mesh SaveMesh(Mesh m, string name)
            {
                string path = ModelsDir + name + ".asset";
                var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if (existing != null) { EditorUtility.CopySerialized(m, existing); Object.DestroyImmediate(m); return existing; }
                AssetDatabase.CreateAsset(m, path);
                return m;
            }

            var mp = new MeshPalette();
            mp.PaperBallMesh = SaveMesh(CreateCrumpledPaperMesh(), "PaperBall");
            mp.SneakerMesh = SaveMesh(CreateSneakerMesh(), "SchoolSneaker");
            mp.PencilMesh = SaveMesh(CreatePencilMesh(), "PencilCue");
            mp.PanelaMesh = SaveMesh(CreatePanelaMesh(), "MaluquinhoPanela");

            AssetDatabase.SaveAssets();
            return mp;
        }

        /// <summary>Gera uma malha de papel amassado com facetas nítidas e deformação irregular fractal.</summary>
        static Mesh CreateCrumpledPaperMesh()
        {
            Mesh baseSphere = Resources.GetBuiltinResource<Mesh>("Sphere.fbx");
            if (baseSphere == null) baseSphere = CreateIcoSphere(2);

            Vector3[] origVerts = baseSphere.vertices;
            int[] origTris = baseSphere.triangles;
            Vector3[] newVerts = new Vector3[origTris.Length];
            Vector3[] newNorms = new Vector3[origTris.Length];
            int[] newTris = new int[origTris.Length];

            // Flat-shading para enfatizar as dobras do papel
            for (int i = 0; i < origTris.Length; i += 3)
            {
                Vector3 v0 = DeformPaperVertex(origVerts[origTris[i]]);
                Vector3 v1 = DeformPaperVertex(origVerts[origTris[i + 1]]);
                Vector3 v2 = DeformPaperVertex(origVerts[origTris[i + 2]]);

                Vector3 normal = Vector3.Cross(v1 - v0, v2 - v0).normalized;

                newVerts[i] = v0; newVerts[i + 1] = v1; newVerts[i + 2] = v2;
                newNorms[i] = normal; newNorms[i + 1] = normal; newNorms[i + 2] = normal;
                newTris[i] = i; newTris[i + 1] = i + 1; newTris[i + 2] = i + 2;
            }

            Mesh m = new Mesh { name = "CrumpledPaper" };
            m.vertices = newVerts;
            m.normals = newNorms;
            m.triangles = newTris;
            m.RecalculateBounds();
            return m;
        }

        static Vector3 DeformPaperVertex(Vector3 v)
        {
            float len = v.magnitude;
            if (len < 0.001f) return v;
            Vector3 dir = v / len;

            // Ruído multi-frequência determinístico
            float noise = Mathf.Sin(dir.x * 9.5f) * Mathf.Cos(dir.y * 11.2f) * Mathf.Sin(dir.z * 8.7f) * 0.16f;
            float crease = Mathf.Abs(Mathf.Sin(dir.x * 16f + dir.y * 14f)) * 0.12f;
            float radius = 0.5f + noise - crease;

            return dir * Mathf.Max(0.35f, radius);
        }

        static Mesh CreateIcoSphere(int subdiv)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            var m = Object.Instantiate(go.GetComponent<MeshFilter>().sharedMesh);
            Object.DestroyImmediate(go);
            return m;
        }

        /// <summary>Gera o tênis escolar clássico estilo All-Star com biqueira branca e cano aberto para receber a bolinha.</summary>
        static Mesh CreateSneakerMesh()
        {
            Mesh m = new Mesh { name = "SchoolSneaker" };
            var verts = new List<Vector3>();
            var tris = new List<int>();

            float length = 0.30f, width = 0.15f, height = 0.18f;

            // 1. Sola de borracha branca
            AddBoxMesh(verts, tris, new Vector3(0, 0.02f, 0), new Vector3(width, 0.04f, length));
            // 2. Biqueira arredondada na frente
            AddBoxMesh(verts, tris, new Vector3(0, 0.05f, length * 0.35f), new Vector3(width * 0.88f, 0.06f, length * 0.28f));
            // 3. Cano e calcanhar de lona (onde a bolinha cai)
            AddBoxMesh(verts, tris, new Vector3(0, height * 0.5f + 0.02f, -length * 0.12f), new Vector3(width * 0.92f, height, length * 0.58f));
            // 4. Detalhes de ilhoses e cadarço superior
            AddBoxMesh(verts, tris, new Vector3(0, height * 0.8f, length * 0.10f), new Vector3(width * 0.6f, 0.03f, length * 0.22f));

            m.SetVertices(verts);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        /// <summary>Gera o lápis escolar onde Z=0 é a ponta de grafite e -Z é o corpo/borracha.</summary>
        static Mesh CreatePencilMesh()
        {
            Mesh m = new Mesh { name = "PencilCue" };
            var verts = new List<Vector3>();
            var tris = new List<int>();

            int segs = 6; // Hexagonal
            float radius = 0.015f;

            // 1. Grafite e ponta afiada: vai de Z = 0 (ponta) até Z = -0.10f (madeira apontada)
            AddConeMesh(verts, tris, new Vector3(0, 0, -0.10f), Vector3.zero, radius, 12);

            // 2. Corpo hexagonal amarelo: de Z = -0.10f até Z = -1.02f
            AddCylinderMesh(verts, tris, new Vector3(0, 0, -0.10f), new Vector3(0, 0, -1.02f), radius, segs);

            // 3. Virola de metal prateada: de Z = -1.02f até Z = -1.07f
            AddCylinderMesh(verts, tris, new Vector3(0, 0, -1.02f), new Vector3(0, 0, -1.07f), radius * 1.06f, 12);

            // 4. Borracha rosa chanfrada: de Z = -1.07f até Z = -1.14f
            AddCylinderMesh(verts, tris, new Vector3(0, 0, -1.07f), new Vector3(0, 0, -1.14f), radius * 0.98f, 12);

            m.SetVertices(verts);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        /// <summary>Gera a clássica panela de alumínio do Menino Maluquinho para encaixar perfeitamente como capacete.</summary>
        static Mesh CreatePanelaMesh()
        {
            Mesh m = new Mesh { name = "PanelaMaluquinho" };
            var verts = new List<Vector3>();
            var tris = new List<int>();

            // Corpo cilíndrico invertido da panela (fundo fechado em cima, abertura embaixo)
            AddCylinderMesh(verts, tris, Vector3.zero, Vector3.up * 0.15f, 0.165f, 18);
            // Borda/Aba dobrada na base da panela
            AddCylinderMesh(verts, tris, Vector3.zero, Vector3.up * 0.025f, 0.18f, 18);
            // Cabo horizontal característico projetando-se para o lado
            AddBoxMesh(verts, tris, new Vector3(0.25f, 0.10f, 0), new Vector3(0.24f, 0.025f, 0.035f));

            m.SetVertices(verts);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        // =========================================================================
        // CONSTRUÇÃO DO AMBIENTE (SALA DE AULA)
        // =========================================================================
        static GameObject BuildClassroomEnvironment(MaterialPalette mats)
        {
            GameObject room = new GameObject("Environment_Classroom");

            // Chão de assoalho escolar
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "Floor";
            floor.transform.parent = room.transform;
            floor.transform.position = new Vector3(0, -0.05f, 0);
            floor.transform.localScale = new Vector3(12f, 0.1f, 14f);
            floor.GetComponent<Renderer>().sharedMaterial = mats.Floor;

            // Parede do Fundo (onde fica o quadro-negro)
            var backWall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            backWall.name = "BackWall";
            backWall.transform.parent = room.transform;
            backWall.transform.position = new Vector3(0, 2.5f, 4.5f);
            backWall.transform.localScale = new Vector3(12f, 5.2f, 0.3f);
            backWall.GetComponent<Renderer>().sharedMaterial = mats.Wall;

            // Parede Esquerda (com janelas sugeridas)
            var leftWall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            leftWall.name = "LeftWall";
            leftWall.transform.parent = room.transform;
            leftWall.transform.position = new Vector3(-6f, 2.5f, 0);
            leftWall.transform.localScale = new Vector3(0.3f, 5.2f, 14f);
            leftWall.GetComponent<Renderer>().sharedMaterial = mats.Wall;

            // Quadro-Negro Gigante de Parede
            var board = GameObject.CreatePrimitive(PrimitiveType.Cube);
            board.name = "Chalkboard";
            board.transform.parent = room.transform;
            board.transform.position = new Vector3(0, 2.4f, 4.3f);
            board.transform.localScale = new Vector3(5.6f, 2.4f, 0.08f);
            board.GetComponent<Renderer>().sharedMaterial = mats.Chalkboard;

            // Fórmulas e anotações escritas em giz no quadro-negro
            CreateChalkText(board.transform, "SINUCA ESCOLAR: FÍSICA CLÁSSICA", new Vector3(0, 0.35f, -0.55f), 1.8f, mats.ChalkYellow);
            CreateChalkText(board.transform, "E = mc²   •   p = m·v", new Vector3(-0.25f, 0.10f, -0.55f), 1.5f, mats.ChalkWhite);
            CreateChalkText(board.transform, "Choque Elástico: θ₁ = θ₂", new Vector3(-0.25f, -0.15f, -0.55f), 1.3f, mats.ChalkWhite);
            CreateChalkText(board.transform, "Vetor Força: F = Δp / Δt", new Vector3(0.25f, -0.15f, -0.55f), 1.3f, mats.ChalkYellow);

            // Moldura do quadro-negro
            var frameTop = GameObject.CreatePrimitive(PrimitiveType.Cube);
            frameTop.name = "BoardFrameTop";
            frameTop.transform.parent = board.transform;
            frameTop.transform.localPosition = new Vector3(0, 0.52f, 0);
            frameTop.transform.localScale = new Vector3(1.02f, 0.04f, 1.4f);
            frameTop.GetComponent<Renderer>().sharedMaterial = mats.DeskWood;

            var frameBottom = GameObject.CreatePrimitive(PrimitiveType.Cube);
            frameBottom.name = "BoardChalkTray";
            frameBottom.transform.parent = board.transform;
            frameBottom.transform.localPosition = new Vector3(0, -0.52f, 0.3f);
            frameBottom.transform.localScale = new Vector3(1.02f, 0.06f, 3.5f); // Calha de giz
            frameBottom.GetComponent<Renderer>().sharedMaterial = mats.DeskWood;

            // Apagador de madeira e gizes na calha
            var eraser = GameObject.CreatePrimitive(PrimitiveType.Cube);
            eraser.name = "ChalkEraser";
            eraser.transform.parent = frameBottom.transform;
            eraser.transform.localPosition = new Vector3(0.35f, 0.45f, 0);
            eraser.transform.localScale = new Vector3(0.12f, 0.04f, 0.06f);
            eraser.GetComponent<Renderer>().sharedMaterial = mats.DeskWood;

            // Carteiras Escolares no fundo (para criar profundidade de sala de aula)
            for (int r = 0; r < 2; r++)
            {
                for (int c = -2; c <= 2; c += 2)
                {
                    Vector3 bgPos = new Vector3(c * 1.8f, 0, 2.2f + r * 1.5f);
                    CreateBackgroundDesk(room.transform, bgPos, mats);
                }
            }

            // Armário Escolar na lateral
            var locker = GameObject.CreatePrimitive(PrimitiveType.Cube);
            locker.name = "LockerCabinet";
            locker.transform.parent = room.transform;
            locker.transform.position = new Vector3(-5.2f, 1.4f, 3.2f);
            locker.transform.localScale = new Vector3(1.1f, 2.8f, 1.8f);
            locker.GetComponent<Renderer>().sharedMaterial = mats.MetalFrame;

            return room;
        }

        /// <summary>Escreve texto em giz (TextMeshPro 3D) na frente do quadro-negro, compensando a escala não uniforme do pai.</summary>
        static void CreateChalkText(Transform parent, string text, Vector3 localPos, float fontSize, Material chalkMat)
        {
            var go = new GameObject("ChalkText");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;

            // O quadro tem escala não uniforme: compensa para o texto não ficar distorcido
            Vector3 ps = parent.lossyScale;
            go.transform.localScale = new Vector3(1f / ps.x, 1f / ps.y, 1f / ps.z);

            var tmp = go.AddComponent<TextMeshPro>();
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.color = chalkMat != null ? chalkMat.color : Color.white;
            tmp.rectTransform.sizeDelta = new Vector2(10f, 1f);
        }

        static void CreateBackgroundDesk(Transform parent, Vector3 pos, MaterialPalette mats)
        {
            var desk = new GameObject("BackgroundDesk");
            desk.transform.parent = parent;
            desk.transform.position = pos;

            var top = GameObject.CreatePrimitive(PrimitiveType.Cube);
            top.transform.parent = desk.transform;
            top.transform.localPosition = new Vector3(0, 0.72f, 0);
            top.transform.localScale = new Vector3(0.9f, 0.04f, 0.6f);
            top.GetComponent<Renderer>().sharedMaterial = mats.DeskWood;

            var chair = GameObject.CreatePrimitive(PrimitiveType.Cube);
            chair.transform.parent = desk.transform;
            chair.transform.localPosition = new Vector3(0, 0.45f, -0.45f);
            chair.transform.localScale = new Vector3(0.45f, 0.04f, 0.42f);
            chair.GetComponent<Renderer>().sharedMaterial = mats.DeskWood;

            var chairBack = GameObject.CreatePrimitive(PrimitiveType.Cube);
            chairBack.transform.parent = desk.transform;
            chairBack.transform.localPosition = new Vector3(0, 0.78f, -0.65f);
            chairBack.transform.localScale = new Vector3(0.42f, 0.35f, 0.03f);
            chairBack.GetComponent<Renderer>().sharedMaterial = mats.DeskWood;
        }

        // =========================================================================
        // A MESA DE SINUCA: CARTEIRA ESCOLAR COM TÊNIS COMO CAÇAPAS
        // =========================================================================
        static GameObject BuildSchoolDeskTable(MaterialPalette mats, MeshPalette meshes, out List<ShoePocket> shoePockets, out Transform cueSpawn)
        {
            shoePockets = new List<ShoePocket>();
            GameObject desk = new GameObject("SchoolDeskTable");
            desk.transform.position = new Vector3(0, 0, 0);

            // Tampo de Madeira da Carteira Escolar
            var tableTop = GameObject.CreatePrimitive(PrimitiveType.Cube);
            tableTop.name = "DeskWoodTop";
            tableTop.transform.parent = desk.transform;
            tableTop.transform.localPosition = new Vector3(0, TableHeight - 0.035f, 0);
            tableTop.transform.localScale = new Vector3(TableWidth + 0.14f, 0.06f, TableLength + 0.14f);
            tableTop.GetComponent<Renderer>().sharedMaterial = mats.DeskWood;

            // Superfície de jogo verde (feltro escolar recortado no tampo)
            var felt = GameObject.CreatePrimitive(PrimitiveType.Cube);
            felt.name = "DeskPlayingFelt";
            felt.transform.parent = desk.transform;
            felt.transform.localPosition = new Vector3(0, TableHeight, 0);
            felt.transform.localScale = new Vector3(TableWidth, 0.02f, TableLength);
            felt.GetComponent<Renderer>().sharedMaterial = mats.DeskFelt;

            // Material Físico da mesa de feltro para atrito realista
            var feltPhysMat = new PhysicsMaterial("ClassroomFeltPhysMat")
            {
                dynamicFriction = 0.35f,
                staticFriction = 0.40f,
                bounciness = 0.55f,
                frictionCombine = PhysicsMaterialCombine.Average,
                bounceCombine = PhysicsMaterialCombine.Average
            };
            felt.GetComponent<BoxCollider>().material = feltPhysMat;

            // Tabela/Bordas de proteção (cushions) ao redor da carteira
            var cushionPhysMat = new PhysicsMaterial("ClassroomCushionPhysMat")
            {
                dynamicFriction = 0.1f,
                staticFriction = 0.1f,
                bounciness = 0.85f,
                frictionCombine = PhysicsMaterialCombine.Minimum,
                bounceCombine = PhysicsMaterialCombine.Maximum
            };

            BuildDeskRails(desk.transform, mats, cushionPhysMat);

            // Estrutura tubular metálica de carteira escolar
            BuildDeskMetalFrame(desk.transform, mats);

            // 6 Tênis Escolares funcionando como Caçapas
            shoePockets = BuildShoePockets(desk.transform, mats, meshes);

            // Ponto de spawn da bola branca
            GameObject cueSpawnObj = new GameObject("CueBallSpawnPoint");
            cueSpawnObj.transform.parent = desk.transform;
            cueSpawnObj.transform.position = new Vector3(0, TableHeight + 0.045f, -TableLength * 0.32f);
            cueSpawn = cueSpawnObj.transform;

            return desk;
        }

        static void BuildDeskRails(Transform desk, MaterialPalette mats, PhysicsMaterial cushionPhysMat)
        {
            float halfW = TableWidth * 0.5f;
            float halfL = TableLength * 0.5f;
            float sideSegmentL = (TableLength - 0.28f) * 0.5f;

            // Bordas Superiores e Inferiores
            CreateRail(desk, new Vector3(0, TableHeight + RailHeight * 0.5f, halfL + RailWidth * 0.5f),
                new Vector3(TableWidth - 0.18f, RailHeight, RailWidth), mats, cushionPhysMat);
            CreateRail(desk, new Vector3(0, TableHeight + RailHeight * 0.5f, -halfL - RailWidth * 0.5f),
                new Vector3(TableWidth - 0.18f, RailHeight, RailWidth), mats, cushionPhysMat);

            // Bordas Laterais (divididas para deixar espaço para as caçapas centrais)
            float sideCenterZ = sideSegmentL * 0.5f + 0.08f;
            CreateRail(desk, new Vector3(halfW + RailWidth * 0.5f, TableHeight + RailHeight * 0.5f, sideCenterZ),
                new Vector3(RailWidth, RailHeight, sideSegmentL - 0.08f), mats, cushionPhysMat);
            CreateRail(desk, new Vector3(halfW + RailWidth * 0.5f, TableHeight + RailHeight * 0.5f, -sideCenterZ),
                new Vector3(RailWidth, RailHeight, sideSegmentL - 0.08f), mats, cushionPhysMat);

            CreateRail(desk, new Vector3(-halfW - RailWidth * 0.5f, TableHeight + RailHeight * 0.5f, sideCenterZ),
                new Vector3(RailWidth, RailHeight, sideSegmentL - 0.08f), mats, cushionPhysMat);
            CreateRail(desk, new Vector3(-halfW - RailWidth * 0.5f, TableHeight + RailHeight * 0.5f, -sideCenterZ),
                new Vector3(RailWidth, RailHeight, sideSegmentL - 0.08f), mats, cushionPhysMat);
        }

        static void CreateRail(Transform parent, Vector3 pos, Vector3 size, MaterialPalette mats, PhysicsMaterial physMat)
        {
            var rail = GameObject.CreatePrimitive(PrimitiveType.Cube);
            rail.name = "DeskRail";
            rail.transform.parent = parent;
            rail.transform.localPosition = pos;
            rail.transform.localScale = size;
            rail.GetComponent<Renderer>().sharedMaterial = mats.DeskWood;
            rail.GetComponent<BoxCollider>().material = physMat;
        }

        static void BuildDeskMetalFrame(Transform parent, MaterialPalette mats)
        {
            // 4 Pernas de ferro tubular com pés de borracha escolar
            float px = TableWidth * 0.44f;
            float pz = TableLength * 0.44f;
            float legHeight = TableHeight - 0.06f;

            CreateTubeLeg(parent, new Vector3(-px, legHeight * 0.5f, -pz), legHeight, mats);
            CreateTubeLeg(parent, new Vector3(px, legHeight * 0.5f, -pz), legHeight, mats);
            CreateTubeLeg(parent, new Vector3(-px, legHeight * 0.5f, pz), legHeight, mats);
            CreateTubeLeg(parent, new Vector3(px, legHeight * 0.5f, pz), legHeight, mats);

            // Grade/cesto porta-livros inferior típico de carteira escolar
            var rack = GameObject.CreatePrimitive(PrimitiveType.Cube);
            rack.name = "BookRackUnderDesk";
            rack.transform.parent = parent;
            rack.transform.localPosition = new Vector3(0, TableHeight * 0.45f, 0);
            rack.transform.localScale = new Vector3(TableWidth * 0.75f, 0.03f, TableLength * 0.75f);
            rack.GetComponent<Renderer>().sharedMaterial = mats.MetalFrame;

            // Livros escolares descansando no cesto inferior
            for (int i = 0; i < 3; i++)
            {
                var book = GameObject.CreatePrimitive(PrimitiveType.Cube);
                book.name = "SchoolBook_" + i;
                book.transform.parent = rack.transform;
                book.transform.localPosition = new Vector3(-0.2f + i * 0.22f, 0.04f, 0.1f * (i - 1));
                book.transform.localScale = new Vector3(0.22f, 0.05f, 0.28f);
                book.GetComponent<Renderer>().sharedMaterial = mats.SneakerCanvas;
            }
        }

        static void CreateTubeLeg(Transform parent, Vector3 pos, float height, MaterialPalette mats)
        {
            var leg = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            leg.name = "DeskLeg";
            leg.transform.parent = parent;
            leg.transform.localPosition = pos;
            leg.transform.localScale = new Vector3(0.045f, height * 0.5f, 0.045f);
            leg.GetComponent<Renderer>().sharedMaterial = mats.MetalFrame;
        }

        static List<ShoePocket> BuildShoePockets(Transform desk, MaterialPalette mats, MeshPalette meshes)
        {
            var list = new List<ShoePocket>();
            float hw = TableWidth * 0.5f;
            float hl = TableLength * 0.5f;

            // Posições das 6 caçapas
            Vector3[] pocketPositions =
            {
                new Vector3(-hw - 0.04f, TableHeight, -hl - 0.04f), // Canto inferior esquerdo
                new Vector3(hw + 0.04f, TableHeight, -hl - 0.04f),  // Canto inferior direito
                new Vector3(-hw - 0.07f, TableHeight, 0f),          // Meio esquerdo
                new Vector3(hw + 0.07f, TableHeight, 0f),           // Meio direito
                new Vector3(-hw - 0.04f, TableHeight, hl + 0.04f),  // Canto superior esquerdo
                new Vector3(hw + 0.04f, TableHeight, hl + 0.04f)   // Canto superior direito
            };

            float[] rotationsY = { 45f, -45f, 90f, -90f, 135f, -135f };

            for (int i = 0; i < pocketPositions.Length; i++)
            {
                var shoe = new GameObject("SneakerPocket_" + (i + 1));
                shoe.transform.parent = desk;
                shoe.transform.position = pocketPositions[i];
                shoe.transform.rotation = Quaternion.Euler(0, rotationsY[i], 0);

                // Modelo do tênis
                var mf = shoe.AddComponent<MeshFilter>();
                mf.sharedMesh = meshes.SneakerMesh;
                var mr = shoe.AddComponent<MeshRenderer>();
                mr.sharedMaterial = mats.SneakerCanvas;

                // Ponto de queda interna
                var drop = new GameObject("DropPoint");
                drop.transform.parent = shoe.transform;
                drop.transform.localPosition = new Vector3(0, -0.06f, 0);

                // Trigger para detectar a bolinha de papel
                var col = shoe.AddComponent<SphereCollider>();
                col.isTrigger = true;
                col.radius = 0.075f;
                col.center = new Vector3(0, 0.04f, 0);

                var pocket = shoe.AddComponent<ShoePocket>();
                pocket.pocketDropPoint = drop.transform;
                list.Add(pocket);
            }

            return list;
        }

        // =========================================================================
        // AS BOLINHAS DE PAPEL AMASSADO (EXATAMENTE 3)
        // =========================================================================
        static GameObject BuildPaperBalls(MaterialPalette mats, MeshPalette meshes, Transform desk, Transform cueSpawn,
            out PaperBall cueBall, out PaperBall target1, out PaperBall target2)
        {
            GameObject root = new GameObject("PaperBalls");
            root.transform.parent = desk;

            float ballR = 0.038f;
            float ballY = TableHeight + ballR;

            // 1. Bolinha de Papel Branca (Cue Ball)
            var cueObj = new GameObject("PaperBall_WhiteCue");
            cueObj.transform.parent = root.transform;
            cueObj.transform.position = cueSpawn.position;
            cueObj.transform.localScale = Vector3.one * (ballR * 2f);

            var mf0 = cueObj.AddComponent<MeshFilter>();
            mf0.sharedMesh = meshes.PaperBallMesh;
            var mr0 = cueObj.AddComponent<MeshRenderer>();
            mr0.sharedMaterial = mats.PaperWhite;

            var col0 = cueObj.AddComponent<SphereCollider>();
            col0.radius = 0.5f;
            cueBall = cueObj.AddComponent<PaperBall>();
            cueBall.ballType = PaperBallType.CueBall;
            cueBall.radius = ballR;

            // 2. Bolinha de Papel Alvo 1 (Caderno com pautas azuis)
            var t1Obj = new GameObject("PaperBall_TargetLined");
            t1Obj.transform.parent = root.transform;
            t1Obj.transform.position = new Vector3(-0.16f, ballY, TableLength * 0.22f);
            t1Obj.transform.localScale = Vector3.one * (ballR * 2f);

            var mf1 = t1Obj.AddComponent<MeshFilter>();
            mf1.sharedMesh = meshes.PaperBallMesh;
            var mr1 = t1Obj.AddComponent<MeshRenderer>();
            mr1.sharedMaterial = mats.PaperLined;

            var col1 = t1Obj.AddComponent<SphereCollider>();
            col1.radius = 0.5f;
            target1 = t1Obj.AddComponent<PaperBall>();
            target1.ballType = PaperBallType.TargetOne;
            target1.radius = ballR;

            // 3. Bolinha de Papel Alvo 2 (Caderno quadriculado / amarelado)
            var t2Obj = new GameObject("PaperBall_TargetGrid");
            t2Obj.transform.parent = root.transform;
            t2Obj.transform.position = new Vector3(0.16f, ballY, TableLength * 0.22f);
            t2Obj.transform.localScale = Vector3.one * (ballR * 2f);

            var mf2 = t2Obj.AddComponent<MeshFilter>();
            mf2.sharedMesh = meshes.PaperBallMesh;
            var mr2 = t2Obj.AddComponent<MeshRenderer>();
            mr2.sharedMaterial = mats.PaperGrid;

            var col2 = t2Obj.AddComponent<SphereCollider>();
            col2.radius = 0.5f;
            target2 = t2Obj.AddComponent<PaperBall>();
            target2.ballType = PaperBallType.TargetTwo;
            target2.radius = ballR;

            return root;
        }

        // =========================================================================
        // TACO: LÁPIS ESCOLAR 3D
        // =========================================================================
        static GameObject BuildPencilCue(MaterialPalette mats, MeshPalette meshes, PaperBall cueBall, out PencilCueController cueCtrl)
        {
            GameObject cueRoot = new GameObject("PencilCueRoot");
            cueRoot.transform.position = cueBall.transform.position;

            GameObject pencilModel = new GameObject("PencilModel");
            pencilModel.transform.parent = cueRoot.transform;
            pencilModel.transform.localPosition = new Vector3(0, 0.015f, -0.08f);

            var mf = pencilModel.AddComponent<MeshFilter>();
            mf.sharedMesh = meshes.PencilMesh;
            var mr = pencilModel.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mats.PencilYellow;

            cueCtrl = cueRoot.AddComponent<PencilCueController>();
            cueCtrl.cueBall = cueBall;
            cueCtrl.pencilModel = pencilModel.transform;

            return cueRoot;
        }

        // =========================================================================
        // PERSONAGENS (MENINO MALUQUINHO E ALBERT EINSTEIN)
        // =========================================================================
        static GameObject BuildCharacters(MaterialPalette mats, MeshPalette meshes, Transform desk,
            out MaluquinhoCharacter maluquinho, out EinsteinProfessor einstein)
        {
            GameObject chars = new GameObject("Characters");

            // --- Menino Maluquinho ---
            GameObject malRoot = new GameObject("MeninoMaluquinho");
            malRoot.transform.parent = chars.transform;
            malRoot.transform.position = new Vector3(TableWidth * 0.62f, 0, -TableLength * 0.35f);
            malRoot.transform.rotation = Quaternion.Euler(0, -65f, 0);

            maluquinho = malRoot.AddComponent<MaluquinhoCharacter>();

            // Corpo/Camiseta amarela
            var torso = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            torso.name = "Torso";
            torso.transform.parent = malRoot.transform;
            torso.transform.localPosition = new Vector3(0, 0.70f, 0);
            torso.transform.localScale = new Vector3(0.24f, 0.28f, 0.18f);
            torso.GetComponent<Renderer>().sharedMaterial = mats.MaluquinhoYellow;

            // Bermuda azul
            var pants = GameObject.CreatePrimitive(PrimitiveType.Cube);
            pants.name = "Shorts";
            pants.transform.parent = malRoot.transform;
            pants.transform.localPosition = new Vector3(0, 0.44f, 0);
            pants.transform.localScale = new Vector3(0.22f, 0.22f, 0.18f);
            pants.GetComponent<Renderer>().sharedMaterial = mats.MaluquinhoBlue;

            // Pernas e sapatos
            var leftLeg = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            leftLeg.transform.parent = malRoot.transform;
            leftLeg.transform.localPosition = new Vector3(-0.06f, 0.22f, 0);
            leftLeg.transform.localScale = new Vector3(0.06f, 0.22f, 0.06f);
            leftLeg.GetComponent<Renderer>().sharedMaterial = mats.MaluquinhoSkin;

            var rightLeg = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            rightLeg.transform.parent = malRoot.transform;
            rightLeg.transform.localPosition = new Vector3(0.06f, 0.22f, 0);
            rightLeg.transform.localScale = new Vector3(0.06f, 0.22f, 0.06f);
            rightLeg.GetComponent<Renderer>().sharedMaterial = mats.MaluquinhoSkin;

            // Cabeça
            var head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            head.name = "Head";
            head.transform.parent = malRoot.transform;
            head.transform.localPosition = new Vector3(0, 1.08f, 0);
            head.transform.localScale = new Vector3(0.26f, 0.28f, 0.26f);
            head.GetComponent<Renderer>().sharedMaterial = mats.MaluquinhoSkin;
            maluquinho.head = head.transform;

            // Panela na Cabeça (Tradicional)
            var panela = new GameObject("PanelaDeAluminio");
            panela.transform.parent = head.transform;
            panela.transform.localPosition = new Vector3(0, 0.14f, 0.02f);
            panela.transform.localRotation = Quaternion.Euler(-10f, 25f, 5f);
            var panMf = panela.AddComponent<MeshFilter>();
            panMf.sharedMesh = meshes.PanelaMesh;
            var panMr = panela.AddComponent<MeshRenderer>();
            panMr.sharedMaterial = mats.PanelaAluminum;
            maluquinho.panela = panela.transform;

            // Braços
            var rightArm = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            rightArm.name = "RightArm";
            rightArm.transform.parent = malRoot.transform;
            rightArm.transform.localPosition = new Vector3(0.18f, 0.78f, 0.12f);
            rightArm.transform.localRotation = Quaternion.Euler(30f, -20f, 0);
            rightArm.transform.localScale = new Vector3(0.06f, 0.22f, 0.06f);
            rightArm.GetComponent<Renderer>().sharedMaterial = mats.MaluquinhoSkin;
            maluquinho.rightArm = rightArm.transform;

            var leftArm = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            leftArm.name = "LeftArm";
            leftArm.transform.parent = malRoot.transform;
            leftArm.transform.localPosition = new Vector3(-0.18f, 0.78f, 0.12f);
            leftArm.transform.localRotation = Quaternion.Euler(20f, 15f, 0);
            leftArm.transform.localScale = new Vector3(0.06f, 0.22f, 0.06f);
            leftArm.GetComponent<Renderer>().sharedMaterial = mats.MaluquinhoSkin;
            maluquinho.leftArm = leftArm.transform;

            maluquinho.bodyRoot = malRoot.transform;

            // --- Professor Albert Einstein ---
            GameObject einRoot = new GameObject("ProfessorEinstein");
            einRoot.transform.parent = chars.transform;
            einRoot.transform.position = new Vector3(-1.85f, 0, 3.1f);
            einRoot.transform.rotation = Quaternion.Euler(0, 140f, 0);

            einstein = einRoot.AddComponent<EinsteinProfessor>();

            // Corpo / Terno de professor
            var einTorso = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            einTorso.name = "SuitTorso";
            einTorso.transform.parent = einRoot.transform;
            einTorso.transform.localPosition = new Vector3(0, 0.95f, 0);
            einTorso.transform.localScale = new Vector3(0.32f, 0.42f, 0.26f);
            einTorso.GetComponent<Renderer>().sharedMaterial = mats.EinsteinSuit;

            // Calça
            var einPants = GameObject.CreatePrimitive(PrimitiveType.Cube);
            einPants.name = "SuitPants";
            einPants.transform.parent = einRoot.transform;
            einPants.transform.localPosition = new Vector3(0, 0.52f, 0);
            einPants.transform.localScale = new Vector3(0.28f, 0.45f, 0.22f);
            einPants.GetComponent<Renderer>().sharedMaterial = mats.EinsteinSuit;

            // Cabeça
            var einHead = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            einHead.name = "EinsteinHead";
            einHead.transform.parent = einRoot.transform;
            einHead.transform.localPosition = new Vector3(0, 1.48f, 0);
            einHead.transform.localScale = new Vector3(0.28f, 0.30f, 0.28f);
            einHead.GetComponent<Renderer>().sharedMaterial = mats.MaluquinhoSkin;
            einstein.head = einHead.transform;

            // Cabelos Brancos Arrepiados Icônicos (agrupamento estilizado)
            for (int i = 0; i < 5; i++)
            {
                var hair = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                hair.name = "WildHair_" + i;
                hair.transform.parent = einHead.transform;
                float angle = -60f + i * 30f;
                hair.transform.localPosition = Quaternion.Euler(0, angle, 0) * new Vector3(0, 0.16f, -0.06f);
                hair.transform.localScale = new Vector3(0.18f, 0.22f, 0.18f);
                hair.GetComponent<Renderer>().sharedMaterial = mats.EinsteinHair;
            }

            // Bigodão Branco Farto
            var mustache = GameObject.CreatePrimitive(PrimitiveType.Cube);
            mustache.name = "WhiteMustache";
            mustache.transform.parent = einHead.transform;
            mustache.transform.localPosition = new Vector3(0, -0.05f, 0.14f);
            mustache.transform.localScale = new Vector3(0.18f, 0.05f, 0.06f);
            mustache.GetComponent<Renderer>().sharedMaterial = mats.EinsteinHair;

            // Mão segurando a grande régua escolar de madeira
            var rulerHand = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            rulerHand.name = "RulerArm";
            rulerHand.transform.parent = einRoot.transform;
            rulerHand.transform.localPosition = new Vector3(0.24f, 1.05f, 0.16f);
            rulerHand.transform.localRotation = Quaternion.Euler(-35f, 0, 15f);
            rulerHand.transform.localScale = new Vector3(0.065f, 0.26f, 0.065f);
            rulerHand.GetComponent<Renderer>().sharedMaterial = mats.EinsteinSuit;
            einstein.rulerHand = rulerHand.transform;

            // Régua de madeira de 1 metro na mão
            var ruler = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ruler.name = "WoodenSchoolRuler";
            ruler.transform.parent = rulerHand.transform;
            ruler.transform.localPosition = new Vector3(0, 0.26f, 0.05f);
            ruler.transform.localScale = new Vector3(0.06f, 0.85f, 0.012f);
            ruler.GetComponent<Renderer>().sharedMaterial = mats.RulerWood;

            einstein.bodyRoot = einRoot.transform;

            return chars;
        }

        // =========================================================================
        // ILUMINAÇÃO CINEMATOGRÁFICA E CÂMERA EM PERSPECTIVA 3D
        // =========================================================================
        static Camera BuildCinematicLightingAndCamera()
        {
            // Luz Principal de Teto (Luminária Pendente Amarelada Quente e Aconchegante)
            var keyLightObj = new GameObject("KeyLight_ClassroomPendant");
            var keyLight = keyLightObj.AddComponent<Light>();
            keyLight.type = LightType.Spot;
            keyLight.range = 8.5f;
            keyLight.spotAngle = 68f;
            keyLight.color = new Color(1.0f, 0.84f, 0.60f); // Luz quente alaranjada
            keyLight.intensity = 2.8f;
            keyLight.shadows = LightShadows.Soft;
            keyLightObj.transform.position = new Vector3(0, 3.2f, 0);
            keyLightObj.transform.rotation = Quaternion.Euler(90f, 0, 0);

            // Luz Direcional de Preenchimento Suave
            var fillLightObj = new GameObject("FillLight_Ambient");
            var fillLight = fillLightObj.AddComponent<Light>();
            fillLight.type = LightType.Directional;
            fillLight.color = new Color(0.85f, 0.88f, 0.95f);
            fillLight.intensity = 0.55f;
            fillLightObj.transform.rotation = Quaternion.Euler(45f, -30f, 0);

            // Spot suave no quadro-negro e no Einstein
            var boardSpot = new GameObject("BlackboardSpot");
            var bLight = boardSpot.AddComponent<Light>();
            bLight.type = LightType.Spot;
            bLight.range = 7f;
            bLight.spotAngle = 75f;
            bLight.color = new Color(1.0f, 0.78f, 0.52f);
            bLight.intensity = 1.9f;
            boardSpot.transform.position = new Vector3(-1.8f, 3.0f, 1.8f);
            boardSpot.transform.rotation = Quaternion.Euler(40f, 35f, 0);

            // Câmera Principal em Perspectiva 3D
            var camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            var cam = camObj.AddComponent<Camera>();
            cam.fieldOfView = 50f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 50f;
            camObj.AddComponent<AudioListener>();

            // Posiciona em ângulo cinematográfico enquadrando a carteira, o Maluquinho e o Einstein
            camObj.transform.position = new Vector3(1.15f, 2.1f, -2.15f);
            camObj.transform.rotation = Quaternion.Euler(32f, -24f, 0);

            return cam;
        }

        // =========================================================================
        // INTERFACE ESCOLAR (CANVAS)
        // =========================================================================
        static ClassroomUI BuildClassroomCanvas(Camera cam)
        {
            var canvasObj = new GameObject("ClassroomHUD");
            var canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            canvasObj.AddComponent<GraphicRaycaster>();

            var ui = canvasObj.AddComponent<ClassroomUI>();

            // Painel Superior: Título Escolar & Bolinhas Restantes
            var topPanel = new GameObject("TopPanel");
            topPanel.transform.parent = canvasObj.transform;
            var topRt = topPanel.AddComponent<RectTransform>();
            topRt.anchorMin = new Vector2(0.5f, 1f);
            topRt.anchorMax = new Vector2(0.5f, 1f);
            topRt.pivot = new Vector2(0.5f, 1f);
            topRt.anchoredPosition = new Vector2(0, -25);
            topRt.sizeDelta = new Vector2(620, 90);

            var topBg = topPanel.AddComponent<Image>();
            topBg.color = new Color(0.12f, 0.18f, 0.15f, 0.88f); // Estilo moldura de lousa

            var titleTextObj = new GameObject("TitleText");
            titleTextObj.transform.parent = topPanel.transform;
            var titleRt = titleTextObj.AddComponent<RectTransform>();
            titleRt.anchorMin = Vector2.zero;
            titleRt.anchorMax = Vector2.one;
            titleRt.offsetMin = new Vector2(15, 45);
            titleRt.offsetMax = new Vector2(-15, -10);
            var titleTmp = titleTextObj.AddComponent<TextMeshProUGUI>();
            titleTmp.text = "SINUCA ESCOLAR 3D";
            titleTmp.fontSize = 26;
            titleTmp.fontStyle = FontStyles.Bold;
            titleTmp.alignment = TextAlignmentOptions.Center;
            titleTmp.color = new Color(1f, 0.88f, 0.25f);

            var remainTextObj = new GameObject("RemainingText");
            remainTextObj.transform.parent = topPanel.transform;
            var remainRt = remainTextObj.AddComponent<RectTransform>();
            remainRt.anchorMin = Vector2.zero;
            remainRt.anchorMax = Vector2.one;
            remainRt.offsetMin = new Vector2(15, 10);
            remainRt.offsetMax = new Vector2(-15, -45);
            var remainTmp = remainTextObj.AddComponent<TextMeshProUGUI>();
            remainTmp.text = "Bolinhas de Papel Restantes: 2 / 2";
            remainTmp.fontSize = 18;
            remainTmp.alignment = TextAlignmentOptions.Center;
            remainTmp.color = Color.white;
            ui.remainingBallsText = remainTmp;

            // Painel Inferior: Régua Escolar de Força
            var powerPanel = new GameObject("PowerMeter_Ruler");
            powerPanel.transform.parent = canvasObj.transform;
            var pRt = powerPanel.AddComponent<RectTransform>();
            pRt.anchorMin = new Vector2(0.5f, 0f);
            pRt.anchorMax = new Vector2(0.5f, 0f);
            pRt.pivot = new Vector2(0.5f, 0f);
            pRt.anchoredPosition = new Vector2(0, 35);
            pRt.sizeDelta = new Vector2(460, 48);

            var pBg = powerPanel.AddComponent<Image>();
            pBg.color = new Color(0.85f, 0.70f, 0.45f, 0.95f); // Madeira de régua
            ui.powerGroup = powerPanel.AddComponent<CanvasGroup>();

            // Preenchimento de Força
            var fillObj = new GameObject("PowerFill");
            fillObj.transform.parent = powerPanel.transform;
            var fillRt = fillObj.AddComponent<RectTransform>();
            fillRt.anchorMin = new Vector2(0, 0);
            fillRt.anchorMax = new Vector2(1, 1);
            fillRt.pivot = new Vector2(0, 0.5f);
            fillRt.offsetMin = new Vector2(6, 6);
            fillRt.offsetMax = new Vector2(-6, -6);
            var fillImg = fillObj.AddComponent<Image>();
            fillImg.color = new Color(0.95f, 0.25f, 0.15f, 0.85f);
            ui.powerBarFill = fillRt;

            var powerLabelObj = new GameObject("PowerLabel");
            powerLabelObj.transform.parent = powerPanel.transform;
            var plRt = powerLabelObj.AddComponent<RectTransform>();
            plRt.anchorMin = Vector2.zero;
            plRt.anchorMax = Vector2.one;
            var plTmp = powerLabelObj.AddComponent<TextMeshProUGUI>();
            plTmp.text = "FORÇA DA TACADA [SEGURE O MOUSE OU ESPAÇO]";
            plTmp.fontSize = 15;
            plTmp.fontStyle = FontStyles.Bold;
            plTmp.alignment = TextAlignmentOptions.Center;
            plTmp.color = new Color(0.2f, 0.12f, 0.05f);

            // Balão de Falas e Reações (Einstein / Maluquinho)
            var dialogueObj = new GameObject("DialogueBalloon");
            dialogueObj.transform.parent = canvasObj.transform;
            var dRt = dialogueObj.AddComponent<RectTransform>();
            dRt.anchorMin = new Vector2(0.5f, 0.78f);
            dRt.anchorMax = new Vector2(0.5f, 0.78f);
            dRt.sizeDelta = new Vector2(580, 65);
            var dBg = dialogueObj.AddComponent<Image>();
            dBg.color = new Color(1f, 1f, 0.95f, 0.96f); // Folha de caderno branca
            ui.dialogueGroup = dialogueObj.AddComponent<CanvasGroup>();

            var dTextObj = new GameObject("DialogueText");
            dTextObj.transform.parent = dialogueObj.transform;
            var dtRt = dTextObj.AddComponent<RectTransform>();
            dtRt.anchorMin = Vector2.zero;
            dtRt.anchorMax = Vector2.one;
            dtRt.offsetMin = new Vector2(20, 10);
            dtRt.offsetMax = new Vector2(-20, -10);
            var dtTmp = dTextObj.AddComponent<TextMeshProUGUI>();
            dtTmp.text = "Prof. Einstein: \"Mire com o Mouse e tente encaçapar as bolinhas nos tênis!\"";
            dtTmp.fontSize = 19;
            dtTmp.alignment = TextAlignmentOptions.Center;
            dtTmp.color = new Color(0.15f, 0.15f, 0.15f);
            ui.dialogueText = dtTmp;

            // Painel de Vitória (Conceito A+ / Nota 10)
            var winObj = new GameObject("WinPanel");
            winObj.transform.parent = canvasObj.transform;
            var winRt = winObj.AddComponent<RectTransform>();
            winRt.anchorMin = new Vector2(0.5f, 0.5f);
            winRt.anchorMax = new Vector2(0.5f, 0.5f);
            winRt.sizeDelta = new Vector2(520, 360);
            var winBg = winObj.AddComponent<Image>();
            winBg.color = new Color(0.10f, 0.15f, 0.12f, 0.96f);
            ui.winPanelGroup = winObj.AddComponent<CanvasGroup>();

            var winTitle = new GameObject("WinTitle");
            winTitle.transform.parent = winObj.transform;
            var wtRt = winTitle.AddComponent<RectTransform>();
            wtRt.anchorMin = new Vector2(0.5f, 1f);
            wtRt.anchorMax = new Vector2(0.5f, 1f);
            wtRt.anchoredPosition = new Vector2(0, -50);
            wtRt.sizeDelta = new Vector2(480, 60);
            var wtTmp = winTitle.AddComponent<TextMeshProUGUI>();
            wtTmp.text = "AULA CONCLUÍDA!";
            wtTmp.fontSize = 32;
            wtTmp.fontStyle = FontStyles.Bold;
            wtTmp.alignment = TextAlignmentOptions.Center;
            wtTmp.color = new Color(1f, 0.88f, 0.2f);

            var winSummary = new GameObject("WinSummary");
            winSummary.transform.parent = winObj.transform;
            var wsRt = winSummary.AddComponent<RectTransform>();
            wsRt.anchorMin = new Vector2(0.5f, 0.5f);
            wsRt.anchorMax = new Vector2(0.5f, 0.5f);
            wsRt.anchoredPosition = new Vector2(0, 10);
            wsRt.sizeDelta = new Vector2(460, 120);
            var wsTmp = winSummary.AddComponent<TextMeshProUGUI>();
            wsTmp.text = "Parabéns! Você encaçapou todas as bolinhas de papel!\n\nConceito: A+ (Gênio da Física!)";
            wsTmp.fontSize = 20;
            wsTmp.alignment = TextAlignmentOptions.Center;
            wsTmp.color = Color.white;
            ui.winSummaryText = wsTmp;

            // Botão Jogar Novamente
            var btnRestart = new GameObject("BtnRestart");
            btnRestart.transform.parent = winObj.transform;
            var brRt = btnRestart.AddComponent<RectTransform>();
            brRt.anchorMin = new Vector2(0.5f, 0f);
            brRt.anchorMax = new Vector2(0.5f, 0f);
            brRt.anchoredPosition = new Vector2(-110, 50);
            brRt.sizeDelta = new Vector2(190, 50);
            var brBg = btnRestart.AddComponent<Image>();
            brBg.color = new Color(0.18f, 0.65f, 0.32f);
            ui.restartButton = btnRestart.AddComponent<Button>();

            var brText = new GameObject("Text");
            brText.transform.parent = btnRestart.transform;
            var brtRt = brText.AddComponent<RectTransform>();
            brtRt.anchorMin = Vector2.zero; brtRt.anchorMax = Vector2.one;
            var brtTmp = brText.AddComponent<TextMeshProUGUI>();
            brtTmp.text = "JOGAR DE NOVO";
            brtTmp.fontSize = 17;
            brtTmp.alignment = TextAlignmentOptions.Center;
            brtTmp.color = Color.white;

            // Botão Menu Principal
            var btnMenu = new GameObject("BtnMenu");
            btnMenu.transform.parent = winObj.transform;
            var bmRt = btnMenu.AddComponent<RectTransform>();
            bmRt.anchorMin = new Vector2(0.5f, 0f);
            bmRt.anchorMax = new Vector2(0.5f, 0f);
            bmRt.anchoredPosition = new Vector2(110, 50);
            bmRt.sizeDelta = new Vector2(190, 50);
            var bmBg = btnMenu.AddComponent<Image>();
            bmBg.color = new Color(0.75f, 0.25f, 0.22f);
            ui.menuButton = btnMenu.AddComponent<Button>();

            var bmText = new GameObject("Text");
            bmText.transform.parent = btnMenu.transform;
            var bmtRt = bmText.AddComponent<RectTransform>();
            bmtRt.anchorMin = Vector2.zero; bmtRt.anchorMax = Vector2.one;
            var bmtTmp = bmText.AddComponent<TextMeshProUGUI>();
            bmtTmp.text = "MENU PRINCIPAL";
            bmtTmp.fontSize = 17;
            bmtTmp.alignment = TextAlignmentOptions.Center;
            bmtTmp.color = Color.white;

            return ui;
        }

        static void AddSceneToBuildSettings(string scenePath)
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            foreach (var s in scenes)
            {
                if (s.path == scenePath) return; // Já está cadastrada
            }
            scenes.Add(new EditorBuildSettingsScene(scenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        // =========================================================================
        // UTILITÁRIOS GEOMÉTRICOS PARA GERAÇÃO PROCEDURAL
        // =========================================================================
        static void AddBoxMesh(List<Vector3> verts, List<int> tris, Vector3 center, Vector3 size)
        {
            int baseIdx = verts.Count;
            Vector3 h = size * 0.5f;

            // 8 vértices
            Vector3[] p =
            {
                center + new Vector3(-h.x, -h.y, -h.z), center + new Vector3(h.x, -h.y, -h.z),
                center + new Vector3(h.x, -h.y, h.z), center + new Vector3(-h.x, -h.y, h.z),
                center + new Vector3(-h.x, h.y, -h.z), center + new Vector3(h.x, h.y, -h.z),
                center + new Vector3(h.x, h.y, h.z), center + new Vector3(-h.x, h.y, h.z)
            };

            int[] t =
            {
                // Bottom
                0, 1, 2, 0, 2, 3,
                // Top
                4, 6, 5, 4, 7, 6,
                // Front
                0, 5, 1, 0, 4, 5,
                // Back
                3, 2, 6, 3, 6, 7,
                // Left
                0, 3, 7, 0, 7, 4,
                // Right
                1, 5, 6, 1, 6, 2
            };

            verts.AddRange(p);
            for (int i = 0; i < t.Length; i++) tris.Add(baseIdx + t[i]);
        }

        static void AddCylinderMesh(List<Vector3> verts, List<int> tris, Vector3 start, Vector3 end, float radius, int segs)
        {
            int baseIdx = verts.Count;
            Vector3 dir = (end - start).normalized;
            Vector3 up = Mathf.Abs(dir.y) > 0.9f ? Vector3.forward : Vector3.up;
            Vector3 side = Vector3.Cross(dir, up).normalized;
            Vector3 ortho = Vector3.Cross(dir, side).normalized;

            for (int i = 0; i < segs; i++)
            {
                float a = (float)i / segs * Mathf.PI * 2f;
                Vector3 offset = (side * Mathf.Cos(a) + ortho * Mathf.Sin(a)) * radius;
                verts.Add(start + offset);
                verts.Add(end + offset);
            }

            for (int i = 0; i < segs; i++)
            {
                int next = (i + 1) % segs;
                int b0 = baseIdx + i * 2;
                int t0 = baseIdx + i * 2 + 1;
                int b1 = baseIdx + next * 2;
                int t1 = baseIdx + next * 2 + 1;

                tris.Add(b0); tris.Add(t0); tris.Add(b1);
                tris.Add(b1); tris.Add(t0); tris.Add(t1);
            }
        }

        static void AddConeMesh(List<Vector3> verts, List<int> tris, Vector3 baseCenter, Vector3 tip, float radius, int segs)
        {
            int baseIdx = verts.Count;
            Vector3 dir = (tip - baseCenter).normalized;
            Vector3 up = Mathf.Abs(dir.y) > 0.9f ? Vector3.forward : Vector3.up;
            Vector3 side = Vector3.Cross(dir, up).normalized;
            Vector3 ortho = Vector3.Cross(dir, side).normalized;

            verts.Add(tip); // 0 = ponta

            for (int i = 0; i < segs; i++)
            {
                float a = (float)i / segs * Mathf.PI * 2f;
                Vector3 offset = (side * Mathf.Cos(a) + ortho * Mathf.Sin(a)) * radius;
                verts.Add(baseCenter + offset);
            }

            for (int i = 0; i < segs; i++)
            {
                int next = (i + 1) % segs;
                tris.Add(baseIdx);
                tris.Add(baseIdx + 1 + i);
                tris.Add(baseIdx + 1 + next);
            }
        }
    }
}
#endif
