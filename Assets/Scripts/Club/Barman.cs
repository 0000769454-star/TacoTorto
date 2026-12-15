using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TacoTorto.Game;
using TacoTorto.Core;

namespace TacoTorto.Club
{
    /// <summary>
    /// O barman: modelo com esqueleto, braços guiados por cinemática inversa e um preparo próprio para cada receita.
    /// Os objetos andam junto com as mãos; nada muda de lugar sozinho.
    /// </summary>
    [DefaultExecutionOrder(65)]
    public class Barman : MonoBehaviour
    {
        public const float Y = 1.112f;                  // tampo do balcão
        const float HomeX = -0.9f, StandZ = -4.34f;
        public static Barman Instance { get; private set; }

        public bool Busy { get; private set; }
        /// <summary>O que ele está fazendo agora (legenda).</summary>
        public string Caption { get; private set; } = "";
        public float LastPrepSeconds { get; private set; }
        public bool Talking;
        public float BodyX => bodyX;
        public ClubProps.GlassProp Served { get; private set; }
        public Vector3 ServeSpot => new Vector3(-0.9f, Y, -3.5f);

        class HandState
        {
            public ArmIK ik;
            public Vector3 pos, fingers, palm; public float curl, weight;
            public Transform held; public float gripY; public float offset = 0.028f; public Quaternion heldRot = Quaternion.identity;
        }

        readonly HandState[] hand = new HandState[2];      // 0 = esquerda (-x), 1 = direita (+x)
        Animator anim; SkinnedMeshRenderer face;
        Transform body, head;
        int jaw = -1, blinkL = -1, blinkR = -1, smileL = -1, smileR = -1;
        float nextBlink, blinkT = -1f, bodyX = HomeX, mouth, look;
        string animState = "Idle";

        Transform station, temp;
        GameObject shaker, knife, board, bucket, sugar, muddler, spoon, jigger, blender, scoop, stream, cloth;
        readonly Dictionary<string, GameObject> bottles = new Dictionary<string, GameObject>();
        Vector3 bottleHome;
        readonly Vector3 glassShelf = new Vector3(-0.5f, Y, -4.0f), work = new Vector3(-0.9f, Y, -3.9f), boardAt = new Vector3(-0.6f, Y, -3.9f),
            iceAt = new Vector3(-0.32f, Y, -3.92f), shakerAt = new Vector3(-1.12f, Y, -3.9f), sugarAt = new Vector3(-0.45f, Y, -3.73f),
            knifeAt = new Vector3(-0.5f, Y + 0.012f, -4.0f), spoonAt = new Vector3(-0.72f, Y, -4.01f), muddlerAt = new Vector3(-0.82f, Y, -4.01f),
            jiggerAt = new Vector3(-1.05f, Y, -4.01f), fruitAt = new Vector3(-0.24f, Y, -3.76f), blenderAt = new Vector3(-1.3f, Y, -3.82f);

        void Awake() { Instance = this; }
        void OnDestroy() { if (Instance == this) Instance = null; }

        void Start()
        {
            var prefab = Resources.Load<GameObject>("Club/Barman");
            if (prefab == null) { Debug.LogWarning("[Barman] Resources/Club/Barman não encontrado."); enabled = false; return; }
            body = Instantiate(prefab, new Vector3(HomeX, 0f, StandZ), Quaternion.identity, transform).transform;
            body.name = "Barman";
            anim = body.GetComponent<Animator>(); anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            face = body.GetComponentInChildren<SkinnedMeshRenderer>(); face.updateWhenOffscreen = true;
            head = ArmIK.Deep(body, "Bip01 Head");
            for (int i = 0; i < face.sharedMesh.blendShapeCount; i++)
            {
                string n = face.sharedMesh.GetBlendShapeName(i);
                if (n.EndsWith("JawOpen")) jaw = i;
                else if (n.EndsWith("EyeBlinkLeft")) blinkL = i; else if (n.EndsWith("EyeBlinkRight")) blinkR = i;
                else if (n.EndsWith("MouthSmileLeft")) smileL = i; else if (n.EndsWith("MouthSmileRight")) smileR = i;
            }
            for (int i = 0; i < 2; i++) hand[i] = new HandState { ik = new ArmIK(body, i == 0), pos = Rest(i), fingers = Fingers(i), palm = Vector3.down };

            var lamp = new GameObject("Luz_Do_Balcao").AddComponent<Light>();
            lamp.transform.SetParent(transform, false); lamp.transform.position = new Vector3(-0.9f, 2.02f, -3.62f);
            lamp.type = LightType.Point; lamp.color = new Color(1f, 0.82f, 0.6f); lamp.intensity = 0.7f; lamp.range = 2.1f; lamp.shadows = LightShadows.None;

            station = new GameObject("Estacao_Do_Bar").transform; station.SetParent(transform, false);
            temp = new GameObject("Preparo").transform; temp.SetParent(transform, false);
            ClearCounter();
            board = Put(ClubProps.Board(), boardAt);
            knife = Put(ClubProps.Knife(), knifeAt, Quaternion.Euler(0f, 0f, 90f));
            bucket = Put(ClubProps.IceBucket(), iceAt);
            sugar = Put(ClubProps.SugarBowl(), sugarAt);
            shaker = Put(ClubProps.Shaker(), shakerAt);
            spoon = Put(ClubProps.Spoon(), spoonAt);
            muddler = Put(ClubProps.Muddler(), muddlerAt);
            jigger = Put(ClubProps.Jigger(), jiggerAt);
            Put(ClubProps.Lime(), fruitAt); Put(ClubProps.Lime(), fruitAt + new Vector3(0.055f, 0f, 0.02f));
            Put(ClubProps.Lemon(), fruitAt + new Vector3(0.02f, 0f, 0.07f)); Put(ClubProps.Orange(), fruitAt + new Vector3(0.09f, 0f, -0.05f));
            // fileira de garrafas à esquerda dele
            string[] rail = { "GIN", "RUM", "VODCA", "BOURBON" };
            for (int i = 0; i < rail.Length; i++) Put(ClubProps.Bottle(rail[i], ClubProps.Hex("#DDE8E8")), new Vector3(-1.68f + i * 0.095f, Y, -4.0f));
            bottleHome = new Vector3(-1.66f, Y, -3.84f);
        }

        GameObject Put(GameObject g, Vector3 at, Quaternion? rot = null)
        {
            g.transform.SetParent(station, false); g.transform.position = at; g.transform.rotation = rot ?? Quaternion.identity;
            return g;
        }

