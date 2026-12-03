using System.Collections.Generic;
using UnityEngine;

namespace TacoTorto.Game
{
    /// <summary>
    /// Oculta suavemente as cúpulas/cabos dos lustres sobre a mesa quando ficam entre a câmera e o alvo
    /// (especialmente durante a mira e a tacada), mantendo as luzes (Spot) acesas o tempo todo.
    /// </summary>
    [DefaultExecutionOrder(150)]
    public class LampOcclusionFader : MonoBehaviour
    {
        [Tooltip("Raio ao redor da linha câmera->alvo que dispara o ocultamento do lustre.")]
        [SerializeField] float occlusionRadius = 0.55f;
        [SerializeField] float fadeSpeed = 8f;

        class LampGroup
        {
            public Renderer[] renderers;
            public Material[][] mats;
            public float alpha = 1f;
            public bool hidden;
        }

        readonly List<LampGroup> groups = new List<LampGroup>();

        void Awake()
        {
            foreach (Transform child in transform)
            {
                if (!child.name.StartsWith("Luminaria")) continue;
                var rs = child.GetComponentsInChildren<Renderer>(true);
                if (rs.Length == 0) continue;
                groups.Add(new LampGroup { renderers = rs });
            }
        }

        void LateUpdate()
        {
            var cam = Camera.main;
            if (cam == null || groups.Count == 0) return;

            var dir = CameraDirector.Instance;
            var pc = PlayerController.Instance;
            bool inAim = (pc != null && (pc.State == PlayerState.Aim || pc.State == PlayerState.Cutscene))
                      || (dir != null && (dir.Mode == CameraMode.Aim));

            Vector3 camPos = cam.transform.position;
            Vector3 target = new Vector3(0f, TableLayout.FeltY, 0f);
            if (MatchManager.Instance != null && MatchManager.Instance.CueBall != null && MatchManager.Instance.CueBall.IsOnTable)
                target = MatchManager.Instance.CueBall.Body.position;

            Vector3 ray = target - camPos;
            float rayLen = ray.magnitude;
            Vector3 rayDir = rayLen > 0.001f ? ray / rayLen : cam.transform.forward;

            foreach (var g in groups)
            {
                bool shouldHide = false;
                if (inAim)
                {
                    // durante a mira/visão superior, verifica se algum renderer do lustre cruza o cone de visão
                    for (int i = 0; i < g.renderers.Length; i++)
                    {
                        var r = g.renderers[i];
                        if (r == null) continue;
                        Vector3 p = r.bounds.center;
                        float proj = Vector3.Dot(p - camPos, rayDir);
                        if (proj > 0.05f && proj < rayLen + 0.6f)
                        {
                            float perp = Vector3.Distance(p, camPos + rayDir * proj);
                            if (perp < occlusionRadius + r.bounds.extents.magnitude * 0.5f)
                            {
                                shouldHide = true;
                                break;
                            }
                        }
                    }
                    // se o jogador estiver em Aim e a câmera estiver abaixo ou próxima do plano das cúpulas (y ~ 1.75), oculta por segurança
                    if (camPos.y > 1.35f && dir != null && dir.Mode == CameraMode.Aim)
                        shouldHide = true;
                }
                else
                {
                    // mesmo andando/orbitando, se a cúpula entrar diretamente na frente da câmera perto do centro da tela
                    for (int i = 0; i < g.renderers.Length; i++)
                    {
                        var r = g.renderers[i];
                        if (r == null) continue;
                        Vector3 p = r.bounds.center;
                        float proj = Vector3.Dot(p - camPos, cam.transform.forward);
                        if (proj > 0.05f && proj < 1.3f)
                        {
                            float perp = Vector3.Distance(p, camPos + cam.transform.forward * proj);
                            if (perp < 0.45f) { shouldHide = true; break; }
                        }
                    }
                }

                if (dir != null && dir.Mode == CameraMode.Top) shouldHide = true; // visão de cima: lustres fora do caminho
                float targetAlpha = shouldHide ? 0f : 1f;
                g.alpha = Mathf.MoveTowards(g.alpha, targetAlpha, fadeSpeed * Time.unscaledDeltaTime);
                bool show = g.alpha > 0.15f;
                if (show != !g.hidden)
                {
                    g.hidden = !show;
                    for (int i = 0; i < g.renderers.Length; i++)
                    {
                        if (g.renderers[i] != null) g.renderers[i].enabled = show;
                    }
                }
            }
        }
    }
}
