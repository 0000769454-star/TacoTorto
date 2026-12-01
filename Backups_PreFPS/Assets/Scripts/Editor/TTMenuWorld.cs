#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using TacoTorto.Menu;

namespace TacoTorto.EditorTools
{
    public static partial class TTMenuBuilder
    {
        // limites do salão
        const float RoomMinX = -5.5f, RoomMaxX = 5.0f, RoomMinZ = -5.2f, RoomMaxZ = 3.6f, RoomH = 3.3f;

        static void BuildWorld()
        {
            var world = Group("Salao", null, Vector3.zero);
            BuildEnvironment();
            BuildRoom(world);
            BuildTable(world);
            BuildBalls(world);
            BuildCues(world);
            BuildLamps(world);
            BuildDecor(world);
            BuildLighting(world);
            BuildCamera();
            BuildVolume();
        }

        // ------------------------------------------------------------------ ambiente

        static void BuildEnvironment()
        {
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.20f, 0.17f, 0.14f);
            RenderSettings.ambientEquatorColor = new Color(0.14f, 0.11f, 0.085f);
            RenderSettings.ambientGroundColor = new Color(0.06f, 0.045f, 0.035f);
            RenderSettings.reflectionIntensity = 0.6f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.035f;
            RenderSettings.fogColor = new Color(0.07f, 0.055f, 0.04f);
        }

        // ------------------------------------------------------------------ sala

        static void BuildRoom(Transform world)
        {
            var room = Group("Sala", world, Vector3.zero);
            float w = RoomMaxX - RoomMinX, d = RoomMaxZ - RoomMinZ;
            float cx = (RoomMinX + RoomMaxX) * 0.5f, cz = (RoomMinZ + RoomMaxZ) * 0.5f;

            Prim(PrimitiveType.Cube, "Piso", room, new Vector3(cx, -0.05f, cz), new Vector3(w, 0.1f, d), M("floor"));
            Prim(PrimitiveType.Cube, "Teto", room, new Vector3(cx, RoomH + 0.05f, cz), new Vector3(w, 0.1f, d), M("ceiling"));
            Prim(PrimitiveType.Cube, "Tapete", room, new Vector3(0f, 0.006f, 0f), new Vector3(4.8f, 0.012f, 3.3f), M("rug"), isStatic: true, castShadow: false);

            // paredes: papel de parede em cima, lambril de madeira embaixo
            Wall(room, "Fundo", new Vector3(cx, 0f, RoomMaxZ + 0.05f), w, 0f);
            Wall(room, "Direita", new Vector3(RoomMaxX + 0.05f, 0f, cz), d, 90f);
            Wall(room, "Esquerda", new Vector3(RoomMinX - 0.05f, 0f, cz), d, 90f);
            Wall(room, "Frente", new Vector3(cx, 0f, RoomMinZ - 0.05f), w, 0f);
        }

        static void Wall(Transform parent, string name, Vector3 basePos, float length, float yaw)
        {
            var g = Group("Parede_" + name, parent, basePos, new Vector3(0f, yaw, 0f));
            const float wain = 1.1f;
            Prim(PrimitiveType.Cube, "Papel", g, new Vector3(0f, wain + (RoomH - wain) * 0.5f, 0f), new Vector3(length, RoomH - wain, 0.1f), M("wallpaper"));
            Prim(PrimitiveType.Cube, "Lambril", g, new Vector3(0f, wain * 0.5f, -0.012f), new Vector3(length, wain, 0.1f), M("wood_wall"));
            // moldura do lambril, rodapé e sanca
            Prim(PrimitiveType.Cube, "Moldura", g, new Vector3(0f, wain, -0.05f), new Vector3(length, 0.07f, 0.06f), M("wall_trim"));
            Prim(PrimitiveType.Cube, "Rodape", g, new Vector3(0f, 0.09f, -0.045f), new Vector3(length, 0.18f, 0.06f), M("wall_trim"));
            Prim(PrimitiveType.Cube, "Sanca", g, new Vector3(0f, RoomH - 0.07f, -0.045f), new Vector3(length, 0.14f, 0.07f), M("wall_trim"));
            // pilastras do lambril
            int n = Mathf.RoundToInt(length / 0.9f);
            for (int i = 1; i < n; i++)
            {
                float x = -length * 0.5f + i * (length / n);
                Prim(PrimitiveType.Cube, "Filete", g, new Vector3(x, wain * 0.5f, -0.06f), new Vector3(0.04f, wain - 0.2f, 0.03f), M("wall_trim"));
            }
        }