        /// <summary>Tira da área de trabalho a decoração do balcão (só esconde; volta ao recarregar a cena).</summary>
        static void ClearCounter()
        {
            var club = GameObject.Find("Clube_Premium");
            if (club == null) return;
            var area = new Bounds(new Vector3(-0.95f, Y + 0.2f, -3.72f), new Vector3(1.9f, 0.4f, 0.78f));
            foreach (var r in club.GetComponentsInChildren<Renderer>())
                if (r.bounds.size.x < 0.5f && r.bounds.size.y < 0.6f && area.Contains(r.bounds.center)) r.enabled = false;
        }

        Vector3 Rest(int h) => new Vector3(bodyX + (h == 0 ? -0.2f : 0.2f), Y + 0.04f, -3.98f);
        static Vector3 Fingers(int h) => new Vector3(h == 0 ? 0.3f : -0.3f, -0.15f, 1f).normalized;
        static Vector3 SidePalm(int h) => new Vector3(h == 0 ? 1f : -1f, -0.15f, 0f).normalized;

        // ------------------------------------------------------------------ atualização
        void LateUpdate()
        {
            if (body == null) return;
            float dt = Time.deltaTime; if (dt <= 0f) return;

            string want = Talking ? "Talk" : "Idle";
            if (want != animState) { animState = want; anim.CrossFadeInFixedTime(want, 0.5f); }

            // o corpo se desloca de lado para alcançar o que está usando
            float tx = HomeX;
            if (Busy && (hand[0].weight > 0.3f || hand[1].weight > 0.3f))
                tx = Mathf.Clamp((hand[0].pos.x + hand[1].pos.x) * 0.5f, -1.38f, -0.48f);
            bodyX = Mathf.MoveTowards(bodyX, tx, dt * 0.75f);
            body.position = new Vector3(bodyX, 0f, StandZ);

            foreach (var h in hand)
            {
                h.ik.palmOffset = Mathf.MoveTowards(h.ik.palmOffset, h.offset, dt * 0.12f);
                h.ik.target = h.pos; h.ik.fingersDir = h.fingers; h.ik.palmDir = h.palm; h.ik.curl = h.curl; h.ik.weight = h.weight;
                h.ik.Apply(body);
                if (h.held != null) { h.held.rotation = h.heldRot; h.held.position = h.pos - h.heldRot * new Vector3(0f, h.gripY, 0f); }
            }

            // cabeça: olha o cliente quando conversa
            var cam = Camera.main;
            look = Mathf.MoveTowards(look, Talking && cam != null ? 1f : 0f, dt * 1.5f);
            if (look > 0.01f && head != null && cam != null)
            {
                Vector3 to = cam.transform.position - head.position;
                float yaw = Mathf.Clamp(Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, -45f, 45f);
                head.rotation = Quaternion.AngleAxis(yaw * look * 0.8f, Vector3.up) * head.rotation;
            }
            Face(dt);
        }

        void Face(float dt)
        {
            mouth = Mathf.MoveTowards(mouth, Talking ? Mathf.PerlinNoise(Time.time * 8f, 0.3f) * 34f : 0f, dt * 260f);
            if (jaw >= 0) face.SetBlendShapeWeight(jaw, mouth);
            if (smileL >= 0) { face.SetBlendShapeWeight(smileL, 14f); face.SetBlendShapeWeight(smileR, 14f); }
            if (Time.time >= nextBlink) { blinkT = 0f; nextBlink = Time.time + UnityEngine.Random.Range(2.4f, 5.6f); }
            if (blinkT < 0f) return;
            blinkT += dt / 0.17f; float w = blinkT >= 1f ? 0f : Mathf.Sin(blinkT * Mathf.PI) * 100f;
            if (blinkL >= 0) face.SetBlendShapeWeight(blinkL, w); if (blinkR >= 0) face.SetBlendShapeWeight(blinkR, w);
            if (blinkT >= 1f) blinkT = -1f;
        }

        // ------------------------------------------------------------------ movimentos básicos
        static float S(float k) => k * k * (3f - 2f * k);

        static IEnumerator Run(float seconds, Action<float> step)
        {
            float t = 0f;
            while (t < seconds) { t += Time.deltaTime; step(Mathf.Clamp01(t / seconds)); yield return null; }
        }

        /// <summary>Leva a mão ao alvo em arco, sem teletransporte.</summary>
        IEnumerator Move(int i, Vector3 to, float seconds, Vector3? fingers = null, Vector3? palm = null, float curl = -1f, float arc = 0.06f)
        {
            var h = hand[i];
            Vector3 from = h.pos, f0 = h.fingers, p0 = h.palm; float c0 = h.curl, w0 = h.weight;
            Vector3 f1 = fingers ?? Fingers(i), p1 = palm ?? SidePalm(i); float c1 = curl < 0f ? h.curl : curl;
            return Run(seconds, k =>
            {
                float s = S(k);
                h.pos = Vector3.Lerp(from, to, s) + Vector3.up * Mathf.Sin(s * Mathf.PI) * arc;
                h.fingers = Vector3.Slerp(f0, f1, s); h.palm = Vector3.Slerp(p0, p1, s);
                h.curl = Mathf.Lerp(c0, c1, s); h.weight = Mathf.Max(w0, S(Mathf.Clamp01(k * 1.6f)));
            });
        }

        /// <summary>A mão vai até o objeto, fecha os dedos e passa a carregá-lo.</summary>
        IEnumerator Grab(int i, GameObject obj, float gripY, float seconds = 0.6f)
        {
            var h = hand[i];
            // garrafas, copos e a coqueteleira são largos: a palma fica mais afastada e os dedos fecham menos
            string n = obj.name;
            bool wide = n.StartsWith("Garrafa") || n.StartsWith("Copo") || n.StartsWith("Coqueteleira") || n.StartsWith("Liquidificador");
            h.offset = wide ? 0.058f * Mathf.Max(0.7f, obj.transform.localScale.x) : 0.028f;
            yield return Move(i, obj.transform.position + Vector3.up * gripY, seconds, null, null, 0.2f);
            float closed = wide ? 0.6f : 1f;
            yield return Run(0.18f, k => h.curl = Mathf.Lerp(0.2f, closed, k));
            h.held = obj.transform; h.gripY = gripY; h.heldRot = obj.transform.rotation;
        }

