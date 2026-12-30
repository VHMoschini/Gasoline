using System;
using System.Collections.Generic;
using UnityEngine;
using Gasoline.Track;
using K = Gasoline.EditorTools.ProposalKit;
using N = Gasoline.EditorTools.NovosKit;

namespace Gasoline.EditorTools
{
    /// <summary>
    /// Túnel de São Paulo (atalho da Rebouças para a Paulista): passa por baixo de uma praça suspensa. Azulejo claro com faixa,
    /// duas linhas de luz, ventiladores no teto e placas de turbo no fundo do mergulho. A praça tampa o buraco do terreno.
    /// </summary>
    public class SaoPauloTunnel
    {
        private const float In = 9.2f, Out = 10.7f, High = 7.8f, Roof = 9f, Wide = 26f;
        private readonly MapBuildContext c; private readonly NovosKit k; private readonly Paint p; private readonly RoadWeb.Lane l;
        public readonly int from, to;
        private readonly float[] _left, _right;   // largura da praça de cada lado

        public SaoPauloTunnel(MapBuildContext ctx, NovosKit kit, int side)
        {
            c = ctx; k = kit; p = kit.p; l = kit.web.side[side];
            from = 2; to = l.pts.Count - 3;
            while (from < to && Main(l.pts[from]) < 13.6f) from++;
            while (to > from && Main(l.pts[to]) < 13.6f) to--;
            _left = new float[l.pts.Count]; _right = new float[l.pts.Count];
            for (int i = from; i <= to; i++) { _left[i] = Room(i, -1f); _right[i] = Room(i, 1f); }
        }

        /// <summary>Distância até o asfalto da principal, em qualquer altura.</summary>
        private float Main(Vector3 q) { float y; return Mathf.Abs(k.web.main.Off(q, out y, 9999f)) - k.web.main.half; }
        private float Room(int i, float s) { float w = Wide; while (w > Out && Main(l.pts[i] + l.right[i] * s * w) < 7.9f) w -= 0.5f; return Mathf.Max(w, Out); }

        /// <summary>Em cima da praça? Devolve a altura do piso dela.</summary>
        public bool Over(float x, float z, float grow, out float top)
        {
            int best = -1; float d = 1e9f; top = 0f;
            for (int i = from; i <= to; i++) { float a = l.pts[i].x - x, b = l.pts[i].z - z, e = a * a + b * b; if (e < d) { d = e; best = i; } }
            if (best < 0 || d > 1600f) return false;
            Vector3 v = new Vector3(x, 0f, z) - l.pts[best]; float lat = v.x * l.right[best].x + v.z * l.right[best].z, along = v.x * l.tans[best].x + v.z * l.tans[best].z;
            if ((best == from && along < -grow - 0.5f) || (best == to && along > grow + 0.5f)) return false;
            top = l.pts[best].y + Roof;
            return lat > -_left[best] - grow && lat < _right[best] + grow;
        }

        /// <summary>Terreno desta região: some embaixo da praça e nunca entra no túnel.</summary>
        public float Dig(float x, float z, float natural)
        {
            float top; if (!Over(x, z, 14f, out top)) return natural;
            float inner; bool under = Over(x, z, -1f, out inner);
            int best = Near(x, z); Vector3 v = new Vector3(x, 0f, z) - l.pts[best]; float lat = Mathf.Abs(v.x * l.right[best].x + v.z * l.right[best].z);
            if (under || lat < Out + 14.5f) return Mathf.Min(natural, top - Roof - 1.8f);
            return Mathf.Min(natural, top - 0.4f);
        }

        private int Near(float x, float z) { int b = from; float d = 1e9f; for (int i = from; i <= to; i++) { float u = l.pts[i].x - x, w = l.pts[i].z - z, e = u * u + w * w; if (e < d) { d = e; b = i; } } return b; }

        private Vector3 At(int i, float lat, float up) { Vector3 q = l.pts[i] + l.right[i] * lat; q.y = k.web.At(l, Mathf.Min(i, l.Segs - 1), i < l.Segs ? 0f : 1f, 0f).y + up; return q; }

