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

        private void OnEnable() { CarrouselComponent.Selected += OnSelected; OnSelected(CarrouselComponent.LastItem, CarrouselComponent.LastIsStore); }
        private void OnDisable() { CarrouselComponent.Selected -= OnSelected; }

        private void OnSelected(ItemData item, bool store) { _item = item; _store = store; Refresh(); }

        private static float Bar(float v) { return 0.5f + v / CarStats.Cap * 0.42f; }

        public void Refresh()
        {
            if (model == null || model.defaultCar == null) return;
            CarLoadout now = CarLoadout.FromPlayer(model.defaultCar);
            CarStats have = now.Stats, would = _store ? now.With(_item).Stats : have;
            carName.text = (_store ? now.With(_item) : now).car.displayName.ToUpperInvariant();
            itemName.text = _item == null || _item.type == SaveItem.ItemType.Carro ? "" : _item.Label.ToUpperInvariant();
            // na garagem o número ao lado é o que a própria peça muda; na loja (ou num carro ainda não comprado), a troca
            bool visual = _item == null || _item.type == SaveItem.ItemType.Color || _item.type == SaveItem.ItemType.Adesivo;
            for (int i = 0; i < 4; i++)
            {
                float a = Bar(have[i]), b = Bar(would[i]);
                Span(fills[i], 0f, Mathf.Min(a, b));
                Span(changes[i], Mathf.Min(a, b), Mathf.Max(a, b));
                changes[i].GetComponent<Image>().color = b >= a ? gain : loss;
                float d = visual ? 0f : _store ? would[i] - have[i]
                    : _item.type == SaveItem.ItemType.Carro && _item.car != null ? _item.car.stats[i] : _item.stats[i];
                deltas[i].text = Mathf.Abs(d) < 0.05f ? "" : (d > 0f ? "+" : "-") + Mathf.Abs(d).ToString("0.#");
                deltas[i].color = d >= 0f ? gain : loss;
            }
        }

        private static void Span(RectTransform r, float from, float to)
        {
            r.anchorMin = new Vector2(from, 0f);
            r.anchorMax = new Vector2(to, 1f);
            r.offsetMin = r.offsetMax = Vector2.zero;
        }
    }
}