        /// <summary>Leva o objeto segurado até o lugar (base), solta e abre a mão.</summary>
        IEnumerator Place(int i, Vector3 baseAt, float seconds = 0.6f, Quaternion? rot = null)
        {
            var h = hand[i];
            Quaternion r0 = h.heldRot, r1 = rot ?? Quaternion.identity; float gy = h.gripY;
            Vector3 from = h.pos, to = baseAt + r1 * new Vector3(0f, gy, 0f);
            yield return Run(seconds, k => { float s = S(k); h.pos = Vector3.Lerp(from, to, s) + Vector3.up * Mathf.Sin(s * Mathf.PI) * 0.07f; h.heldRot = Quaternion.Slerp(r0, r1, s); });
            if (h.held != null) { h.held.position = baseAt; h.held.rotation = r1; }
            h.held = null; h.offset = 0.028f;
            float was = h.curl;
            yield return Run(0.16f, k => h.curl = Mathf.Lerp(was, 0.15f, k));
        }

        IEnumerator Relax(float seconds = 0.6f)
        {
            Vector3 a = hand[0].pos, b = hand[1].pos; float wa = hand[0].weight, wb = hand[1].weight;
            yield return Run(seconds, k =>
            {
                float s = S(k);
                hand[0].pos = Vector3.Lerp(a, Rest(0), s); hand[1].pos = Vector3.Lerp(b, Rest(1), s);
                hand[0].weight = Mathf.Lerp(wa, 0f, s); hand[1].weight = Mathf.Lerp(wb, 0f, s);
                hand[0].curl = Mathf.Lerp(hand[0].curl, 0f, s); hand[1].curl = Mathf.Lerp(hand[1].curl, 0f, s);
            });
        }

        // ------------------------------------------------------------------ preparo
        ClubProps.GlassProp glass, mixing;
        Color d_juice;
        Color mix, finalColor; float mixMl, totalMl, fillTarget;

        void Say(string text) { Caption = text; }

        /// <summary>Prepara a bebida inteira e a deixa no balcão, do lado do cliente.</summary>
        public IEnumerator Prepare(Drink d)
        {
            if (Busy) yield break;
            Busy = true; Talking = false;
            float start = Time.time;
            Clean();
            mix = d.liquid; finalColor = d.liquid; mixMl = 0f; totalMl = 0f; foreach (var p in d.parts) totalMl += p.ml;
            fillTarget = d.glass == GlassType.Wine && d.method == Method.Pour ? 0.5f : (d.ice ? 0.82f : 0.86f);

            glass = ClubProps.MakeGlass(d.glass); glass.root.transform.SetParent(temp, false); glass.root.transform.position = glassShelf;
            Say("Escolhe o copo");
            yield return Grab(1, glass.root, glass.height * 0.45f, 0.8f);
            yield return Place(1, work, 0.8f);

            switch (d.method)
            {
                case Method.MuddleBuild: yield return MuddleBuild(d); break;
                case Method.Build: yield return Build(d); break;
                case Method.Shake: yield return Shake(d); break;
                case Method.Stir: yield return Stir(d); break;
                case Method.Blend: yield return Blend(d); break;
                default: yield return Wine(d); break;
            }

            yield return Finish(d);
            if (Time.time - start < 16f) { yield return Wipe(16f - (Time.time - start)); }

            glass.SetLiquid(glass.Level, d.liquid);
            Say("Serve: " + d.name);
            yield return Grab(1, glass.root, glass.height * 0.45f, 0.7f);
            yield return Place(1, ServeSpot, 1.3f);
            yield return Relax(0.8f);
            LastPrepSeconds = Time.time - start;
            Served = glass; Caption = ""; Busy = false;
        }

        /// <summary>O cliente pegou o copo: a bancada volta a ficar livre.</summary>
        public void TakeServed() { Served = null; }

        public void Clean()
        {
            for (int i = temp.childCount - 1; i >= 0; i--) Destroy(temp.GetChild(i).gameObject);
            foreach (var b in bottles.Values) if (b != null) Destroy(b);
            bottles.Clear(); Served = null; glass = null; mixing = null; blender = null; stream = null; scoop = null; cloth = null;
        }

        GameObject BottleFor(Ingredient p)
        {
            GameObject b;
            if (bottles.TryGetValue(p.bottle, out b) && b != null) return b;
            b = ClubProps.Bottle(p.bottle, p.color);
            if (p.bottle == "ANGOSTURA") b.transform.localScale = Vector3.one * 0.55f;
            b.transform.SetParent(transform, false); b.transform.position = bottleHome + Vector3.right * (bottles.Count % 4) * 0.085f;
            bottles[p.bottle] = b;
            return b;
        }

        Ingredient Part(Drink d, string bottle) { foreach (var p in d.parts) if (p.bottle == bottle) return p; return null; }

        /// <summary>Pega a garrafa, inclina sobre o recipiente (o nível sobe) e devolve.</summary>
        IEnumerator Pour(Ingredient p, ClubProps.GlassProp into, float seconds)
        {
            Say("Despeja " + p.name);
            var b = BottleFor(p);
            Vector3 home = b.transform.position;
            float scale = b.transform.localScale.y, gripY = 0.11f * scale, mouthUp = 0.29f * scale;
            yield return Grab(0, b, gripY, 0.65f);
            var h = hand[0];
            Vector3 mouthAt = into.root.transform.position + Vector3.up * (into.height * into.root.transform.localScale.y + 0.055f);
            Quaternion tilt = Quaternion.AngleAxis(-112f, Vector3.forward);
            Vector3 overUpright = mouthAt - Vector3.up * (mouthUp - gripY) + Vector3.left * 0.07f, overTilted = mouthAt - tilt * new Vector3(0f, mouthUp - gripY, 0f);
            yield return Move(0, overUpright, 0.6f, null, null, 0.6f);
            Vector3 from = h.pos;
            yield return Run(0.45f, k => { float s = S(k); h.heldRot = Quaternion.Slerp(Quaternion.identity, tilt, s); h.pos = Vector3.Lerp(from, overTilted, s); });

            float startLevel = into.Level;
            float add = totalMl > 0f ? fillTarget * (into == mixing ? 0.8f : (into.type == GlassType.Highball && blender != null ? 0.9f : 1f)) * p.ml / totalMl * (into.liquidMesh != null && HasIce(into) ? 0.8f : 1f) : 0.2f;
            if (totalMl > 0f) { mix = mixMl <= 0f ? p.color : Color.Lerp(mix, p.color, p.ml / (mixMl + p.ml)); mixMl += p.ml; }
            Stream(mouthAt, into, p.color, true);
            yield return Run(seconds, k => { into.SetLiquid(startLevel + add * k, mix); Stream(mouthAt, into, p.color, true); });
            Stream(mouthAt, into, p.color, false);

            yield return Run(0.4f, k => { float s = S(k); h.heldRot = Quaternion.Slerp(tilt, Quaternion.identity, s); h.pos = Vector3.Lerp(overTilted, overUpright, s); });
            yield return Place(0, home, 0.6f);
        }

