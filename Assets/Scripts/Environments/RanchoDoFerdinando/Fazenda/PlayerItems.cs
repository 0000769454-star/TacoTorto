using UnityEngine;
using UnityEngine.InputSystem;

namespace Rancho
{
    /// <summary>
    /// Itens do jogador no modo de andar (Tab):
    /// F pega ovo/garrafa ou ordenha a vaca; clique esquerdo atira o ovo ou bebe o leite.
    /// Segura um item por vez; fora do modo de andar o item fica escondido.
    /// </summary>
    [DefaultExecutionOrder(100)]   // depois do RanchoCharacter, para poder posar o braco
    [RequireComponent(typeof(PlayerWalker))]
    public class PlayerItems : MonoBehaviour
    {
        public GameObject splatPrefab;
        public float pickupRadius = 1.1f;
        public float milkRadius = 1.1f;
        public float throwSpeed = 8f;
        public float throwUp = 2.5f;
        public float drinkSeconds = 1.8f;

        public Pickup Held { get; private set; }
        public bool Drinking => drinkT >= 0f;
        public int MilkDrunk { get; private set; }

        PlayerWalker walker;
        RanchoCharacter body;
        float drinkT = -1f, throwT = -1f, messageUntil;
        string message = "";
        GUIStyle style;

        void Awake()
        {
            walker = GetComponent<PlayerWalker>();
            body = GetComponent<RanchoCharacter>();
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
            var item = NearestPickup();
            var cow = NearestCow();
            if (Held == null && item != null)
            {
                Held = item;
                item.enabled = false;   // sai da lista de itens no chao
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
            if (Held == null || Drinking) return;
            if (Held.kind == Pickup.Kind.Egg) Throw();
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
            egg.transform.position = transform.position + Vector3.up * 1.3f + dir * 0.45f + transform.right * 0.2f;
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
            throwT = 0f;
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

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (body == null) return;

            if (throwT >= 0f)
            {
                throwT += dt;
                if (throwT > 0.35f) throwT = -1f;
                else if (body.shoulderR) body.shoulderR.localRotation = Quaternion.Euler(Mathf.Lerp(-140f, -20f, throwT / 0.35f), 0f, 0f);
            }

            if (Held == null) { drinkT = -1f; return; }

            // Fora do modo de andar o item fica guardado (nao atrapalha a postura de tacada).
            if (!walker.Walking) { drinkT = -1f; Held.gameObject.SetActive(false); return; }
            Held.gameObject.SetActive(true);

            float lift = 0f;
            if (drinkT >= 0f)
            {
                drinkT += dt;
                lift = Mathf.Clamp01(Mathf.Min(drinkT, drinkSeconds - drinkT) / 0.35f);
            }

            // Antebraco levantado ao segurar; sobe ate a boca ao beber.
            if (body.shoulderR) body.shoulderR.localRotation = Quaternion.Euler(Mathf.Lerp(-15f, -55f, lift), 0f, Mathf.Lerp(0f, -12f, lift));
            if (body.elbowR) body.elbowR.localRotation = Quaternion.Euler(Mathf.Lerp(-70f, -105f, lift), 0f, 0f);

            if (body.handR != null)
            {
                Vector3 inHand = body.handR.position + transform.forward * 0.06f;
                Quaternion upright = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
                if (Held.kind == Pickup.Kind.Milk)
                {
                    inHand += Vector3.down * 0.08f;
                    if (lift > 0f && body.head != null)
                    {
                        // garrafa inclinada com o gargalo na boca
                        Quaternion tilt = upright * Quaternion.Euler(-115f, 0f, 0f);
                        Vector3 mouth = body.head.position + transform.forward * 0.17f;
                        inHand = Vector3.Lerp(inHand, mouth - tilt * Vector3.up * 0.3f, lift);
                        upright = Quaternion.Slerp(upright, tilt, lift);
                    }
                }
                else inHand += Vector3.up * 0.04f;
                Held.transform.SetPositionAndRotation(inHand, upright);
            }

            if (drinkT >= drinkSeconds)
            {
                drinkT = -1f;
                MilkDrunk++;
                Destroy(Held.gameObject);
                Held = null;
                Say("Leite fresquinho! Que delícia!");
            }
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