        // ------------------------------------------------------------------ mesa

        static void BuildTable(Transform world)
        {
            var t = Group("Mesa", world, Vector3.zero);
            var wood = M("wood_table");
            var gold = M("gold");

            // base e feltro
            Prim(PrimitiveType.Cube, "Avental", t, new Vector3(0f, 0.66f, 0f), new Vector3(2.86f, 0.16f, 1.56f), wood);
            Prim(PrimitiveType.Cube, "Ardosia", t, new Vector3(0f, 0.78f, 0f), new Vector3(2.7f, 0.04f, 1.42f), M("cue_dark"));
            Prim(PrimitiveType.Cube, "Feltro", t, new Vector3(0f, TableTop - 0.01f, 0f), new Vector3(2.66f, 0.02f, 1.39f), M("felt"), castShadow: false);

            // tabelas de madeira
            Prim(PrimitiveType.Cube, "Tabela_Norte", t, new Vector3(0f, 0.81f, 0.76f), new Vector3(2.93f, 0.14f, 0.14f), wood);
            Prim(PrimitiveType.Cube, "Tabela_Sul", t, new Vector3(0f, 0.81f, -0.76f), new Vector3(2.93f, 0.14f, 0.14f), wood);
            Prim(PrimitiveType.Cube, "Tabela_Leste", t, new Vector3(1.395f, 0.81f, 0f), new Vector3(0.14f, 0.14f, 1.38f), wood);
            Prim(PrimitiveType.Cube, "Tabela_Oeste", t, new Vector3(-1.395f, 0.81f, 0f), new Vector3(0.14f, 0.14f, 1.38f), wood);
            // friso dourado na borda externa
            Prim(PrimitiveType.Cube, "Friso_N", t, new Vector3(0f, 0.8795f, 0.76f), new Vector3(2.93f, 0.003f, 0.012f), gold, castShadow: false);
            Prim(PrimitiveType.Cube, "Friso_S", t, new Vector3(0f, 0.8795f, -0.76f), new Vector3(2.93f, 0.003f, 0.012f), gold, castShadow: false);

            // almofadas (cunhas de borracha forradas)
            var profile = new[] { new Vector2(0f, 0.800f), new Vector2(0f, 0.836f), new Vector2(0.055f, 0.874f), new Vector2(0.055f, 0.800f) };
            var longMesh = SaveMesh(Prism("CushionLong", profile, 1.105f), "CushionLong");
            var shortMesh = SaveMesh(Prism("CushionShort", profile, 1.16f), "CushionShort");
            var cm = new[] { M("cushion") };
            foreach (float sx in new[] { -1f, 1f })
            {
                MeshObj("Almofada_N", t, longMesh, cm, new Vector3(sx * 0.63f, 0f, 0.635f), Vector3.zero, Vector3.one);
                MeshObj("Almofada_S", t, longMesh, cm, new Vector3(sx * 0.63f, 0f, -0.635f), new Vector3(0f, 180f, 0f), Vector3.one);
            }
            MeshObj("Almofada_L", t, shortMesh, cm, new Vector3(1.27f, 0f, 0f), new Vector3(0f, 90f, 0f), Vector3.one);
            MeshObj("Almofada_O", t, shortMesh, cm, new Vector3(-1.27f, 0f, 0f), new Vector3(0f, -90f, 0f), Vector3.one);

            // caçapas
            var ring = AssetDatabase.LoadAssetAtPath<Mesh>(ModelDir + "PocketRing.asset");
            var pockets = new List<Vector3>();
            foreach (float sx in new[] { -1f, 1f })
                foreach (float sz in new[] { -1f, 1f })
                    pockets.Add(new Vector3(sx * 1.335f, 0f, sz * 0.70f));
            pockets.Add(new Vector3(0f, 0f, 0.765f));
            pockets.Add(new Vector3(0f, 0f, -0.765f));
            foreach (var p in pockets)
            {
                Prim(PrimitiveType.Cylinder, "Cacapa_Boca", t, new Vector3(p.x, 0.8815f, p.z), new Vector3(0.165f, 0.0015f, 0.165f), M("pocket"), castShadow: false);
                if (ring != null) MeshObj("Cacapa_Aro", t, ring, new[] { gold }, new Vector3(p.x, 0.8845f, p.z), Vector3.zero, new Vector3(1f, 0.55f, 1f));
            }
            foreach (var p in new[] { new Vector3(1.27f, 0f, 0.635f), new Vector3(-1.27f, 0f, 0.635f), new Vector3(1.27f, 0f, -0.635f), new Vector3(-1.27f, 0f, -0.635f), new Vector3(0f, 0f, 0.635f), new Vector3(0f, 0f, -0.635f) })
                Prim(PrimitiveType.Cylinder, "Cacapa_Fundo", t, new Vector3(p.x, TableTop + 0.0015f, p.z), new Vector3(0.14f, 0.001f, 0.14f), M("pocket"), castShadow: false);

            // diamantes
            foreach (float x in new[] { -0.9525f, -0.635f, -0.3175f, 0.3175f, 0.635f, 0.9525f })
            {
                Prim(PrimitiveType.Cube, "Diamante", t, new Vector3(x, 0.8805f, 0.76f), new Vector3(0.026f, 0.004f, 0.026f), M("pearl"), new Vector3(0f, 45f, 0f), castShadow: false);
                Prim(PrimitiveType.Cube, "Diamante", t, new Vector3(x, 0.8805f, -0.76f), new Vector3(0.026f, 0.004f, 0.026f), M("pearl"), new Vector3(0f, 45f, 0f), castShadow: false);
            }
            foreach (float z in new[] { -0.4f, 0f, 0.4f })
            {
                Prim(PrimitiveType.Cube, "Diamante", t, new Vector3(1.395f, 0.8805f, z), new Vector3(0.026f, 0.004f, 0.026f), M("pearl"), new Vector3(0f, 45f, 0f), castShadow: false);
                Prim(PrimitiveType.Cube, "Diamante", t, new Vector3(-1.395f, 0.8805f, z), new Vector3(0.026f, 0.004f, 0.026f), M("pearl"), new Vector3(0f, 45f, 0f), castShadow: false);
            }

            // pernas torneadas
            var leg = AssetDatabase.LoadAssetAtPath<Mesh>(ModelDir + "TableLeg.asset");
            if (leg != null)
                foreach (float sx in new[] { -1f, 1f })
                    foreach (float sz in new[] { -1f, 1f })
                        MeshObj("Perna", t, leg, new[] { wood }, new Vector3(sx * 1.28f, 0f, sz * 0.62f), Vector3.zero, Vector3.one);

            // giz esquecido na tabela
            Prim(PrimitiveType.Cube, "Giz", t, new Vector3(0.52f, 0.895f, -0.77f), new Vector3(0.034f, 0.026f, 0.034f), M("cue_tip"), new Vector3(0f, 22f, 0f));
        }