        static bool HasIce(ClubProps.GlassProp g) => g.root.transform.Find("Gelo") != null;

        void Stream(Vector3 mouthAt, ClubProps.GlassProp into, Color c, bool on)
        {
            if (stream == null)
            {
                stream = ClubProps.Prim(temp, PrimitiveType.Cylinder, "Jato", ClubProps.Solid(c, 0.9f), Vector3.zero, Vector3.one);
            }
            stream.SetActive(on);
            if (!on) return;
            float bottom = into.root.transform.position.y + into.SurfaceY * into.root.transform.localScale.y;
            float len = Mathf.Max(0.01f, mouthAt.y - bottom);
            stream.GetComponent<Renderer>().sharedMaterial = ClubProps.Solid(c, 0.9f);
            stream.transform.position = new Vector3(mouthAt.x, mouthAt.y - len * 0.5f, mouthAt.z);
            stream.transform.localScale = new Vector3(0.0055f, len * 0.5f, 0.0055f);
        }

        /// <summary>Pega gelo no balde com a pinça e solta os cubos no recipiente.</summary>
        IEnumerator Ice(Transform into, float depth, int cubes, int rounds)
        {
            Say("Coloca o gelo");
            for (int r = 0; r < rounds; r++)
            {
                yield return Move(1, iceAt + Vector3.up * 0.17f, 0.45f, new Vector3(-0.2f, -0.8f, 0.5f), Vector3.left, 0.5f);
                var carried = new List<Transform>();
                for (int c = 0; c < cubes; c++)
                {
                    var g = ClubProps.IceCube(); g.name = "Gelo"; g.transform.SetParent(hand[1].ik.Hand, true);
                    g.transform.position = hand[1].pos + new Vector3((c - 1) * 0.014f, -0.015f * (c % 2), 0f); carried.Add(g.transform);
                }
                AudioManager.Click();
                yield return Move(1, into.position + Vector3.up * (depth + 0.1f), 0.55f, new Vector3(-0.3f, -0.6f, 0.6f), Vector3.left, 0.5f);
                var from = new Vector3[cubes];
                for (int c = 0; c < cubes; c++) { from[c] = carried[c].position; carried[c].SetParent(into, true); }
                yield return Run(0.28f, k =>
                {
                    for (int c = 0; c < carried.Count; c++)
                    {
                        float a = (c * 2.4f + r * 1.3f);
                        Vector3 end = into.position + new Vector3(Mathf.Cos(a) * 0.014f, depth * 0.28f + (r * cubes + c) * depth * 0.1f, Mathf.Sin(a) * 0.014f);
                        carried[c].position = Vector3.Lerp(from[c], end, k * k);
                        carried[c].rotation = Quaternion.Euler(c * 31f, r * 47f + c * 19f, 12f * c);
                    }
                });
            }
        }

        /// <summary>Corta a fruta na tábua: uma mão segura, a outra usa a faca.</summary>
        IEnumerator Cut(GameObject fruit, Func<GameObject> piece, int pieces, List<GameObject> result, string what)
        {
            Say("Corta " + what);
            fruit.transform.SetParent(temp, false); fruit.transform.position = fruitAt + new Vector3(-0.01f, 0f, 0.01f);
            Vector3 onBoard = boardAt + new Vector3(0f, 0.022f, 0f);
            yield return Grab(0, fruit, 0.025f, 0.55f);
            yield return Place(0, onBoard, 0.6f);
            yield return Move(0, onBoard + new Vector3(-0.035f, 0.05f, 0f), 0.3f, new Vector3(0.7f, -0.5f, 0.4f), Vector3.down, 0.45f);
            Quaternion knifeRot = Quaternion.Euler(0f, -12f, 0f);
            yield return Grab(1, knife, 0.01f, 0.55f);
            var h = hand[1];
            Vector3 above = onBoard + new Vector3(0.012f, 0.09f, -0.03f); Quaternion r0 = h.heldRot; Vector3 p0 = h.pos;
            yield return Run(0.4f, k => { h.pos = Vector3.Lerp(p0, above, S(k)); h.heldRot = Quaternion.Slerp(r0, knifeRot, S(k)); });
            for (int i = 0; i < 4; i++)
            {
                float x = -0.006f + i * 0.008f;
                yield return Run(0.42f, k => h.pos = above + new Vector3(x, -0.058f * Mathf.Sin(k * Mathf.PI), 0.022f * (k - 0.5f)));
            }
            fruit.SetActive(false);
            for (int i = 0; i < pieces; i++)
            {
                var g = piece(); g.transform.SetParent(temp, false);
                g.transform.position = onBoard + new Vector3(-0.035f + i * 0.035f, 0.006f, 0.01f * (i % 2));
                result.Add(g);
            }
            yield return Place(1, knifeAt, 0.55f, Quaternion.Euler(0f, 0f, 90f));
        }

        /// <summary>Leva um pedacinho (fruta, hortelã, cereja...) da bancada até o ponto.</summary>
        IEnumerator Carry(GameObject item, Vector3 to, Transform parent, float seconds = 0.45f)
        {
            yield return Move(1, item.transform.position + Vector3.up * 0.015f, seconds, new Vector3(-0.2f, -0.7f, 0.6f), Vector3.left, 0.7f, 0.04f);
            var h = hand[1]; h.held = item.transform; h.gripY = 0.012f; h.heldRot = item.transform.rotation;
            yield return Move(1, to + Vector3.up * 0.05f, seconds, new Vector3(-0.2f, -0.7f, 0.6f), Vector3.left, 0.7f, 0.08f);
            h.held = null;
            Vector3 a = item.transform.position;
            item.transform.SetParent(parent, true);
            yield return Run(0.2f, k => item.transform.position = Vector3.Lerp(a, to, k * k));
        }

