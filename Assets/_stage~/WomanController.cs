using System.Collections;
using UnityEngine;

namespace TacoTorto.Game
{
    /// <summary>
    /// A dama de vestido vermelho: sentada de pernas cruzadas, taça de vinho na mão direita, a esquerda
    /// descansando no joelho. Acompanha a partida com o olhar e a cabeça (movimento discreto), respira, balança o pé
    /// e, de tempos em tempos, leva a taça aos lábios e bebe.
    /// </summary>
    [DefaultExecutionOrder(50)]
    public class WomanController : MonoBehaviour
    {
        [SerializeField] StylizedHumanoid body;
        [SerializeField] Transform glass;          // taça (filha da mão direita)
        [SerializeField] float drinkEvery = 11f;

        float breath, nextDrink, gazeTimer;
        Vector3 gazePoint;
        bool drinking;
        float drinkK;       // 0 = taça no colo, 1 = taça na boca
        float lookAround;

        void Awake()
        {
            if (body == null) body = GetComponentInChildren<StylizedHumanoid>();
        }

        void Start()
        {
            body.seated = true; body.crossLegs = true; body.freezeWalk = true; body.hasLook = true;
            nextDrink = Time.time + Random.Range(3f, 6f);
            gazePoint = new Vector3(0f, 0.85f, 0f);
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
        }

        void LateUpdate()
        {
            if (body == null) return;
            body.seated = true; body.crossLegs = true; body.freezeWalk = true;
            body.hasLook = true;
            body.lookPoint = Vector3.Lerp(body.lookPoint, gazePoint, 1f - Mathf.Exp(-3f * Time.deltaTime));
            body.headRoll = Mathf.Sin(breath * 0.5f) * 3f + 2f;
            body.bend = 3f + Mathf.Sin(breath * 0.9f) * 0.8f;
            body.headPitch = drinkK * 14f;

            // mão esquerda repousa no joelho de cima; direita segura a taça
            if (body.shinL != null)
            {
                Vector3 knee = body.shinL.position + Vector3.up * 0.075f;
                body.SetHand(0, knee, Vector3.up, 0.35f, 0.2f, -transform.right * 0.8f + Vector3.up * 0.2f);
            }
            Vector3 rest = transform.TransformPoint(new Vector3(0.16f, 0.88f, 0.33f));
            Vector3 mouth = body.head != null ? body.head.TransformPoint(new Vector3(0f, 0.05f, 0.13f)) : rest;
            Vector3 lift = mouth - transform.forward * 0.045f - Vector3.up * 0.115f;
            Vector3 target = Vector3.Lerp(rest, lift, Mathf.SmoothStep(0f, 1f, drinkK));
            body.SetHand(1, target, Vector3.up, 0.65f, 0.4f, transform.right * 0.7f - Vector3.up * 0.4f);
        }

        IEnumerator Drink()
        {
            drinking = true;
            var pc = PlayerController.Instance;
            gazePoint = body.head != null ? body.head.position + transform.forward * 1.5f : gazePoint;
            float t = 0f;
            while (t < 1.2f) { t += Time.deltaTime; drinkK = Mathf.Clamp01(t / 1.2f); yield return null; }
            yield return new WaitForSeconds(Random.Range(1.2f, 2f));
            t = 0f;
            while (t < 1.1f) { t += Time.deltaTime; drinkK = 1f - Mathf.Clamp01(t / 1.1f); yield return null; }
            drinkK = 0f;
            drinking = false;
            nextDrink = Time.time + drinkEvery + Random.Range(-3f, 5f);
            gazeTimer = 0.3f;
        }
    }
}
