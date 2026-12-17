using UnityEngine;
using UnityEngine.InputSystem;

namespace Rancho
{
    /// <summary>
    /// Itens do jogador no modo de andar (Tab):
    /// F pega ovo/garrafa ou ordenha a vaca; clique esquerdo atira o ovo ou bebe o leite.
    /// Segura um item por vez; fora do modo de andar o item fica escondido.
    /// </summary>
    [DefaultExecutionOrder(600)]   // depois do RanchoModelSkin, para posar o braco do modelo
    [RequireComponent(typeof(PlayerWalker))]
    public class PlayerItems : MonoBehaviour
    {
        public GameObject splatPrefab;
        public float pickupRadius = 1.1f;
        public float milkRadius = 1.1f;
        public float throwSpeed = 8f;
        public float throwUp = 2.5f;
        public float drinkSeconds = 2.6f;
        public float pickSeconds = 1.1f;

        public Pickup Held { get; private set; }
        public bool Drinking => drinkT >= 0f;
        public int MilkDrunk { get; private set; }

        PlayerWalker walker;
        RanchoCharacter body;
        float drinkT = -1f, throwT = -1f, pickT = -1f, messageUntil;
        bool thrown;
        RanchoModelSkin skin;
        Vector3 pickFrom, standAt;
        string message = "";
        GUIStyle style;

        void Awake()
        {
            walker = GetComponent<PlayerWalker>();
            body = GetComponent<RanchoCharacter>();
            skin = GetComponent<RanchoModelSkin>();
        }

        void Update()
        {
            if (!walker.Walking || Jukebox.IsOpen || HelpGuide.IsOpen || PauseMenu.IsOpen) return;
            var kb = Keyboard.current;
            var mouse = Mouse.current;
            if (kb != null && kb.fKey.wasPressedThisFrame) Interact();
            if (mouse != null && mouse.leftButton.wasPressedThisFrame) UseHeld();
        }

        public void Interact()
        {
            if (pickT >= 0f) return;
            var item = NearestPickup();
            var cow = NearestCow();
            if (Held == null && item != null)
            {
                Held = item;
                item.enabled = false;   // sai da lista de itens no chao
                BeginPick();
                Say(item.kind == Pickup.Kind.Egg ? "Você pegou um ovo" : "Você pegou o leite");
            }
            else if (cow != null)
            {
                if (cow.StartMilking(transform.position)) Say("Ordenhando...");
                else if (!cow.Milking) Say("Esta vaca precisa de " + Mathf.CeilToInt(cow.SecondsToReady) + " s para ter leite");
            }
            else if (Held != null && item != null) Say("Suas mãos estão ocupadas");
        }

        public void UseHeld()
        {
            if (Held == null || Drinking || pickT >= 0f || throwT >= 0f) return;
            if (Held.kind == Pickup.Kind.Egg) 
            {
                throwT = 0f; thrown = false;
                if (walker.cameraRig != null) transform.rotation = Quaternion.Euler(0f, walker.cameraRig.walkYaw, 0f);
            }
            else drinkT = 0f;
        }

        void Throw()
        {
            var egg = Held.gameObject;
            Held = null;
            float yaw = walker.cameraRig != null ? walker.cameraRig.walkYaw : transform.eulerAngles.y;
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            Vector3 dir = transform.forward;

            egg.SetActive(true);
            // sai de onde a mao esta no momento de soltar
            egg.transform.position += dir * 0.08f;
            var col = egg.AddComponent<SphereCollider>();
            col.radius = 0.055f;
            // O ovo nao atinge o proprio jogador nem as bolas de sinuca.
            var cc = GetComponent<CharacterController>();
            if (cc != null) Physics.IgnoreCollision(col, cc);
            foreach (var ball in FindObjectsByType<DungBall>())
            {
                var bc = ball.GetComponent<Collider>();
                if (bc != null) Physics.IgnoreCollision(col, bc);
            }
            egg.AddComponent<ThrownEgg>().splatPrefab = splatPrefab;
            var rb = egg.AddComponent<Rigidbody>();
            rb.mass = 0.06f;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            // Mirando na mesa: arco calculado para cair no feltro (de perto o ovo passaria por cima).
            if (TableTarget(egg.transform.position, dir, out Vector3 target))
                rb.linearVelocity = (target - egg.transform.position - 0.5f * Physics.gravity * LobSeconds * LobSeconds) / LobSeconds;
            else
                rb.linearVelocity = dir * throwSpeed + Vector3.up * throwUp;
        }