        /// <summary>Espreme meio limão sobre o recipiente.</summary>
        IEnumerator Squeeze(ClubProps.GlassProp into, Ingredient p)
        {
            Say("Espreme o limão");
            var half = p != null && p.name.Contains("siciliano") ? ClubProps.Lemon() : ClubProps.Lime();
            half.transform.localScale = new Vector3(1f, 0.75f, 1f); half.transform.SetParent(temp, false); half.transform.position = boardAt + Vector3.up * 0.022f;
            yield return Grab(1, half, 0.02f, 0.5f);
            Vector3 over = into.root.transform.position + Vector3.up * (into.height + 0.075f);
            yield return Move(1, over, 0.55f, new Vector3(-1f, 0f, 0.3f), Vector3.down, 1f);
            float start = into.Level; var h = hand[1];
            float add = p != null && totalMl > 0f ? fillTarget * p.ml / totalMl : 0.05f;
            if (p != null && totalMl > 0f) { mix = mixMl <= 0f ? p.color : Color.Lerp(mix, p.color, p.ml / (mixMl + p.ml)); mixMl += p.ml; }
            var col = p != null ? p.color : ClubProps.Hex("#CBDA78");
            yield return Run(1.4f, k => { h.curl = 0.75f + Mathf.Sin(k * Mathf.PI * 5f) * 0.25f; into.SetLiquid(start + add * k, mix); Stream(over + Vector3.down * 0.03f, into, col, k < 0.95f); });
            Stream(over, into, col, false);
            yield return Place(1, boardAt + new Vector3(0.08f, 0.022f, 0.04f), 0.5f);
        }

        IEnumerator Sugar(Transform into, float depth, int spoons, string what)
        {
            Say(what);
            yield return Grab(1, spoon, 0.2f, 0.55f);
            for (int i = 0; i < spoons; i++)
            {
                yield return Move(1, sugarAt + Vector3.up * 0.23f, 0.4f, null, null, 1f);
                var grain = ClubProps.Prim(spoon.transform, PrimitiveType.Sphere, "Acucar", ClubProps.Solid("#FBF8F0", 0.15f), new Vector3(0f, 0.014f, 0f), Vector3.one * 0.016f);
                yield return Move(1, into.position + Vector3.up * (depth + 0.19f), 0.45f, null, null, 1f);
                var h = hand[1];
                yield return Run(0.35f, k => h.heldRot = Quaternion.AngleAxis(Mathf.Sin(k * Mathf.PI) * 55f, Vector3.forward));
                Destroy(grain);
            }
            yield return Place(1, spoonAt, 0.5f);
        }

        IEnumerator Muddle(ClubProps.GlassProp g, float seconds, float juice = 0f)
        {
            Say("Macera devagar, sem triturar");
            yield return Move(0, g.root.transform.position + new Vector3(-0.01f, g.height * 0.35f, 0f), 0.45f, null, null, 0.85f);
            yield return Grab(1, muddler, 0.19f, 0.55f);
            var h = hand[1];
            Vector3 top = g.root.transform.position + Vector3.up * (g.height + 0.17f);
            yield return Move(1, top, 0.45f, null, null, 1f);
            float level = g.Level;
            yield return Run(seconds, k =>
            {
                if (juice > 0f) { mix = d_juice; g.SetLiquid(level + juice * k, mix); } // o sumo sai conforme macera
                float a = k * seconds * 7.5f;
                h.pos = top + new Vector3(Mathf.Cos(a * 0.5f) * 0.008f, -0.1f * Mathf.Abs(Mathf.Sin(a)) - 0.02f, Mathf.Sin(a * 0.5f) * 0.008f);
                h.heldRot = Quaternion.Euler(0f, a * 30f, 3f);
            });
            yield return Place(1, muddlerAt, 0.55f);
        }

        IEnumerator SpoonStir(ClubProps.GlassProp g, float seconds)
        {
            Say("Mexe com a colher bailarina");
            yield return Move(0, g.root.transform.position + new Vector3(-0.015f, g.height * 0.3f, 0f), 0.4f, null, null, 0.8f);
            yield return Grab(1, spoon, 0.2f, 0.55f);
            var h = hand[1];
            Vector3 c = g.root.transform.position + Vector3.up * (0.21f + g.height * 0.25f);
            yield return Move(1, c, 0.45f, null, null, 1f);
            Color before = mix;
            yield return Run(seconds, k => { float a = k * seconds * 8f; h.pos = c + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 0.016f; mix = Color.Lerp(before, finalColor, k); g.SetLiquid(g.Level, mix); });
            yield return Move(1, c + Vector3.up * 0.14f, 0.35f, null, null, 1f);
            yield return Place(1, spoonAt, 0.5f);
        }

        IEnumerator ShakeIt(float seconds)
        {
            Say("Bate a coqueteleira");
            yield return Grab(1, shaker, 0.11f, 0.5f);
            var h = hand[1]; var l = hand[0];
            Vector3 c = new Vector3(Mathf.Clamp(bodyX, -1.2f, -0.7f) + 0.06f, 1.4f, -4.02f);
            Vector3 p0 = h.pos, q0 = l.pos; float w0 = l.weight;
            Quaternion side = Quaternion.Euler(0f, 0f, 55f);
            yield return Run(0.6f, k =>
            {
                float s = S(k);
                h.pos = Vector3.Lerp(p0, c + new Vector3(0.06f, -0.03f, 0f), s); h.heldRot = Quaternion.Slerp(Quaternion.identity, side, s);
                l.pos = Vector3.Lerp(q0, c + new Vector3(-0.07f, 0.05f, 0f), s); l.weight = Mathf.Max(w0, s); l.curl = 1f;
                l.fingers = Vector3.Slerp(l.fingers, Fingers(0), s); l.palm = Vector3.Slerp(l.palm, SidePalm(0), s);
            });
            Vector3 a0 = h.pos, b0 = l.pos;
            yield return Run(seconds, k =>
            {
                float t = k * seconds, env = Mathf.Min(1f, Mathf.Min(t, seconds - t) * 3f);
                Vector3 off = new Vector3(0.055f, 0.038f, 0f) * Mathf.Sin(t * 17f) * env + Vector3.forward * Mathf.Cos(t * 17f) * 0.012f * env;
                h.pos = a0 + off; l.pos = b0 + off;
                h.heldRot = side * Quaternion.Euler(0f, 0f, Mathf.Sin(t * 17f) * 12f * env);
                if (UnityEngine.Random.value < 0.08f) AudioManager.Click();
            });
            yield return Move(0, Rest(0), 0.4f, null, null, 0.2f);
            yield return Place(1, shakerAt, 0.55f);
        }

