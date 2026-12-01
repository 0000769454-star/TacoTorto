using System;
using System.Collections;
using UnityEngine;

namespace TacoTorto.Game
{
    /// <summary>
    /// Posiciona o taco da cena (Salao/Tacos/Taco_Mira) atrás da bola branca, com recuo
    /// proporcional à força e a animação de estocada que dispara a tacada no momento do contato.
    /// A malha do taco tem a origem na base (ponta em +Y, 1,46 m).
    ///
    /// Posicionamento (sem mexer na escala do objeto):
    ///  - o eixo do taco passa pelo ponto de contato na bola branca (centro, ou deslocado pelo "efeito" escolhido);
    ///  - a ponta fica a TipGap da superfície da bola (encosta exatamente no instante da batida);
    ///  - a inclinação é a natural (elevationDegrees) e só aumenta o necessário para o corpo do taco passar
    ///    por cima das bordas/almofadas e das outras bolas (alturas reais da mesa), nunca atravessando a mesa.
    /// </summary>
    public class CueStick : MonoBehaviour
    {
        public const float CueLength = 1.46f;
        public const float TipGap = 0.012f;
        const float TipRadius = 0.007f, ButtRadius = 0.0156f;   // medidos na malha do taco
        const float ClearMargin = 0.006f;
        // alturas reais da mesa (Tabela_* e friso: 0,88; aros das caçapas: 0,893)
        const float RailTopY = 0.882f, PocketTopY = 0.896f;
        const float RailOuterX = 1.47f, RailOuterZ = 0.83f;
        const float CushionRise = 1.6f;                         // subida da almofada (m de altura por m para fora do feltro)

        [SerializeField] Transform cue;
        [Tooltip("Inclinação natural do taco (graus): base mais alta que a ponta.")]
        [SerializeField] float elevationDegrees = 5f;
        [Tooltip("Inclinação máxima quando a bola está colada em uma borda.")]
        [SerializeField] float maxElevationDegrees = 42f;
        [SerializeField] float riseSpeed = 360f;
        [SerializeField] float lowerSpeed = 70f;

        public bool IsStriking { get; private set; }
        public Transform CueTransform => cue;
        public bool IsVisible { get; private set; }
        /// <summary>Inclinação atual (graus) do taco em relação ao feltro.</summary>
        public float CurrentElevation => elev;

        Renderer[] renderers;
        float elev, strikeElev, cacheTarget;
        bool elevValid, cacheValid;
        int lastElevFrame = -1;
        Vector3 cacheC, cacheDir;

        void Awake()
        {
            if (cue == null)
            {
                var go = GameObject.Find("Taco_Mira");
                if (go != null) cue = go.transform;
            }
            if (cue != null) renderers = cue.GetComponentsInChildren<Renderer>(true);
            Hide();
        }

        public void Show() { SetVisible(true); }
        public void Hide() { SetVisible(false); }

        void SetVisible(bool v)
        {
            if (v && !IsVisible) elevValid = false;
            IsVisible = v;
            if (renderers == null) return;
            foreach (var r in renderers) if (r != null) r.enabled = v;
        }

        static float BallRadius()
        {
            var mm = MatchManager.Instance;
            return (mm != null && mm.CueBall != null) ? mm.CueBall.WorldRadius : TableLayout.BallRadius;
        }

        // ------------------------------------------------------------------ alturas da mesa

        /// <summary>Altura do topo da mesa no ponto (x,z): 0 fora da mesa, feltro na área de jogo, almofada subindo até o topo da borda.</summary>
        public static float RailTop(float x, float z)
        {
            float ax = Mathf.Abs(x), az = Mathf.Abs(z);
            if (ax > RailOuterX || az > RailOuterZ) return 0f;
            float e = Mathf.Max(ax - TableLayout.HalfX, az - TableLayout.HalfZ);
            if (e <= 0f) return TableLayout.FeltY;
            float top = Mathf.Min(RailTopY, TableLayout.FeltY + e * CushionRise);
            var pockets = TableLayout.PocketPositions;
            for (int i = 0; i < pockets.Length; i++)
            {
                float dx = x - pockets[i].x, dz = z - pockets[i].z;
                if (dx * dx + dz * dz < 0.12f * 0.12f) { top = Mathf.Max(top, PocketTopY); break; }
            }
            return top;
        }

        /// <summary>O corpo do taco, inclinado 'e' radianos, passa livre por cima das bordas e das outras bolas?</summary>
        public static bool ShaftClear(Vector3 contact, Vector3 dir, float e, float R)
        {
            var mm = MatchManager.Instance;
            Vector3 back = -dir * Mathf.Cos(e) + Vector3.up * Mathf.Sin(e);   // da ponta para a base
            Vector3 tip = contact + back * R;                                   // ponta encostada na bola
            for (float q = 0f; q <= CueLength + 0.001f; q += 0.025f)
            {
                Vector3 p = tip + back * q;
                float rq = Mathf.Lerp(TipRadius, ButtRadius, Mathf.Clamp01(q / 0.9f));
                float top = Mathf.Max(Mathf.Max(RailTop(p.x, p.z), RailTop(p.x + rq, p.z)),
                                      Mathf.Max(RailTop(p.x - rq, p.z), Mathf.Max(RailTop(p.x, p.z + rq), RailTop(p.x, p.z - rq))));
                if (top > 0f && p.y - rq < top + ClearMargin) return false;
                if (mm != null && q > 0.02f)
                {
                    float need = R + rq + 0.004f;
                    foreach (var b in mm.ColoredBalls)
                    {
                        if (b == null || !b.IsOnTable) continue;
                        if ((p - b.Body.position).sqrMagnitude < need * need) return false;
                    }
                }
            }
            return true;
        }

