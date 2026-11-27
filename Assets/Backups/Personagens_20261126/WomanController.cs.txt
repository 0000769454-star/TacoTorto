using System.Collections;
using UnityEngine;

namespace TacoTorto.Game
{
    /// <summary>
    /// A dama de vestido vermelho: sentada de pernas cruzadas, taça de vinho na mão direita, a esquerda
    /// descansando na coxa. Acompanha a partida com o olhar e a cabeça, respira, balança o pé e, de tempos em tempos,
    /// leva a taça aos lábios e bebe.
    ///
    /// A TAÇA é o objeto controlado (GlassTarget): sua pose é calculada a partir do MouthTarget (âncora nos lábios,
    /// filha do osso da cabeça do modelo realista) e a mão direita é posicionada no ponto da haste (HandTarget).
    /// Assim a borda da taça chega à boca, inclinada, e a mão sempre acompanha o vidro.
    /// </summary>
    [DefaultExecutionOrder(50)]
    public class WomanController : MonoBehaviour
    {
        [SerializeField] StylizedHumanoid body;
        [SerializeField] Transform glass;          // GlassTarget: a taça (agora filha da dama, não da mão)
        [SerializeField] Transform mouthTarget;    // MouthTarget: lábios (filho do osso da cabeça do modelo)
        [SerializeField] Transform handTarget;     // HandTarget: ponto da haste onde a mão segura (filho da taça)
        [SerializeField] float drinkEvery = 11f;

        // geometria da taça (origem na base; haste 0..0,095; bojo 0,08..0,17)
        const float StemHold = 0.055f, RimY = 0.168f, RimR = 0.034f;
        const float PreTilt = 8f, MaxTilt = 50f;

        float breath, nextDrink, gazeTimer;
        Vector3 gazePoint;
        bool drinking;
        float posK, posT, posV;      // 0 = taça no colo, 1 = taça diante do peito/queixo
        float tiltK, tiltT, tiltV;   // 0 = em pé, 1 = inclinada nos lábios
        float sipK, sipT, sipV;      // pequeno gole extra
        float postureTimer, postureT, postureK, postureV;
        Transform modelHead;
        Animator modelAnim;

        void Awake()
        {
            if (body == null) body = GetComponentInChildren<StylizedHumanoid>();
            if (glass == null) { var g = FindDeep(transform, "Taca"); if (g != null) glass = g; }
            var rig = GetComponent<RealisticHumanoidRig>();
            modelAnim = rig != null && rig.modelAnimator != null ? rig.modelAnimator : GetComponentInChildren<Animator>(true);
            if (modelAnim != null && modelAnim.avatar != null && modelAnim.avatar.isHuman)
                modelHead = modelAnim.GetBoneTransform(HumanBodyBones.Head);
            EnsureAnchors();
        }

        static Transform FindDeep(Transform root, string n)
        {
            if (root == null) return null;
            if (root.name == n) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                var r = FindDeep(root.GetChild(i), n);
                if (r != null) return r;
            }
            return null;
        }

        void EnsureAnchors()
        {
            // a taça deixa de ser filha da mão do guia: quem a move agora é este script
            if (glass != null && glass.parent != transform) glass.SetParent(transform, true);

            if (handTarget == null && glass != null)
            {
                var h = glass.Find("HandTarget");
                if (h == null)
                {
                    h = new GameObject("HandTarget").transform;
                    h.SetParent(glass, false);
                    h.localPosition = new Vector3(0f, StemHold, 0f);
                }
                handTarget = h;
            }

            if (mouthTarget == null && modelHead != null)
            {
                var m = FindDeep(modelHead, "MouthTarget");
                if (m == null)
                {
                    var up = FindDeep(modelHead, "lip_up"); var low = FindDeep(modelHead, "lip_under");
                    Vector3 p = up != null && low != null ? (up.position + low.position) * 0.5f
                              : modelHead.position + transform.forward * 0.09f - Vector3.up * 0.03f;
                    m = new GameObject("MouthTarget").transform;
                    m.SetParent(modelHead, true);
                    m.position = p;
                }
                mouthTarget = m;
            }
        }

        void Start()
        {
            body.seated = true; body.crossLegs = false; body.freezeWalk = true; body.hasLook = true;
            nextDrink = Time.time + Random.Range(3f, 6f);
            gazePoint = new Vector3(0f, 0.85f, 0f);
            EnsureAnchors();
            var tm = TurnManager.Instance;
            if (tm != null) tm.ShotTaken += OnShot;
        }