        /// <summary>Verte o conteúdo da coqueteleira/copo de mistura/jarra no copo de serviço.</summary>
        IEnumerator Strain(GameObject vessel, float gripY, float mouthUp, Vector3 home, ClubProps.GlassProp source, string what)
        {
            Say(what);
            yield return Grab(0, vessel, gripY, 0.55f);
            var h = hand[0];
            Vector3 mouthAt = glass.root.transform.position + Vector3.up * (glass.height + 0.06f);
            Quaternion tilt = Quaternion.AngleAxis(-105f, Vector3.forward);
            Vector3 upright = mouthAt + new Vector3(-0.09f, -0.06f, 0f), tilted = mouthAt - tilt * new Vector3(0f, mouthUp - gripY, 0f);
            yield return Move(0, upright, 0.55f, null, null, 1f);
            yield return Run(0.45f, k => { float s = S(k); h.heldRot = Quaternion.Slerp(Quaternion.identity, tilt, s); h.pos = Vector3.Lerp(upright, tilted, s); });
            float start = glass.Level, srcStart = source != null ? source.Level : 0f;
            mix = finalColor; // já misturado dentro da coqueteleira / copo de mistura
            yield return Run(2.2f, k =>
            {
                glass.SetLiquid(Mathf.Lerp(start, fillTarget, k), mix);
                if (source != null) source.SetLiquid(srcStart * (1f - k), mix);
                Stream(mouthAt, glass, mix, k < 0.96f);
            });
            Stream(mouthAt, glass, mix, false);
            yield return Run(0.4f, k => { float s = S(k); h.heldRot = Quaternion.Slerp(tilt, Quaternion.identity, s); h.pos = Vector3.Lerp(tilted, upright, s); });
            yield return Place(0, home, 0.55f);
        }

        IEnumerator Lid(bool off)
        {
            var lid = shaker.transform.Find("Tampa");
            Say(off ? "Abre a coqueteleira" : "Fecha a coqueteleira");
            Vector3 closed = shaker.transform.position + Vector3.up * 0.148f, aside = shaker.transform.position + new Vector3(-0.11f, 0f, -0.01f);
            Vector3 from = off ? closed : aside, to = off ? aside : closed;
            yield return Move(0, from + Vector3.up * 0.04f, 0.45f, null, null, 0.9f);
            Vector3 p0 = lid.position;
            var h = hand[0];
            yield return Run(0.55f, k =>
            {
                float s = S(k);
                lid.position = Vector3.Lerp(p0, to, s) + Vector3.up * Mathf.Sin(s * Mathf.PI) * 0.09f;
                h.pos = lid.position + Vector3.up * 0.04f;
            });
        }

        IEnumerator Wipe(float seconds)
        {
            Say("Passa o pano no balcão");
            cloth = ClubProps.Prim(temp, PrimitiveType.Cube, "Pano", ClubProps.Solid("#E9E4D8", 0.1f), Vector3.zero, new Vector3(0.14f, 0.008f, 0.1f));
            Vector3 c = new Vector3(-1.0f, Y + 0.012f, -3.68f);
            yield return Move(1, c + Vector3.up * 0.03f, 0.5f, new Vector3(-0.2f, -0.2f, 1f), Vector3.down, 0.2f);
            var h = hand[1];
            yield return Run(Mathf.Max(0.8f, seconds - 0.5f), k =>
            {
                float a = k * Mathf.PI * 6f;
                h.pos = c + new Vector3(Mathf.Sin(a) * 0.12f, 0.03f, Mathf.Cos(a * 0.5f) * 0.03f);
                cloth.transform.position = h.pos + new Vector3(-0.02f, -0.025f, 0.07f);
            });
            Destroy(cloth);
        }

        // ------------------------------------------------------------------ receitas
        IEnumerator MuddleBuild(Drink d)
        {
            var pieces = new List<GameObject>();
            bool mojito = d.id == "mojito";
            yield return Cut(ClubProps.Lime(), ClubProps.LimeWedge, 3, pieces, "o limão em gomos");
            var g = glass.root.transform;
            if (mojito)
            {
                Say("Coloca a hortelã");
                var mint = ClubProps.Mint(); mint.transform.SetParent(temp, false); mint.transform.position = boardAt + new Vector3(0.08f, 0.022f, 0f);
                yield return Carry(mint, g.position + Vector3.up * 0.015f, g);
                yield return Sugar(g, glass.height, 2, "Duas colheres de açúcar");
                yield return Squeeze(glass, Part(d, "LIMÃO"));
                yield return Muddle(glass, 3.2f);
                yield return Ice(g, glass.height, 3, 2);
                yield return Pour(Part(d, "RUM"), glass, 1.8f);
                yield return SpoonStir(glass, 2.2f);
                yield return Pour(Part(d, "SODA"), glass, 1.4f);
            }
            else
            {
                Say("Gomos no copo");
                for (int i = 0; i < pieces.Count; i++) yield return Carry(pieces[i], g.position + new Vector3((i - 1) * 0.014f, 0.022f + i * 0.006f, 0f), g, 0.35f);
                yield return Sugar(g, glass.height, 3, "Açúcar sobre o limão");
                d_juice = ClubProps.Hex("#CBDA78");
                yield return Muddle(glass, 4f, fillTarget * 0.28f);
                yield return Ice(g, glass.height, 3, 2);
                yield return Pour(Part(d, "CACHAÇA"), glass, 2.4f);
                yield return SpoonStir(glass, 2.6f);
            }
        }

        IEnumerator Build(Drink d)
        {
            var g = glass.root.transform;
            var pieces = new List<GameObject>();
            if (d.id == "aperolspritz") yield return Cut(ClubProps.Orange(), ClubProps.OrangeSlice, 2, pieces, "a laranja");
            else yield return Cut(ClubProps.Lime(), ClubProps.LimeSlice, 2, pieces, "o limão");
            yield return Ice(g, glass.height, 3, 2);
            foreach (var p in d.parts)
            {
                if (p.bottle.Length == 0) continue;
                if (p.bottle == "LIMÃO") yield return Squeeze(glass, p);
                else yield return Pour(p, glass, p.ml > 80f ? 2.4f : 1.7f);
            }
            yield return SpoonStir(glass, d.id == "gintonica" ? 1.8f : 2.4f);
        }

