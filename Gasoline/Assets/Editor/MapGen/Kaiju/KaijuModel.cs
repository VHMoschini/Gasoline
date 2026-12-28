using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Gasoline.Kaiju;

namespace Gasoline.EditorTools
{
    /// <summary>
    /// Monta o Kaiju: um corpo só com esqueleto (fonte: ArtSource/TokyoKaiju/kaiju.py). O FBX traz os
    /// ossos de cada vértice em UV1 (osso A, osso B) e UV2.x (peso do B); aqui vira SkinnedMeshRenderer.
    /// </summary>
    public static class KaijuModel
    {
        public const string Fbx = KaijuKit.Dir + "Kaiju.fbx";
        private const string Skin = KaijuKit.Dir + "KJ_KaijuSkin.png";

        // mesma ordem de BONES em kaiju.py; posições no corpo, de kaiju_joints.txt
        private static readonly string[] Names =
        {
            "Root", "Body", "Head", "Lids", "Jaw", "ArmUpL", "ArmLoL", "ArmUpR", "ArmLoR", "LegL", "LegR",
            "Tail1", "Tail2", "Tail3", "Tail4", "Tail5", "Tail6"
        };
        private static readonly int[] Parents = { -1, 0, 1, 2, 2, 1, 5, 1, 7, 0, 0, 0, 11, 12, 13, 14, 15 };
        private static readonly Vector3[] Joints =
        {
            Vector3.zero, new Vector3(0f, 20f, 0f), new Vector3(0f, 50f, 0f), new Vector3(0f, 57.6f, 8.3f), new Vector3(0f, 51f, 1f),
            new Vector3(-15f, 41f, 0f), new Vector3(-21.8f, 31f, 0f), new Vector3(15f, 41f, 0f), new Vector3(21.8f, 31f, 0f),
            new Vector3(-13f, 20f, -1f), new Vector3(13f, 20f, -1f),
            new Vector3(0f, 17f, -14f), new Vector3(0f, 17f, -26f), new Vector3(0f, 17f, -37.2f),
            new Vector3(0f, 17f, -47.6f), new Vector3(0f, 17f, -57.2f), new Vector3(0f, 17f, -66f)
        };

        /// <summary>Cria os ossos em "root" (que ainda deve estar na origem, com escala 1) e o corpo.</summary>
        public static KaijuRig Build(Transform root, string mapId)
        {
            Transform[] b = new Transform[Names.Length];
            Matrix4x4[] bind = new Matrix4x4[Names.Length];
            for (int i = 0; i < b.Length; i++)
            {
                b[i] = i == 0 ? root : new GameObject("Bone_" + Names[i]).transform;
                if (i > 0)
                {
                    b[i].SetParent(b[Parents[i]], false);
                    b[i].position = root.TransformPoint(Joints[i]);
                }
                bind[i] = b[i].worldToLocalMatrix * root.localToWorldMatrix;
            }

            Mesh mesh = null;
            foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(Fbx)) if (o is Mesh) mesh = Object.Instantiate((Mesh)o);
            List<Vector2> ids = new List<Vector2>(), w = new List<Vector2>();
            mesh.GetUVs(1, ids);
            mesh.GetUVs(2, w);
            BoneWeight[] weights = new BoneWeight[ids.Count];
            for (int i = 0; i < weights.Length; i++)
            {
                weights[i].boneIndex0 = Mathf.RoundToInt(ids[i].x);
                weights[i].boneIndex1 = Mathf.RoundToInt(ids[i].y);
                weights[i].weight0 = 1f - w[i].x;
                weights[i].weight1 = w[i].x;
            }
            mesh.uv2 = null;
            mesh.uv3 = null;
            mesh.boneWeights = weights;
            mesh.bindposes = bind;
            mesh = MapAssets.SaveMesh(mesh, mapId, "KaijuBody");

            GameObject go = new GameObject("KaijuBody");
            go.transform.SetParent(root, false);
            SkinnedMeshRenderer r = go.AddComponent<SkinnedMeshRenderer>();
            r.sharedMesh = mesh;
            r.bones = b;
            r.rootBone = root;
            r.quality = SkinQuality.Bone2;
            r.localBounds = new Bounds(new Vector3(0f, 38f, -18f), new Vector3(90f, 100f, 130f));   // cabe qualquer pose
            r.sharedMaterial = Material();
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;

            // trem na mão esquerda dele, como no conceito
            GameObject train = KaijuKit.Object("KaijuTrain", KaijuKit.Mesh("KJ_Train"), KaijuKit.LooseMat, b[6]);
            train.transform.position = root.TransformPoint(new Vector3(-21.2f, 16.6f, 5f));
            train.transform.rotation = root.rotation * Quaternion.Euler(4f, 90f, 0f);
            train.transform.localScale = new Vector3(1.15f, 1.5f, 1.35f);

            KaijuRig rig = root.gameObject.AddComponent<KaijuRig>();
            rig.skin = r;
            rig.body = b[1]; rig.head = b[2]; rig.lids = b[3]; rig.jaw = b[4];
            rig.armUpL = b[5]; rig.armLoL = b[6]; rig.armUpR = b[7]; rig.armLoR = b[8];
            rig.legL = b[9]; rig.legR = b[10];
            rig.tail = new Transform[6];
            for (int i = 0; i < 6; i++) rig.tail[i] = b[11 + i];
            return rig;
        }

        private static Material Material()
        {
            TextureImporter ti = AssetImporter.GetAtPath(Skin) as TextureImporter;
            if (ti != null && (ti.alphaIsTransparency || ti.anisoLevel != 4))
            {
                ti.alphaIsTransparency = false;
                ti.anisoLevel = 4;
                ti.SaveAndReimport();
            }
            string path = KaijuKit.Dir + "KJ_Kaiju.mat";
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find("Gasoline/KaijuToon"));
                AssetDatabase.CreateAsset(m, path);
            }
            m.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(Skin);
            EditorUtility.SetDirty(m);
            return m;
        }
    }
}