        void OnDestroy()
        {
            var tm = TurnManager.Instance;
            if (tm != null) tm.ShotTaken -= OnShot;
        }

        void OnShot() { gazeTimer = 2.2f; gazePoint = MatchManager.Instance != null ? MatchManager.Instance.CueBall.Body.position : gazePoint; }

        void Update()
        {
            breath += Time.deltaTime;
            if (!drinking && Time.time >= nextDrink) StartCoroutine(Drink());

            gazeTimer -= Time.deltaTime;
            if (gazeTimer <= 0f && !drinking)
            {
                gazeTimer = Random.Range(3f, 7f);
                float r = Random.value;
                var pc = PlayerController.Instance;
                if (r < 0.5f) gazePoint = new Vector3(Random.Range(-0.6f, 0.6f), 0.85f, Random.Range(-0.3f, 0.3f));
                else if (r < 0.8f && pc != null) gazePoint = pc.EyePosition;
                else gazePoint = transform.position + transform.forward * 3f + Vector3.up * 1.4f + transform.right * Random.Range(-1.2f, 1.2f);
            }

            // pequenos ajustes de postura (inclina um pouco o tronco, volta, etc.)
            postureTimer -= Time.deltaTime;
            if (postureTimer <= 0f && !drinking)
            {
                postureTimer = Random.Range(4f, 9f);
                postureT = Random.Range(-1.5f, 4f);
            }
            float dt = Time.deltaTime;
            posK = Mathf.SmoothDamp(posK, posT, ref posV, 0.55f, Mathf.Infinity, dt);
            tiltK = Mathf.SmoothDamp(tiltK, tiltT, ref tiltV, 0.34f, Mathf.Infinity, dt);
            sipK = Mathf.SmoothDamp(sipK, sipT, ref sipV, 0.28f, Mathf.Infinity, dt);
            postureK = Mathf.SmoothDamp(postureK, postureT, ref postureV, 1.2f, Mathf.Infinity, dt);
        }

        // eixo e "frente" da taça inclinada theta graus: o topo da taça se inclina em direção ao rosto (-F)
        static void GlassFrame(Vector3 F, Vector3 U, float thetaDeg, out Vector3 axis, out Vector3 fwd)
        {
            float c = Mathf.Cos(thetaDeg * Mathf.Deg2Rad), s = Mathf.Sin(thetaDeg * Mathf.Deg2Rad);
            axis = (U * c - F * s).normalized;
            fwd = (F * c + U * s).normalized;
        }

