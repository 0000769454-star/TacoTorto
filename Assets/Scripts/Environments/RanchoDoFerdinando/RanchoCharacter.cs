using UnityEngine;

namespace Rancho
{
    /// <summary>
    /// Personagem humanoide do Rancho (jogador e Ferdinando): representacao fisica e animacao.
    /// - Caminhada: pernas e bracos balancam conforme a velocidade real do corpo.
    /// - Na vez de jogar: vai ate a posicao de tacada atras do taco (contornando a mesa), se inclina,
    ///   segura o taco com a mao direita e apoia a mao esquerda no feltro (IK de dois ossos).
    /// - Depois da tacada: acompanha o golpe, volta a postura natural e, quando a vez passa
    ///   para o outro, caminha ate o seu ponto de espera.
    /// Apenas LE o estado de BilliardGame/CueController; nao altera regras, IA nem fisica.
    /// </summary>
    public class RanchoCharacter : MonoBehaviour
    {
        [Header("Esqueleto (pivos)")]
        public Transform torso;
        public Transform head;
        public Transform hipL, hipR;
        public Transform shoulderL, shoulderR;
        public Transform elbowL, elbowR;
        public Transform handL, handR;
        public float upperArmLength = 0.40f;
        public float foreArmLength = 0.40f;

        [Header("Partida")]
        [Tooltip("0 = jogador humano, 1 = Ferdinando")]
        public int playerIndex;
        public CueController cue;
        public Transform felt;
        public GameCameraRig cameraRig;
        [Tooltip("Esconde o corpo (mantem a sombra) quando a camera de mira esta dentro dele.")]
        public bool hideBodyInAimView;

        [Header("Postura de tacada")]
        public float standDistance = 1.05f;
        public float cueSideOffset = 0.13f;
        public float leanDegrees = 48f;
        public Vector2 tableHalfSize = new Vector2(1.63f, 0.96f);
        public float tableMargin = 0.30f;
        public float moveSpeed = 2.4f;
        public float turnSpeed = 220f;
        [Tooltip("Velocidade (por segundo) com que o corpo entra/sai da postura de tacada.")]
        public float stanceBlendSpeed = 1.8f;
        [Tooltip("Tolerancia (m) para continuar 'em posicao' enquanto o corpo acompanha a mira.")]
        public float holdDistance = 0.45f;
        [Tooltip("Tolerancia (graus) para continuar 'em posicao' enquanto o corpo gira junto com a mira.")]
        public float holdYaw = 30f;

        [Header("Execucao da tacada")]
        [Tooltip("Inclinacao extra do tronco no follow-through logo apos a tacada.")]
        public float strikeLungeDegrees = 7f;
        public float strikeLungeSeconds = 0.45f;

        [Header("Espera (fora da vez)")]
        [Tooltip("Para onde o personagem vai quando a vez e do outro. Vazio = fica parado.")]
        public Transform restSpot;

        [Header("Caminhada")]
        public float stride = 5.2f;
        public float legSwing = 32f;
        public float armSwing = 24f;

        /// <summary>Quando verdadeiro o personagem fica livre (andando) mesmo na vez dele.</summary>
        [HideInInspector] public bool overrideFree;

        public bool InPosition { get; private set; }
        public bool UsingCue { get; private set; }
        /// <summary>Caminhando sozinho para o ponto de espera (vez do outro).</summary>
        public bool Resting { get; private set; }
        /// <summary>0..1: quanto o corpo esta na postura de tacada (inclinado, bracos no taco).</summary>
        public float StanceWeight => ikW;
        public float Speed { get; private set; }

        CharacterController cc;
        Renderer[] renderers;
        Vector3 lastPos, torsoRestPos;
        float phase, ikW, strikeT = -1f;
        bool bodyHidden;
        CueController hooked;

        float K => Mathf.Max(0.01f, transform.lossyScale.y);

