using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Gasoline.UI
{
    /// <summary>
    /// Movimento das telas: entrar, sair, saltar, contar. Tudo por cima do que está montado na cena: ao terminar (ou ser
    /// interrompido) o objeto fica exatamente onde estava, então mudar o layout não exige mexer aqui.
    /// Anda com o tempo parado (pausa) e nunca segura o toque: um botão já funciona enquanto entra.
    /// </summary>
    public class UIMotion : MonoBehaviour
    {
        private enum Kind { Slide, Scale, Fade, Value }

        private class Tween
        {
            public Object owner;
            public Kind kind;
            public float t, delay, seconds;
            public Action<float> step;    // recebe 0..1, sem curva
            public Action undo, done;
        }

        private static UIMotion _runner;
        private static readonly List<Tween> _all = new List<Tween>();

        /// <summary>Passo do quadro. O quadro longo depois de uma carga não pode comer a animação inteira.</summary>
        public static float Delta
        {
            get { return Time.captureFramerate > 0 ? 1f / Time.captureFramerate : Mathf.Min(Time.unscaledDeltaTime, 0.05f); }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Forget() { _runner = null; _all.Clear(); }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Boot()
        {
            GameObject go = new GameObject("UIMotion");
            DontDestroyOnLoad(go);
            _runner = go.AddComponent<UIMotion>();
            SceneManager.sceneLoaded += (scene, mode) => ButtonFeel.InstallAll();
        }

        private void Update()
        {
            float dt = Delta;
            for (int i = 0; i < _all.Count; i++)
            {
                Tween w = _all[i];
                if (w == null) continue;
                if (w.owner == null) { _all[i] = null; continue; }   // a cena dele fechou
                if (w.delay > 0f) { w.delay -= dt; continue; }
                w.t += dt;
                float u = w.seconds <= 0f ? 1f : Mathf.Clamp01(w.t / w.seconds);
                w.step(u);
                // o passo pode ter trocado esta animação por outra
                if (u >= 1f && _all[i] == w) { _all[i] = null; if (w.done != null) w.done(); }
            }
            _all.RemoveAll(w => w == null);
        }

        private static void Add(Object owner, Kind kind, float seconds, float delay, Action<float> step, Action undo, Action done)
        {
            Tween w = new Tween { owner = owner, kind = kind, seconds = seconds, delay = delay, step = step, undo = undo, done = done };
            step(0f);
            _all.Add(w);
        }

        private static void Stop(Object owner, Kind kind)
        {
            for (int i = 0; i < _all.Count; i++)
            {
                Tween w = _all[i];
                if (w == null || w.owner != owner || w.kind != kind) continue;
                _all[i] = null;
                if (w.undo != null) w.undo();
            }
        }

        /// <summary>Leva ao fim, agora, tudo o que está animando debaixo deste objeto.</summary>
        public static void Finish(Transform root)
        {
            for (int i = 0; i < _all.Count; i++)
            {
                Tween w = _all[i];
                if (w == null || w.owner == null || w.seconds == float.MaxValue) continue;   // botão que o dedo segura
                Transform at = w.owner is Component c ? c.transform : w.owner is GameObject g ? g.transform : null;
                if (at == null || !at.IsChildOf(root)) continue;
                _all[i] = null;
                w.step(1f);
                if (w.done != null) w.done();
            }
        }

        public static bool Busy(Transform root)
        {
            foreach (Tween w in _all)
                if (w != null && w.owner is Component c && c != null && c.transform.IsChildOf(root)) return true;
            return false;
        }

        // ---------- curvas ----------

        public static float Out(float u) { u = 1f - u; return 1f - u * u * u; }

        /// <summary>Passa um pouco do ponto e volta.</summary>
        public static float Back(float u) { u -= 1f; return 1f + u * u * (2.7f * u + 1.7f); }

        // ---------- movimentos ----------

        /// <summary>Vem de <paramref name="from"/> (em pontos da tela de referência) até o lugar dele.</summary>
        public static void Slide(RectTransform r, Vector2 from, float delay = 0f, float seconds = 0.3f, bool overshoot = false)
        {
            Stop(r, Kind.Slide);
            Vector2 now = Vector2.zero;
            Action<Vector2> to = v => { r.anchoredPosition += v - now; now = v; };
            Add(r, Kind.Slide, seconds, delay, u => to(from * (1f - (overshoot ? Back(u) : Out(u)))), () => to(Vector2.zero), null);
        }

        private static void Scale(Transform t, float seconds, float delay, Func<float, Vector2> factor)
        {
            Stop(t, Kind.Scale);
            Vector2 now = Vector2.one;
            Action<Vector2> to = v =>
            {
                Vector3 s = t.localScale;
                t.localScale = new Vector3(s.x / now.x * v.x, s.y / now.y * v.y, s.z);
                now = v;
            };
            Add(t, Kind.Scale, seconds, delay, u => to(factor(u)), () => to(Vector2.one), null);
        }

        /// <summary>Cresce (ou encolhe, com from maior que 1) até o tamanho dele, passando um pouco do ponto.</summary>
        public static void Pop(Transform t, float from = 0.7f, float delay = 0f, float seconds = 0.28f)
        {
            Scale(t, seconds, delay, u => Vector2.one * Mathf.LerpUnclamped(from, 1f, Back(u)));
        }

        /// <summary>Vai até o tamanho dele sem passar do ponto: para fotos que cobrem a tela.</summary>
        public static void Settle(Transform t, float from, float seconds = 0.35f)
        {
            Scale(t, seconds, 0f, u => Vector2.one * Mathf.Lerp(from, 1f, Out(u)));
        }

        /// <summary>Pulinho no lugar, para dizer "mudou isto".</summary>
        public static void Punch(Transform t, float amount = 0.16f, float seconds = 0.26f, float delay = 0f)
        {
            Scale(t, seconds, delay, u => Vector2.one * (1f + amount * Mathf.Sin(u * Mathf.PI * 1.5f) * (1f - u) * 1.6f));
        }

        /// <summary>Objeto do cenário amassa e estica no lugar, com os pés no chão.</summary>
        public static void Hop(Transform t, float strength = 1f)
        {
            Scale(t, 0.42f, 0f, u =>
            {
                float s = Mathf.Sin(u * Mathf.PI * 3f) * (1f - u) * (1f - u) * 0.16f * strength;
                return new Vector2(1f + s * 0.6f, 1f - s);
            });
        }

        /// <summary>Fica neste tamanho até outra animação de tamanho (ou <see cref="Rest"/>) tirar.</summary>
        public static void Hold(Transform t, float size)
        {
            Scale(t, float.MaxValue, 0f, u => Vector2.one * size);
        }

        public static void Rest(Transform t) { Stop(t, Kind.Scale); }

        /// <summary>Balança para os lados: "assim não dá".</summary>
        public static void Shake(RectTransform r, float amount = 22f)
        {
            Stop(r, Kind.Slide);
            Vector2 now = Vector2.zero;
            Action<float> to = x => { Vector2 v = new Vector2(x, 0f); r.anchoredPosition += v - now; now = v; };
            Add(r, Kind.Slide, 0.34f, 0f, u => to(Mathf.Sin(u * Mathf.PI * 6f) * amount * (1f - u)), () => to(0f), null);
        }

        public static CanvasGroup Group(GameObject go)
        {
            CanvasGroup g = go.GetComponent<CanvasGroup>();
            return g != null ? g : go.AddComponent<CanvasGroup>();
        }

        public static void Fade(CanvasGroup g, float from, float to, float seconds = 0.2f, float delay = 0f, Action done = null)
        {
            Stop(g, Kind.Fade);
            Add(g, Kind.Fade, seconds, delay, u => g.alpha = Mathf.Lerp(from, to, u), null, done);
        }

        /// <summary>Aparece deslizando. É a entrada padrão de tudo.</summary>
        public static void Enter(Component c, Vector2 from, float delay = 0f, float seconds = 0.3f)
        {
            Fade(Group(c.gameObject), 0f, 1f, seconds * 0.7f, delay);
            Slide((RectTransform)c.transform, from, delay, seconds);
        }

        /// <summary>Qualquer valor de 0 a 1, com a curva de saída suave. O dono identifica: outra no mesmo dono substitui.</summary>
        public static void Value(Object owner, float seconds, float delay, Action<float> step, Action done = null)
        {
            Stop(owner, Kind.Value);
            Add(owner, Kind.Value, seconds, delay, u => step(Out(u)), null, done);
        }

        /// <summary>Como <see cref="Value"/>, sem curva.</summary>
        public static void Linear(Object owner, float seconds, float delay, Action<float> step, Action done = null)
        {
            Stop(owner, Kind.Value);
            Add(owner, Kind.Value, seconds, delay, step, null, done);
        }

        /// <summary>Número correndo de um valor a outro.</summary>
        public static void Count(TMP_Text label, int from, int to, Func<int, string> text, float seconds = 0.7f, float delay = 0f, Action done = null)
        {
            int shown = int.MinValue;
            Value(label, seconds, delay, u =>
            {
                int n = Mathf.RoundToInt(Mathf.Lerp(from, to, u));
                if (n == shown) return;   // montar texto igual só gastaria memória
                shown = n;
                label.text = text(n);
            }, done);
        }

        // ---------- painéis por cima da tela ----------

        /// <summary>Liga o painel: o fundo escurece e o conteúdo sobe junto.</summary>
        public static void OpenPanel(GameObject panel)
        {
            panel.SetActive(true);
            CanvasGroup g = Group(panel);
            g.blocksRaycasts = true;
            Fade(g, 0f, 1f, 0.16f);
            foreach (Transform t in panel.transform)
            {
                RectTransform r = (RectTransform)t;
                if (r.anchorMin == r.anchorMax) Slide(r, new Vector2(0f, -70f), 0f, 0.24f);
            }
        }

        /// <summary>Some rápido e desliga. O toque passa direto desde o primeiro quadro.</summary>
        public static void ClosePanel(GameObject panel)
        {
            if (!panel.activeInHierarchy) { panel.SetActive(false); return; }
            CanvasGroup g = Group(panel);
            g.blocksRaycasts = false;
            Fade(g, g.alpha, 0f, 0.12f, 0f, () => panel.SetActive(false));
        }
    }
}
