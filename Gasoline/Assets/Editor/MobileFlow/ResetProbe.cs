using System;
using System.Collections;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Gasoline.Core;
using Gasoline.Kaiju;
using Gasoline.Track;
using Debug = UnityEngine.Debug;
using Object = UnityEngine.Object;

namespace Gasoline.EditorTools
{
    /// <summary>
    /// Confere batidas e reposicionamento sem abrir a janela da Unity: muro de frente, sentido errado, rival na frente,
    /// freio de propósito, beirada, volta inteira sem reset indevido e a rampa secreta. Sem -quit:
    /// Unity -batchmode -nographics -projectPath . -executeMethod Gasoline.EditorTools.ResetProbe.Batch -scene Assets/a.unity,Assets/b.unity
    /// </summary>
    [InitializeOnLoad]
    public static class ResetProbe
    {
        private const string Key = "gasoline.resetProbe";
        private static readonly StringBuilder Report = new StringBuilder();
        private static int _resets;
        private static float _putAt;
        private static string _log = "";
        private static RaceDirector _d;
        private static RaceParticipant _p;
        private static ScriptedInputProvider _in;

        static ResetProbe()
        {
            if (!Application.isBatchMode || !SessionState.GetBool(Key, false)) return;
            EditorApplication.playModeStateChanged += s =>
            {
                if (s == PlayModeStateChange.EnteredEditMode) Next();
                if (s != PlayModeStateChange.EnteredPlayMode) return;
                RaceDirector.Instance.StartCoroutine(Steps());
            };
        }

        public static void Batch()
        {
            SessionState.SetBool(Key, true);
            Next();
        }

        /// <summary>Abre a próxima cena da lista (-scene a.unity,b.unity) ou encerra.</summary>
        private static void Next()
        {
            string[] a = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(a, "-scene"), at = SessionState.GetInt(Key + ".at", 0);
            string[] scenes = (i >= 0 ? a[i + 1] : "Assets/Scenes/GS_Map_04_NeonTouge.unity").Split(',');
            if (at >= scenes.Length) { EditorApplication.Exit(0); return; }
            SessionState.SetInt(Key + ".at", at + 1);
            EditorSceneManager.OpenScene(scenes[at]);
            EditorApplication.EnterPlaymode();
        }

        private static void Line(string s) { Report.AppendLine(s); }

        private static void Put(RaceParticipant p, int node, float yaw, float speed, float lateral = 0f)
        {
            TrackNode n = _d.track.GetActiveNode(node);
            Quaternion rot = Quaternion.LookRotation(n.forward) * Quaternion.Euler(0f, yaw, 0f);
            p.PlaceAt(n.PointAt(lateral), rot);
            p.bodyRigidbody.linearVelocity = p.sphereRigidbody.linearVelocity = rot * Vector3.forward * speed;
            RoadAssist.Of(_p).Clear();
            _resets = 0;
            _putAt = Time.time;
            _log = "";
        }

        /// <summary>Espera o reset (ou o limite). Devolve o tempo em t[0], -1 se não veio.</summary>
        private static IEnumerator Wait(float limit, float[] t)
        {
            float s = Time.time;
            while (_resets == 0 && Time.time - s < limit) yield return null;
            t[0] = _resets > 0 ? Time.time - s : -1f;
        }

        private static float Lateral()
        {
            TrackNode n = _d.track.GetActiveNode(_d.track.ClosestActiveNodeFull(_p.transform.position));
            return Mathf.Abs(Vector3.Dot(_p.transform.position - n.position, n.Right));
        }

        private static string Near()
        {
            string s = "";
            foreach (Collider c in Physics.OverlapSphere(_p.transform.position + Vector3.up, 3f, ~0, QueryTriggerInteraction.Ignore))
                if (c.GetComponentInParent<RaceParticipant>() != _p) s += c.name + " ";
            return s;
        }

        private static float Facing()
        {
            Vector3 f = _d.track.ForwardAt(_p.transform.position, _p.NodeHint), b = _p.bodyRigidbody.rotation * Vector3.forward;
            f.y = b.y = 0f;
            return Vector3.Angle(f, b);
        }

