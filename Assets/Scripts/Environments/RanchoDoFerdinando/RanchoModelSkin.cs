using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Rancho
{
    /// <summary>
    /// Troca o corpo procedural (formas simples) de um RanchoCharacter por um modelo 3D rigado (glb/fbx).
    /// O esqueleto procedural continua existindo (invisivel) e e quem decide a logica: andar, postura de
    /// tacada e IK. Este componente apenas:
    ///  - toca Idle/Walk/Run no modelo conforme a velocidade real do personagem;
    ///  - na postura de tacada, inclina a cintura, gira a cabeca e leva as maos do modelo ate o taco (IK de 2 ossos);
    ///  - opcionalmente mantem partes procedurais visiveis (ex.: cabeca de touro e chapeu) presas ao pescoco do modelo.
    /// Para voltar ao visual antigo: remova este componente e reative os MeshRenderers do boneco.
    /// </summary>
    [DefaultExecutionOrder(500)]
    [RequireComponent(typeof(RanchoCharacter))]
    public class RanchoModelSkin : MonoBehaviour
    {
        [Header("Modelo")]
        public GameObject modelPrefab;
        public AnimationClip idleClip, walkClip, runClip;
        [Tooltip("Multiplica a escala calculada (que casa a altura dos ombros do modelo com a do boneco).")]
        public float scaleMultiplier = 1f;
        [Tooltip("Distancia do pulso ate o centro da palma, em metros no mundo.")]
        public float palmOffset = 0.09f;

        [Header("Aparencia")]
        [Tooltip("Nomes de SkinnedMeshRenderer do modelo a esconder (ex.: Farmer_Head).")]
        public string[] hideModelMeshes;
        public bool tintMaterial;
        public string tintMaterialName = "Skin";
        public Color tintColor = Color.white;

        [Header("Partes procedurais mantidas")]
        [Tooltip("Pivo (ex.: Cabeca) cujos filhos continuam visiveis e que fica preso ao pescoco do modelo. Vazio = esconde tudo.")]
        public Transform keepVisible;
        [Tooltip("Nomes de partes dentro de keepVisible que devem ser escondidas.")]
        public string[] hideInsideKeep;

        RanchoCharacter rc;
        GameObject model;
        Transform bAbd, bHead, uaL, laL, wrL, uaR, laR, wrR;
        Quaternion abd0, head0, torsoRp0, headRp0;
        Vector3 headOffsetRoot;
        float modelScale = 1f;

        PlayableGraph graph;
        AnimationMixerPlayable mixer;
        AnimationClipPlayable pIdle, pWalk, pRun;
        float tIdle, tWalk, tRun;
        float wIdle = 1f, wWalk, wRun;
        bool ready;

        static Transform Find(Transform root, string n)
        {
            if (root.name == n) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                var r = Find(root.GetChild(i), n);
                if (r != null) return r;
            }
            return null;
        }

        void Start()
        {
            rc = GetComponent<RanchoCharacter>();
            if (modelPrefab == null || rc == null || rc.torso == null) { enabled = false; return; }

            model = Instantiate(modelPrefab, transform);
            model.name = modelPrefab.name + "_Model";
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
            model.transform.localScale = Vector3.one;

            bAbd = Find(model.transform, "Abdomen");
            bHead = Find(model.transform, "Head");
            uaL = Find(model.transform, "UpperArm.L"); laL = Find(model.transform, "LowerArm.L"); wrL = Find(model.transform, "Wrist.L");
            uaR = Find(model.transform, "UpperArm.R"); laR = Find(model.transform, "LowerArm.R"); wrR = Find(model.transform, "Wrist.R");
            if (bAbd == null || bHead == null || uaL == null || laL == null || wrL == null || uaR == null || laR == null || wrR == null)
            {
                Debug.LogWarning("RanchoModelSkin: ossos nao encontrados no modelo " + modelPrefab.name);
                Destroy(model); enabled = false; return;
            }

            // Escala: casa a altura dos ombros do modelo com a dos ombros do boneco.
            float feetY = transform.position.y;
            float procH = rc.shoulderR != null ? rc.shoulderR.position.y - feetY : 1.4f;
            float modH = uaR.position.y - feetY;
            if (modH > 0.01f && procH > 0.01f) model.transform.localScale = Vector3.one * (procH / modH) * scaleMultiplier;
            modelScale = model.transform.lossyScale.y / Mathf.Max(0.01f, transform.lossyScale.y);

            // Poses de repouso (espaco da raiz do personagem).
            Quaternion inv = Quaternion.Inverse(transform.rotation);
            abd0 = inv * bAbd.rotation;
            head0 = inv * bHead.rotation;
            torsoRp0 = inv * rc.torso.rotation;
            headRp0 = rc.head != null ? inv * rc.head.rotation : Quaternion.identity;
            if (keepVisible != null) headOffsetRoot = inv * (keepVisible.position - bHead.position);

            // Visual: esconde o corpo procedural (exceto o que deve ficar) e partes do modelo.
            foreach (var r in GetComponentsInChildren<Renderer>(true))
            {
                if (r.transform.IsChildOf(model.transform)) continue;
                bool keep = keepVisible != null && r.transform.IsChildOf(keepVisible) && !InList(r.name, hideInsideKeep);
                if (!keep) r.enabled = false;
            }
            foreach (var s in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (InList(s.name, hideModelMeshes)) { s.enabled = false; continue; }
                if (tintMaterial)
                {
                    var mats = s.materials;
                    for (int i = 0; i < mats.Length; i++)
                        if (mats[i].name.StartsWith(tintMaterialName) && mats[i].HasProperty("baseColorFactor"))
                            mats[i].SetColor("baseColorFactor", tintColor);
                    s.materials = mats;
                }
            }

            // Animacao (Idle / Walk / Run) via Playables, sem precisar de AnimatorController.
            var animator = model.GetComponentInChildren<Animator>();
            if (animator != null && idleClip != null && walkClip != null && runClip != null)
            {
                animator.applyRootMotion = false;
                graph = PlayableGraph.Create("RanchoModelSkin_" + name);
                graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
                var output = AnimationPlayableOutput.Create(graph, "out", animator);
                mixer = AnimationMixerPlayable.Create(graph, 3);
                pIdle = AnimationClipPlayable.Create(graph, idleClip);
                pWalk = AnimationClipPlayable.Create(graph, walkClip);
                pRun = AnimationClipPlayable.Create(graph, runClip);
                graph.Connect(pIdle, 0, mixer, 0);
                graph.Connect(pWalk, 0, mixer, 1);
                graph.Connect(pRun, 0, mixer, 2);
                mixer.SetInputWeight(0, 1f);
                output.SetSourcePlayable(mixer);
                graph.Play();
            }
            ready = true;
        }

        static bool InList(string n, string[] list)
        {
            if (list == null) return false;
            for (int i = 0; i < list.Length; i++) if (list[i] == n) return true;
            return false;
        }

        void OnDestroy()
        {
            if (graph.IsValid()) graph.Destroy();
        }

        void LateUpdate()
        {
            if (!ready) return;
            float dt = Time.deltaTime;
            float w = Mathf.Clamp01(rc.StanceWeight);

            // ---- locomocao
            if (graph.IsValid())
            {
                float sp = rc.Speed;
                float run = Mathf.Clamp01(Mathf.InverseLerp(2.8f, 3.8f, sp));
                float walk = Mathf.Clamp01(Mathf.InverseLerp(0.12f, 0.7f, sp)) * (1f - run);
                float k = 1f - Mathf.Exp(-12f * dt);
                wRun = Mathf.Lerp(wRun, run, k);
                wWalk = Mathf.Lerp(wWalk, walk, k);
                wIdle = Mathf.Max(0f, 1f - wRun - wWalk);
                mixer.SetInputWeight(0, wIdle);
                mixer.SetInputWeight(1, wWalk);
                mixer.SetInputWeight(2, wRun);

                tIdle += dt;
                tWalk += dt * Mathf.Clamp(sp / 1.6f, 0.5f, 1.8f);
                tRun += dt * Mathf.Clamp(sp / 4.0f, 0.8f, 1.5f);
                pIdle.SetTime(Wrap(tIdle, idleClip.length));
                pWalk.SetTime(Wrap(tWalk, walkClip.length));
                pRun.SetTime(Wrap(tRun, runClip.length));
                graph.Evaluate(0f);
            }

            // ---- postura de tacada: cintura, bracos (IK) e cabeca
            if (w > 0.001f) ApplyStance(w);

            // ---- partes procedurais mantidas seguem o pescoco do modelo
            if (keepVisible != null)
                keepVisible.position = bHead.position + transform.rotation * headOffsetRoot;
        }

        static float Wrap(float t, float len)
        {
            return len > 0.0001f ? Mathf.Repeat(t, len) : 0f;
        }

        void ApplyStance(float w)
        {
            Quaternion rootRot = transform.rotation;
            Quaternion inv = Quaternion.Inverse(rootRot);

            // cintura: mesma inclinacao do tronco procedural
            Quaternion dT = (inv * rc.torso.rotation) * Quaternion.Inverse(torsoRp0);
            bAbd.rotation = Quaternion.Slerp(bAbd.rotation, rootRot * (dT * abd0), w);

            // bracos: IK ate a posicao das maos procedurais (que ja estao no taco / na ponte)
            SolveArm(uaR, laR, wrR, rc.handR, rc.elbowR, 1f, w);
            SolveArm(uaL, laL, wrL, rc.handL, rc.elbowL, -1f, w);

            // cabeca: olha onde o boneco olha
            if (rc.head != null)
            {
                Quaternion dH = (inv * rc.head.rotation) * Quaternion.Inverse(headRp0);
                bHead.rotation = Quaternion.Slerp(bHead.rotation, rootRot * (dH * head0), w);
            }
        }

        void SolveArm(Transform ua, Transform la, Transform wr, Transform procHand, Transform procElbow, float side, float w)
        {
            if (ua == null || la == null || wr == null || procHand == null) return;

            Vector3 S = ua.position, E = la.position, W = wr.position;
            float l1 = (E - S).magnitude, l2 = (W - E).magnitude;
            if (l1 < 1e-4f || l2 < 1e-4f) return;

            Vector3 T = procHand.position;
            Vector3 dirT = T - S;
            if (dirT.sqrMagnitude < 1e-6f) return;
            Vector3 Tw = T - dirT.normalized * palmOffset;        // alvo do pulso
            Vector3 toW = Tw - S;
            float dist = Mathf.Clamp(toW.magnitude, 0.05f, (l1 + l2) * 0.999f);
            Vector3 d = toW.sqrMagnitude > 1e-8f ? toW.normalized : Vector3.down;

            float a = (l1 * l1 - l2 * l2 + dist * dist) / (2f * dist);
            float h = Mathf.Sqrt(Mathf.Max(0f, l1 * l1 - a * a));

            Vector3 pole = procElbow != null ? procElbow.position - S : (Vector3.down + transform.right * side * 0.5f);
            Vector3 pd = Vector3.ProjectOnPlane(pole, d);
            if (pd.sqrMagnitude < 1e-6f) pd = Vector3.ProjectOnPlane(Vector3.down + transform.right * side * 0.5f, d);
            pd.Normalize();

            Vector3 Enew = S + d * a + pd * h;
            Quaternion q1 = Quaternion.FromToRotation(E - S, Enew - S);
            Vector3 Wp = Enew + q1 * (W - E);
            Vector3 Wgoal = S + d * dist;
            Quaternion q2 = Quaternion.FromToRotation(Wp - Enew, Wgoal - Enew);

            Quaternion uaT = q1 * ua.rotation;
            Quaternion laT = q2 * q1 * la.rotation;
            ua.rotation = Quaternion.Slerp(ua.rotation, uaT, w);
            la.rotation = Quaternion.Slerp(la.rotation, laT, w);
        }
    }
}