        public void Build()
        {
            Color tile = N.C(0xf3ead6), tileLow = N.C(0xb9b2a4), green = N.C(0x1f8f4d), yellow = N.C(0xffc62e), roof = N.C(0x8a8580), lamp = N.C(0xfff0c8), conc = N.C(0xb4aea4), dark = N.C(0x5d5a58);
            Color[] wall = { N.C(0xd9674a), N.C(0x3f9aa6), N.C(0xe8a83c), N.C(0x7b63a8), N.C(0x5f9f57) };
            for (int i = from; i < to; i++)
            {
                int j = i + 1; Vector3 up = Vector3.up;
                foreach (float s in new[] { -1f, 1f })
                {
                    Vector3 inward = -l.right[i] * s; Vector3 a, b;
                    Action<float, float, float, float, Color, Color, int, float> band = (y0, y1, x0, x1, lo, hi, tex, glow) =>
                    {
                        p.tex = tex; p.glow = glow; p.wind = tex == Paint.Azulejo ? 0.35f : 0f;
                        p.Face(At(i, s * x0, y0), At(j, s * x0, y0), At(j, s * x1, y1), At(i, s * x1, y1), inward + up * (y1 > 5f ? -0.4f : 0f), lo, hi);
                        p.glow = 0f; p.tex = 0; p.wind = 0f;
                    };
                    band(-0.5f, 1.9f, In, In, tileLow, tile, Paint.Azulejo, 0.10f);
                    band(1.9f, 2.5f, In, In, green, green, Paint.Azulejo, 0.16f);
                    band(2.5f, 3.1f, In, In, yellow, yellow, Paint.Azulejo, 0.16f);
                    band(3.1f, 5.7f, In, In, tile, tile, Paint.Azulejo, 0.16f);
                    band(5.7f, High, In, In - 1.7f, conc, roof, Paint.Concreto, 0.05f);
                    // linha de luz contínua, com junta a cada lance
                    a = At(i, s * (In - 1.2f), 6.55f); b = At(j, s * (In - 1.2f), 6.55f); b = Vector3.Lerp(a, b, 0.88f);
                    Vector3 r = l.right[i] * s; p.Bar(a + r * 0.25f, b + r * 0.25f, 0.62f, dark); p.glow = 1f; p.Bar(a - r * 0.05f - up * 0.12f, b - r * 0.05f - up * 0.12f, 0.42f, lamp); p.glow = 0f;
                    // muro de fora, até o chão, pintado nos trechos que dão para a avenida
                    float w0 = s < 0f ? _left[i] : _right[i], w1 = s < 0f ? _left[j] : _right[j], y, top0 = Roof, top1 = Roof;
                    Vector3 e0 = At(i, s * w0, 0f), e1 = At(j, s * w1, 0f);
                    k.web.main.Off(e0, out y, 9999f); if (w0 < Wide) top0 = Mathf.Max(Roof, y - e0.y + 0.1f); k.web.main.Off(e1, out y, 9999f); if (w1 < Wide) top1 = Mathf.Max(Roof, y - e1.y + 0.1f);
                    Color face = w0 < Wide ? wall[(i / 3) % wall.Length] : conc;
                    p.tex = w0 < Wide ? Paint.Reboco : Paint.Concreto;
                    p.Face(e0 - up * 2.5f, e1 - up * 2.5f, e1 + up * top1, e0 + up * top0, r, face * 0.86f, face);
                    p.tex = Paint.Concreto; p.Bar(e0 + up * (Roof + 0.35f), e1 + up * (Roof + 0.35f), 0.7f, conc); p.tex = 0;
                }
                // teto
                p.tex = Paint.Concreto; p.Face(At(i, -In + 1.7f, High), At(i, In - 1.7f, High), At(j, In - 1.7f, High), At(j, -In + 1.7f, High), Vector3.down, roof, roof);
                // piso da praça: caminho no meio e gramado dos lados
                Action<float, float, float, float, Color, int> floor = (l0, r0, l1, r1, col, tex) => { p.tex = tex; p.Face(At(i, l0, Roof), At(i, r0, Roof), At(j, r1, Roof), At(j, l1, Roof), Vector3.up, col, col); };
                floor(-_left[i], -3f, -_left[j], -3f, N.C(0x7da653), Paint.Grama); floor(3f, _right[i], 3f, _right[j], N.C(0x7da653), Paint.Grama);
                floor(-3f, 3f, -3f, 3f, N.C(0xe2dccd), Paint.Calcada); p.tex = 0;
                if ((i - from) % 6 == 3) foreach (float s in new[] { -1f, 1f }) Fan(At(i, s * 3.1f, High - 1.25f), l.tans[i]);
                if ((i - from) % 7 == 5) Exit(i, (i / 7) % 2 == 0 ? 1f : -1f);
                Vector3 m = At(i, 0f, Roof);
                if (i % 2 == 0) foreach (float s in new[] { -1f, 1f })
                {
                    float w = s < 0f ? _left[i] : _right[i];
                    for (float x = 6.5f; x < w - 2.5f; x += 7f) p.Piece((i + (int)x) % 5 == 0 ? "Ipe_Rosa" : (i + (int)x) % 3 == 0 ? "Ipe_Amarelo" : "Arvore", At(i, s * (x + (i % 4 - 1.5f) * 0.8f), Roof - 0.1f), N.Yaw(i * 61f + x * 9f), c.Range(0.8f, 1.15f), c.Range(0.9f, 1.06f));
                }
                else if (i % 4 == 1) p.Piece("Poste", At(i, 3.6f, Roof), Quaternion.LookRotation(-l.right[i]));
                k.Take(m, 14f);
            }
            Mouth(from, -1f); Mouth(to, 1f);
            Solid();
            // turbo só na saída: depois da última curva, com a reta da avenida inteira pela frente
            int exit = to - 1; Vector3 way = l.pts[to] - l.pts[to - 1];
            while (exit > from + 1 && Vector3.Angle(l.pts[exit] - l.pts[exit - 1], way) < 6f) exit--;
            k.PadOn(l, Mathf.Min(exit + 2, to - 2));
            K.Chooser(c, l.name, c.track.branches.Find(b => b.routeId == l.name).entryNode, 0.45f);
        }