        // ------------------------------------------------------------------ bolas

        static void BuildBalls(Transform world)
        {
            ballRoot = Group("Bolas", world, new Vector3(0f, TableTop, 0f));
            var sphere = EnsureBallMesh(); // malha própria (diâmetro 1): a Sphere.fbx embutida tem diâmetro 2
            float diameter = BallR * 2f;
            float d = diameter + 0.0012f;

            var rows = new[] { new[] { 1 }, new[] { 9, 2 }, new[] { 10, 8, 3 }, new[] { 11, 4, 14, 5 }, new[] { 6, 13, 15, 7, 12 } };
            var rng = new System.Random(8);

            // bola branca
            AddBall(sphere, 0, new Vector3(-0.62f, BallR, -0.06f), diameter);

            const float apexX = 0.58f;
            for (int r = 0; r < rows.Length; r++)
                for (int i = 0; i < rows[r].Length; i++)
                {
                    int id = rows[r][i];
                    float x = apexX + r * d * 0.866f;
                    float z = (i - r * 0.5f) * d;
                    // abertura da tacada: algumas bolas já saíram do triângulo
                    if (id == 7) { x = 0.12f; z = -0.38f; }
                    else if (id == 13) { x = -0.18f; z = 0.36f; }
                    else if (id == 11) { x = 0.95f; z = -0.33f; }
                    else if (id == 4) { x = 0.34f; z = 0.2f; }
                    else { x += (float)(rng.NextDouble() - 0.5) * 0.0008f; z += (float)(rng.NextDouble() - 0.5) * 0.0008f; }
                    AddBall(sphere, id, new Vector3(x, BallR, z), diameter);
                }
        }