        void Start()
        {
            cc = GetComponent<CharacterController>();
            renderers = GetComponentsInChildren<Renderer>();
            lastPos = transform.position;
            if (torso != null) torsoRestPos = torso.localPosition;

            var g = BilliardGame.Instance;
            if (g != null)
            {
                if (cue == null) cue = g.cue;
                if (felt == null) felt = g.felt;
                if (cameraRig == null) cameraRig = g.cameraRig;
                if (playerIndex == 1) g.opponentReady = () => InPosition && ikW >= 0.99f;   // so taca com o corpo totalmente debrucado
            }

            if (cue != null)
            {
                hooked = cue;
                hooked.ShotFired += OnShotFired;
            }
        }

        void OnDestroy()
        {
            if (hooked != null) hooked.ShotFired -= OnShotFired;
            var g = BilliardGame.Instance;
            if (g != null && playerIndex == 1) g.opponentReady = null;
        }

        void OnShotFired()
        {
            var g = BilliardGame.Instance;
            if (g != null && g.Current == playerIndex && UsingCue) strikeT = 0f;
        }

        // ------------------------------------------------------------------
        void Update()
        {
            var g = BilliardGame.Instance;
            bool want = g != null && cue != null && cue.Target != null
                        && g.Current == playerIndex
                        && g.Phase == BilliardGame.State.Aiming
                        && (cue.State == CueController.CueState.Aiming || cue.State == CueController.CueState.Striking);

            UsingCue = want && !overrideFree;

            // Vez do outro: vai esperar no ponto de espera (libera a posicao de tacada).
            Resting = !UsingCue && !overrideFree && restSpot != null && g != null
                      && g.Current != playerIndex && g.Phase != BilliardGame.State.GameOver;

            // Enquanto o corpo e conduzido por script, o CharacterController nao pode brigar com o transform.
            if (cc != null) cc.enabled = !(UsingCue || Resting);

            if (UsingCue) MoveToStance();
            else
            {
                InPosition = false;
                if (Resting) MoveToRest();
            }
        }

        void MoveToStance()
        {
            Vector3 ball = cue.Target.Position;
            Vector3 dir = cue.Dir;
            Vector3 right = Vector3.Cross(Vector3.up, dir);
            float k = K;

            Vector3 center = felt != null ? felt.position : Vector3.zero;
            Vector2 half = tableHalfSize + Vector2.one * tableMargin;

            // Recua pela linha do taco ate sair da area da mesa.
            float d = standDistance * k;
            Vector3 hip = ball;
            for (int i = 0; i < 80; i++)
            {
                hip = ball - dir * d - right * (cueSideOffset * k);
                if (Mathf.Abs(hip.x - center.x) >= half.x || Mathf.Abs(hip.z - center.z) >= half.y) break;
                d += 0.05f;
            }
            hip.y = GroundY(hip);

            float aimYaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
            float dist = GoTo(hip, aimYaw);
            float yawErr = Mathf.Abs(Mathf.DeltaAngle(transform.eulerAngles.y, aimYaw));
            // Histerese: para ENTRAR na posicao exige precisao; depois de dentro tolera o corpo acompanhando a mira,
            // senao o ajuste da mira travaria (InputEnabled cai e a velocidade de giro e zerada).
            bool tight = dist < 0.06f && yawErr < 6f;
            bool loose = dist < holdDistance && yawErr < holdYaw;
            InPosition = InPosition ? loose : tight;
        }

        void MoveToRest()
        {
            Vector3 goal = restSpot.position;
            goal.y = GroundY(goal);
            GoTo(goal, restSpot.eulerAngles.y);
        }

