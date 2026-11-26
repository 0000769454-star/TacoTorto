using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace TacoTorto.Classroom
{
    /// <summary>
    /// Interface temática escolar (estilo folha de caderno e régua graduada).
    /// Mostra indicador de força da tacada, bolinhas restantes, balão de fala e tela de vitória.
    /// </summary>
    public class ClassroomUI : MonoBehaviour
    {
        [Header("Indicador de Força (Régua Escolar)")]
        public RectTransform powerBarFill;       // Barra/marcador que preenche conforme a força
        public CanvasGroup powerGroup;

        [Header("Contador de Bolinhas")]
        public TMP_Text remainingBallsText;
        public Image[] targetBallIcons;          // 2 ícones de bolinhas alvo

        [Header("Balão de Falas e Reações")]
        public CanvasGroup dialogueGroup;
        public TMP_Text dialogueText;

        [Header("Painel de Vitória")]
        public CanvasGroup winPanelGroup;
        public TMP_Text winSummaryText;
        public Button restartButton;
        public Button menuButton;

        Coroutine dialogueCoroutine;

        void Awake()
        {
            if (winPanelGroup != null)
            {
                winPanelGroup.alpha = 0f;
                winPanelGroup.blocksRaycasts = false;
                winPanelGroup.gameObject.SetActive(false);
            }

            if (restartButton != null)
            {
                restartButton.onClick.AddListener(() =>
                {
                    if (winPanelGroup != null)
                    {
                        winPanelGroup.alpha = 0f;
                        winPanelGroup.blocksRaycasts = false;
                        winPanelGroup.gameObject.SetActive(false);
                    }
                    ClassroomGameManager.Instance?.ResetMatch();
                });
            }

            if (menuButton != null)
            {
                menuButton.onClick.AddListener(() =>
                {
                    SceneManager.LoadScene("MainMenu");
                });
            }
        }

        public void SetPower(float power01)
        {
            if (powerBarFill != null)
            {
                powerBarFill.localScale = new Vector3(Mathf.Clamp01(power01), 1f, 1f);
            }
            if (powerGroup != null)
            {
                powerGroup.alpha = power01 > 0.01f ? 1f : 0.4f;
            }
        }

        public void UpdateRemaining(int remaining)
        {
            if (remainingBallsText != null)
            {
                remainingBallsText.text = "Bolinhas de Papel Restantes: " + remaining + " / 2";
            }

            if (targetBallIcons != null)
            {
                for (int i = 0; i < targetBallIcons.Length; i++)
                {
                    if (targetBallIcons[i] != null)
                    {
                        targetBallIcons[i].color = i < remaining ? Color.white : new Color(0.4f, 0.4f, 0.4f, 0.35f);
                    }
                }
            }
        }

        public void ShowDialogue(string message, float duration = 2.5f)
        {
            if (dialogueCoroutine != null) StopCoroutine(dialogueCoroutine);
            dialogueCoroutine = StartCoroutine(DialogueRoutine(message, duration));
        }

        IEnumerator DialogueRoutine(string message, float duration)
        {
            if (dialogueText != null) dialogueText.text = message;
            if (dialogueGroup != null)
            {
                dialogueGroup.alpha = 1f;
                yield return new WaitForSeconds(duration);

                while (dialogueGroup.alpha > 0f)
                {
                    dialogueGroup.alpha -= Time.deltaTime * 3f;
                    yield return null;
                }
                dialogueGroup.alpha = 0f;
            }
        }

        public void ShowWinScreen(int shots)
        {
            if (winPanelGroup == null) return;

            winPanelGroup.gameObject.SetActive(true);
            winPanelGroup.blocksRaycasts = true;

            string grade = shots <= 3 ? "A+ (Gênio da Física!)" : (shots <= 6 ? "A (Excelente!)" : "B (Aprovado!)");
            if (winSummaryText != null)
            {
                winSummaryText.text = $"<b>Parabéns!</b>\nVocê encaçapou todas as bolinhas de papel em {shots} tacadas!\n\nConceito: <color=#FFD700>{grade}</color>";
            }

            StartCoroutine(FadeInWin());
        }

        IEnumerator FadeInWin()
        {
            float elapsed = 0f;
            while (elapsed < 0.5f)
            {
                elapsed += Time.deltaTime;
                winPanelGroup.alpha = elapsed / 0.5f;
                yield return null;
            }
            winPanelGroup.alpha = 1f;
        }
    }
}
