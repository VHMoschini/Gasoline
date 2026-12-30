using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Gasoline.Cars;

namespace Gasoline.UI
{
    /// <summary>
    /// Nome do carro, da peça no meio do carrossel e as quatro barrinhas. Na loja mostra como o
    /// carro ficaria com a peça: verde ganha, vermelho perde.
    /// </summary>
    public class GarageStatsPanel : MonoBehaviour
    {
        public CarModel model;
        public TextMeshProUGUI carName, itemName;
        public RectTransform[] fills = new RectTransform[4], changes = new RectTransform[4];
        public TextMeshProUGUI[] deltas = new TextMeshProUGUI[4];
        public Color gain = new Color(0.45f, 0.9f, 0.45f), loss = new Color(1f, 0.42f, 0.36f);

        private ItemData _item;
        private bool _store;
        private readonly float[] _have = new float[4], _would = new float[4];   // o que as barras mostram agora
        private bool _shown;

        private void OnEnable() { CarrouselComponent.Selected += OnSelected; OnSelected(CarrouselComponent.LastItem, CarrouselComponent.LastIsStore); }
        private void OnDisable() { CarrouselComponent.Selected -= OnSelected; }

        private void OnSelected(ItemData item, bool store) { _item = item; _store = store; Refresh(); }

        private static float Bar(float v) { return 0.5f + v / CarStats.Cap * 0.42f; }

        public void Refresh()
        {
            if (model == null || model.defaultCar == null) return;
            CarLoadout now = CarLoadout.FromPlayer(model.defaultCar);
            CarStats have = now.Stats, would = _store ? now.With(_item).Stats : have;
            string title = (_store ? now.With(_item) : now).car.displayName.ToUpperInvariant();
            if (_shown && title != carName.text) UIMotion.Slide(carName.rectTransform, new Vector2(60f, 0f), 0f, 0.22f);
            carName.text = title;
            itemName.text = _item == null || _item.type == SaveItem.ItemType.Carro ? "" : _item.Label.ToUpperInvariant();
            // na garagem o número ao lado é o que a própria peça muda; na loja (ou num carro ainda não comprado), a troca
            bool visual = _item == null || _item.type == SaveItem.ItemType.Color || _item.type == SaveItem.ItemType.Adesivo;
            for (int i = 0; i < 4; i++)
            {
                float a = Bar(have[i]), b = Bar(would[i]);
                float d = visual ? 0f : _store ? would[i] - have[i]
                    : _item.type == SaveItem.ItemType.Carro && _item.car != null ? _item.car.stats[i] : _item.stats[i];
                deltas[i].text = Mathf.Abs(d) < 0.05f ? "" : (d > 0f ? "+" : "-") + Mathf.Abs(d).ToString("0.#");
                deltas[i].color = d >= 0f ? gain : loss;
                Run(i, a, b);
            }
            _shown = true;
        }

        /// <summary>As barras correm do que mostravam até o valor novo.</summary>
        private void Run(int i, float a, float b)
        {
            float a0 = _shown ? _have[i] : 0f, b0 = _shown ? _would[i] : 0f;
            Image color = changes[i].GetComponent<Image>();
            UIMotion.Value(fills[i], 0.28f, 0f, u =>
            {
                float x = _have[i] = Mathf.Lerp(a0, a, u), y = _would[i] = Mathf.Lerp(b0, b, u);
                Span(fills[i], 0f, Mathf.Min(x, y));
                Span(changes[i], Mathf.Min(x, y), Mathf.Max(x, y));
                color.color = y >= x ? gain : loss;
            });
        }

        private static void Span(RectTransform r, float from, float to)
        {
            r.anchorMin = new Vector2(from, 0f);
            r.anchorMax = new Vector2(to, 1f);
            r.offsetMin = r.offsetMax = Vector2.zero;
        }
    }
}