        const float LobSeconds = 0.7f;
        const float LobRange = 7f;

        // A linha de mira cruza o feltro? Devolve o meio do trecho sobre a mesa.
        bool TableTarget(Vector3 from, Vector3 dir, out Vector3 target)
        {
            target = default;
            var g = BilliardGame.Instance;
            if (g == null || g.felt == null) return false;
            Vector3 c = g.felt.position, size = g.felt.lossyScale;
            float t0 = 0f, t1 = LobRange;
            if (!Slab(from.x, dir.x, c.x, size.x * 0.5f - 0.12f, ref t0, ref t1)) return false;
            if (!Slab(from.z, dir.z, c.z, size.z * 0.5f - 0.12f, ref t0, ref t1)) return false;
            target = from + dir * ((t0 + t1) * 0.5f);
            target.y = c.y + size.y * 0.5f;
            return true;
        }

        static bool Slab(float p, float d, float center, float half, ref float t0, ref float t1)
        {
            if (Mathf.Abs(d) < 1e-5f) return Mathf.Abs(p - center) < half;
            float a = (center - half - p) / d, b = (center + half - p) / d;
            t0 = Mathf.Max(t0, Mathf.Min(a, b));
            t1 = Mathf.Min(t1, Mathf.Max(a, b));
            return t0 < t1;
        }

        Pickup NearestPickup()
        {
            Pickup best = null;
            float bd = pickupRadius;
            foreach (var p in Pickup.OnGround)
            {
                Vector3 d = p.transform.position - transform.position;
                d.y = 0f;
                if (d.magnitude < bd) { bd = d.magnitude; best = p; }
            }
            return best;
        }

        Cow NearestCow()
        {
            Cow best = null;
            float bd = milkRadius;
            foreach (var c in FindObjectsByType<Cow>())
            {
                var col = c.GetComponent<Collider>();
                Vector3 from = transform.position + Vector3.up * 0.8f;
                Vector3 near = col != null ? col.ClosestPoint(from) : c.transform.position;
                Vector3 d = near - from;
                d.y = 0f;
                if (d.magnitude < bd) { bd = d.magnitude; best = c; }
            }
            return best;
        }

        // ---------- animacao ----------
        const float ReleaseAt = 0.22f, ThrowSeconds = 0.5f;
        static readonly RanchoModelSkin.HandShape EggShape = new RanchoModelSkin.HandShape(new Vector4(0f, 28f, 32f, 25f), new Vector3(10f, 18f, 12f));
        static readonly RanchoModelSkin.HandShape BottleShape = new RanchoModelSkin.HandShape(new Vector4(3f, 42f, 48f, 35f), new Vector3(18f, 22f, 20f));
        static readonly RanchoModelSkin.HandShape OpenShape = new RanchoModelSkin.HandShape(new Vector4(0f, 8f, 10f, 8f), new Vector3(-10f, 0f, 0f));

        void BeginPick()
        {
            pickT = 0f;
            pickFrom = Held.transform.position;
            Vector3 d = pickFrom - transform.position;
            d.y = 0f;
            float yaw = d.sqrMagnitude > 0.001f ? Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg : transform.eulerAngles.y;
            // Da um passo ate o item ficar ao alcance da mao direita.
            standAt = pickFrom - Quaternion.Euler(0f, yaw, 0f) * new Vector3(0.18f, 0f, 0.48f);
            standAt.y = transform.position.y;
            walker.busy = true;
        }

        void CancelActions()
        {
            pickT = drinkT = throwT = -1f;
            walker.busy = false;
        }