        IEnumerator Shake(Drink d)
        {
            var g = glass.root.transform;
            var pieces = new List<GameObject>();
            if (d.id == "margarita")
            {
                Say("Passa a borda no sal");
                yield return Grab(1, glass.root, glass.height * 0.45f, 0.5f);
                Vector3 dish = sugarAt + new Vector3(0.11f, 0.03f, -0.04f);
                var plate = ClubProps.Prim(temp, PrimitiveType.Cylinder, "PratoSal", ClubProps.Solid("#F7F4EC", 0.15f), dish + Vector3.down * 0.022f, new Vector3(0.12f, 0.006f, 0.12f));
                var h = hand[1]; Vector3 p0 = h.pos;
                Vector3 over = dish + Vector3.up * (glass.height - glass.height * 0.45f + 0.04f);
                Quaternion flip = Quaternion.Euler(0f, 0f, 180f);
                yield return Run(0.7f, k => { h.heldRot = Quaternion.Slerp(Quaternion.identity, flip, S(k)); h.pos = Vector3.Lerp(p0, over, S(k)) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 0.1f; });
                yield return Run(0.9f, k => h.pos = over + new Vector3(Mathf.Sin(k * 12f) * 0.006f, -0.035f * Mathf.Sin(k * Mathf.PI), 0f));
                ClubProps.Salt(glass);
                Vector3 p1 = h.pos;
                yield return Run(0.6f, k => { h.heldRot = Quaternion.Slerp(flip, Quaternion.identity, S(k)); h.pos = Vector3.Lerp(p1, work + Vector3.up * glass.height * 0.45f, S(k)) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 0.08f; });
                yield return Place(1, work, 0.4f);
            }
            if (d.id == "cosmopolitan") yield return Cut(ClubProps.Lemon(), ClubProps.LemonTwist, 1, pieces, "a casca do limão");
            if (d.id == "whiskeysour") yield return Cut(ClubProps.Lemon(), ClubProps.LimeWedge, 2, pieces, "o limão siciliano");

            // copo auxiliar invisível dentro da coqueteleira: recebe os líquidos
            mixing = ClubProps.MakeGlass(GlassType.Highball); mixing.root.transform.SetParent(temp, false);
            mixing.root.transform.position = shaker.transform.position; foreach (var r in mixing.root.GetComponentsInChildren<Renderer>(true)) r.forceRenderingOff = true;

            yield return Lid(true);
            yield return Ice(mixing.root.transform, mixing.height, 3, 1);
            foreach (var r in mixing.root.GetComponentsInChildren<Renderer>(true)) r.forceRenderingOff = true;
            if (d.id == "espressomartini") yield return Espresso(d);
            foreach (var p in d.parts)
            {
                if (p.bottle.Length == 0 || p.bottle == "ESPRESSO") continue;
                if (p.bottle.StartsWith("LIMÃO")) yield return Squeeze(mixing, p);
                else yield return Pour(p, mixing, 1.5f);
            }
            yield return Lid(false);
            var lid = shaker.transform.Find("Tampa");
            yield return ShakeIt(d.id == "espressomartini" ? 4.8f : 4f);
            lid.localPosition = new Vector3(0f, 0.148f, 0f);
            if (d.id == "whiskeysour") yield return Ice(g, glass.height, 3, 1);
            yield return Lid(true);
            yield return Strain(shaker, 0.09f, 0.15f, shakerAt, null, "Coa no copo");
            lid.localPosition = new Vector3(0f, 0.148f, 0f);
        }

        IEnumerator Espresso(Drink d)
        {
            var p = Part(d, "ESPRESSO");
            Say("Tira o espresso");
            var cup = ClubProps.CoffeeCup(); cup.transform.SetParent(temp, false); cup.transform.position = bottleHome + new Vector3(0.05f, 0f, 0.1f);
            yield return Grab(0, cup, 0.035f, 0.6f);
            var h = hand[0];
            Vector3 mouthAt = mixing.root.transform.position + Vector3.up * (mixing.height + 0.05f);
            Quaternion tilt = Quaternion.AngleAxis(-95f, Vector3.forward);
            yield return Move(0, mouthAt + new Vector3(-0.06f, 0f, 0f), 0.6f, null, null, 1f);
            mix = p.color; mixMl += p.ml;
            float start = mixing.Level, add = fillTarget * p.ml / totalMl;
            yield return Run(1.4f, k => { h.heldRot = Quaternion.Slerp(Quaternion.identity, tilt, S(Mathf.Min(1f, k * 2.5f))); mixing.SetLiquid(start + add * k, mix); Stream(mouthAt, mixing, p.color, k > 0.3f && k < 0.95f); });
            Stream(mouthAt, mixing, p.color, false);
            foreach (var r in mixing.root.GetComponentsInChildren<Renderer>(true)) r.forceRenderingOff = true;
            yield return Run(0.35f, k => h.heldRot = Quaternion.Slerp(tilt, Quaternion.identity, S(k)));
            yield return Place(0, bottleHome + new Vector3(0.05f, 0f, 0.1f), 0.5f);
        }

        IEnumerator Stir(Drink d)
        {
            var g = glass.root.transform;
            var pieces = new List<GameObject>();
            if (d.id == "negroni" || d.id == "oldfashioned") yield return Cut(ClubProps.Orange(), ClubProps.OrangeSlice, 2, pieces, "a laranja");

            if (d.id == "negroni")
            {
                yield return Ice(g, glass.height, 3, 2);
                foreach (var p in d.parts) yield return Pour(p, glass, 1.5f);
                yield return SpoonStir(glass, 3.2f);
                yield break;
            }
            if (d.id == "oldfashioned")
            {
                Say("Um cubo de açúcar no fundo");
                var cube = ClubProps.Prim(temp, PrimitiveType.Cube, "Cubo", ClubProps.Solid("#FBF8F0", 0.15f), sugarAt + Vector3.up * 0.06f, Vector3.one * 0.018f);
                yield return Carry(cube, g.position + Vector3.up * 0.026f, g);
                yield return Pour(Part(d, "ANGOSTURA"), glass, 0.7f);
                yield return Pour(Part(d, "ÁGUA"), glass, 0.6f);
                yield return Muddle(glass, 3f);
                cube.SetActive(false);
                yield return Ice(g, glass.height, 2, 2);
                yield return Pour(Part(d, "BOURBON"), glass, 2f);
                yield return SpoonStir(glass, 4f);
                yield break;
            }

            // martini e manhattan: copo de mistura, taça gelada, coa
            Say("Gela a taça");
            yield return Ice(g, glass.height, 2, 1);
            var mixObj = ClubProps.MixingGlass(out mixing); mixObj.transform.SetParent(temp, false); mixObj.transform.position = new Vector3(-1.12f, Y, -3.72f);
            yield return Ice(mixObj.transform, mixing.height, 3, 2);
            foreach (var p in d.parts) yield return Pour(p, mixing, 1.5f);
            yield return SpoonStir(mixing, 4f);
            Say("Descarta o gelo da taça");
            yield return Grab(1, glass.root, glass.height * 0.45f, 0.5f);
            var h = hand[1];
            yield return Run(0.9f, k => h.heldRot = Quaternion.AngleAxis(Mathf.Sin(k * Mathf.PI) * 120f, Vector3.forward));
            for (int i = g.childCount - 1; i >= 0; i--) if (g.GetChild(i).name == "Gelo") Destroy(g.GetChild(i).gameObject);
            yield return Place(1, work, 0.5f);
            yield return Strain(mixObj, 0.08f, 0.165f, new Vector3(-1.12f, Y, -3.72f), mixing, "Coa na taça");
        }

