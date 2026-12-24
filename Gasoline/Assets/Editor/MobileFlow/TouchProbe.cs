using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Gasoline.EditorTools
{
    /// <summary>
    /// Toque simulado para testes no Editor: acerta o que estiver por cima naquele ponto da tela,
    /// então acusa botão coberto por outro elemento.
    /// </summary>
    public static class TouchProbe
    {
        /// <summary>Toca no centro do objeto (caminho aceito pelo GameObject.Find) e diz o que recebeu o toque.</summary>
        public static string Tap(string path)
        {
            GameObject target = GameObject.Find(path);
            if (target == null) return "NÃO ACHEI " + path;
            Vector3[] c = new Vector3[4];
            ((RectTransform)target.transform).GetWorldCorners(c);
            Canvas canvas = target.GetComponentInParent<Canvas>().rootCanvas;
            Camera cam = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            Vector2 at = RectTransformUtility.WorldToScreenPoint(cam, (c[0] + c[2]) * 0.5f);
            return path + ": " + TapAt(at);
        }

        public static string TapAt(Vector2 at)
        {
            PointerEventData e = new PointerEventData(EventSystem.current) { position = at, pressPosition = at, pointerId = 0 };
            List<RaycastResult> hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(e, hits);
            if (hits.Count == 0) return at + " vazio";
            e.pointerCurrentRaycast = e.pointerPressRaycast = hits[0];
            GameObject top = hits[0].gameObject;
            GameObject down = ExecuteEvents.ExecuteHierarchy(top, e, ExecuteEvents.pointerDownHandler);
            GameObject click = ExecuteEvents.GetEventHandler<IPointerClickHandler>(top);
            if (down != null) ExecuteEvents.Execute(down, e, ExecuteEvents.pointerUpHandler);
            if (click != null) ExecuteEvents.Execute(click, e, ExecuteEvents.pointerClickHandler);
            return at + " topo=" + top.name + " clique=" + (click != null ? click.name : "nenhum");
        }

        /// <summary>Tamanho físico das áreas de toque, em milímetros, para uma tela de 'ppi' pontos.</summary>
        public static string Sizes(float ppi)
        {
            StringBuilder sb = new StringBuilder();
            foreach (UnityEngine.UI.Button b in Object.FindObjectsByType<UnityEngine.UI.Button>(FindObjectsSortMode.None))
            {
                UnityEngine.UI.Graphic g = b.targetGraphic;
                if (g == null) continue;
                Vector3 s = b.transform.lossyScale / g.canvas.rootCanvas.transform.lossyScale.x * g.canvas.rootCanvas.scaleFactor;
                Rect r = g.rectTransform.rect;
                Vector4 p = g.raycastPadding;
                float w = (r.width - p.x - p.z) * Mathf.Abs(s.x) / ppi * 25.4f, h = (r.height - p.y - p.w) * Mathf.Abs(s.y) / ppi * 25.4f;
                sb.AppendLine(b.transform.parent.name + "/" + b.name + " " + w.ToString("0.0") + " x " + h.ToString("0.0") + " mm");
            }
            return sb.ToString();
        }
    }
}