        static float Ease(float a, float b, float t) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, t));

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (body == null) return;

            // Fim do arremesso (a mao continua o movimento ja sem o ovo).
            if (Held == null)
            {
                pickT = drinkT = -1f;
                walker.busy = false;
                if (throwT >= 0f) { throwT += dt; PoseThrow(); if (throwT >= ThrowSeconds) throwT = -1f; }
                return;
            }

            // Fora do modo de andar o item fica guardado (nao atrapalha a postura de tacada).
            if (!walker.Walking) { CancelActions(); Held.gameObject.SetActive(false); return; }
            Held.gameObject.SetActive(true);
            if (skin == null || !skin.Ready)
            {
                pickT = -1f; walker.busy = false;
                Held.transform.position = transform.position + transform.rotation * new Vector3(0.25f, 1f, 0.35f);
                if (throwT >= 0f) { throwT = -1f; Throw(); }
                else if (drinkT >= 0f) FinishDrink();
                return;
            }

            bool milk = Held.kind == Pickup.Kind.Milk;
            if (pickT >= 0f) PosePick(milk, dt);
            else if (throwT >= 0f)
            {
                throwT += dt;
                Vector3 hand = PoseThrow();
                Held.transform.position = hand;
                if (throwT >= ReleaseAt && !thrown) { thrown = true; Throw(); }
            }
            else if (drinkT >= 0f) PoseDrink(dt);
            else PoseHold(milk);
        }

        // Posicao de descanso do item na frente do corpo.
        Vector3 HoldGrip() => skin.RightShoulder + transform.rotation * new Vector3(-0.02f, -0.25f, 0.27f);

        // forward = dedos, up = palma. Ovo: palma para cima. Garrafa: palma para dentro, polegar para cima.
        Quaternion HoldFrame(bool milk) => transform.rotation * Quaternion.LookRotation(
            new Vector3(-0.2f, 0f, 1f).normalized, milk ? new Vector3(-1f, 0f, -0.2f).normalized : Vector3.up);

        static float Depth(bool milk) => milk ? 0.065f : 0.055f;
        Vector3 Elbow() => transform.rotation * new Vector3(0.6f, -1f, -0.35f);

        void PlaceItem(Vector3 grip, Quaternion itemRot, bool milk)
        {
            // o pivo da garrafa fica na base; o do ovo, no centro
            Held.transform.SetPositionAndRotation(milk ? grip - itemRot * Vector3.up * 0.13f : grip, itemRot);
        }

        void PoseHold(bool milk)
        {
            Vector3 grip = HoldGrip();
            skin.PoseHand(true, grip, HoldFrame(milk), 0.09f, Depth(milk), Elbow(), 1f, milk ? BottleShape : EggShape);
            PlaceItem(grip, Quaternion.Euler(0f, transform.eulerAngles.y, 0f), milk);
        }

        // Abaixa ate o item, fecha a mao e levanta trazendo junto.
        void PosePick(bool milk, float dt)
        {
            pickT += dt;
            float u = pickT / pickSeconds;
            var cc = GetComponent<CharacterController>();
            if (u < 0.4f && cc != null && cc.enabled)
            {
                Vector3 step = standAt - transform.position;
                step.y = 0f;
                cc.Move(Vector3.ClampMagnitude(step, 2.5f * dt));
            }
            Vector3 look = pickFrom - transform.position;
            look.y = 0f;
            if (u < 0.5f && look.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation,
                    Quaternion.LookRotation(Quaternion.Euler(0f, -18f, 0f) * look), 540f * dt);

            float down = Ease(0f, 0.45f, u) * (1f - Ease(0.55f, 1f, u));
            float lift = Ease(0.55f, 1f, u);
            skin.Crouch(0.48f * down, 62f * down);
            skin.TiltHead(-20f * down);

            Vector3 ground = pickFrom + Vector3.up * (milk ? 0.13f : 0f);
            Vector3 grip = Vector3.Lerp(ground, HoldGrip(), lift);
            Quaternion from = milk ? HoldFrame(true)
                : transform.rotation * Quaternion.LookRotation(new Vector3(0f, -0.7f, 0.7f), new Vector3(0f, -0.7f, -0.7f));
            var shape = RanchoModelSkin.HandShape.Lerp(OpenShape, milk ? BottleShape : EggShape, Ease(0.38f, 0.52f, u));
            skin.PoseHand(true, grip, Quaternion.Slerp(from, HoldFrame(milk), lift), 0.09f, Depth(milk), Elbow(), Ease(0f, 0.4f, u), shape);

            if (u < 0.5f) Held.transform.position = pickFrom;
            else PlaceItem(grip, Quaternion.Euler(0f, transform.eulerAngles.y, 0f), milk);

            if (u >= 1f) { pickT = -1f; walker.busy = false; }
        }

        // Leva o gargalo a boca, vira a garrafa aos poucos com goles e abaixa.
        void PoseDrink(float dt)
        {
            drinkT += dt;
            float raise = Ease(0f, 0.55f, drinkT) * (1f - Ease(drinkSeconds - 0.5f, drinkSeconds, drinkT));
            float pour = Ease(0.45f, drinkSeconds - 0.5f, drinkT);
            float gulp = Mathf.Sin(drinkT * 11f) * 2f * raise;
            float headTilt = -(10f + 16f * pour) * raise + gulp;
            skin.TiltHead(headTilt);

            Quaternion yaw = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
            Quaternion tilt = yaw * Quaternion.Euler(-Mathf.Lerp(95f, 130f, pour) - gulp, 0f, 0f);
            Vector3 mouth = skin.HeadPosition + yaw * Quaternion.Euler(headTilt, 0f, 0f) * new Vector3(0f, 0.06f, 0.14f);
            Quaternion rot = Quaternion.Slerp(yaw, tilt, raise);
            // base -> gargalo = 0,30 m; a mao segura a 0,13 m da base
            Vector3 atMouth = mouth - tilt * Vector3.up * 0.17f;
            Vector3 grip = Vector3.Lerp(HoldGrip(), atMouth, raise) + transform.forward * (Mathf.Sin(raise * Mathf.PI) * 0.08f);

            Quaternion frame = rot * Quaternion.Inverse(yaw) * HoldFrame(true);
            Vector3 pole = transform.rotation * Vector3.Lerp(new Vector3(0.6f, -1f, -0.35f), new Vector3(1f, -0.6f, 0.3f), raise);
            skin.PoseHand(true, grip, frame, 0.09f, Depth(true), pole, 1f, BottleShape);
            PlaceItem(grip, rot, true);

            if (drinkT >= drinkSeconds) FinishDrink();
        }

        void FinishDrink()
        {
            drinkT = -1f;
            MilkDrunk++;
            Destroy(Held.gameObject);
            Held = null;
            Say("Leite fresquinho! Que delícia!");
        }

        // Arremesso por cima: puxa atras da cabeca, lanca para frente e relaxa. Devolve o ponto da mao.
        Vector3 PoseThrow()
        {
            if (skin == null || !skin.Ready) return transform.position;
            float wind = Ease(0f, 0.16f, throwT), swing = Ease(0.16f, 0.3f, throwT);
            Vector3 local = Vector3.Lerp(new Vector3(-0.02f, -0.25f, 0.27f), new Vector3(0.12f, 0.18f, -0.12f), wind);
            local = Vector3.Lerp(local, new Vector3(-0.05f, 0.02f, 0.45f), swing);
            Vector3 grip = skin.RightShoulder + transform.rotation * local;
            Quaternion frame = transform.rotation * Quaternion.Slerp(
                Quaternion.LookRotation(Vector3.up, Vector3.forward), Quaternion.LookRotation(Vector3.forward, Vector3.down), swing);
            float w = 1f - Ease(0.34f, ThrowSeconds, throwT);
            skin.PoseHand(true, grip, frame, 0.09f, 0.055f, Elbow() + transform.right, w,
                thrown ? OpenShape : EggShape);
            return grip;
        }

        void Say(string text)
        {
            message = text;
            messageUntil = Time.time + 2.5f;
        }

        void OnGUI()
        {
            if (!walker.Walking || Jukebox.IsOpen || HelpGuide.IsOpen || PauseMenu.IsOpen) return;
            if (style == null) style = new GUIStyle(GUI.skin.label) { fontSize = 17, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };

            string hint = "";
            var cow = NearestCow();
            if (cow != null && cow.Milking) hint = "Ordenhando... " + Mathf.RoundToInt(cow.Progress * 100f) + "%";
            else if (Time.time < messageUntil) hint = message;
            else if (Held != null && Held.kind == Pickup.Kind.Egg)
            {
                float yaw = walker.cameraRig != null ? walker.cameraRig.walkYaw : transform.eulerAngles.y;
                bool atTable = TableTarget(transform.position + Vector3.up * 1.3f, Quaternion.Euler(0f, yaw, 0f) * Vector3.forward, out _);
                hint = atTable ? "[Clique] Atirar o ovo na mesa (pode virar bola!)" : "[Clique] Atirar o ovo";
            }
            else if (Held != null) hint = "[Clique] Beber o leite";
            else
            {
                var item = NearestPickup();
                if (item != null) hint = item.kind == Pickup.Kind.Egg ? "[F] Pegar ovo" : "[F] Pegar leite";
                else if (cow != null) hint = "[F] Ordenhar a vaca";
            }
            if (hint.Length == 0) return;

            float s = Screen.height / 720f;
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(s, s, 1f));
            Rect r = new Rect(Screen.width / s * 0.5f - 220f, 720f - 140f, 440f, 34f);
            Color old = GUI.color;
            GUI.color = new Color(0.08f, 0.05f, 0.03f, 0.7f);
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = new Color(1f, 0.9f, 0.6f, 1f);
            GUI.Label(r, hint, style);
            GUI.color = old;
        }
    }
}