        /// <summary>Menor inclinação (graus) em que o taco, encostado em 'contact', não atravessa mesa nem bolas.</summary>
        float SolveElevation(Vector3 contact, Vector3 dir)
        {
            float R = BallRadius();
            float eMin = elevationDegrees, eMax = Mathf.Max(eMin, maxElevationDegrees);
            for (float e = eMin; e <= eMax + 0.01f; e += 0.5f)
                if (ShaftClear(contact, dir, e * Mathf.Deg2Rad, R)) return e;
            return eMax;
        }

        /// <summary>Sobe na hora quando precisa (nunca atravessa) e desce suavemente quando a folga volta.</summary>
        float Elevation(Vector3 contact, Vector3 dir)
        {
            float target;
            if (cacheValid && (contact - cacheC).sqrMagnitude < 1e-8f && (dir - cacheDir).sqrMagnitude < 1e-8f) target = cacheTarget;
            else { target = SolveElevation(contact, dir); cacheC = contact; cacheDir = dir; cacheTarget = target; cacheValid = true; }

            if (!elevValid) { elev = target; elevValid = true; lastElevFrame = Time.frameCount; }
            else if (lastElevFrame != Time.frameCount)
            {
                float dt = Mathf.Max(Time.deltaTime, 0.0001f);
                elev = target > elev ? Mathf.MoveTowards(elev, target, riseSpeed * dt) : Mathf.MoveTowards(elev, target, lowerSpeed * dt);
                lastElevFrame = Time.frameCount;
            }
            else if (target > elev) elev = target;
            return elev;
        }

        // ------------------------------------------------------------------ pose

        /// <summary>Ponto da bola branca onde a ponta toca (centro ou deslocado pelo efeito) e a distância real até a superfície.</summary>
        static Vector3 ContactPoint(Vector3 ballPos, Vector3 dir, Vector2 spin, float R, out float surfaceDist)
        {
            Vector3 lat = Vector3.Cross(Vector3.up, dir);
            Vector2 off = spin * (0.55f * R);
            Vector3 c = ballPos + lat * off.x + Vector3.up * off.y;
            surfaceDist = Mathf.Sqrt(Mathf.Max(0.0001f, R * R - off.sqrMagnitude));
            return c;
        }

        /// <summary>
        /// pull = distância extra (m) que o taco está recuado da bola (0 = ponta a TipGap da bola; -TipGap = encostada).
        /// spin = ponto de impacto escolhido na bola (-1..1); só desloca o ponto de contato do taco.
        /// </summary>
        public void Pose(Vector3 ballPos, Vector3 dir, float pull, Vector2 spin = default(Vector2))
        {
            if (cue == null) return;
            dir.y = 0f;
            if (dir.sqrMagnitude < 1e-6f) return;
            dir.Normalize();
            float R = BallRadius();
            float surf;
            Vector3 c = ContactPoint(ballPos, dir, spin, R, out surf);
            float e = (IsStriking ? strikeElev : Elevation(c, dir)) * Mathf.Deg2Rad;
            Vector3 dirT = (dir * Mathf.Cos(e) + Vector3.down * Mathf.Sin(e)).normalized;   // sentido do avanço do taco
            Vector3 tip = c - dirT * (surf + TipGap + pull);
            cue.position = tip - dirT * CueLength;
            cue.rotation = Quaternion.FromToRotation(Vector3.up, dirT);
        }

        /// <summary>Recua, estoca e chama onContact no instante em que a ponta encosta na bola.</summary>
        public IEnumerator Strike(Vector3 ballPos, Vector3 dir, float startPull, float backSwing, Action onContact, Vector2 spin = default(Vector2))
        {
            Show();
            dir.y = 0f; dir.Normalize();
            float R = BallRadius();
            float surf;
            Vector3 c = ContactPoint(ballPos, dir, spin, R, out surf);
            strikeElev = Elevation(c, dir);     // mantém a mesma inclinação durante toda a tacada
            IsStriking = true;

            // recuo (antecipação)
            float t = 0f, dur = 0.18f;
            float from = startPull, to = startPull + backSwing;
            while (t < dur)
            {
                t += Time.deltaTime;
                Pose(ballPos, dir, Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / dur)), spin);
                yield return null;
            }

            // estocada rápida até a ponta encostar na bola (pull = -TipGap)
            const float contactPull = -TipGap;
            t = 0f; dur = 0.09f; from = to;
            while (t < dur)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / dur);
                Pose(ballPos, dir, Mathf.Lerp(from, contactPull, k * k), spin);
                yield return null;
            }
            Pose(ballPos, dir, contactPull, spin);
            onContact?.Invoke();

            // acompanha o movimento e se afasta
            t = 0f; dur = 0.35f;
            while (t < dur)
            {
                t += Time.deltaTime;
                Pose(ballPos, dir, Mathf.Lerp(contactPull, 0.25f, Mathf.SmoothStep(0f, 1f, t / dur)), spin);
                yield return null;
            }
            yield return new WaitForSeconds(0.25f);
            Hide();
            IsStriking = false;
        }
    }
}
