using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.PostProcessing;
using Gasoline.Events;
using Gasoline.FX;
using Gasoline.Track;

namespace Gasoline.EditorTools
{
    /// <summary>
    /// Ganchos de tech art usados pelo gerador de mapas (MapBuilder e blueprints):
    /// câmera com pós por qualidade e linhas de velocidade, boost pads com setas e
    /// flash, FX de eventos pré-colocados e o passe de otimização de renderers.
    /// </summary>
    public static class MapFX
    {
        // ------------------------------------------------------------------
        // Câmera
        // ------------------------------------------------------------------

        public static void SetupCamera(Camera cam, Transform sceneRoot)
        {
            GasolineFXSetup.Ensure();
            GameObject go = cam.gameObject;

            // far clip: com a névoa dos mapas nada se lê além de ~600 m
            cam.farClipPlane = 700f;

            PostProcessLayer layer = go.AddComponent<PostProcessLayer>();
            string[] guids = AssetDatabase.FindAssets("t:PostProcessResources");
            if (guids.Length > 0)
            {
                PostProcessResources res = AssetDatabase.LoadAssetAtPath<PostProcessResources>(AssetDatabase.GUIDToAssetPath(guids[0]));
                layer.Init(res);
            }
            layer.volumeTrigger = go.transform;
            layer.volumeLayer = 1 << 0;   // Default
            layer.antialiasingMode = PostProcessLayer.Antialiasing.None;
            layer.stopNaNPropagation = false;

            GameObject volGo = new GameObject("PostFX_Volume");
            volGo.transform.SetParent(sceneRoot, false);
            volGo.layer = 0;
            PostProcessVolume vol = volGo.AddComponent<PostProcessVolume>();
            vol.isGlobal = true;
            vol.priority = 0f;
            PostProcessProfile mobile = AssetDatabase.LoadAssetAtPath<PostProcessProfile>(GasolineFXSetup.MobileProfilePath);
            PostProcessProfile high = AssetDatabase.LoadAssetAtPath<PostProcessProfile>(GasolineFXSetup.HighProfilePath);
            vol.sharedProfile = mobile;

            PostFXQuality q = go.AddComponent<PostFXQuality>();
            q.volume = vol;
            q.mobileProfile = mobile;
            q.highProfile = high;

            GameObject lines = Instantiate("FX_SpeedLines", go.transform);
            if (lines != null)
            {
                lines.transform.localPosition = Vector3.zero;
                lines.transform.localRotation = Quaternion.identity;
            }
        }

        // ------------------------------------------------------------------
        // Boost pads
        // ------------------------------------------------------------------

        public static void DecorateBoostPad(BoostPad pad, Vector3 worldPos, Quaternion rot)
        {
            GasolineFXSetup.Ensure();
            Transform parent = pad.transform.parent;

            // setas animadas da Synty sobre a placa, apontando para a frente
            GameObject arrowsSrc = GasolineFXSetup.SyntyPrefab("FX_Direction_Arrows_Fast_01");
            if (arrowsSrc != null)
            {
                GameObject a = (GameObject)PrefabUtility.InstantiatePrefab(arrowsSrc, parent);
                a.name = pad.name + "_Arrows";
                a.transform.SetPositionAndRotation(worldPos + Vector3.up * 0.25f, rot);
                // as setas da Synty são vermelhas; na pista o boost é ciano (cor da placa).
                // Só a instância muda, o prefab da Synty fica intacto.
                ParticleSystem aps = a.GetComponent<ParticleSystem>();
                if (aps != null)
                {
                    ParticleSystem.MainModule am = aps.main;
                    am.startColor = new Color(0.15f, 0.95f, 1f, 1f);
                    am.maxParticles = 8;
                }
            }

            GameObject flash = Instantiate("FX_BoostPadFlash", parent);
            if (flash != null)
            {
                flash.name = pad.name + "_Flash";
                flash.transform.SetPositionAndRotation(worldPos + Vector3.up * 0.3f, rot);
                pad.vfx = flash.GetComponent<ParticleSystem>();
            }
        }

        // ------------------------------------------------------------------
        // FX de evento
        // ------------------------------------------------------------------

        public static GameObject Instantiate(string fxName, Transform parent)
        {
            GameObject prefab = GasolineFXSetup.FXPrefab(fxName);
            if (prefab == null) { Debug.LogWarning("[MapFX] FX não encontrado: " + fxName); return null; }
            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            return inst;
        }

        public static GameObject Place(string fxName, Vector3 pos, Quaternion rot, Transform parent, bool active)
        {
            GameObject go = Instantiate(fxName, parent);
            if (go == null) return null;
            go.transform.SetPositionAndRotation(pos, rot);
            go.SetActive(active);
            return go;
        }

        public static GameObject DangerRing(Vector3 pos, float diameter, Transform parent, string name)
        {
            GameObject go = Place("FX_DangerRing", pos + Vector3.up * 0.2f, Quaternion.identity, parent, false);
            if (go == null) return null;
            go.name = name;
            Transform quad = go.transform.GetChild(0);
            quad.localScale = new Vector3(diameter, diameter, 1f);
            return go;
        }