        IEnumerator Blend(Drink d)
        {
            blender = ClubProps.Blender(); blender.transform.SetParent(temp, false); blender.transform.position = blenderAt;
            var jar = ClubProps.MakeGlass(GlassType.Highball); jar.root.transform.SetParent(temp, false);
            jar.root.transform.position = blenderAt + Vector3.up * 0.1f;
            jar.root.transform.localScale = new Vector3(1.6f, 1.15f, 1.6f);
            var wall = jar.root.transform.Find("Parede"); if (wall != null) wall.gameObject.SetActive(false);
            mixing = jar;
            var lid = blender.transform.Find("Tampa"); Vector3 lidHome = lid.localPosition;
            var pieces = new List<GameObject>();
            yield return Cut(ClubProps.Orange(), ClubProps.PineappleWedge, 1, pieces, "o abacaxi");
            Say("Abre o liquidificador");
            yield return Move(1, lid.position + Vector3.up * 0.04f, 0.45f, null, null, 0.9f);
            lid.gameObject.SetActive(false);
            yield return Ice(jar.root.transform, 0.14f, 3, 2);
            foreach (var p in d.parts) yield return Pour(p, jar, 1.6f);
            lid.gameObject.SetActive(true);
            yield return Move(1, lid.position + Vector3.up * 0.045f, 0.5f, null, null, 0.8f);
            Say("Bate com o gelo até ficar cremoso");
            var h = hand[1]; Vector3 basePos = blender.transform.position, jarPos = jar.root.transform.position, hp = h.pos;
            yield return Run(4.2f, k =>
            {
                Vector3 j = new Vector3(Mathf.Sin(Time.time * 95f), 0f, Mathf.Cos(Time.time * 83f)) * 0.0022f * Mathf.Sin(k * Mathf.PI);
                blender.transform.position = basePos + j; jar.root.transform.position = jarPos + j; h.pos = hp + j;
                mix = Color.Lerp(mix, d.liquid, k * 0.1f); jar.SetLiquid(jar.Level, mix);
            });
            mix = d.liquid;
            for (int i = jar.root.transform.childCount - 1; i >= 0; i--) if (jar.root.transform.GetChild(i).name == "Gelo") Destroy(jar.root.transform.GetChild(i).gameObject);
            lid.gameObject.SetActive(false);
            jar.root.transform.SetParent(blender.transform, true);
            yield return Strain(blender, 0.2f, 0.29f, basePos, jar, "Verte no copo");
            lid.localPosition = lidHome;
        }

        IEnumerator Wine(Drink d)
        {
            var p = d.parts[0];
            var b = BottleFor(p); Vector3 home = b.transform.position;
            Say("Apresenta a garrafa");
            yield return Grab(0, b, 0.11f, 0.7f);
            yield return Move(0, new Vector3(-1.02f, 1.34f, -3.82f), 0.9f, null, null, 1f);
            yield return Move(1, new Vector3(-0.92f, 1.2f, -3.82f), 0.6f, null, null, 0.6f);
            yield return new WaitForSeconds(1.2f);
            yield return Place(0, work + new Vector3(-0.14f, 0f, 0f), 0.8f);
            Say("Saca a rolha");
            yield return Move(0, work + new Vector3(-0.14f, 0.14f, 0f), 0.4f, null, null, 1f);
            var screw = ClubProps.Prim(temp, PrimitiveType.Cylinder, "SacaRolhas", ClubProps.Metal("#C9CCD2"), Vector3.zero, new Vector3(0.012f, 0.03f, 0.012f));
            Vector3 top = work + new Vector3(-0.14f, 0.32f, 0f);
            yield return Move(1, top, 0.6f, new Vector3(-1f, -0.3f, 0.2f), Vector3.down, 1f);
            var h = hand[1];
            yield return Run(2.4f, k => { h.fingers = Quaternion.AngleAxis(Mathf.Sin(k * Mathf.PI * 7f) * 45f, Vector3.up) * new Vector3(-1f, -0.3f, 0.2f).normalized; screw.transform.position = h.pos + Vector3.down * 0.03f; });
            yield return Run(0.7f, k => { h.pos = top + Vector3.up * 0.09f * S(k); screw.transform.position = h.pos + Vector3.down * 0.03f; });
            Destroy(screw);
            yield return Move(1, work + new Vector3(0.05f, 0.04f, 0f), 0.6f, null, null, 0.7f);
            b.transform.position = work + new Vector3(-0.14f, 0f, 0f);
            yield return Pour(p, glass, 2.8f);
            Say("Gira a taça para o vinho respirar");
            yield return Grab(1, glass.root, 0.04f, 0.5f);
            Vector3 c = h.pos;
            yield return Run(2f, k => { float a = k * Mathf.PI * 8f; h.pos = c + new Vector3(Mathf.Cos(a) - 1f, 0f, Mathf.Sin(a)) * 0.02f; });
            yield return Place(1, work, 0.4f);
        }

        IEnumerator Finish(Drink d)
        {
            if (d.garnish == Garnish.None || d.garnish == Garnish.Salt) yield break;
            Say("Decora o copo");
            var g = glass.root.transform;
            // a mão leva a guarnição até a borda; a peça final é montada no ponto exato
            var token = d.garnish == Garnish.Cherry ? ClubProps.Cherry() : d.garnish == Garnish.Olive ? ClubProps.Olive()
                : d.garnish == Garnish.CoffeeBeans ? ClubProps.CoffeeBeans() : d.garnish == Garnish.Mint ? ClubProps.Mint()
                : d.garnish == Garnish.OrangeSlice ? ClubProps.OrangeSlice() : d.garnish == Garnish.LemonTwist ? ClubProps.LemonTwist()
                : d.garnish == Garnish.Pineapple ? ClubProps.PineappleWedge() : ClubProps.LimeWedge();
            token.transform.SetParent(temp, false); token.transform.position = boardAt + new Vector3(0.03f, 0.028f, -0.02f);
            yield return Carry(token, g.position + new Vector3(glass.rimRadius * 0.7f, glass.height, 0f), temp, 0.55f);
            token.SetActive(false);
            ClubProps.Decorate(glass, d.garnish);
        }
    }
}
