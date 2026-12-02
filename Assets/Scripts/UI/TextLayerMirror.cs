using TMPro;
using UnityEngine;

namespace TacoTorto.UI
{
    /// <summary>
    /// Mantém as camadas de profundidade (cópias do texto usadas no efeito 3D dos botões)
    /// sincronizadas com o texto original. Assim, textos que mudam em runtime
    /// (ex.: "LIGADA"/"DESLIGADA") continuam corretos em todas as camadas.
    /// Só visual: não mexe em cliques, eventos nem no texto original.
    /// </summary>
    [DisallowMultipleComponent]
    public class TextLayerMirror : MonoBehaviour
    {
        [SerializeField] TMP_Text source;
        [SerializeField] TMP_Text[] layers;

        string lastText;
        float lastSize = -1f, lastSpacing = float.NaN;
        TextAlignmentOptions lastAlign;
        bool primed;

        public void Setup(TMP_Text src, TMP_Text[] copies)
        {
            source = src;
            layers = copies;
            primed = false;
        }

        void OnEnable() { primed = false; }

        void LateUpdate()
        {
            if (source == null || layers == null) return;

            if (primed
                && source.text == lastText
                && Mathf.Approximately(source.fontSize, lastSize)
                && Mathf.Approximately(source.characterSpacing, lastSpacing)
                && source.alignment == lastAlign)
                return;

            primed = true;
            lastText = source.text;
            lastSize = source.fontSize;
            lastSpacing = source.characterSpacing;
            lastAlign = source.alignment;

            for (int i = 0; i < layers.Length; i++)
            {
                var l = layers[i];
                if (l == null) continue;
                l.text = lastText;
                l.fontSize = lastSize;
                l.characterSpacing = lastSpacing;
                l.alignment = lastAlign;
            }
        }
    }
}