        /// <summary>
        /// Paredes e teto que seguram o carro: a mureta da pista tem pouca altura e quem subia nela numa batida atravessava o azulejo.
        /// </summary>
        private void Solid()
        {
            List<Vector3> v = new List<Vector3>(); List<int> t = new List<int>();
            for (int i = from; i <= to; i++)
            {
                v.Add(At(i, -In, -1f)); v.Add(At(i, -In, High)); v.Add(At(i, In, High)); v.Add(At(i, In, -1f));
                if (i == from) continue;
                for (int e = 0; e < 3; e++) { int b = v.Count - 4 + e, a = b - 4; foreach (int q in new[] { a, b, b + 1, a, b + 1, a + 1 }) t.Add(q); }
            }
            int n = t.Count; for (int i = 0; i < n; i += 3) { t.Add(t[i]); t.Add(t[i + 2]); t.Add(t[i + 1]); }   // os dois lados
            Mesh m = new Mesh(); m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateBounds();
            GameObject go = c.PlaceEmpty("TunnelWalls", Vector3.zero, Quaternion.identity, k.root);
            go.AddComponent<MeshCollider>().sharedMesh = MapAssets.SaveMesh(m, "saopaulo", "TunnelWalls");
        }

        /// <summary>Ventilador de túnel: cilindro com bocal e grade.</summary>
        private void Fan(Vector3 at, Vector3 fwd)
        {
            Quaternion q = Quaternion.LookRotation(K.Flat(fwd)) * Quaternion.Euler(90f, 0f, 0f); Color steel = N.C(0xc9ced2), ink = N.C(0x2c2d33);
            p.wind = 0.5f; p.Cone(at - q * Vector3.up * 2.2f, 0.95f, 0.8f, 0.7f, 14, steel, q); p.Cone(at - q * Vector3.up * 1.5f, 0.8f, 0.8f, 3f, 14, steel, q); p.Cone(at + q * Vector3.up * 1.5f, 0.8f, 0.95f, 0.7f, 14, steel, q); p.wind = 0f;
            foreach (float s in new[] { -1f, 1f }) { p.Cone(at + q * Vector3.up * (s * 2.23f - (s > 0f ? 0f : 0.02f)), 0.7f, 0.68f, 0.03f, 12, ink, q); p.Bar(at + q * Vector3.up * s * 1.2f, at + q * Vector3.up * s * 1.2f + Vector3.up * 1.3f, 0.16f, ink); }
        }