        /// <summary>Caminha em direcao a goal (contornando a mesa) e alinha com finalYaw ao chegar. Retorna a distancia restante.</summary>
        float GoTo(Vector3 goal, float finalYaw)
        {
            Vector3 pos = transform.position;
            Vector3 flatPos = new Vector3(pos.x, 0f, pos.z);
            Vector3 flatGoal = new Vector3(goal.x, 0f, goal.z);
            float dist = Vector3.Distance(flatPos, flatGoal);

            Vector3 wp = NextWaypoint(flatPos, flatGoal);
            Vector3 np = Vector3.MoveTowards(flatPos, wp, moveSpeed * Time.deltaTime);
            np.y = Mathf.Lerp(pos.y, goal.y, 1f - Mathf.Exp(-10f * Time.deltaTime));
            transform.position = np;

            // Longe: olha para onde anda. Perto: alinha com a direcao final.
            float yaw = finalYaw;
            if (dist > 0.35f)
            {
                Vector3 mv = wp - flatPos;
                if (mv.sqrMagnitude > 1e-4f) yaw = Mathf.Atan2(mv.x, mv.z) * Mathf.Rad2Deg;
            }
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.Euler(0f, yaw, 0f), turnSpeed * Time.deltaTime);
            return dist;
        }

        // ------------------------------------------------------------------
        // Desvio da mesa: grafo de visibilidade com os 4 cantos de um retangulo ao redor dela.
        // ------------------------------------------------------------------
        readonly Vector2[] pathNodes = new Vector2[6];
        readonly float[] pathCost = new float[6];
        readonly int[] pathPrev = new int[6];
        readonly bool[] pathDone = new bool[6];

        Vector3 NextWaypoint(Vector3 from, Vector3 to)
        {
            if (felt == null) return to;
            float k = K;
            Vector2 c = new Vector2(felt.position.x, felt.position.z);
            // A zona de desvio precisa ficar DENTRO da folga da posicao de tacada (tableMargin),
            // senao o destino cai dentro dela, o caminho falha e o personagem atravessa a mesa.
            float clearance = Mathf.Max(0f, Mathf.Min(0.22f * k, tableMargin - 0.02f));
            Vector2 half = tableHalfSize + Vector2.one * clearance;
            Vector2 a = new Vector2(from.x, from.z);
            Vector2 goal = new Vector2(to.x, to.z);

            // Comecou dentro da zona (ex.: encostado na mesa): sai pela borda mais proxima antes de contornar.
            if (InsideRect(a, c, half))
            {
                Vector2 exit = PushOutside(a, c, half);
                return new Vector3(exit.x, 0f, exit.y);
            }
            // Destino dentro da zona: contorna ate a borda mais proxima dele e so entao entra.
            Vector2 b = InsideRect(goal, c, half) ? PushOutside(goal, c, half) : goal;

            if (!SegmentHitsRect(a, b, c, half))
                return Vector2.Distance(a, b) > 0.07f ? new Vector3(b.x, 0f, b.y) : to;

            Vector2 ch = half + Vector2.one * (0.14f * k);
            pathNodes[0] = a;
            pathNodes[1] = c + new Vector2(-ch.x, -ch.y);
            pathNodes[2] = c + new Vector2(-ch.x, ch.y);
            pathNodes[3] = c + new Vector2(ch.x, ch.y);
            pathNodes[4] = c + new Vector2(ch.x, -ch.y);
            pathNodes[5] = b;

            for (int i = 0; i < 6; i++) { pathCost[i] = float.MaxValue; pathPrev[i] = -1; pathDone[i] = false; }
            pathCost[0] = 0f;
            for (int iter = 0; iter < 6; iter++)
            {
                int u = -1; float best = float.MaxValue;
                for (int i = 0; i < 6; i++) if (!pathDone[i] && pathCost[i] < best) { best = pathCost[i]; u = i; }
                if (u < 0) break;
                pathDone[u] = true;
                for (int v = 0; v < 6; v++)
                {
                    if (pathDone[v]) continue;
                    if (SegmentHitsRect(pathNodes[u], pathNodes[v], c, half)) continue;
                    float nc = pathCost[u] + Vector2.Distance(pathNodes[u], pathNodes[v]);
                    if (nc < pathCost[v]) { pathCost[v] = nc; pathPrev[v] = u; }
                }
            }
            if (pathPrev[5] < 0) return to;

            // Reconstroi o caminho de tras para frente; pega o primeiro no (depois do inicio) ainda nao alcancado.
            int[] order = new int[6]; int n = 0;
            for (int cur = 5; cur >= 0; cur = pathPrev[cur]) { order[n++] = cur; if (cur == 0) break; }
            for (int i = n - 2; i >= 0; i--)
            {
                Vector2 node = pathNodes[order[i]];
                if (order[i] == 5 || Vector2.Distance(a, node) > 0.07f)
                    return new Vector3(node.x, 0f, node.y);
            }
            return to;
        }