        static Mesh EnsureBallMesh()
        {
            const string path = "Assets/Models/BilliardBall.asset";
            var m = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (m != null) return m;
            int seg = 96, ring = 64;
            var verts = new List<Vector3>(); var norms = new List<Vector3>(); var uvs = new List<Vector2>(); var tans = new List<Vector4>(); var tris = new List<int>();
            for (int y = 0; y <= ring; y++)
            {
                float v = (float)y / ring, phi = Mathf.PI * v;
                for (int x = 0; x <= seg; x++)
                {
                    float u = (float)x / seg, th = u * Mathf.PI * 2f;
                    var n = new Vector3(Mathf.Sin(phi) * Mathf.Cos(th), Mathf.Cos(phi), Mathf.Sin(phi) * Mathf.Sin(th));
                    verts.Add(n * 0.5f); norms.Add(n); uvs.Add(new Vector2(u, 1f - v));
                    tans.Add(new Vector4(-Mathf.Sin(th), 0f, Mathf.Cos(th), -1f));
                }
            }
            for (int y = 0; y < ring; y++)
                for (int x = 0; x < seg; x++)
                {
                    int a = y * (seg + 1) + x, b = a + seg + 1;
                    tris.Add(a); tris.Add(a + 1); tris.Add(b);
                    tris.Add(a + 1); tris.Add(b + 1); tris.Add(b);
                }
            m = new Mesh { name = "BilliardBall", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            m.SetVertices(verts); m.SetNormals(norms); m.SetUVs(0, uvs); m.SetTangents(tans); m.SetTriangles(tris, 0);
            m.RecalculateBounds();
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        static void AddBall(Mesh sphere, int id, Vector3 localPos, float diameter)
        {
            var go = new GameObject(id == 0 ? "Bola_Branca" : "Bola_" + id, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(ballRoot, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = Vector3.one * diameter;
            go.transform.localRotation = Random.rotation;
            go.GetComponent<MeshFilter>().sharedMesh = sphere;
            go.GetComponent<MeshRenderer>().sharedMaterial = M("ball_" + id.ToString("00"));
            balls.Add(go.transform);
        }

        // ------------------------------------------------------------------ tacos

        static void BuildCues(Transform world)
        {
            var cue = AssetDatabase.LoadAssetAtPath<Mesh>(ModelDir + "Cue.asset");
            if (cue == null) { Debug.LogWarning("Malha Cue.asset ausente"); return; }
            var mats = new[] { M("cue_rubber"), M("cue_dark"), M("gold"), M("cue_maple"), M("cue_ferrule"), M("cue_tip") };
            var cues = Group("Tacos", world, Vector3.zero);

            // taco mirando na bola branca
            var cueBall = new Vector3(-0.62f, TableTop + BallR, -0.06f);
            var aim = new Vector3(1f, 0f, 0.1f).normalized;
            float elev = 9f * Mathf.Deg2Rad;
            var toButt = new Vector3(-aim.x * Mathf.Cos(elev), Mathf.Sin(elev), -aim.z * Mathf.Cos(elev)).normalized;
            var tip = cueBall - aim * (BallR + 0.045f) + new Vector3(0f, 0.002f, 0f);
            var butt = tip + toButt * 1.46f;
            var rot = Quaternion.FromToRotation(Vector3.up, -toButt);
            var go = MeshObj("Taco_Mira", cues, cue, mats, butt, rot.eulerAngles, Vector3.one, false);
            go.transform.localRotation = rot;

            // porta-tacos na parede do fundo
            var rack = Group("PortaTacos", cues, new Vector3(-2.7f, 0f, RoomMaxZ - 0.03f));
            Prim(PrimitiveType.Cube, "Tabua", rack, new Vector3(0f, 1.18f, 0.0f), new Vector3(0.62f, 1.55f, 0.04f), M("wood_table"));
            Prim(PrimitiveType.Cube, "Friso", rack, new Vector3(0f, 1.18f, -0.022f), new Vector3(0.54f, 1.47f, 0.006f), M("wall_trim"), castShadow: false);
            Prim(PrimitiveType.Cube, "Suporte_Baixo", rack, new Vector3(0f, 0.62f, -0.07f), new Vector3(0.56f, 0.05f, 0.1f), M("gold"));
            Prim(PrimitiveType.Cube, "Suporte_Alto", rack, new Vector3(0f, 1.38f, -0.07f), new Vector3(0.56f, 0.05f, 0.1f), M("gold"));
            float[] xs = { -0.2f, -0.07f, 0.07f, 0.2f };
            for (int i = 0; i < xs.Length; i++)
                MeshObj("Taco_Rack" + i, rack, cue, mats, new Vector3(xs[i], 0.30f + (i % 2) * 0.1f, -0.1f), new Vector3(-4f + (i * 1.5f), i * 40f, 0f), Vector3.one, false);

            // dois tacos encostados no canto direito
            for (int i = 0; i < 2; i++)
                MeshObj("Taco_Canto" + i, cues, cue, mats, new Vector3(3.6f + i * 0.09f, 0f, 3.45f - i * 0.04f), new Vector3(-6f - i * 2f, 50f * i, 4f), Vector3.one, false);
        }

        // ------------------------------------------------------------------ luminárias

        static void BuildLamps(Transform world)
        {
            var lamps = Group("Luminarias", world, Vector3.zero);
            var shade = AssetDatabase.LoadAssetAtPath<Mesh>(ModelDir + "LampShade.asset");
            if (shade == null) { Debug.LogWarning("Malha LampShade.asset ausente"); return; }
            const float barY = 2.62f, shadeY = -0.87f;

            // trilho dourado
            Prim(PrimitiveType.Cylinder, "Trilho", lamps, new Vector3(0f, barY + 0.02f, 0f), new Vector3(0.035f, 1.15f, 0.035f), M("gold"), new Vector3(0f, 0f, 90f));
            foreach (float x in new[] { -1.05f, 1.05f })
            {
                float len = RoomH - (barY + 0.02f);
                Prim(PrimitiveType.Cylinder, "Cabo_Teto", lamps, new Vector3(x, barY + 0.02f + len * 0.5f, 0f), new Vector3(0.012f, len * 0.5f, 0.012f), M("cord"), castShadow: false);
            }

            for (int i = 0; i < 3; i++)
            {
                float x = (i - 1) * 0.88f;
                var lamp = Group("Luminaria_" + i, lamps, new Vector3(x, barY, 0f));

                float cord = -shadeY - 0.2f;
                Prim(PrimitiveType.Cylinder, "Cabo", lamp, new Vector3(0f, -cord * 0.5f, 0f), new Vector3(0.011f, cord * 0.5f, 0.011f), M("cord"), isStatic: false, castShadow: false);
                Prim(PrimitiveType.Cylinder, "Colar", lamp, new Vector3(0f, shadeY + 0.236f, 0f), new Vector3(0.085f, 0.014f, 0.085f), M("gold"), isStatic: false);
                MeshObj("Cupula", lamp, shade, new[] { M("lamp_enamel"), M("lamp_inner") }, new Vector3(0f, shadeY, 0f), Vector3.zero, Vector3.one, false);
                // aro dourado na borda
                Prim(PrimitiveType.Cylinder, "Aro", lamp, new Vector3(0f, shadeY + 0.004f, 0f), new Vector3(0.668f, 0.004f, 0.668f), M("gold"), isStatic: false, castShadow: false);

                var bulb = Prim(PrimitiveType.Sphere, "Lampada", lamp, new Vector3(0f, shadeY + 0.085f, 0f), Vector3.one * 0.085f, M("bulb"), isStatic: false, castShadow: false);
                var spot = MakeLight("Foco", lamp, LightType.Spot, new Vector3(0f, shadeY + 0.07f, 0f), new Vector3(90f, 0f, 0f),
                    new Color(1f, 0.76f, 0.46f), 3.6f, 6f, 100f, true);
                spot.shadowStrength = 0.85f;

                var sway = lamp.gameObject.AddComponent<LampSway>();
                var so = new SerializedObject(sway);
                var lights = so.FindProperty("lights");
                lights.arraySize = 1;
                lights.GetArrayElementAtIndex(0).objectReferenceValue = spot;
                so.FindProperty("bulb").objectReferenceValue = bulb.GetComponent<Renderer>();
                so.ApplyModifiedPropertiesWithoutUndo();
                lampSways.Add(sway);
            }
        }

        // ------------------------------------------------------------------ decoração

        static void BuildDecor(Transform world)
        {
            var decor = Group("Decoracao", world, Vector3.zero);

            // banquetas
            var pole = AssetDatabase.LoadAssetAtPath<Mesh>(ModelDir + "StoolPole.asset");
            var stoolPos = new[] { new Vector3(-0.75f, 0f, 1.65f), new Vector3(0.85f, 0f, 1.78f), new Vector3(2.3f, 0f, 1.0f) };
            for (int i = 0; i < stoolPos.Length; i++)
            {
                var s = Group("Banqueta_" + i, decor, stoolPos[i], new Vector3(0f, 25f * i, 0f));
                if (pole != null) MeshObj("Pe", s, pole, new[] { M("metal_dark") }, Vector3.zero, Vector3.zero, Vector3.one);
                Prim(PrimitiveType.Cylinder, "Assento", s, new Vector3(0f, 0.635f, 0f), new Vector3(0.38f, 0.035f, 0.38f), M("stool_leather"));
                Prim(PrimitiveType.Cylinder, "Aro", s, new Vector3(0f, 0.601f, 0f), new Vector3(0.40f, 0.008f, 0.40f), M("gold"), castShadow: false);
            }

            // lousa de placar na parede do fundo
            var board = Group("Lousa", decor, new Vector3(1.55f, 1.95f, RoomMaxZ - 0.02f));
            Prim(PrimitiveType.Cube, "Moldura", board, Vector3.zero, new Vector3(1.9f, 1.1f, 0.06f), M("wood_table"));
            Prim(PrimitiveType.Cube, "Quadro", board, new Vector3(0f, 0f, -0.032f), new Vector3(1.74f, 0.94f, 0.01f), M("chalkboard"), castShadow: false);
            Prim(PrimitiveType.Cube, "Giz_Suporte", board, new Vector3(0f, -0.59f, -0.04f), new Vector3(1.7f, 0.04f, 0.07f), M("wood_table"));

            // quadros dourados
            AddFrame(decor, "Quadro_A", new Vector3(-0.6f, 1.95f, RoomMaxZ - 0.02f), new Vector2(0.8f, 0.6f));
            AddFrame(decor, "Quadro_B", new Vector3(3.55f, 2.0f, RoomMaxZ - 0.02f), new Vector2(0.55f, 0.75f));
            AddFrame(decor, "Quadro_C", new Vector3(RoomMaxX - 0.02f, 1.95f, 0.8f), new Vector2(0.9f, 0.65f), 90f);

            // arandelas de parede (luz quente de fundo)
            AddSconce(decor, new Vector3(-3.5f, 2.05f, RoomMaxZ - 0.05f), 0f);
            AddSconce(decor, new Vector3(2.9f, 2.05f, RoomMaxZ - 0.05f), 0f);
            AddSconce(decor, new Vector3(RoomMaxX - 0.05f, 2.05f, -1.4f), 90f);
        }

        static void AddFrame(Transform parent, string name, Vector3 pos, Vector2 size, float yaw = 0f)
        {
            var g = Group(name, parent, pos, new Vector3(0f, yaw, 0f));
            Prim(PrimitiveType.Cube, "Moldura", g, Vector3.zero, new Vector3(size.x, size.y, 0.05f), M("gold"));
            Prim(PrimitiveType.Cube, "Tela", g, new Vector3(0f, 0f, -0.028f), new Vector3(size.x - 0.1f, size.y - 0.1f, 0.01f), M("felt"), castShadow: false);
            Prim(PrimitiveType.Cube, "Passe", g, new Vector3(0f, 0f, -0.03f), new Vector3(size.x - 0.22f, size.y - 0.22f, 0.01f), M("cue_maple"), castShadow: false);
        }

        static void AddSconce(Transform parent, Vector3 pos, float yaw)
        {
            var g = Group("Arandela", parent, pos, new Vector3(0f, yaw, 0f));
            Prim(PrimitiveType.Cylinder, "Base", g, new Vector3(0f, 0f, 0f), new Vector3(0.08f, 0.03f, 0.08f), M("gold"), new Vector3(90f, 0f, 0f));
            Prim(PrimitiveType.Sphere, "Bulbo", g, new Vector3(0f, 0.06f, -0.09f), Vector3.one * 0.11f, M("bulb"), castShadow: false);
            MakeLight("Luz", g, LightType.Point, new Vector3(0f, 0.08f, -0.15f), Vector3.zero, new Color(1f, 0.65f, 0.35f), 0.9f, 3.2f);
        }

        // ------------------------------------------------------------------ iluminação extra

        static void BuildLighting(Transform world)
        {
            var lights = Group("Luzes", world, Vector3.zero);
            // contraluz frio para recortar a silhueta da mesa
            MakeLight("Contraluz", lights, LightType.Spot, new Vector3(3.2f, 2.9f, 2.6f), new Vector3(40f, -130f, 0f),
                new Color(0.32f, 0.62f, 0.58f), 5f, 9f, 70f, false);
            // preenchimento quente suave no lado da câmera
            MakeLight("Preenchimento", lights, LightType.Point, new Vector3(-2.6f, 2.4f, -2.2f), Vector3.zero,
                new Color(1f, 0.72f, 0.45f), 0.8f, 7f, 0f, false);

            // reflexos do salão nas bolas e na madeira
            var probeGo = new GameObject("SondaReflexo");
            probeGo.transform.SetParent(lights, false);
            probeGo.transform.localPosition = new Vector3(0f, 1.4f, 0f);
            var probe = probeGo.AddComponent<ReflectionProbe>();
            probe.mode = ReflectionProbeMode.Realtime;
            probe.refreshMode = ReflectionProbeRefreshMode.OnAwake;
            probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.NoTimeSlicing;
            probe.resolution = 128;
            probe.size = new Vector3(10f, 3.4f, 9f);
            probe.boxProjection = true;
            probe.intensity = 1f;
        }

        // ------------------------------------------------------------------ câmera e pós-processamento

        static void BuildCamera()
        {
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.02f, 0.015f, 0.012f);
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 40f;
            cam.fieldOfView = 38f;
            cam.allowHDR = true;
            cam.transform.position = new Vector3(-2.6f, 2.15f, -3.3f);
            cam.transform.LookAt(new Vector3(0.6f, 0.85f, 0f));

            var data = cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            data.antialiasingQuality = AntialiasingQuality.High;
            data.renderShadows = true;

            var rig = cam.GetComponent<MenuCameraRig>();
            if (rig == null) rig = cam.gameObject.AddComponent<MenuCameraRig>();
            var so = new SerializedObject(rig);
            so.FindProperty("cam").objectReferenceValue = cam;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static T Ov<T>(VolumeProfile p) where T : VolumeComponent
        {
            if (!p.TryGet(out T c)) c = p.Add<T>(false);
            return c;
        }

        static void BuildVolume()
        {
            var go = GameObject.Find("Global Volume");
            if (go == null) go = new GameObject("Global Volume");
            var vol = go.GetComponent<Volume>();
            if (vol == null) vol = go.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.priority = 5f;
            vol.weight = 1f;

            const string path = "Assets/Settings/MenuVolumeProfile.asset";
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, path);
            }

            var tone = Ov<Tonemapping>(profile);
            tone.mode.Override(TonemappingMode.ACES);

            var bloom = Ov<Bloom>(profile);
            bloom.threshold.Override(0.85f);
            bloom.intensity.Override(0.55f);
            bloom.scatter.Override(0.68f);
            bloom.tint.Override(new Color(1f, 0.86f, 0.7f));
            bloom.highQualityFiltering.Override(true);

            var vig = Ov<Vignette>(profile);
            vig.intensity.Override(0.38f);
            vig.smoothness.Override(0.5f);
            vig.color.Override(new Color(0.02f, 0.01f, 0.005f));

            var ca = Ov<ColorAdjustments>(profile);
            ca.postExposure.Override(0.15f);
            ca.contrast.Override(14f);
            ca.saturation.Override(6f);
            ca.colorFilter.Override(new Color(1f, 0.97f, 0.92f));

            var grain = Ov<FilmGrain>(profile);
            grain.type.Override(FilmGrainLookup.Thin1);
            grain.intensity.Override(0.16f);
            grain.response.Override(0.8f);

            var dof = Ov<DepthOfField>(profile);
            dof.mode.Override(DepthOfFieldMode.Bokeh);
            dof.focusDistance.Override(4.9f);
            dof.focalLength.Override(58f);
            dof.aperture.Override(5.2f);

            EditorUtility.SetDirty(profile);
            vol.sharedProfile = profile;
        }
    }
}
#endif
