using System;
using System.Collections;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Gasoline.Core;
using Gasoline.Proposals;

namespace Gasoline.EditorTools
{
    /// <summary>
    /// Corre cada fase e compara, na câmera do jogo, o mesmo quadro com e sem occlusion: diferença é coisa que sumiu. Sem -quit:
    /// Unity -batchmode -projectPath . -executeMethod Gasoline.EditorTools.OcclusionProbe.Batch -scenes a,b -shots pasta
    /// </summary>
    [InitializeOnLoad]
    public static class OcclusionProbe
    {
        private const string Queue = "gasoline.occlusionProbe";

        static OcclusionProbe()
        {
            if (!Application.isBatchMode || SessionState.GetString(Queue, "") == "") return;
            EditorApplication.playModeStateChanged += s =>
            {
                if (s == PlayModeStateChange.EnteredPlayMode) RaceDirector.Instance.StartCoroutine(Run());
                if (s == PlayModeStateChange.EnteredEditMode) EditorApplication.delayCall += Next;
            };
        }

        private static string Arg(string name) { string[] a = Environment.GetCommandLineArgs(); return a[Array.IndexOf(a, name) + 1]; }

        public static void Batch() { SessionState.SetString(Queue, Arg("-scenes") + ",fim"); Next(); }

        private static void Next()
        {
            string[] left = SessionState.GetString(Queue, "").Split(new[] { ',' }, 2);
            if (left[0] == "fim") { EditorApplication.Exit(0); return; }
            SessionState.SetString(Queue, left[1]);
            EditorSceneManager.OpenScene("Assets/Scenes/" + left[0] + ".unity");
            EditorApplication.EnterPlaymode();
        }

        private static Camera _cam; private static RenderTexture _rt; private static Texture2D _tex; private static int _n, _bad; private static string _where;

        private static void Compare(string when)
        {
            Camera main = Camera.main; if (main == null) return;
            if (_cam == null) { _cam = new GameObject("occ").AddComponent<Camera>(); _cam.enabled = false; _rt = new RenderTexture(640, 288, 24); _tex = new Texture2D(640, 288, TextureFormat.RGB24, false); }
            _cam.CopyFrom(main); _cam.enabled = false; _cam.targetTexture = _rt; _cam.allowHDR = false; _cam.transform.SetPositionAndRotation(main.transform.position, main.transform.rotation);
            Color32[][] px = new Color32[2][]; byte[][] png = new byte[2][];
            for (int on = 0; on < 2; on++)
            {
                _cam.useOcclusionCulling = on == 1; _cam.Render(); RenderTexture.active = _rt;
                _tex.ReadPixels(new Rect(0, 0, 640, 288), 0, 0); px[on] = _tex.GetPixels32(); png[on] = null;
                if (on == 1)
                {
                    int diff = 0; for (int k = 0; k < px[0].Length; k++) if (Mathf.Abs(px[0][k].r - px[1][k].r) + Mathf.Abs(px[0][k].g - px[1][k].g) + Mathf.Abs(px[0][k].b - px[1][k].b) > 24) diff++;
                    _n++; if (diff <= 20) continue;
                    _bad++; _where += " " + when + ":" + diff; if (_bad > 8) continue;
                    string f = Arg("-shots") + "/jogo_" + RaceDirector.Instance.track.trackId + "_" + when;
                    File.WriteAllBytes(f + "_com.png", _tex.EncodeToPNG());
                    _tex.SetPixels32(px[0]); File.WriteAllBytes(f + "_sem.png", _tex.EncodeToPNG());
                }
            }
            RenderTexture.active = null;
        }

        private static IEnumerator Run()
        {
            _n = _bad = 0; _where = ""; Time.captureFramerate = 30;
            RaceDirector d = RaceDirector.Instance;
            for (int i = 0; i < 300; i++) { if (i % 6 == 0) Compare("abertura" + i); yield return null; }
            int intro = _n; d.HoldIntro(false);
            for (int i = 0; i < 600 && !d.IsRacing; i++) { if (i == 30) d.StartRace(); yield return null; }
            RaceParticipant me = d.LocalPlayer; ScriptedInputProvider pad = me.gameObject.AddComponent<ScriptedInputProvider>(); me.car.inputProvider = pad; me.SetInputProvider(pad);
            float begin = Time.time, real = Time.realtimeSinceStartup; int f = 0;
            while (d.IsRacing && !me.finished && Time.realtimeSinceStartup - real < 75f)
            {
                Vector3 aim = d.track.GetActiveNode(me.NodeHint + 4).position - me.transform.position, l = Quaternion.Inverse(me.bodyRigidbody.rotation) * aim;
                pad.Set(Mathf.Atan2(l.x, l.z) * Mathf.Rad2Deg / 18f, me.SpeedKmh > 140f ? 0.4f : 1f, 0f);
                if (f++ % 10 == 0) Compare("t" + (int)(Time.time - begin));
                yield return null;
            }
            GrandEvent big = UnityEngine.Object.FindFirstObjectByType<GrandEvent>();
            Debug.Log("[OccJogo] " + d.track.trackId + ": " + _n + " quadros comparados (" + intro + " na abertura), " + (int)(Time.time - begin) + " s de corrida, volta " + me.lap + ", evento " + (big != null ? big.Started.ToString() : "não tem") + "; quadros diferentes " + _bad + _where);
            EditorApplication.ExitPlaymode();
        }
    }
}