        // Ponto logo fora da borda mais proxima do retangulo.
        static Vector2 PushOutside(Vector2 p, Vector2 c, Vector2 half)
        {
            if (half.x - Mathf.Abs(p.x - c.x) < half.y - Mathf.Abs(p.y - c.y))
                p.x = c.x + Mathf.Sign(p.x - c.x) * (half.x + 0.005f);
            else
                p.y = c.y + Mathf.Sign(p.y - c.y) * (half.y + 0.005f);
            return p;
        }

        static bool InsideRect(Vector2 p, Vector2 c, Vector2 half)
        {
            return Mathf.Abs(p.x - c.x) < half.x - 0.001f && Mathf.Abs(p.y - c.y) < half.y - 0.001f;
        }

        // Segmento a-b atravessa o interior do retangulo (metodo das "slabs").
        static bool SegmentHitsRect(Vector2 a, Vector2 b, Vector2 c, Vector2 half)
        {
            Vector2 d = b - a;
            float t0 = 0f, t1 = 1f;
            Vector2 mn = c - half + Vector2.one * 0.002f;
            Vector2 mx = c + half - Vector2.one * 0.002f;
            for (int axis = 0; axis < 2; axis++)
            {
                float p0 = axis == 0 ? a.x : a.y;
                float dd = axis == 0 ? d.x : d.y;
                float lo = axis == 0 ? mn.x : mn.y;
                float hi = axis == 0 ? mx.x : mx.y;
                if (Mathf.Abs(dd) < 1e-6f)
                {
                    if (p0 <= lo || p0 >= hi) return false;
                }
                else
                {
                    float ta = (lo - p0) / dd, tb = (hi - p0) / dd;
                    if (ta > tb) { float t = ta; ta = tb; tb = t; }
                    t0 = Mathf.Max(t0, ta);
                    t1 = Mathf.Min(t1, tb);
                    if (t0 >= t1) return false;
                }
            }
            return true;
        }

        float GroundY(Vector3 p)
        {
            float best = float.NegativeInfinity;
            var hits = Physics.RaycastAll(new Vector3(p.x, Mathf.Max(transform.position.y, 0.2f) + 1.5f, p.z), Vector3.down, 4f, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < hits.Length; i++)
            {
                var c = hits[i].collider;
                if (c.transform.IsChildOf(transform)) continue;
                if (c.attachedRigidbody != null) continue;
                // Nao pisa em outros personagens (CharacterController do jogador, etc.).
                if (c is CharacterController || c.GetComponentInParent<RanchoCharacter>() != null) continue;
                if (hits[i].point.y > best) best = hits[i].point.y;
            }
            return float.IsNegativeInfinity(best) ? transform.position.y : best;
        }

