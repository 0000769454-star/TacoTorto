#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using TacoTorto.Game;

namespace TacoTorto.EditorTools
{
    /// <summary>
    /// Gera um vestido longo vermelho elegante (em pose sentada fluida, sem distorção nas canelas) para a Dama,
    /// configura colliders nos NPCs, remove o clipping de jaqueta do Jogador (dando visual distinto do Zé)
    /// e refina o material do cabelo/barba do Zé do Taco.
    /// </summary>
    public static class TTDamaDress
    {
        const string MeshPath = "Assets/Meshes/Characters/Dama_VestidoLongo.asset";

        [MenuItem("Taco Torto/Personagens/Aplicar Vestido Longo na Dama")]
        public static string Apply()
        {
            var sb = new System.Text.StringBuilder();

            // ---------------- 1. DAMA ----------------
            var dama = GameObject.Find("Dama");
            if (dama == null) return "Dama não encontrada na cena.";
            var rig = dama.GetComponent<RealisticHumanoidRig>();
            var hum = dama.GetComponent<StylizedHumanoid>();
            if (rig == null || rig.modelAnimator == null) return "RealisticHumanoidRig/Animator ausente na Dama.";
            var anim = rig.modelAnimator;
            var model = anim.transform;

            var stool = GameObject.Find("Salao/Decoracao/Banqueta_2");
            if (stool != null)
            {
                Vector3 sp = stool.transform.position;
                Vector3 toTable = new Vector3(-sp.x, 0f, -sp.z).normalized;
                dama.transform.position = new Vector3(sp.x, 0f, sp.z) - toTable * 0.02f;
                dama.transform.rotation = Quaternion.Euler(0f, Mathf.Atan2(toTable.x, toTable.z) * Mathf.Rad2Deg, 0f);
            }
            if (hum != null) { hum.hipsHeight = 0.74f; EditorUtility.SetDirty(hum); }

            // Collider na Dama para o jogador não atravessá-la nem a banqueta
            var damaCol = dama.GetComponent<CapsuleCollider>();
            if (damaCol == null) damaCol = dama.AddComponent<CapsuleCollider>();
            damaCol.center = new Vector3(0f, 0.78f, 0.05f);
            damaCol.radius = 0.34f;
            damaCol.height = 1.56f;
            EditorUtility.SetDirty(damaCol);

            var mat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Characters/civilian_girl_vermelho.mat");
            if (mat == null) return "Material civilian_girl_vermelho.mat não encontrado.";
            mat.SetColor("_BaseColor", new Color(0.68f, 0.03f, 0.07f, 1f));
            mat.SetFloat("_Smoothness", 0.35f);
            mat.SetFloat("_Cull", 0f);
            EditorUtility.SetDirty(mat);

            // Oculta a calça (pant) mantendo o top (shirt_t) e as botas
            var pant = model.Find("pant");
            if (pant != null) pant.gameObject.SetActive(false);

            var old = model.Find("Dama_SaiaLonga");
            if (old != null) Object.DestroyImmediate(old.gameObject);

            var hipsBone = anim.GetBoneTransform(HumanBodyBones.Hips);
            var spineBone = anim.GetBoneTransform(HumanBodyBones.Spine);
            if (hipsBone == null || spineBone == null) return "Ossos Hips/Spine ausentes na Dama.";

            var bones = new[] { hipsBone, spineBone };
            var skirtGo = new GameObject("Dama_SaiaLonga");
            skirtGo.transform.SetParent(model, false);

            var mesh = BuildSeatedDressMesh(model, bones);
            if (!AssetDatabase.IsValidFolder("Assets/Meshes")) AssetDatabase.CreateFolder("Assets", "Meshes");
            if (!AssetDatabase.IsValidFolder("Assets/Meshes/Characters")) AssetDatabase.CreateFolder("Assets/Meshes", "Characters");
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(MeshPath);
            if (existing != null) { EditorUtility.CopySerialized(mesh, existing); mesh = existing; EditorUtility.SetDirty(existing); }
            else AssetDatabase.CreateAsset(mesh, MeshPath);

            var smr = skirtGo.AddComponent<SkinnedMeshRenderer>();
            smr.sharedMesh = mesh;
            smr.sharedMaterial = mat;
            smr.bones = bones;
            smr.rootBone = hipsBone;
            smr.updateWhenOffscreen = true;

            if (hum != null)
            {
                var rList = new List<Renderer>(model.GetComponentsInChildren<Renderer>(false));
                hum.bodyRenderers = rList.ToArray();
                EditorUtility.SetDirty(hum);
            }
            sb.AppendLine("Vestido longo sentado aplicado à Dama.");

            // ---------------- 2. ZÉ DO TACO ----------------
            var ze = GameObject.Find("ZeDoTaco");
            if (ze != null)
            {
                var zeCol = ze.GetComponent<CapsuleCollider>();
                if (zeCol == null) zeCol = ze.AddComponent<CapsuleCollider>();
                zeCol.center = new Vector3(0f, 0.88f, 0f);
                zeCol.radius = 0.28f;
                zeCol.height = 1.76f;
                EditorUtility.SetDirty(zeCol);
            }

            var hairZe = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Characters/Beard_man_hair_Ze.mat");
            if (hairZe != null)
            {
                hairZe.SetColor("_BaseColor", new Color(0.58f, 0.54f, 0.50f, 1f));
                EditorUtility.SetDirty(hairZe);
            }

            // ---------------- 3. JOGADOR ----------------
            // Remove Jacket/Button_jacket no Jogador para evitar clipping no ombro ao inclinar e cria camisa própria azul-petróleo
            var jogador = GameObject.Find("Jogador");
            if (jogador != null)
            {
                var corpo = jogador.transform.Find("Jogador_Corpo");
                if (corpo != null)
                {
                    var hider = corpo.GetComponent<FirstPersonHeadHider>();
                    if (hider == null) hider = corpo.gameObject.AddComponent<FirstPersonHeadHider>();
                    var jRig = corpo.GetComponent<RealisticHumanoidRig>();
                    if (jRig != null) hider.modelAnimator = jRig.modelAnimator;

                    var jModel = corpo.Find("Modelo_Realista");
                    if (jModel != null)
                    {
                        var rList = new List<Renderer>();
                        foreach (var r in jModel.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                        {
                            if (r.name == "Jacket" || r.name == "Button_jacket")
                            {
                                r.gameObject.SetActive(false);
                                continue;
                            }
                            if (r.name == "Hair" || r.name == "Eyes") rList.Add(r);
                        }
                        var jHum = corpo.GetComponent<StylizedHumanoid>();
                        if (jHum != null) { jHum.bodyRenderers = rList.ToArray(); EditorUtility.SetDirty(jHum); }

                        var shirt = jModel.Find("Shirt")?.GetComponent<SkinnedMeshRenderer>();
                        if (shirt != null && shirt.sharedMaterial != null)
                        {
                            const string pClothes = "Assets/Materials/Characters/Jogador_Clothes.mat";
                            var jm = AssetDatabase.LoadAssetAtPath<Material>(pClothes);
                            if (jm == null)
                            {
                                jm = new Material(shirt.sharedMaterial);
                                AssetDatabase.CreateAsset(jm, pClothes);
                            }
                            jm.SetColor("_BaseColor", new Color(0.45f, 0.62f, 0.72f, 1f)); // camisa azul-petróleo distinta do Zé
                            EditorUtility.SetDirty(jm);
                            shirt.sharedMaterial = jm;
                        }
                    }
                }
            }
            sb.AppendLine("Colliders dos NPCs e visual do Jogador atualizados.");

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();
            return sb.ToString();
        }

        /// <summary>
        /// Constrói uma saia longa modelada na silhueta sentada (caindo da cintura sobre as coxas
        /// e descendo verticalmente até os tornozelos, presa apenas ao quadril e coluna para nunca distorcer).
        /// </summary>
        static Mesh BuildSeatedDressMesh(Transform model, Transform[] bones)
        {
            // Hips da Dama no bind pose fica em (0, 1.104, -0.045) e Spine em (0, 1.210, 0.001)
            // Em pose sentada, o assento está logo abaixo do quadril e os joelhos avançam para +Z (em local do modelo: +Z é frente)
            const int seg = 32;
            const int rings = 12;

            // Cada anel define: Y (altura), ZCenter (avanço da saia sobre o colo/joelhos), Rx (meia-largura), Rz (meia-profundidade)
            float[] ys  = { 1.21f, 1.14f, 1.07f, 1.01f, 0.95f, 0.88f, 0.78f, 0.68f, 0.56f, 0.44f, 0.34f, 0.25f };
            float[] zc  = { -0.005f, -0.025f, -0.030f, 0.020f, 0.095f, 0.165f, 0.215f, 0.240f, 0.245f, 0.240f, 0.232f, 0.225f };
            float[] rxs = { 0.132f, 0.158f, 0.185f, 0.195f, 0.200f, 0.205f, 0.212f, 0.222f, 0.235f, 0.250f, 0.268f, 0.285f };
            float[] rzs = { 0.102f, 0.130f, 0.155f, 0.185f, 0.225f, 0.265f, 0.260f, 0.240f, 0.225f, 0.220f, 0.225f, 0.235f };

            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var weights = new List<BoneWeight>();
            var tris = new List<int>();

            for (int ri = 0; ri < rings; ri++)
            {
                float v = ri / (float)(rings - 1);
                float pleatAmp = Mathf.Lerp(0.002f, 0.012f, Mathf.Clamp01((v - 0.35f) / 0.65f));
                for (int si = 0; si <= seg; si++)
                {
                    float u = si / (float)seg;
                    float ang = u * Mathf.PI * 2f;
                    float pleat = Mathf.Sin(ang * 9f) * pleatAmp;
                    float x = Mathf.Sin(ang) * (rxs[ri] + pleat);
                    float z = zc[ri] + Mathf.Cos(ang) * (rzs[ri] + pleat);
                    verts.Add(new Vector3(x, ys[ri], z));
                    uvs.Add(new Vector2(u * 2f, 1f - v));

                    var bw = new BoneWeight();
                    if (ri == 0)
                    {
                        bw.boneIndex0 = 1; bw.weight0 = 0.70f; // Spine
                        bw.boneIndex1 = 0; bw.weight1 = 0.30f; // Hips
                    }
                    else if (ri == 1)
                    {
                        bw.boneIndex0 = 1; bw.weight0 = 0.25f;
                        bw.boneIndex1 = 0; bw.weight1 = 0.75f;
                    }
                    else
                    {
                        bw.boneIndex0 = 0; bw.weight0 = 1.0f; // Hips
                    }
                    weights.Add(bw);
                }
            }

            int stride = seg + 1;
            for (int ri = 0; ri < rings - 1; ri++)
            {
                for (int si = 0; si < seg; si++)
                {
                    int a = ri * stride + si;
                    int b = a + 1;
                    int c = (ri + 1) * stride + si;
                    int d = c + 1;
                    tris.Add(a); tris.Add(c); tris.Add(b);
                    tris.Add(b); tris.Add(c); tris.Add(d);
                }
            }

            var bindPoses = new Matrix4x4[bones.Length];
            for (int i = 0; i < bones.Length; i++)
                bindPoses[i] = bones[i].worldToLocalMatrix * model.localToWorldMatrix;

            var mesh = new Mesh { name = "Dama_VestidoLongo" };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.boneWeights = weights.ToArray();
            mesh.bindposes = bindPoses;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
#endif