        /// <summary>Saída de emergência: porta verde acesa e boneco correndo.</summary>
        private void Exit(int i, float s)
        {
            Vector3 r = l.right[i] * s, f = K.Flat(l.tans[i]), o = At(i, s * (In - 0.08f), 0f), n = -r; Color g = N.C(0x18a35a), w = N.C(0xf4fff6);
            Action<float, float, float, float, float, Color> pane = (x0, x1, y0, y1, lift, col) => p.Face(o + f * x0 + Vector3.up * y0 + n * lift, o + f * x1 + Vector3.up * y0 + n * lift, o + f * x1 + Vector3.up * y1 + n * lift, o + f * x0 + Vector3.up * y1 + n * lift, n, col, col);
            pane(-1.1f, 1.1f, 0f, 3.3f, 0.05f, N.C(0x3c4a48)); p.glow = 0.75f; pane(-1.3f, 1.3f, 3.7f, 5f, 0.12f, g);
            pane(-0.18f, 0.12f, 4.1f, 4.55f, 0.16f, w); pane(-0.12f, 0.12f, 4.62f, 4.84f, 0.16f, w); pane(-0.55f, -0.1f, 3.95f, 4.12f, 0.16f, w); pane(0.05f, 0.5f, 4.02f, 4.16f, 0.16f, w); pane(0.6f, 1.05f, 4.25f, 4.4f, 0.16f, w); p.glow = 0f;
        }

        /// <summary>Boca: testeira de concreto com faixa listrada e luminárias.</summary>
        private void Mouth(int i, float s)
        {
            Vector3 dir = K.Flat(l.tans[i]) * s; Color conc = N.C(0xc4beb3), a = N.C(0xffc62e), b = N.C(0x2b2b2e);
            Func<float, float, float, Vector3> at = (x, y, z) => At(i, x, y) + dir * z;
            Action<float, float, float, float> panel = (x0, x1, y0, y1) => p.Face(at(x0, y0, 0.6f), at(x1, y0, 0.6f), at(x1, y1, 0.6f), at(x0, y1, 0.6f), dir, conc * 0.92f, conc);
            float lw = -Mathf.Min(_left[i], Main(l.pts[i] - l.right[i] * (Out + 2f)) > 5f ? 17f : Out), rw = Mathf.Min(_right[i], Main(l.pts[i] + l.right[i] * (Out + 2f)) > 5f ? 17f : Out), top = Roof + 1.3f;
            p.tex = Paint.Concreto;
            panel(lw, -In, -2.5f, top); panel(In, rw, -2.5f, top); panel(-In, In, High, top);
            foreach (float q in new[] { -1f, 1f }) p.Tri(at(q * In, High, 0.6f), at(q * In, 5.7f, 0.6f), at(q * (In - 1.7f), High, 0.6f), dir, conc);
            // espessura da testeira
            p.Face(at(-In, High, 0.6f), at(In, High, 0.6f), at(In, High, -0.4f), at(-In, High, -0.4f), Vector3.down, conc, conc);
            p.Face(at(lw, top, 0.6f), at(rw, top, 0.6f), at(rw, top, -0.6f), at(lw, top, -0.6f), Vector3.up, conc, conc); p.Face(at(lw, top, -0.6f), at(rw, top, -0.6f), at(rw, Roof - 0.5f, -0.6f), at(lw, Roof - 0.5f, -0.6f), -dir, conc, conc);
            p.tex = 0;
            int n = 14; for (int e = 0; e < n; e++) { float x0 = Mathf.Lerp(-In + 1.7f, In - 1.7f, e / (float)n), x1 = Mathf.Lerp(-In + 1.7f, In - 1.7f, (e + 1f) / n); p.Face(at(x0, High, 0.68f), at(x1, High, 0.68f), at(x1, High + 0.8f, 0.68f), at(x0, High + 0.8f, 0.68f), dir, e % 2 == 0 ? a : b, e % 2 == 0 ? a : b); }
            p.glow = 1f; foreach (float x in new[] { -6f, -2f, 2f, 6f }) p.Box(at(x, High + 1.3f, 0.85f), new Vector3(1.6f, 0.35f, 0.4f), Quaternion.LookRotation(dir), N.C(0xfff2cf)); p.glow = 0f;
        }
    }
}
