using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Gasoline.UI
{
    /// <summary>
    /// Revela a tabela do resultado linha por linha, do último ao primeiro. Os botões entram antes de tudo e já valem;
    /// um toque em qualquer lugar mostra o resto na hora.
    /// As linhas são cópias do texto montado na cena, na altura em que ele as desenharia.
    /// </summary>
    public class ResultsReveal : MonoBehaviour
    {
        private static readonly Color Gold = new Color(1f, 0.714f, 0.153f);
        private const float RowStart = 0.15f, RowStep = 0.09f;

        private TextMeshProUGUI _source;
        private Transform _all;
        private readonly List<TextMeshProUGUI> _rows = new List<TextMeshProUGUI>();
        private Image _band;
        private float _clock, _end;
        private Quaternion _plateRest;
        private Transform _plate;

        /// <summary>Quando a tabela está inteira na tela, contado do começo.</summary>
        public float TableSeconds { get; private set; }

        public void Setup(TextMeshProUGUI source, TextMeshProUGUI title, Transform all)
        {
            _source = source;
            _all = all;
            _plate = title != null ? title.transform.parent : null;
            if (_plate != null) _plateRest = _plate.localRotation;
        }

        /// <summary>Abre a tela: fundo, quadro e botões.</summary>
        public void Open()
        {
            UIMotion.Fade(UIMotion.Group(gameObject), 0f, 1f, 0.2f);
            Transform card = transform.Find("Card");
            if (card != null) UIMotion.Slide((RectTransform)card, new Vector2(0f, -120f), 0f, 0.28f);
            string[] buttons = { "Bt_Again", "Bt_Stages", "Bt_Menu" };
            for (int i = 0; i < buttons.Length; i++)
            {
                Transform b = transform.Find(buttons[i]);
                if (b != null) UIMotion.Enter(b, new Vector2(0f, -220f), 0.05f + i * 0.05f, 0.3f);
            }
        }

        /// <param name="lines">Uma por linha da tabela, já com as marcações de cor e coluna.</param>
        /// <param name="player">Linha do jogador, ou -1.</param>
        /// <param name="lastFirst">Do último ao primeiro, para dar suspense; senão, de cima para baixo.</param>
        public void Rows(IList<string> lines, int player, bool lastFirst)
        {
            _source.text = string.Join("\n", lines);
            _source.enabled = true;
            _source.ForceMeshUpdate();
            TMP_TextInfo info = _source.textInfo;
            int n = Mathf.Min(lines.Count, info.lineCount);
            _source.enabled = false;

            float down = lastFirst ? -60f : 0f;
            for (int i = 0; i < Mathf.Max(n, _rows.Count); i++)
            {
                if (i >= _rows.Count)
                {
                    TextMeshProUGUI made = Instantiate(_source, _source.transform.parent);
                    made.name = "Linha" + (i + 1);
                    made.enabled = true;
                    made.transform.SetSiblingIndex(_source.transform.GetSiblingIndex() + 1);
                    _rows.Add(made);
                }
                TextMeshProUGUI row = _rows[i];
                row.gameObject.SetActive(i < n);
                if (i >= n) continue;
                row.text = lines[i];
                UIMotion.Finish(row.transform);
                row.rectTransform.anchoredPosition = _source.rectTransform.anchoredPosition +
                    new Vector2(0f, info.lineInfo[i].baseline - info.lineInfo[0].baseline);
                float delay = RowStart + (lastFirst ? n - 1 - i : i) * RowStep;
                UIMotion.Enter(row, lastFirst ? new Vector2(0f, down) : new Vector2(200f, 0f), delay, 0.26f);
            }
            TableSeconds = RowStart + n * RowStep;
            Band(player >= 0 && player < n ? info.lineInfo[player] : default(TMP_LineInfo), player >= 0 && player < n);
            _clock = 0f;
            _end = TableSeconds + 1.6f;
        }

        public TextMeshProUGUI Row(int i) { return _rows[i]; }

        /// <summary>Faixa atrás da linha do jogador, que se abre quando a tabela termina de entrar.</summary>
        private void Band(TMP_LineInfo line, bool show)
        {
            if (_band == null)
            {
                GameObject go = new GameObject("FaixaDoJogador", typeof(RectTransform));
                go.transform.SetParent(_source.transform.parent, false);
                go.transform.SetSiblingIndex(_source.transform.GetSiblingIndex());
                _band = go.AddComponent<Image>();
                _band.color = new Color(Gold.r, Gold.g, Gold.b, 0.16f);
                _band.raycastTarget = false;
            }
            _band.gameObject.SetActive(show);
            if (!show) return;
            RectTransform from = _source.rectTransform, r = _band.rectTransform;
            r.anchorMin = r.anchorMax = from.anchorMin;
            r.pivot = new Vector2(0.5f, 0.5f);
            r.anchoredPosition = from.anchoredPosition + new Vector2(0f, (line.ascender + line.descender) * 0.5f);
            float width = from.rect.width + 60f, height = (line.ascender - line.descender) * 1.12f;
            UIMotion.Value(_band, 0.3f, TableSeconds + 0.05f, u => r.sizeDelta = new Vector2(width * u, height));
        }

        /// <summary>A placa do título bate na tela.</summary>
        public void Slam(float delay)
        {
            if (_plate == null) return;
            _plate.localRotation = _plateRest;
            UIMotion.Fade(UIMotion.Group(_plate.gameObject), 0f, 1f, 0.1f, delay);
            UIMotion.Pop(_plate, 1.9f, delay, 0.32f);
        }

        /// <summary>Último lugar: um parafuso da placa solta, ela balança e fica torta.</summary>
        public void Loosen(float delay)
        {
            if (_plate == null) return;
            UIMotion.Value(_plate.gameObject, 1.1f, delay, u =>
            {
                float swing = Mathf.Cos(u * Mathf.PI * 5f) * (1f - u);
                _plate.localRotation = _plateRest * Quaternion.Euler(0f, 0f, u <= 0f ? 0f : -5f * (1f - swing));
            });
        }

        /// <summary>Papel picado para quem ganhou. São poucas peças e somem sozinhas.</summary>
        public void Confetti(float delay)
        {
            RectTransform area = (RectTransform)transform;
            Vector2 size = area.rect.size;
            Color[] colors = { Gold, new Color(0.996f, 0.965f, 0.788f), new Color(1f, 0.42f, 0.2f), new Color(0.35f, 0.75f, 0.85f) };
            for (int i = 0; i < 44; i++)
            {
                RectTransform r = (RectTransform)new GameObject("Papel", typeof(RectTransform)).transform;
                r.SetParent(area, false);
                r.sizeDelta = new Vector2(16f, 26f) * UnityEngine.Random.Range(0.8f, 1.5f);
                Image face = r.gameObject.AddComponent<Image>();
                face.color = colors[i % colors.Length];
                face.raycastTarget = false;
                float x = UnityEngine.Random.Range(-0.5f, 0.5f) * size.x, sway = UnityEngine.Random.Range(30f, 90f),
                      phase = UnityEngine.Random.value * 6f, spin = UnityEngine.Random.Range(-500f, 500f);
                float top = size.y * 0.5f + 40f;
                UIMotion.Linear(r, UnityEngine.Random.Range(1.6f, 2.6f), delay + UnityEngine.Random.value * 0.5f, u =>
                {
                    r.anchoredPosition = new Vector2(x + Mathf.Sin(u * 7f + phase) * sway, top - u * (size.y + 80f));
                    r.localRotation = Quaternion.Euler(u * spin * 1.4f, 0f, u * spin);
                }, () => Destroy(r.gameObject));
            }
        }

        private void Update()
        {
            if (_clock >= _end) return;
            _clock += UIMotion.Delta;
            // o dedo que ainda estava na pista não conta
            if (_clock > 0.3f && Input.GetMouseButtonDown(0)) { _clock = _end; UIMotion.Finish(_all); }
        }
    }
}
