using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace TacoTortoEditor
{
    /// <summary>
    /// Ferramentas do modo "mãos em primeira pessoa": extrai do modelo realista (Beard_man) somente os braços e mãos
    /// (pele + mangas), mantendo o esqueleto e os pesos originais. Os meshes novos ficam em Assets/Models/FirstPerson.
    /// </summary>
    public static class TTFirstPersonHands
    {
        public const string FbxPath = "Assets/Agarkova_CG/Beard_man/Art/Mesh/Beard_man.fbx";
        public const string OutDir = "Assets/Models/FirstPerson";
        public static readonly string[] SourceMeshes = { "Body", "Shirt", "Jacket" };

        public static string BuildArmMeshes()
        {
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath);
            if (src == null) return "FBX nao encontrado: " + FbxPath;
            if (!AssetDatabase.IsValidFolder("Assets/Models")) AssetDatabase.CreateFolder("Assets", "Models");
            if (!AssetDatabase.IsValidFolder(OutDir)) AssetDatabase.CreateFolder("Assets/Models", "FirstPerson");

            var inst = Object.Instantiate(src);
            var sb = new StringBuilder();
            try
            {
                var anim = inst.GetComponentInChildren<Animator>(true);
                if (anim == null || anim.avatar == null || !anim.avatar.isHuman) return "Animator humanoide ausente";

                var armSet = new HashSet<Transform>();
                foreach (var hb in new[] { HumanBodyBones.LeftShoulder, HumanBodyBones.RightShoulder })
                { var t = anim.GetBoneTransform(hb); if (t != null) armSet.Add(t); }
                foreach (var hb in new[] { HumanBodyBones.LeftUpperArm, HumanBodyBones.RightUpperArm })
                {
                    var t = anim.GetBoneTransform(hb);
                    if (t == null) continue;
                    foreach (var c in t.GetComponentsInChildren<Transform>(true)) armSet.Add(c);
                }
                sb.AppendLine("ossos do braco: " + armSet.Count);

                foreach (var smr in inst.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    if (System.Array.IndexOf(SourceMeshes, smr.name) < 0) continue;
                    var m = smr.sharedMesh;
                    var bones = smr.bones;
                    var bw = m.boneWeights;
                    var verts = m.vertices; var normals = m.normals; var tangents = m.tangents; var uv = m.uv;
                    var tris = m.triangles;

                    var isArm = new bool[verts.Length];
                    for (int i = 0; i < verts.Length; i++)
                    {
                        int bi = bw[i].boneIndex0;
                        isArm[i] = bi >= 0 && bi < bones.Length && bones[bi] != null && armSet.Contains(bones[bi]);
                    }

                    var map = new int[verts.Length];
                    for (int i = 0; i < map.Length; i++) map[i] = -1;
                    var nv = new List<Vector3>(); var nn = new List<Vector3>(); var nt = new List<Vector4>(); var nuv = new List<Vector2>();
                    var nbw = new List<BoneWeight>(); var ntris = new List<int>();
                    for (int t = 0; t < tris.Length; t += 3)
                    {
                        int a = tris[t], b = tris[t + 1], c = tris[t + 2];
                        if (!(isArm[a] && isArm[b] && isArm[c])) continue;
                        foreach (int idx in new[] { a, b, c })
                        {
                            if (map[idx] < 0)
                            {
                                map[idx] = nv.Count;
                                nv.Add(verts[idx]);
                                if (normals.Length > idx) nn.Add(normals[idx]);
                                if (tangents.Length > idx) nt.Add(tangents[idx]);
                                if (uv.Length > idx) nuv.Add(uv[idx]);
                                nbw.Add(bw[idx]);
                            }
                            ntris.Add(map[idx]);
                        }
                    }

                    var mesh = new Mesh { name = "FP_Arms_" + smr.name };
                    mesh.indexFormat = nv.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
                    mesh.SetVertices(nv);
                    if (nn.Count == nv.Count) mesh.SetNormals(nn);
                    if (nt.Count == nv.Count) mesh.SetTangents(nt);
                    if (nuv.Count == nv.Count) mesh.SetUVs(0, nuv);
                    mesh.boneWeights = nbw.ToArray();
                    mesh.bindposes = m.bindposes;
                    mesh.SetTriangles(ntris, 0);
                    if (nn.Count != nv.Count) mesh.RecalculateNormals();
                    mesh.RecalculateBounds();

                    string path = OutDir + "/FP_Arms_" + smr.name + ".asset";
                    if (AssetDatabase.LoadAssetAtPath<Mesh>(path) != null) AssetDatabase.DeleteAsset(path);
                    AssetDatabase.CreateAsset(mesh, path);
                    sb.AppendLine(smr.name + ": " + nv.Count + " verts / " + (ntris.Count / 3) + " tris (de " + verts.Length + "/" + (tris.Length / 3) + ") -> " + path);
                }
            }
            finally { Object.DestroyImmediate(inst); }
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return sb.ToString();
        }
    }
}