        // ------------------------------------------------------------------
        void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f || torso == null) return;

            Vector3 delta = transform.position - lastPos;
            delta.y = 0f;
            float inst = delta.magnitude / dt;
            Speed = Mathf.Lerp(Speed, inst, 1f - Mathf.Exp(-12f * dt));
            lastPos = transform.position;

            // mantem a postura durante o avanco da tacada (follow-through), depois volta a ficar ereto
            float targetW = ((UsingCue && InPosition) || strikeT >= 0f) ? 1f : 0f;
            ikW = Mathf.MoveTowards(ikW, targetW, dt * stanceBlendSpeed);

            // follow-through da tacada
            float lunge = 0f;
            if (strikeT >= 0f)
            {
                strikeT += dt;
                float t = strikeT / Mathf.Max(0.05f, strikeLungeSeconds);
                if (t >= 1f) strikeT = -1f;
                else lunge = Mathf.Sin(t * Mathf.PI) * strikeLungeDegrees;
            }

            // ---- caminhada
            float walkAmt = Mathf.Clamp01(Speed / 1.4f);
            phase += Speed * stride * dt;
            float s = Mathf.Sin(phase) * walkAmt;

            if (hipL) hipL.localRotation = Quaternion.Euler(s * legSwing, 0f, 0f);
            if (hipR) hipR.localRotation = Quaternion.Euler(-s * legSwing, 0f, 0f);

            float breathe = Mathf.Sin(Time.time * 1.3f) * 0.01f * (1f - walkAmt);
            float bounce = Mathf.Abs(Mathf.Sin(phase)) * 0.025f * walkAmt;
            torso.localPosition = torsoRestPos + Vector3.up * (breathe + bounce);
            torso.localRotation = Quaternion.Euler(Mathf.Lerp(0f, leanDegrees, Mathf.SmoothStep(0f, 1f, ikW)) + lunge * ikW, 0f, 0f);

            // bracos livres
            float bend = -(8f + walkAmt * 20f);
            if (shoulderL) shoulderL.localRotation = Quaternion.Euler(-s * armSwing, 0f, 0f);
            if (shoulderR) shoulderR.localRotation = Quaternion.Euler(s * armSwing, 0f, 0f);
            if (elbowL) elbowL.localRotation = Quaternion.Euler(bend, 0f, 0f);
            if (elbowR) elbowR.localRotation = Quaternion.Euler(bend, 0f, 0f);

            // ---- IK e cabeca
            if (cue != null && cue.Target != null && ikW > 0.001f)
            {
                SolveHands();
                AimHead();
            }
            else if (head != null)
            {
                head.rotation = Quaternion.Slerp(head.rotation, torso.rotation, 1f - Mathf.Exp(-8f * dt));
            }

            UpdateBodyVisibility();
        }

        void SolveHands()
        {
            Vector3 dir = cue.Dir;
            float k = K;
            Transform cr = cue.cueRoot;
            if (cr == null) return;

            Vector3 tip = cr.position;
            Vector3 cf = cr.forward;      // aponta para a ponta (para frente)

            // Mao direita: segura o taco, um pouco a frente do ombro.
            float sp = Vector3.Dot(shoulderR.position - tip, -cf);
            float sR = Mathf.Clamp(sp - 0.22f * k, 0.45f, 1.40f);
            Vector3 gripR = tip - cf * sR;

            // Mao esquerda: ponte apoiada no feltro, atras da bola.
            float topY = felt != null ? felt.position.y + felt.lossyScale.y * 0.5f : cue.Target.Position.y - DungBall.Radius;
            Vector3 bp = cue.Target.Position;
            // Ponte limitada ao alcance do braco: a mao E fica sobre a linha do taco, o mais perto da bola que o braco alcanca.
            // Se nenhum ponto da linha for alcancavel, a mao apoia no feltro, o mais perto possivel da linha.
            float bridgeGap = 0.30f;
            bool bridgeReached = true;
            float reachL = 0f, gapMax = 0.30f;
            Vector3 onFelt = new Vector3(bp.x, topY + 0.04f, bp.z);
            if (shoulderL != null)
            {
                reachL = (upperArmLength + foreArmLength) * k * 0.97f;
                float tipToBall = Mathf.Max(0f, Vector3.Dot(bp - tip, dir));
                gapMax = Mathf.Max(0.30f, tipToBall + sR - 0.30f);   // nao encosta na mao D
                bridgeReached = false;
                for (float g = 0.30f; g <= gapMax + 1e-4f; g += 0.02f)
                {
                    bridgeGap = g;
                    if (Vector3.Distance(shoulderL.position, onFelt - dir * g) <= reachL) { bridgeReached = true; break; }
                }
            }
            Vector3 bridge = onFelt - dir * bridgeGap;
            if (!bridgeReached && shoulderL != null)
            {
                Vector3 c = shoulderL.position;
                float dyF = c.y - onFelt.y;
                float rH = Mathf.Sqrt(Mathf.Max(0f, reachL * reachL - dyF * dyF));   // raio horizontal alcancavel sobre o feltro
                float gStar = Mathf.Clamp(Vector3.Dot(new Vector3(bp.x - c.x, 0f, bp.z - c.z), dir), 0.30f, gapMax);
                Vector3 q = onFelt - dir * gStar;
                Vector3 flatV = new Vector3(q.x - c.x, 0f, q.z - c.z);
                float fl = flatV.magnitude;
                bridge = new Vector3(c.x, onFelt.y, c.z) + (fl > 1e-4f ? flatV / fl * Mathf.Min(rH, fl) : Vector3.zero);
            }

            Vector3 rightV = transform.right;
            Vector3 down = Vector3.down;
            SolveArm(shoulderR, elbowR, gripR, rightV * 0.8f + down * 0.6f, ikW);
            SolveArm(shoulderL, elbowL, bridge, -rightV * 0.8f + down * 0.6f, ikW);
        }

        void SolveArm(Transform shoulder, Transform elbow, Vector3 target, Vector3 pole, float w)
        {
            if (shoulder == null || elbow == null) return;
            float k = K;
            float l1 = upperArmLength * k, l2 = foreArmLength * k;

            Vector3 s = shoulder.position;
            Vector3 toT = target - s;
            float dist = Mathf.Clamp(toT.magnitude, 0.05f, (l1 + l2) * 0.999f);
            Vector3 d = toT.sqrMagnitude > 1e-8f ? toT.normalized : Vector3.down;

            float a = (l1 * l1 - l2 * l2 + dist * dist) / (2f * dist);
            float h = Mathf.Sqrt(Mathf.Max(0f, l1 * l1 - a * a));
            Vector3 pd = Vector3.ProjectOnPlane(pole, d);
            pd = pd.sqrMagnitude > 1e-6f ? pd.normalized : Vector3.down;

            Vector3 elbowPos = s + d * a + pd * h;
            Vector3 handPos = s + d * dist;

            Vector3 up1 = (elbowPos - s).normalized;
            Quaternion rs = BoneRotation(up1);
            shoulder.rotation = Quaternion.Slerp(shoulder.rotation, rs, w);

            Vector3 up2 = (handPos - elbow.position);
            up2 = up2.sqrMagnitude > 1e-8f ? up2.normalized : up1;
            Quaternion re = BoneRotation(up2);
            elbow.rotation = Quaternion.Slerp(elbow.rotation, re, w);
        }

        // Osso aponta para -Y local; usa o "frente" do corpo como referencia de giro.
        Quaternion BoneRotation(Vector3 boneDir)
        {
            Vector3 fwd = Vector3.ProjectOnPlane(transform.forward, boneDir);
            if (fwd.sqrMagnitude < 1e-4f) fwd = Vector3.ProjectOnPlane(transform.right, boneDir);
            return Quaternion.LookRotation(fwd.normalized, -boneDir);
        }

        void AimHead()
        {
            if (head == null) return;
            Vector3 look = cue.Target.Position + cue.Dir * 0.4f;
            Vector3 v = look - head.position;
            if (v.sqrMagnitude < 1e-4f) return;
            Quaternion want = Quaternion.LookRotation(v, Vector3.up);
            Quaternion goal = Quaternion.Slerp(torso.rotation, want, Mathf.SmoothStep(0f, 1f, ikW));
            head.rotation = Quaternion.Slerp(head.rotation, goal, 1f - Mathf.Exp(-8f * Time.deltaTime));
        }

        void UpdateBodyVisibility()
        {
            if (renderers == null) return;
            bool hide = hideBodyInAimView && UsingCue && ikW > 0.3f && cameraRig != null && !cameraRig.IsOverview;
            if (hide == bodyHidden) return;
            bodyHidden = hide;
            var mode = hide ? UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly : UnityEngine.Rendering.ShadowCastingMode.On;
            for (int i = 0; i < renderers.Length; i++)
                if (renderers[i] != null) renderers[i].shadowCastingMode = mode;
        }
    }
}