        /// <summary>Componente que "aquece" os FX de evento no carregamento (evita hitch no 1º disparo).</summary>
        public static void AddPrewarm(Transform systemsRoot, params GameObject[] roots)
        {
            List<GameObject> list = new List<GameObject>();
            for (int i = 0; i < roots.Length; i++) if (roots[i] != null) list.Add(roots[i]);
            if (list.Count == 0) return;

            Transform t = systemsRoot.Find("FXPrewarm");
            FXPrewarm pw;
            if (t == null)
            {
                GameObject go = new GameObject("FXPrewarm");
                go.transform.SetParent(systemsRoot, false);
                pw = go.AddComponent<FXPrewarm>();
            }
            else pw = t.GetComponent<FXPrewarm>();

            List<GameObject> all = new List<GameObject>(pw.targets);
            all.AddRange(list);
            pw.targets = all.ToArray();
        }

        // ------------------------------------------------------------------
        // Otimização de renderers do cenário
        // ------------------------------------------------------------------

        /// <summary>
        /// Passe barato no cenário gerado (DECOR):
        ///  - props pequenos (maior lado &lt; 4 m) não projetam sombra;
        ///  - props até 10 m ganham LODGroup de 1 nível que some abaixo de 1.2% da tela;
        ///  - Batching Static em toda a árvore (antes só a raiz do prefab era estática).
        /// Objetos movidos por eventos (MoveObjectAction, CollapseStructureAction) ficam de fora.
        /// </summary>
        public static void OptimizeDecor(Transform decorRoot, Transform eventsRoot)
        {
            if (decorRoot == null) return;

            HashSet<Transform> skip = new HashSet<Transform>();
            if (eventsRoot != null)
            {
                foreach (MoveObjectAction a in eventsRoot.GetComponentsInChildren<MoveObjectAction>(true))
                    if (a.target != null) skip.Add(a.target);
                foreach (CollapseStructureAction c in eventsRoot.GetComponentsInChildren<CollapseStructureAction>(true))
                {
                    foreach (Transform ch in c.chunks) if (ch != null) skip.Add(ch);
                }
            }

            int noShadow = 0, lods = 0, statics = 0;
            Renderer[] renderers = decorRoot.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer r = renderers[i];
                if (r is ParticleSystemRenderer) continue;
                if (UnderAny(r.transform, skip)) continue;
                Vector3 size = r.bounds.size;
                float maxSide = Mathf.Max(size.x, Mathf.Max(size.y, size.z));
                if (maxSide < 4f && r.shadowCastingMode != ShadowCastingMode.Off)
                {
                    r.shadowCastingMode = ShadowCastingMode.Off;
                    noShadow++;
                }
            }

            // LOD de corte nos props pequenos: por raiz de prefab
            List<GameObject> roots = new List<GameObject>();
            CollectPrefabRoots(decorRoot, roots);
            for (int i = 0; i < roots.Count; i++)
            {
                GameObject g = roots[i];
                if (UnderAny(g.transform, skip)) continue;
                if (g.GetComponentInChildren<LODGroup>(true) != null) continue;
                if (g.GetComponentInChildren<Animator>(true) != null) continue;
                Renderer[] rs = g.GetComponentsInChildren<Renderer>(true);
                if (rs.Length == 0) continue;
                Bounds b = rs[0].bounds;
                for (int k = 1; k < rs.Length; k++) b.Encapsulate(rs[k].bounds);
                float maxSide = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
                if (maxSide > 10f) continue;

                LODGroup lg = g.AddComponent<LODGroup>();
                lg.SetLODs(new[] { new LOD(0.012f, rs) });
                lg.fadeMode = LODFadeMode.None;
                lg.RecalculateBounds();
                lods++;
            }

            // Batching Static recursivo
            Transform[] all = decorRoot.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < all.Length; i++)
            {
                Transform t = all[i];
                if (UnderAny(t, skip)) continue;
                if (t.GetComponent<Animator>() != null || t.GetComponent<Rigidbody>() != null || t.GetComponent<ParticleSystem>() != null) continue;
                StaticEditorFlags f = GameObjectUtility.GetStaticEditorFlags(t.gameObject);
                StaticEditorFlags want = f | StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic;
                if (want != f) { GameObjectUtility.SetStaticEditorFlags(t.gameObject, want); statics++; }
            }

            Debug.Log("[MapFX] Cenário otimizado: " + noShadow + " renderers sem sombra, " + lods +
                      " LODGroups de corte, " + statics + " objetos marcados Batching Static.");
        }

        private static void CollectPrefabRoots(Transform t, List<GameObject> outList)
        {
            for (int i = 0; i < t.childCount; i++)
            {
                Transform c = t.GetChild(i);
                if (PrefabUtility.IsOutermostPrefabInstanceRoot(c.gameObject)) outList.Add(c.gameObject);
                else CollectPrefabRoots(c, outList);
            }
        }

        private static bool UnderAny(Transform t, HashSet<Transform> set)
        {
            if (set.Count == 0) return false;
            while (t != null)
            {
                if (set.Contains(t)) return true;
                t = t.parent;
            }
            return false;
        }
    }
}