        /// <summary>Motorista simples: mira o meio da pista adiante.</summary>
        private static void Steer(float throttle)
        {
            Vector3 aim = _d.track.GetActiveNode(_p.NodeHint + 4).position - _p.transform.position;
            Vector3 local = Quaternion.Inverse(_p.bodyRigidbody.rotation) * aim;
            float angle = Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg;
            _in.Set(angle / 18f, _p.SpeedKmh > 125f ? throttle * 0.3f : throttle, 0f);
        }

        private static IEnumerator Steps()
        {
            int reset0 = GameSettings.AutoReset, edge0 = GameSettings.EdgeSlow;
            GameSettings.AutoReset = GameSettings.DefaultReset;
            GameSettings.EdgeSlow = GameSettings.DefaultEdge;
            Time.captureFramerate = 60;
            _d = RaceDirector.Instance;
            for (int i = 0; i < 60; i++) yield return null;
            _d.HoldIntro(false);
            for (int i = 0; i < 900 && !_d.IsRacing; i++) { if (i == 60) _d.StartRace(); yield return null; }
            _p = _d.LocalPlayer;
            _in = _p.gameObject.AddComponent<ScriptedInputProvider>();
            _p.car.inputProvider = _in;
            _p.SetInputProvider(_in);
            RaceSignals.ParticipantRespawned += w => { if (w != _p) return; _resets++; _log += "[" + (Time.time - _putAt).ToString("0.0") + "s pos " + w.transform.position.ToString("F0") + " nó " + w.NodeHint + "] "; };
            RaceParticipant rival = null;
            foreach (RaceParticipant o in _d.Participants)
                if (o != _p) { rival = o; o.SetMovementEnabled(false); o.safetyGraceUntil = Time.time + 9999f; }
            int count = _d.track.ActiveNodeCount;
            // na largada: nem pulo nem boost
            Gasoline.Combat.CarBoost boost = Gasoline.Combat.BoostCombat.Instance.Of(_p);
            float meter0 = boost.Meter;
            _in.jump = _in.boost = true;
            yield return new WaitForSeconds(0.3f);
            Line("largada: medidor " + meter0.ToString("0.00") + ", pulos " + boost.Jump.Count + ", boost " + boost.Active);
            _in.jump = _in.boost = false;
            yield return null;
            boost.Gain(0.13f, Gasoline.Combat.CarBoost.Source.Energy);
            _in.jump = true;
            yield return new WaitForSeconds(0.3f);
            Line("com 13% ganhos na pista: pulos " + boost.Jump.Count);
            _in.jump = false;
            // a bola de neve pega quem o teste põe atrás dela
            foreach (MonoBehaviour m in Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
                if (m.GetType().Name == "Snowball") { m.StopAllCoroutines(); m.gameObject.SetActive(false); }
            float[] t = new float[1];
            _in.Set(0f, 1f, 0f);
            yield return new WaitForSeconds(2f);
            Line(_d.track.trackId + ": " + count + " nós, fase " + _d.Phase);

            // pista inteira dirigindo, com drift nas curvas: nenhum reset pode acontecer sozinho
            int from = _d.track.pointToPoint ? Mathf.RoundToInt(_d.track.startFraction * count) + 2 : 4;
            Put(_p, from, 0f, 15f);
            yield return null;
            _resets = 0;
            float begin = Time.time, sum = 0f, edge = 0f;
            int last = _p.NodeHint, frames = 0;
            while (sum < count * (_d.track.pointToPoint ? 0.8f : 0.95f) && Time.time - begin < 240f && !_p.finished)
            {
                Steer(1f);
                if (Mathf.Abs(_in.horizontal) > 0.6f) _in.handbrake = 1f;
                int before = _resets;
                yield return null;
                if (_resets > before) Line("   reset no nó " + last + " aos " + (Time.time - begin).ToString("0") + " s, pos " + _p.transform.position.ToString("F0"));
                int now = _p.NodeHint, step = now - last;
                if (step < -count / 2) step += count;
                sum += step;
                last = now;
                frames++;
                if (RoadAssist.Of(_p).Edge > 0f) edge++;
            }
            Line("pista inteira: " + sum + "/" + count + " nós em " + (Time.time - begin).ToString("0") + " s, resets " + _resets + ", tempo na beirada " + (100f * edge / Mathf.Max(1, frames)).ToString("0") + "%");

            foreach (float yaw in new[] { 90f, -60f, 180f })
            {
                int ok = 0, none = 0, again = 0, hit = 0, total = 0;
                float worstT = 0f, sumT = 0f, worstLat = 0f, worstAng = 0f;
                for (int k = 1; k < 15; k++)
                {
                    int node = count * k / 16;
                    _in.Set(0f, 1f, 0f);
                    Put(_p, node, yaw, yaw == 180f ? 5f : 25f);
                    yield return null;
                    _resets = 0;
                    total++;
                    yield return Wait(5f, t);
                    if (t[0] < 0f) { none++; Line("   nó " + node + " sem reset: agora no nó " + _p.NodeHint + ", ângulo " + Facing().ToString("0") + ", " + _p.SpeedKmh.ToString("0") + " km/h"); continue; }
                    sumT += t[0];
                    worstT = Mathf.Max(worstT, t[0]);
                    float lat = Lateral(), ang = Facing();
                    worstLat = Mathf.Max(worstLat, lat);
                    worstAng = Mathf.Max(worstAng, ang);
                    if (lat < 1.5f && ang < 25f) ok++;
                    else Line("   nó " + node + ": lateral " + lat.ToString("0.0") + ", ângulo " + ang.ToString("0"));
                    // 0,8 s sem tocar em nada depois de voltar, e então dirigindo
                    _resets = 0;
                    float slow = 999f, s = Time.time;
                    string track = "";
                    while (Time.time - s < 0.8f)
                    {
                        yield return null;
                        if (_p.SpeedKmh < 25f && slow >= 25f)
                            track = "lento aos " + (Time.time - s).ToString("0.00") + " s, lateral " + Lateral().ToString("0.0") + ", ângulo " + Facing().ToString("0") + ", pos " + _p.transform.position.ToString("F0") + " perto de " + Near();
                        slow = Mathf.Min(slow, _p.SpeedKmh);
                    }
                    if (slow < 25f) { hit++; Line("   nó " + node + " " + track); }
                    while (Time.time - s < 4f) { Steer(0.6f); yield return null; }
                    if (_resets > 0) { again++; Line("   nó " + node + " de novo: " + _log); }
                }
                Line("ângulo " + yaw + ": " + total + " testes, sem reset " + none + ", bem colocado " + ok + ", tempo médio " +
                     (sumT / Mathf.Max(1, total - none)).ToString("0.0") + " s (pior " + worstT.ToString("0.0") + "), pior lateral " + worstLat.ToString("0.0") +
                     " m, pior ângulo " + worstAng.ToString("0") + ", bateu em 0,8 s sem tocar " + hit + ", outro reset em 4 s " + again);
            }

            // de frente com um rival parado
            int straight = 0;
            for (int i = 10; i < count * 0.8f; i++)
            {
                float c = 0f;
                for (int j = 0; j < 8; j++) c += _d.track.GetActiveNode(i + j).curvature;
                float b = 0f;
                for (int j = 0; j < 8; j++) b += _d.track.GetActiveNode(straight + j).curvature;
                if (c < b || straight == 0) straight = i;
            }
            _in.Set(0f, 1f, 0f);
            Put(rival, straight + 3, 180f, 0f);
            rival.bodyRigidbody.constraints = rival.sphereRigidbody.constraints = RigidbodyConstraints.FreezeAll;
            Put(_p, straight, 0f, 10f);
            yield return null;
            _resets = 0;
            yield return Wait(6f, t);
            Vector3 gap = rival.transform.position - _p.transform.position;
            yield return new WaitForSeconds(1.5f);
            Line("rival travado na frente: reset em " + t[0].ToString("0.0") + " s, voltou a " + gap.magnitude.ToString("0") + " m dele, 1,5 s depois a " + _p.SpeedKmh.ToString("0") + " km/h");
            rival.bodyRigidbody.constraints = rival.sphereRigidbody.constraints = RigidbodyConstraints.None;
            rival.PlaceAt(_d.track.GetActiveNode(straight).position + Vector3.up * 300f, Quaternion.identity);
            rival.bodyRigidbody.isKinematic = rival.sphereRigidbody.isKinematic = true;

            // de propósito: freando 3 s e ré 2 s não pode resetar
            Put(_p, straight, 0f, 25f);
            yield return null;
            _resets = 0;
            _in.Set(0f, -1f, 0f);
            yield return new WaitForSeconds(3f);
            _in.Set(0f, 0f, 0f);
            yield return new WaitForSeconds(2f);
            Line("freio e ré por 3 s, parado sem acelerar 2 s: resets " + _resets);

            // volante contra o muro, antes e depois
            GameSettings.AutoReset = 3;
            foreach (float crawl in new[] { 0f, RoadAssist.CrawlSteer })
            {
                _p.car.crawlSteer = crawl;
                _in.Set(0f, 1f, 0f);
                Put(_p, straight, 90f, 20f);
                yield return new WaitForSeconds(1.2f);
                float a0 = Facing();
                _in.Set(-1f, 1f, 0f);
                yield return new WaitForSeconds(1f);
                Line("de bico no muro, volante cheio 1 s, mínimo " + crawl + ": ângulo " + a0.ToString("0") + " > " + Facing().ToString("0") + ", " + _p.SpeedKmh.ToString("0") + " km/h");
            }
            GameSettings.AutoReset = 1;

            // beirada
            foreach (int e in new[] { 2, 1, 2, 3, 1 })
            {
                GameSettings.EdgeSlow = e;
                float w = _d.track.GetActiveNode(straight).width * 0.5f;
                _in.Set(0f, 1f, 0f);
                Put(_p, straight, 0f, 50f, (w + 0.7f) / w);
                float s = Time.time, slow = 999f;
                while (Time.time - s < 0.7f) { yield return null; slow = Mathf.Min(slow, _p.SpeedKmh); }
                Line("beirada " + e + ": 180 km/h, 0,7 s no acostamento > " + _p.SpeedKmh.ToString("0") + " km/h (mínima " + slow.ToString("0") + ")");
            }
            GameSettings.EdgeSlow = 2;

            // rampa secreta
            foreach (RoofJump j in Object.FindObjectsByType<RoofJump>(FindObjectsSortMode.None))
            {
                Vector3 at = j.transform.position - j.transform.forward * 22f;
                RaycastHit h;
                if (Physics.Raycast(at + Vector3.up * 4f, Vector3.down, out h, 12f, _p.car.drivableSurface)) at = h.point;
                _in.Set(0f, 1f, 0f);
                _p.PlaceAt(at, j.transform.rotation);
                _p.bodyRigidbody.linearVelocity = _p.sphereRigidbody.linearVelocity = j.transform.forward * 20f;
                yield return null;
                _resets = 0;
                float ang = Facing();
                _putAt = Time.time;
                _log = "";
                float close = 999f, end = Time.time + 4f;
                while (Time.time < end) { yield return null; close = Mathf.Min(close, Vector3.Distance(_p.transform.position, j.landing.position)); }
                Line("rampa " + j.name + ": entrada a " + ang.ToString("0") + " graus da pista, 4 s depois resets " + _resets + " " + _log + ", a " +
                     Vector3.Distance(_p.transform.position, j.landing.position).ToString("0") + " m do pouso (passou a " + close.ToString("0") + " m), " + _p.SpeedKmh.ToString("0") + " km/h");
            }

            GameSettings.AutoReset = reset0;
            GameSettings.EdgeSlow = edge0;
            Debug.Log("[ResetProbe]\n" + Report + "[ResetProbe FIM]");
            EditorApplication.ExitPlaymode();
        }
    }
}