        void LateUpdate()
        {
            if (body == null) return;
            body.seated = true; body.crossLegs = false; body.freezeWalk = true;
            body.hasLook = true;
            body.lookPoint = Vector3.Lerp(body.lookPoint, gazePoint, 1f - Mathf.Exp(-3f * Time.deltaTime));

            float lift = Mathf.SmoothStep(0f, 1f, posK);
            float tl = Mathf.SmoothStep(0f, 1f, tiltK);
            body.headRoll = Mathf.Sin(breath * 0.5f) * 2.5f + 2f - tl * 2f;
            body.bend = 3f + postureK + Mathf.Sin(breath * 0.9f) * 0.8f + lift * 1.5f;
            body.headPitch = lift * 2f + tl * 10f + sipK * 3f;

            // ---------------- mão esquerda: repousa sobre a própria coxa (não atravessa o corpo) ----------------
            if (body.thighL != null && body.shinL != null)
            {
                Vector3 onThigh = Vector3.Lerp(body.thighL.position, body.shinL.position, 0.6f) + Vector3.up * 0.085f - transform.right * 0.02f;
                body.SetHand(0, onThigh, Vector3.up, 0.35f + Mathf.Sin(breath * 0.6f) * 0.03f, 0.2f,
                             -transform.right * 0.9f + Vector3.up * 0.1f - transform.forward * 0.3f);
            }

            // ---------------- taça e mão direita ----------------
            if (glass == null) { body.ReleaseHand(1); return; }

            Transform hd = body.head;
            Vector3 F = hd != null ? hd.forward : transform.forward;
            Vector3 U = hd != null ? Vector3.Slerp(Vector3.up, hd.up, 0.6f).normalized : Vector3.up;
            Vector3 M = mouthTarget != null ? mouthTarget.position
                      : (hd != null ? hd.TransformPoint(new Vector3(0f, 0.05f, 0.1f)) : transform.position + Vector3.up * 1.4f);

            // repouso: taça em pé diante do colo/lateral direita, sem invadir a mesa
            Vector3 restOrigin = transform.TransformPoint(new Vector3(0.22f, 0.88f, 0.34f));
            Quaternion restRot = Quaternion.LookRotation(transform.forward, Vector3.up);

            // pré-bebida: taça diante do peito/queixo, quase em pé
            GlassFrame(F, U, PreTilt, out Vector3 gAxisP, out Vector3 gFwdP);
            Quaternion preRot = Quaternion.LookRotation(gFwdP, gAxisP);
            Vector3 preOrigin = M + F * 0.19f - U * 0.28f;

            Vector3 origin = Vector3.Lerp(restOrigin, preOrigin, lift);
            Quaternion rot = Quaternion.Slerp(restRot, preRot, lift);

            // beber: inclina e leva a borda (lado próximo) aos lábios sem atravessar o rosto
            if (tl > 0.001f)
            {
                float theta = Mathf.Lerp(PreTilt, MaxTilt, tl) + sipK * 5f;
                GlassFrame(F, U, theta, out Vector3 gAxis, out Vector3 gFwd);
                Quaternion dRot = Quaternion.LookRotation(gFwd, gAxis);
                Vector3 rimLocal = new Vector3(0f, RimY, -RimR);
                Vector3 dOrigin = M + F * 0.018f - U * 0.005f - dRot * rimLocal;
                origin = Vector3.Lerp(origin, dOrigin, tl);
                rot = Quaternion.Slerp(rot, dRot, Mathf.Clamp01(tl * 1.1f));
            }
            glass.SetPositionAndRotation(origin, rot);

            // mão: segura a haste com as costas da mão voltadas naturalmente para fora/direita
            Vector3 stem = handTarget != null ? handTarget.position : glass.TransformPoint(new Vector3(0f, StemHold, 0f));
            Vector3 gUp = glass.up;
            Vector3 sh = body.ShoulderPos(1);
            Vector3 f = stem - sh; if (f.sqrMagnitude < 1e-5f) f = transform.forward; f.Normalize();
            Vector3 b = (transform.right * 0.82f + transform.forward * 0.35f + Vector3.Cross(f, -gUp) * 0.35f).normalized;
            Vector3 wrist = stem - f * 0.048f + b * 0.025f;

            // se o punho estiver fora do alcance do braço do modelo, a taça acompanha a mão (nunca flutua longe dela)
            if (modelAnim != null)
            {
                var ua = modelAnim.GetBoneTransform(HumanBodyBones.RightUpperArm);
                var la = modelAnim.GetBoneTransform(HumanBodyBones.RightLowerArm);
                var ha = modelAnim.GetBoneTransform(HumanBodyBones.RightHand);
                if (ua != null && la != null && ha != null)
                {
                    float reach = (Vector3.Distance(ua.position, la.position) + Vector3.Distance(la.position, ha.position)) * 0.96f;
                    Vector3 off = wrist - ua.position;
                    if (off.magnitude > reach)
                    {
                        Vector3 cw = ua.position + off.normalized * reach;
                        glass.position += cw - wrist;
                        wrist = cw;
                    }
                }
            }

            Vector3 pole = transform.right * 0.9f - Vector3.up * 0.35f - transform.forward * 0.15f;
            body.SetHand(1, wrist, b, 0.85f, 0.45f, pole);
        }

        // sequência: levanta o braço (cotovelo dobra) -> aproxima a taça -> inclina -> segura -> desce
        IEnumerator Drink()
        {
            drinking = true;
            gazePoint = body.head != null ? body.head.position + transform.forward * 1.2f - Vector3.up * 0.1f : gazePoint;

            posT = 1f;                                   // 1-2) braço sobe, cotovelo dobra, taça vai diante do peito
            yield return new WaitForSeconds(1.15f);

            tiltT = 1f;                                  // 3-6) aproxima da boca, cabeça ajusta, taça inclina
            yield return new WaitForSeconds(0.85f);

            float hold = Random.Range(1.1f, 1.9f);       // 7) permanece por um breve momento (com um golinho)
            yield return new WaitForSeconds(hold * 0.45f);
            sipT = 1f;
            yield return new WaitForSeconds(0.45f);
            sipT = 0f;
            yield return new WaitForSeconds(hold * 0.55f);

            tiltT = 0f;                                  // 8) desinclina e devolve ao colo
            yield return new WaitForSeconds(0.6f);
            posT = 0f;
            float guard = 0f;
            while (posK > 0.03f && guard < 3f) { guard += Time.deltaTime; yield return null; }

            drinking = false;
            nextDrink = Time.time + drinkEvery + Random.Range(-3f, 5f);
            gazeTimer = 0.3f;
        }
    }
}
