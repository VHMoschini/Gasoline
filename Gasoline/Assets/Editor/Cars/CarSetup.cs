using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Gasoline.Cars;
using Gasoline.FX;
using Gasoline.Spawn;
using Gasoline.UI;

namespace Gasoline.EditorTools
{
    /// <summary>
    /// Leva os carros de ArtSource/Carros para o jogo: importa as malhas, cria os dados dos carros e
    /// dos itens (com miniaturas), prepara o prefab do carro, o catálogo da corrida e a garagem.
    /// Pode rodar de novo a qualquer hora: refaz tudo por cima, sem duplicar.
    /// </summary>
    public static class CarSetup
    {
        private const string Art = "Assets/Art/Carros", Data = "Assets/Generated/Carros", Icons = "Assets/Textures/UI/Pecas";
        private const string PrefabPath = "Assets/Prefabs/Car/Hatchback car.prefab";
        private const string CatalogPath = "Assets/Generated/Config/VehicleCatalog.asset";
        private const string Measures = "ArtSource/Carros/medidas/";
        private const string Paints = "Assets/External Assets/Toon Vehicles Free/Materials/";

        [System.Serializable]
        private class Measure
        {
            public string nome, roda, paint;
            public float R, wb, track, ww, W, nose, tail, rz, hood, spf, spz;
        }

        // O Clássico vem de um pacote pronto e tinha na grade um losango parecido com o de uma marca real.
        // O modelo original não é alterado: para voltar a ele, ponha false e rode "Refazer tudo".
        private static readonly bool HideOldEmblem = true;
        private const string OldModel = "Assets/External Assets/Toon Vehicles Free/Models/City Cars/Hatchback.fbx", OldBodyName = "Hatchback";

        private struct Def
        {
            public string id, label; public CarStats s;
            public Def(string id, string label, float v, float a, float d, float p) { this.id = id; this.label = label; s = new CarStats(v, a, d, p); }
        }

        // velocidade, aceleração, drift, peso: cada linha soma zero
        private static readonly Def[] Cars =
        {
            new Def("antigo", "Clássico", 0, 0, 0, 0),
            new Def("tijolo", "Tijolo", -1, 3, 1, -3),
            new Def("trovao", "Trovão", 4, -1, -5, 2),
            new Def("serra", "Serra", -2, 1, 3, -2),
            new Def("brutal", "Brutal", -4, 2, 1, 1),
            new Def("cacamba", "Caçamba", -1, -1, -2, 4),
            new Def("fumaca", "Fumaça", -3, -1, 5, -1),
            new Def("marmita", "Marmita", -2, -4, 1, 5),
            new Def("cunha", "Cunha", 5, -2, -1, -2),
            new Def("turbina", "Turbina", 2, 2, -2, -2)
        };
        private static readonly Def[] Bumpers =
        {
            new Def("Bumper_Serie", "De série", 0, 0, 0, 0),
            new Def("Bumper_Rua", "Saia de rua", 1, -1, 0, 0),
            new Def("Bumper_Drift", "Kit drift", -2, 0, 2, 0),
            new Def("Bumper_Rali", "Quebra-mato", 0, -2, 0, 2),
            new Def("Bumper_Cromado", "Cromado", -1, 0, 0, 1),
            new Def("Bumper_Sorriso", "Sorriso de tubarão", 1, 0, 0, -1),
            new Def("Bumper_Trem", "Limpa-trilhos", 0, 0, -2, 2)
        };
        private static readonly Def[] Spoilers =
        {
            new Def("Spoiler_Serie", "De série", 0, 0, 0, 0),
            new Def("Spoiler_Nenhum", "Sem aerofólio", 1, 0, -1, 0),
            new Def("Spoiler_Rabeta", "Rabeta", 0, -1, 1, 0),
            new Def("Spoiler_AsaGT", "Asa alta", -2, 0, 2, 0),
            new Def("Spoiler_Dupla", "Asa dupla", 0, -2, 2, 0),
            new Def("Spoiler_Arco", "Arco", -1, 0, 1, 0),
            new Def("Spoiler_Peixe", "Rabo de peixe", 2, 0, -2, 0),
            new Def("Spoiler_Tabua", "Tábua de passar", 0, 0, 1, -1)
        };
        private static readonly Def[] Extras =
        {
            new Def("Extra_Serie", "De série", 0, 0, 0, 0),
            new Def("Extra_Nenhum", "Sem acessório", 0, 0, 0, 0),
            new Def("Extra_BarraLuz", "Barra de luz", -1, 0, 0, 1),
            new Def("Extra_Bagageiro", "Bagageiro", -2, 0, 0, 2),
            new Def("Extra_Mala", "Mala de teto", 0, -1, 0, 1),
            new Def("Extra_Scoop", "Tomada de ar", 0, 2, 0, -2),
            new Def("Extra_Snorkel", "Kit trilha", 0, 0, -1, 1),
            new Def("Extra_Prancha", "Prancha de surfe", 1, 0, 0, -1),
            new Def("Extra_Pato", "Pato de borracha", 0, -1, 1, 0)
        };
        private static readonly Def[] Liveries =
        {
            new Def("Livery_Serie", "De série", 0, 0, 0, 0),
            new Def("Livery_Nenhum", "Sem adesivo", 0, 0, 0, 0),
            new Def("Livery_Faixas", "Faixas", 0, 0, 0, 0),
            new Def("Livery_Lateral", "Lateral", 0, 0, 0, 0),
            new Def("Livery_Raio", "Diagonal", 0, 0, 0, 0),
            new Def("Livery_Bicolor", "Duas cores", 0, 0, 0, 0),
            new Def("Livery_Chamas", "Chamas", 0, 0, 0, 0),
            new Def("Livery_Xadrez", "Xadrez", 0, 0, 0, 0),
            new Def("Livery_Joaninha", "Joaninha", 0, 0, 0, 0)
        };
        private static readonly Def[] Wheels =
        {
            new Def("Wheel_Serie", "De série", 0, 0, 0, 0),
            new Def("Wheel_Raiada", "Raiada", 0, 1, 0, -1),
            new Def("Wheel_Copo", "Copo dourado", -1, 0, 1, 0),
            new Def("Wheel_Estrela", "Estrela", 1, 0, 0, -1),
            new Def("Wheel_Calota", "Calota", 1, 0, -1, 0),
            new Def("Wheel_Trilha", "Trilha", -2, 0, 0, 2),
            new Def("Wheel_Leque", "Leque", -1, 1, 0, 0)
        };
        // itens que já existiam: ganham nome e atributos, o resto fica como estava
        private static readonly Def[] Old =
        {
            new Def("BumperData/Bumper_One_Data", "Motor exposto", 0, 1, 0, -1),
            new Def("BumperData/Bumper_Two_Data", "Frente com faróis", -1, 0, 0, 1),
            new Def("BumperData/Bumper_Three_Data", "Barra frontal", 0, -2, 0, 2),
            new Def("SpoilerDatas/Spoiler_One_Data", "Estribo", 0, -1, 1, 0),
            new Def("SpoilerDatas/Spoiler_Two_Data", "Estribo largo", -1, 0, 1, 0),
            new Def("SpoilerDatas/Spoiler_Three_Data", "Grade de teto", 0, -1, 0, 1),
            new Def("WheelDatas/Wheel_One_Data", "Carbono", 0, 1, -1, 0),
            new Def("WheelDatas/Wheel_Two_Data", "Clássica", 1, 0, 0, -1),
            new Def("WheelDatas/Wheel_Three_Data", "Larga", 0, 0, 1, -1)
        };

        [MenuItem("Gasoline/Carros/Refazer tudo (dados, prefab, catálogo e garagem)", false, 60)]
        public static void All()
        {
            BuildData();
            EconomySetup.Build();   // carro ou peça nova entra na lista de preços
            PatchPrefab();
            PatchCatalog();
            PatchMenu();
            PatchGarage();
        }

        /// <summary>
        /// Só peças: refaz os dados e atualiza as listas dos carrosséis, sem remontar a tela da garagem.
        /// Sem interface: -executeMethod Gasoline.EditorTools.CarSetup.PartsOnly
        /// </summary>
        [MenuItem("Gasoline/Carros/Atualizar só as peças (dados e listas da garagem)", false, 61)]
        public static void PartsOnly()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            BuildData();
            EconomySetup.Build();
            UnityEngine.SceneManagement.Scene scene = EditorSceneManager.OpenScene("Assets/Scenes/Garage.unity");
            Transform ui = GameObject.Find("UI").transform, garage = ui.Find("OficinaUI"), store = ui.Find("VendedorUI");
            Fill(garage, "Bumper", New("Bumper_Serie", Bumpers, "BumperData/Bumper_"));
            Fill(garage, "Spoiler", New("Spoiler_Serie", Spoilers, "SpoilerDatas/Spoiler_"));
            Fill(garage, "Wheel", New("Wheel_Serie", Wheels, "WheelDatas/Wheel_"));
            Fill(garage, "Acessorio", Extras.Select(d => New(d.id)));
            Fill(garage, "Adesivo", Liveries.Select(d => New(d.id)));
            Fill(store, "Bumper", New("", Bumpers, "BumperData/Bumper_").Where(Sold));
            Fill(store, "Spoiler", New("", Spoilers, "SpoilerDatas/Spoiler_").Where(Sold));
            Fill(store, "Wheel", New("", Wheels, "WheelDatas/Wheel_").Where(Sold));
            Fill(store, "Acessorio", Extras.Select(d => New(d.id)).Where(Sold));
            foreach (CarrouselComponent c in garage.GetComponentsInChildren<CarrouselComponent>(true))
                if (c.name != "SubCanvas_Carrousel_Carro" && c.name != "SubCanvas_Color_Carrousel") MobileFlowSetup.AddBuyButton(c);
            foreach (Component c in ui.GetComponentsInChildren<Component>(true))
                if (c != null && PrefabUtility.IsPartOfPrefabInstance(c)) PrefabUtility.RecordPrefabInstancePropertyModifications(c);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static void Fill(Transform screen, string kind, IEnumerable<ItemData> items)
        {
            FillList(new SerializedObject(screen.Find("SubCanvas_Carrousel_" + kind).GetComponent<CarrouselComponent>()), items.ToArray(), false, screen.name == "OficinaUI");
        }

        // ------------------------------------------------------------------ dados
        public static void BuildData()
        {
            foreach (string d in new[] { Data, Icons, Data + "/Vitrine" }) Directory.CreateDirectory(d);
            foreach (string f in Directory.GetFiles(Art, "*.fbx")) Import(f.Replace('\\', '/'));
            AssetDatabase.Refresh();

            Material white = AssetDatabase.LoadAssetAtPath<Material>(FindPaint("Cars_White"));
            Dictionary<string, Mesh> wheels = Meshes(Art + "/rodas.fbx");
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            ModelImporter old = (ModelImporter)AssetImporter.GetAtPath(OldModel);
            if (!old.isReadable) { old.isReadable = true; old.SaveAndReimport(); }
            Mesh oldBody = AssetDatabase.LoadAllAssetsAtPath(OldModel).OfType<Mesh>().First(x => x.name == OldBodyName);
            if (HideOldEmblem) oldBody = WithoutEmblem(oldBody);
            MeshRenderer oldWheel = prefab.transform.Find("Mesh/Wheels/WheelFL/WheelFL Axel/Wheel_FL/BaseS").GetComponent<MeshRenderer>();

            foreach (Def d in Cars)
            {
                Dictionary<string, Mesh> m = Meshes(Art + "/" + d.id + ".fbx");
                Measure k = JsonUtility.FromJson<Measure>(File.ReadAllText(Measures + d.id + ".json"));
                CarModelData c = Asset<CarModelData>(Data + "/Car_" + d.id + ".asset");
                bool legacy = d.id == "antigo";
                c.id = d.id; c.displayName = d.label; c.stats = d.s;
                c.body = legacy ? oldBody : m["Corpo"];
                c.parts = m.Where(x => x.Key != "Corpo").Select(x => new CarPart { id = x.Key, mesh = x.Value }).ToArray();
                c.stockWheel = legacy ? oldWheel.GetComponent<MeshFilter>().sharedMesh : wheels["Wheel_" + k.roda];
                c.wheelMaterial = legacy ? oldWheel.sharedMaterial : white;
                c.defaultPaint = AssetDatabase.LoadAssetAtPath<Material>(FindPaint(legacy ? "Cars_Orange" : k.paint));
                c.wheelRadius = k.R; c.wheelBase = k.wb; c.track = k.track; c.tyreWidth = k.ww; c.halfWidth = k.W;
                c.nose = k.nose; c.tail = k.tail; c.roof = k.rz; c.hood = k.hood; c.spoilerZ = k.spf; c.spoilerY = k.spz;
                EditorUtility.SetDirty(c);

                ItemData item = Item("Carro_" + d.id, d, SaveItem.ItemType.Carro);
                item.car = c;
                item.stats = new CarStats();   // os atributos vêm do próprio carro
                Material paint = c.defaultPaint != null ? c.defaultPaint : AssetDatabase.LoadAssetAtPath<Material>(FindPaint("Cars_Orange"));
                item.icon = CarIcon(d.id, c, paint);
                EditorUtility.SetDirty(item);
            }

            CarModelData sample = AssetDatabase.LoadAssetAtPath<CarModelData>(Data + "/Car_tijolo.asset");
            Material show = AssetDatabase.LoadAssetAtPath<Material>(FindPaint("Cars_Orange"));
            Parts(Bumpers, SaveItem.ItemType.Bumper, sample, show, new Vector3(-25f, 155f, 0f));
            Parts(Spoilers, SaveItem.ItemType.Spoiler, sample, show, new Vector3(-20f, 30f, 0f));
            Parts(Extras, SaveItem.ItemType.Acessorio, sample, show, new Vector3(-20f, 150f, 0f));
            Parts(Liveries, SaveItem.ItemType.Adesivo, sample, show, new Vector3(-20f, 145f, 0f));
            foreach (Def d in Wheels)
            {
                ItemData item = Item(d.id, d, SaveItem.ItemType.Wheel);
                bool stock = d.id == "Wheel_Serie";
                item.wheelMesh = stock ? null : wheels[d.id];
                item.wheelMaterial = white;
                item.icon = Shot(d.id, new[] { wheels[d.id] }, new[] { white }, new Vector3(-10f, -60f, 0f));
                item.showcaseObj = stock ? null : Showcase(d.id, wheels[d.id], white, 0.5f, new Vector3(0f, 240f, 0f));
                EditorUtility.SetDirty(item);
            }
            foreach (Def d in Old)
            {
                ItemData item = AssetDatabase.LoadAssetAtPath<ItemData>("Assets/Scripts/ScriptableObjects/" + d.id + ".asset");
                item.displayName = d.label; item.stats = d.s;
                MeshFilter[] mf = item.carObject.GetComponentsInChildren<MeshFilter>(true);
                if (item.type == SaveItem.ItemType.Wheel)
                {
                    item.wheelMesh = mf[0].sharedMesh; item.wheelMaterial = mf[0].GetComponent<MeshRenderer>().sharedMaterial;
                    item.icon = Shot(item.name, new[] { mf[0].sharedMesh }, new[] { item.wheelMaterial }, new Vector3(-10f, -60f, 0f));
                }
                else item.icon = Shot(item.name, item.showcaseObj, new Vector3(-20f, 200f, 0f));
                EditorUtility.SetDirty(item);
            }
            foreach (Def d in Cars.Concat(Bumpers).Concat(Spoilers).Concat(Extras).Concat(Liveries).Concat(Wheels).Concat(Old))
                if (Mathf.Abs(d.s.Sum) > 0.001f) Debug.LogError("[CarSetup] atributos de " + d.id + " somam " + d.s.Sum);
            AssetDatabase.SaveAssets();
        }

        private static void Parts(Def[] defs, SaveItem.ItemType type, CarModelData car, Material mat, Vector3 euler)
        {
            foreach (Def d in defs)
            {
                ItemData item = Item(d.id, d, type);
                item.partId = d.id;
                Mesh m = car.Part(d.id);
                if (type == SaveItem.ItemType.Bumper && m != null) m = Front(m, d.id);
                bool none = d.id.EndsWith("_Nenhum"), stock = d.id.EndsWith("_Serie");
                if (none || stock) item.icon = Glyph(none ? "Nenhum" : "Serie", none ? 0 : 1);
                else if (type == SaveItem.ItemType.Adesivo)
                    item.icon = Shot(d.id, new[] { car.body, m }, new[] { AssetDatabase.LoadAssetAtPath<Material>(FindPaint("Cars_White")), mat }, euler);
                else item.icon = Shot(d.id, new[] { m }, new[] { mat }, euler);
                item.showcaseObj = none || stock ? null : Showcase(d.id, m, mat, 0.72f, new Vector3(0f, 180f - euler.y, 0f));
                EditorUtility.SetDirty(item);
            }
        }

        /// <summary>Só a frente do para-choque: na vitrine as duas metades ficariam longe uma da outra.</summary>
        private static Mesh Front(Mesh full, string id)
        {
            Vector3[] v = full.vertices, n = full.normals; Vector2[] uv = full.uv; int[] t = full.triangles;
            List<Vector3> nv = new List<Vector3>(), nn = new List<Vector3>(); List<Vector2> nu = new List<Vector2>(); List<int> nt = new List<int>();
            for (int i = 0; i < t.Length; i += 3)
                if (v[t[i]].z > 0f)
                    for (int k = 0; k < 3; k++) { nt.Add(nv.Count); nv.Add(v[t[i + k]]); nn.Add(n[t[i + k]]); nu.Add(uv[t[i + k]]); }
            string path = Data + "/Vitrine/" + id + "_Frente.asset";
            Mesh m = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (m == null) { m = new Mesh(); AssetDatabase.CreateAsset(m, path); }
            m.Clear();
            m.SetVertices(nv); m.SetNormals(nn); m.SetUVs(0, nu); m.SetTriangles(nt, 0);
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>Cópia da carroceria sem o losango: tira os triângulos soltos no meio da grade.</summary>
        private static Mesh WithoutEmblem(Mesh source)
        {
            Bounds emblem = new Bounds(new Vector3(0f, 0.622f, 1.777f), new Vector3(0.19f, 0.19f, 0.06f));
            Vector3[] v = source.vertices; int[] t = source.triangles;
            List<int> keep = new List<int>();
            for (int i = 0; i < t.Length; i += 3)
                if (!(emblem.Contains(v[t[i]]) && emblem.Contains(v[t[i + 1]]) && emblem.Contains(v[t[i + 2]])))
                    keep.AddRange(new[] { t[i], t[i + 1], t[i + 2] });
            string path = Data + "/Classico_sem_losango.asset";
            Mesh copy = Object.Instantiate(source), saved = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            copy.name = "Classico_sem_losango";
            copy.triangles = keep.ToArray();
            Debug.Log("[CarSetup] losango: " + (t.Length - keep.Count) / 3 + " triângulos fora");
            if (saved == null) { AssetDatabase.CreateAsset(copy, path); return copy; }
            EditorUtility.CopySerialized(copy, saved);
            Object.DestroyImmediate(copy);
            return saved;
        }

        private static void Import(string path)
        {
            AssetDatabase.ImportAsset(path);
            ModelImporter i = (ModelImporter)AssetImporter.GetAtPath(path);
            i.materialImportMode = ModelImporterMaterialImportMode.None;
            i.importAnimation = false; i.animationType = ModelImporterAnimationType.None;
            i.importCameras = i.importLights = i.importBlendShapes = false;
            i.importTangents = ModelImporterTangents.None;
            i.isReadable = true;   // o CarModel junta carroceria e peças numa malha só
            i.preserveHierarchy = true;
            i.SaveAndReimport();
        }

        private static Dictionary<string, Mesh> Meshes(string path)
        {
            return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Mesh>().ToDictionary(m => m.name, m => m);
        }

        private static string FindPaint(string name)
        {
            foreach (string g in AssetDatabase.FindAssets(name + " t:Material"))
            {
                string p = AssetDatabase.GUIDToAssetPath(g);
                if (Path.GetFileNameWithoutExtension(p) == name) return p;
            }
            return null;
        }

        private static T Asset<T>(string path) where T : ScriptableObject
        {
            T a = AssetDatabase.LoadAssetAtPath<T>(path);
            if (a != null) return a;
            a = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(a, path);
            return a;
        }

        private static ItemData Item(string file, Def d, SaveItem.ItemType type)
        {
            ItemData item = Asset<ItemData>(Data + "/" + file + ".asset");
            SerializedObject so = new SerializedObject(item);
            so.FindProperty("type").enumValueIndex = (int)type;
            so.FindProperty("isIcon").boolValue = true;
            so.ApplyModifiedPropertiesWithoutUndo();
            item.displayName = d.label; item.stats = d.s;
            return item;
        }

        private static GameObject Showcase(string id, Mesh mesh, Material mat, float size, Vector3 euler)
        {
            GameObject root = new GameObject(id), child = new GameObject("Malha");
            child.transform.SetParent(root.transform, false);
            child.AddComponent<MeshFilter>().sharedMesh = mesh;
            child.AddComponent<MeshRenderer>().sharedMaterial = mat;
            Vector3 b = mesh.bounds.size;
            float s = size / Mathf.Max(b.x, Mathf.Max(b.y, b.z));
            child.transform.localScale = Vector3.one * s;
            child.transform.localRotation = Quaternion.Euler(euler);
            child.transform.localPosition = new Vector3(0.36f, 0.14f, 0f) - child.transform.localRotation * mesh.bounds.center * s;
            GameObject p = PrefabUtility.SaveAsPrefabAsset(root, Data + "/Vitrine/" + id + "_Vitrine.prefab");
            Object.DestroyImmediate(root);
            return p;
        }

        // ------------------------------------------------------------------ miniaturas
        private static Sprite CarIcon(string id, CarModelData c, Material paint)
        {
            GameObject root = new GameObject("icone");
            string[] ids = { "Bumper_Serie", "Spoiler_Serie", "Extra_Serie", "Livery_Serie" };
            foreach (Mesh m in new[] { c.body }.Concat(ids.Select(c.Part)).Where(x => x != null)) Child(root, m, paint);
            for (int i = 0; i < 4; i++)
            {
                Transform t = Child(root, c.stockWheel, c.wheelMaterial).transform;
                t.localPosition = new Vector3(i % 2 == 0 ? -c.track : c.track, c.wheelRadius, i < 2 ? c.wheelBase / 2f : -c.wheelBase / 2f);
                t.localRotation = Quaternion.Euler(0f, (i % 2 == 0) == (c.id == "antigo") ? 0f : 180f, 0f);
                Vector3 e = c.stockWheel.bounds.extents;
                t.localScale = new Vector3(c.tyreWidth * 0.5f / e.x, c.wheelRadius / e.y, c.wheelRadius / e.y);
            }
            return Render("Carro_" + id, root, new Vector3(-14f, 140f, 0f), null);
        }

        private static GameObject Child(GameObject root, Mesh m, Material mat)
        {
            GameObject go = new GameObject(m.name);
            go.transform.SetParent(root.transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = m;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        private static Sprite Shot(string id, Mesh[] meshes, Material[] mats, Vector3 euler)
        {
            GameObject root = new GameObject("icone");
            for (int i = 0; i < meshes.Length; i++) Child(root, meshes[i], mats[i]);
            return Render(id, root, euler, null);
        }

        private static Sprite Shot(string id, GameObject prefab, Vector3 euler)
        {
            GameObject root = Object.Instantiate(prefab);
            return Render(id, root, euler, null);
        }

        /// <summary>Fotografa o objeto com fundo transparente. 'flat' = silhueta de uma cor só.</summary>
        private static Sprite Render(string id, GameObject root, Vector3 euler, Material flat)
        {
            const int W = 512, H = 304;
            UnityEngine.SceneManagement.Scene stage = EditorSceneManager.NewPreviewScene();
            EditorSceneManager.MoveGameObjectToScene(root, stage);
            Renderer[] rs = root.GetComponentsInChildren<Renderer>();
            if (flat != null) foreach (Renderer r in rs) r.sharedMaterial = flat;
            Quaternion view = Quaternion.Euler(-euler.x, euler.y, 0f);
            // enquadra pelos vértices, não pela caixa: a peça enche a miniatura
            Vector3 lo = Vector3.one * 1e9f, hi = -lo;
            foreach (MeshFilter mf in root.GetComponentsInChildren<MeshFilter>())
            {
                if (!mf.sharedMesh.isReadable)
                {
                    Bounds b = mf.GetComponent<Renderer>().bounds;
                    for (int i = 0; i < 8; i++)
                    {
                        Vector3 q = Quaternion.Inverse(view) * (b.center + Vector3.Scale(b.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1)));
                        lo = Vector3.Min(lo, q); hi = Vector3.Max(hi, q);
                    }
                    continue;
                }
                foreach (Vector3 v in mf.sharedMesh.vertices)
                {
                    Vector3 q = Quaternion.Inverse(view) * mf.transform.TransformPoint(v);
                    lo = Vector3.Min(lo, q); hi = Vector3.Max(hi, q);
                }
            }
            Camera cam = new GameObject("cam").AddComponent<Camera>();
            EditorSceneManager.MoveGameObjectToScene(cam.gameObject, stage);
            cam.scene = stage; cam.orthographic = true; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.clear;
            cam.orthographicSize = Mathf.Max((hi.y - lo.y) * 0.5f, (hi.x - lo.x) * 0.5f * H / W) * 1.06f;
            cam.transform.rotation = view;
            cam.transform.position = view * new Vector3((lo.x + hi.x) * 0.5f, (lo.y + hi.y) * 0.5f, lo.z - 5f);
            cam.nearClipPlane = 0.1f; cam.farClipPlane = 40f; cam.allowHDR = false; cam.renderingPath = RenderingPath.Forward;
            foreach (Vector4 l in new[] { new Vector4(35f, -35f, 0f, 1.15f), new Vector4(15f, 60f, 0f, 0.6f), new Vector4(-30f, 180f, 0f, 0.4f) })
            {
                Light light = new GameObject("luz").AddComponent<Light>();
                EditorSceneManager.MoveGameObjectToScene(light.gameObject, stage);
                light.type = LightType.Directional; light.intensity = l.w;
                light.transform.rotation = view * Quaternion.Euler(l.x, l.y, 0f);
            }
            RenderTexture rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 8 };
            cam.targetTexture = rt; cam.Render();
            RenderTexture.active = rt;
            Texture2D tex = new Texture2D(W, H, TextureFormat.ARGB32, false);
            tex.ReadPixels(new Rect(0, 0, W, H), 0, 0); tex.Apply();
            RenderTexture.active = null; cam.targetTexture = null;
            Object.DestroyImmediate(rt);
            EditorSceneManager.ClosePreviewScene(stage);
            return Save(id, tex);
        }

        /// <summary>Símbolos desenhados: 0 = sem peça, 1 = de série, 2 = adesivo.</summary>
        private static Sprite Glyph(string id, int kind)
        {
            const int N = 256;
            Texture2D t = new Texture2D(N, N, TextureFormat.ARGB32, false);
            Vector2[] bolt = { new Vector2(20, 78), new Vector2(-46, -8), new Vector2(-6, -8), new Vector2(-20, -78), new Vector2(46, 12), new Vector2(8, 12) };
            Color dark = MobileFlowSetup.Dark, clear = new Color(1f, 1f, 1f, 0f);
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float px = x - N / 2f + 0.5f, py = y - N / 2f + 0.5f, r = Mathf.Sqrt(px * px + py * py), d;
                    if (kind == 0) d = Mathf.Min(Mathf.Abs(r - 84f) - 13f, Mathf.Max(Mathf.Abs(px + py) * 0.707f - 13f, r - 84f));
                    else if (kind == 1)
                    {
                        // seta de voltar: anel aberto e ponta
                        float ang = Mathf.Atan2(py, px) * Mathf.Rad2Deg;
                        d = ang > 40f && ang < 100f ? 99f : Mathf.Abs(r - 74f) - 13f;
                        Vector2 a = new Vector2(px - 12f, py - 74f);
                        d = Mathf.Min(d, Mathf.Max(-a.x - 26f, Mathf.Abs(a.y) - (30f - a.x) * 0.72f));
                    }
                    else
                    {
                        Vector2 q = new Vector2(Mathf.Abs(px) - 84f, Mathf.Abs(py) - 84f);
                        d = new Vector2(Mathf.Max(q.x, 0f), Mathf.Max(q.y, 0f)).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - 26f;
                        d = Mathf.Max(d, (px - py) * 0.707f - 112f);   // canto dobrado
                        if (Inside(bolt, new Vector2(px, py))) d = 9f;
                    }
                    Color c = kind == 2 ? Color.white : dark;
                    c.a = Mathf.Clamp01(0.5f - d / 1.6f);
                    t.SetPixel(x, y, c.a <= 0f ? clear : c);
                }
            t.Apply();
            return Save(id, t);
        }

        private static bool Inside(Vector2[] p, Vector2 q)
        {
            bool c = false;
            for (int i = 0, j = p.Length - 1; i < p.Length; j = i++)
                if ((p[i].y > q.y) != (p[j].y > q.y) && q.x < (p[j].x - p[i].x) * (q.y - p[i].y) / (p[j].y - p[i].y) + p[i].x) c = !c;
            return c;
        }

        private static Sprite Save(string id, Texture2D tex)
        {
            string path = Icons + "/" + id.Replace(' ', '_') + ".png";
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);
            TextureImporter i = (TextureImporter)AssetImporter.GetAtPath(path);
            i.textureType = TextureImporterType.Sprite; i.spriteImportMode = SpriteImportMode.Single;
            i.alphaIsTransparency = true; i.mipmapEnabled = true; i.maxTextureSize = 256;
            i.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        // ------------------------------------------------------------------ prefab e corrida
        public static void PatchPrefab()
        {
            GameObject g = PrefabUtility.LoadPrefabContents(PrefabPath);
            CarModel m = g.GetComponent<CarModel>();
            if (m == null) m = g.AddComponent<CarModel>();
            Transform body = g.transform.Find("Mesh/Body/Hatchback/Body/Hatchback"), wheels = g.transform.Find("Mesh/Wheels");
            m.defaultCar = AssetDatabase.LoadAssetAtPath<CarModelData>(Data + "/Car_antigo.asset");
            m.body = body.GetComponent<MeshFilter>();
            m.paint = body.GetComponent<MeshRenderer>();
            m.body.sharedMesh = m.defaultCar.body;
            string[] w = { "FL", "FR", "RL", "RR" }, inner = { "FL", "FR", "BL", "BR" };
            m.wheelRoots = w.Select(x => wheels.Find("Wheel" + x)).ToArray();
            m.wheels = Enumerable.Range(0, 4).Select(i => wheels.Find("Wheel" + w[i] + "/Wheel" + w[i] + " Axel/Wheel_" + inner[i] + "/BaseS").GetComponent<MeshFilter>()).ToArray();
            m.skids = w.Select(x => wheels.Find("Skid marks " + x)).ToArray();
            m.bumperHolder = body.Find("Bumper Instantiator").GetComponent<PoolInstantiator>();
            m.spoilerHolder = body.Find("Spoiler Instantiator").GetComponent<PoolInstantiator>();
            m.exhausts = new[] { "Mesh/Exhaust_L", "Mesh/Exhaust_R", "ToonFX/Exhaust_L_Flame", "ToonFX/Exhaust_L_Pop", "ToonFX/Exhaust_R_Flame", "ToonFX/Exhaust_R_Pop" }
                .Select(x => g.transform.Find(x)).Where(x => x != null).ToArray();
            m.box = g.GetComponent<BoxCollider>();
            m.trails = g.GetComponent<CarLightTrails>();
            PrefabUtility.SaveAsPrefabAsset(g, PrefabPath);
            PrefabUtility.UnloadPrefabContents(g);
        }

        public static void PatchCatalog()
        {
            VehicleCatalog c = AssetDatabase.LoadAssetAtPath<VehicleCatalog>(CatalogPath);
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            string[] liveries = { null, "Livery_Faixas", null, "Livery_Lateral", "Livery_Raio", null, "Livery_Bicolor" };
            foreach (Def d in Cars)
            {
                if (d.id == "antigo") continue;
                VehicleEntry e = c.Get(d.id);
                if (e == null) { e = new VehicleEntry { vehicleId = d.id }; c.vehicles.Add(e); }
                e.displayName = d.label; e.prefab = prefab;
                e.model = AssetDatabase.LoadAssetAtPath<CarModelData>(Data + "/Car_" + d.id + ".asset");
                e.aiLiveryItems = liveries.Select(x => x == null ? null : AssetDatabase.LoadAssetAtPath<ItemData>(Data + "/" + x + ".asset")).ToArray();
            }
            EditorUtility.SetDirty(c);
            AssetDatabase.SaveAssets();
        }

        /// <summary>O Clássico parado no menu principal usa a mesma carroceria da garagem.</summary>
        public static void PatchMenu()
        {
            UnityEngine.SceneManagement.Scene scene = EditorSceneManager.OpenScene("Assets/Scenes/Menu.unity");
            Mesh body = AssetDatabase.LoadAssetAtPath<CarModelData>(Data + "/Car_antigo.asset").body;
            int n = 0;
            foreach (MeshFilter f in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                string from = AssetDatabase.GetAssetPath(f.sharedMesh);
                bool old = from == OldModel && f.sharedMesh.name == OldBodyName, copy = from == Data + "/Classico_sem_losango.asset";
                if (!(old || copy) || f.sharedMesh == body) continue;
                f.sharedMesh = body; n++;
                PrefabUtility.RecordPrefabInstancePropertyModifications(f);
            }
            Debug.Log("[CarSetup] menu: " + n + " carro(s) trocado(s)");
            if (n == 0) return;
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        // ------------------------------------------------------------------ garagem
        private static readonly string[] Added = { "SubCanvas_Carrousel_Carro", "SubCanvas_Carrousel_Acessorio", "SubCanvas_Carrousel_Adesivo", "Icon_Carro", "Icon_Acessorio", "Icon_Adesivo", "StatsPanel" };

        public static void PatchGarage()
        {
            UnityEngine.SceneManagement.Scene scene = EditorSceneManager.OpenScene("Assets/Scenes/Garage.unity");
            Transform ui = GameObject.Find("UI").transform, stages = GameObject.Find("Stages").transform;
            Transform garage = ui.Find("OficinaUI"), store = ui.Find("VendedorUI"), shop = stages.Find("Oficina");
            foreach (Transform t in ui.GetComponentsInChildren<Transform>(true).ToArray())
                if (t != null && Added.Contains(t.name)) Object.DestroyImmediate(t.gameObject);

            // carro da garagem
            Transform hatch = shop.Find("Hatchback");
            CarModel m = hatch.GetComponent<CarModel>();
            if (m == null) m = hatch.gameObject.AddComponent<CarModel>();
            m.defaultCar = AssetDatabase.LoadAssetAtPath<CarModelData>(Data + "/Car_antigo.asset");
            m.body = hatch.Find("Body/Hatchback").GetComponent<MeshFilter>();
            m.paint = m.body.GetComponent<MeshRenderer>();
            m.body.sharedMesh = m.defaultCar.body;
            m.wheelRoots = new[] { "Wheel_FL", "Wheel_FR", "Wheel_BL", "Wheel_BR" }.Select(x => hatch.Find(x)).ToArray();
            m.wheels = m.wheelRoots.Select(x => x.Find("BaseS").GetComponent<MeshFilter>()).ToArray();
            m.bumperHolder = hatch.Find("Body/BumperHolder").GetComponent<PoolInstantiator>();
            m.spoilerHolder = hatch.Find("Body/SpoilerHolder").GetComponent<PoolInstantiator>();
            if (hatch.GetComponent<GarageCar>() == null) hatch.gameObject.AddComponent<GarageCar>();

            Sprite carGlyph, extraGlyph, stickerGlyph = Glyph("Categoria_Adesivo", 2);
            Material flat = new Material(Shader.Find("Unlit/Color")) { color = Color.white };
            CarModelData sample = AssetDatabase.LoadAssetAtPath<CarModelData>(Data + "/Car_tijolo.asset");
            GameObject side = new GameObject("lado");
            Child(side, sample.body, flat);
            for (int i = 0; i < 2; i++)
            {
                Transform t = Child(side, sample.stockWheel, flat).transform;
                t.localPosition = new Vector3(0.7f, sample.wheelRadius, (i * 2 - 1) * sample.wheelBase / 2f);
                t.localScale = Vector3.one * sample.wheelRadius * 2f;
            }
            carGlyph = Render("Categoria_Carro", side, new Vector3(0f, -90f, 0f), flat);
            // acessório: o mesmo carro apagado, com a mala de teto em destaque
            Material dim = new Material(flat) { color = new Color(0.42f, 0.42f, 0.42f) };
            GameObject rack = new GameObject("teto");
            Child(rack, sample.body, dim);
            Child(rack, sample.Part("Extra_Mala"), flat);
            extraGlyph = Render("Categoria_Acessorio", rack, new Vector3(0f, -90f, 0f), null);
            Object.DestroyImmediate(flat); Object.DestroyImmediate(dim);

            // carrosséis: lista completa em cada um
            ItemData[] none = new ItemData[0];
            Transform bumper = garage.Find("SubCanvas_Carrousel_Bumper");
            Transform cars = Clone(bumper, "SubCanvas_Carrousel_Carro", "CARRO");
            Transform extras = Clone(bumper, "SubCanvas_Carrousel_Acessorio", "ACESSÓRIO");
            Transform stickers = Clone(bumper, "SubCanvas_Carrousel_Adesivo", "ADESIVO");
            Items(cars, m, Cars.Select(d => New("Carro_" + d.id)), true);
            Items(stickers, m, Liveries.Select(d => New(d.id)), true);
            Items(extras, m, Extras.Select(d => New(d.id)), false);
            Items(bumper, m, New("Bumper_Serie", Bumpers, "BumperData/Bumper_"), false);
            Items(garage.Find("SubCanvas_Carrousel_Spoiler"), m, New("Spoiler_Serie", Spoilers, "SpoilerDatas/Spoiler_"), false);
            Items(garage.Find("SubCanvas_Carrousel_Wheel"), m, New("Wheel_Serie", Wheels, "WheelDatas/Wheel_"), false);
            SerializedObject color = new SerializedObject(garage.Find("SubCanvas_Color_Carrousel").GetComponent<CarrouselComponent>());
            color.FindProperty("model").objectReferenceValue = m;
            color.ApplyModifiedPropertiesWithoutUndo();

            Transform sbumper = store.Find("SubCanvas_Carrousel_Bumper");
            Transform sextras = Clone(sbumper, "SubCanvas_Carrousel_Acessorio", "ACESSÓRIO");
            Items(sextras, null, Extras.Select(d => New(d.id)).Where(Sold), false);
            Items(sbumper, null, New("", Bumpers, "BumperData/Bumper_").Where(Sold), false);
            Items(store.Find("SubCanvas_Carrousel_Spoiler"), null, New("", Spoilers, "SpoilerDatas/Spoiler_").Where(Sold), false);
            Items(store.Find("SubCanvas_Carrousel_Wheel"), null, New("", Wheels, "WheelDatas/Wheel_").Where(Sold), false);

            // categorias à esquerda
            Transform menu = garage.Find("Horizontal_Menu"), smenu = store.Find("Horizontal_Menu");
            GameObject wide = shop.Find("Color Camera").gameObject, high = shop.Find("Spoiler Camera").gameObject;
            Column(menu, new[]
            {
                Category(menu, "Icon_Carro", carGlyph, 1.15f), menu.Find("Icon_Color"), menu.Find("Icon_Bumper"), menu.Find("Icon_Wheel"), menu.Find("Icon_Spoiler"),
                Category(menu, "Icon_Acessorio", extraGlyph, 1f), Category(menu, "Icon_Adesivo", stickerGlyph, 0.7f)
            }, new[]
            {
                new[] { cars.gameObject, wide }, new[] { garage.Find("SubCanvas_Color_Carrousel").gameObject, wide },
                new[] { bumper.gameObject, shop.Find("Bumper Camera").gameObject },
                new[] { garage.Find("SubCanvas_Carrousel_Wheel").gameObject, shop.Find("Wheels Camera").gameObject },
                new[] { garage.Find("SubCanvas_Carrousel_Spoiler").gameObject, high },
                new[] { extras.gameObject, wide }, new[] { stickers.gameObject, wide }
            }, new[] { "Carro", "Cor", "Parachoque", "Rodas", "Aerofolios", "Acessorios", "Adesivos" }, 104f, 292f);
            Column(smenu, new[] { smenu.Find("Icon_Bumper"), smenu.Find("Icon_Wheel"), smenu.Find("Icon_Spoiler"), Category(smenu, "Icon_Acessorio", extraGlyph, 1f) }, new[]
            {
                new[] { sbumper.gameObject }, new[] { store.Find("SubCanvas_Carrousel_Wheel").gameObject },
                new[] { store.Find("SubCanvas_Carrousel_Spoiler").gameObject }, new[] { sextras.gameObject }
            }, new[] { "Parachoque", "Rodas", "Aerofolios", "Acessorios" }, 119f, 150f);

            foreach (Transform root in new[] { garage, store }) Panel(root, m, root == store ? 0.27f : 0.47f);

            foreach (Transform root in new[] { garage, store })
                root.Find("SubCanvas_Carrousel_Spoiler/Carrousel/Header").GetComponent<TextMeshProUGUI>().text = "AEROFÓLIO";
            // os carros novos são mais compridos que o Clássico: câmeras um pouco mais longe
            high.transform.position = new Vector3(-4.35f, 2.35f, -4.8f);
            shop.Find("Wheels Camera").position = new Vector3(-3.35f, 0.32f, -8.28f);

            MobileFlowSetup.AddCoinsToGarage(ui);
            foreach (Component c in ui.GetComponentsInChildren<Component>(true))
            {
                if (c == null || !PrefabUtility.IsPartOfPrefabInstance(c)) continue;
                PrefabUtility.RecordPrefabInstancePropertyModifications(c);
                PrefabUtility.RecordPrefabInstancePropertyModifications(c.gameObject);
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static bool Sold(ItemData d) { return d.showcaseObj != null; }
        private static ItemData New(string id) { return AssetDatabase.LoadAssetAtPath<ItemData>(Data + "/" + id + ".asset"); }
        private static IEnumerable<ItemData> New(string first, Def[] defs, string old)
        {
            return defs.Select(d => New(d.id)).Concat(new[] { "One", "Two", "Three" }.Select(x =>
                AssetDatabase.LoadAssetAtPath<ItemData>("Assets/Scripts/ScriptableObjects/" + old + x + "_Data.asset")));
        }

        private static Transform Clone(Transform source, string name, string title)
        {
            GameObject go = Object.Instantiate(source.gameObject, source.parent);
            go.name = name;
            go.transform.SetSiblingIndex(source.GetSiblingIndex() + 1);
            go.SetActive(false);
            go.transform.Find("Carrousel/Header").GetComponent<TextMeshProUGUI>().text = title;
            CarrouselComponent c = go.GetComponent<CarrouselComponent>();
            // as setas e o botão de compra do original apontam para o carrossel original
            foreach (Button b in go.GetComponentsInChildren<Button>(true))
                for (int i = b.onClick.GetPersistentEventCount() - 1; i >= 0; i--)
                {
                    string method = b.onClick.GetPersistentMethodName(i);
                    if (b.onClick.GetPersistentTarget(i) == c) continue;
                    UnityEventTools.RemovePersistentListener(b.onClick, i);
                    if (method == "BuySelected") UnityEventTools.AddPersistentListener(b.onClick, c.BuySelected);
                    else UnityEventTools.AddBoolPersistentListener(b.onClick, c.RollItemsPublic, b.name == "Left_Arrow");
                }
            return go.transform;
        }

        private static void Items(Transform carousel, CarModel model, IEnumerable<ItemData> items, bool free)
        {
            SerializedObject so = new SerializedObject(carousel.GetComponent<CarrouselComponent>());
            FillList(so, items.ToArray(), free, model != null);
            so.FindProperty("model").objectReferenceValue = model;
            so.ApplyModifiedPropertiesWithoutUndo();

            // miniaturas maiores: a do meio enche a bandeja, uma de cada lado
            RectTransform mask = (RectTransform)carousel.Find("Carrousel/Carrousel_Component/Mask");
            mask.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, 560f);
            mask.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 150f);
            for (int i = -2; i <= 2; i++)
            {
                RectTransform point = (RectTransform)mask.Find(i.ToString());
                float side = -Mathf.Sign(i);
                point.anchoredPosition = new Vector2(i == 0 ? 0f : side * (i == 1 || i == -1 ? 185f : 400f), 1f);
                point.localScale = Vector3.one * (i == 0 ? 3.3f : i == 1 || i == -1 ? 2f : 1f);
            }
        }

        private static void FillList(SerializedObject so, ItemData[] all, bool free, bool garage)
        {
            SerializedProperty list = so.FindProperty("items");
            list.arraySize = all.Length;
            for (int i = 0; i < all.Length; i++)
            {
                SerializedProperty e = list.GetArrayElementAtIndex(i);
                e.FindPropertyRelative("data").objectReferenceValue = all[i];
                e.FindPropertyRelative("acquired").boolValue = free || (garage && all[i].showcaseObj == null);
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Transform Category(Transform menu, string name, Sprite sprite, float scale)
        {
            Transform t = Object.Instantiate(menu.Find("Icon_Wheel").gameObject, menu).transform;
            t.name = name;
            foreach (string layer in new[] { "OnHold", "Selected" })
            {
                Image i = t.Find(layer).GetComponent<Image>();
                i.sprite = sprite; i.preserveAspect = true;
                i.transform.localScale = Vector3.one * 0.82f * scale;
            }
            return t;
        }

        /// <summary>Alinha os ícones numa coluna e liga cada um ao seu perfil.</summary>
        private static void Column(Transform menu, Transform[] icons, GameObject[][] objs, string[] names, float step, float top)
        {
            ObjectProfileController control = menu.GetComponent<ObjectProfileController>();
            Transform holder = menu.Find("Base_Menu");
            List<Transform> boxes = holder.Cast<Transform>().OrderByDescending(x => x.localPosition.y).ToList();
            while (boxes.Count < icons.Length) boxes.Add(Object.Instantiate(boxes[0].gameObject, holder).transform);
            SerializedObject so = new SerializedObject(control);
            SerializedProperty list = so.FindProperty("objects");
            list.arraySize = icons.Length;
            for (int i = 0; i < icons.Length; i++)
            {
                Transform box = boxes[i];
                box.name = "Icon"; box.SetSiblingIndex(i);
                box.localPosition = new Vector3(0f, top - step * i, 0f);
                Button b = box.GetComponent<Button>();
                for (int k = b.onClick.GetPersistentEventCount() - 1; k >= 0; k--) UnityEventTools.RemovePersistentListener(b.onClick, k);
                UnityEventTools.AddIntPersistentListener(b.onClick, control.SetObjProfile, i);
                float pad = (100f - step) * 0.5f;
                box.GetComponent<Image>().raycastPadding = new Vector4(-60f, pad, -40f, pad);
                foreach (string layer in new[] { "OnHold", "Selected" }) icons[i].Find(layer).position = box.position;
                Transform arrows = icons[i].Find("Arrows");
                if (arrows != null) arrows.gameObject.SetActive(false);   // os ícones já são os botões
                SerializedProperty e = list.GetArrayElementAtIndex(i);
                e.FindPropertyRelative("profileName").stringValue = names[i];
                SerializedProperty o = e.FindPropertyRelative("objs");
                o.arraySize = objs[i].Length + 1;
                o.GetArrayElementAtIndex(0).objectReferenceValue = icons[i].Find("Selected").gameObject;
                for (int k = 0; k < objs[i].Length; k++) o.GetArrayElementAtIndex(k + 1).objectReferenceValue = objs[i][k];
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Panel(Transform root, CarModel model, float height)
        {
            GameObject go = new GameObject("StatsPanel", typeof(RectTransform), typeof(Image));
            RectTransform r = (RectTransform)go.transform;
            r.SetParent(root, false);
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(1f, 0.5f);
            r.sizeDelta = new Vector2(470f, 400f);
            Color back = MobileFlowSetup.Dark; back.a = 0.82f;
            Image face = go.GetComponent<Image>(); face.color = back; face.raycastTarget = false;
            GarageStatsPanel p = go.AddComponent<GarageStatsPanel>();
            p.model = model;
            p.carName = Text(r, "Carro", 58f, 28f, 14f, 414f, 64f, TextAlignmentOptions.Left);
            p.itemName = Text(r, "Peca", 36f, 28f, 74f, 414f, 44f, TextAlignmentOptions.Left);
            string[] n = { "VELOCIDADE", "ACELERAÇÃO", "DRIFT", "PESO" };
            for (int i = 0; i < 4; i++)
            {
                float y = 132f + i * 64f;
                Text(r, "Nome_" + n[i], 32f, 28f, y, 300f, 36f, TextAlignmentOptions.Left).text = n[i];
                p.deltas[i] = Text(r, "Muda_" + i, 32f, 332f, y, 110f, 36f, TextAlignmentOptions.Right);
                RectTransform bar = Box(r, "Barra_" + i, new Color(1f, 1f, 1f, 0.14f));
                bar.anchorMin = bar.anchorMax = bar.pivot = new Vector2(0f, 1f);
                bar.anchoredPosition = new Vector2(28f, -(y + 38f)); bar.sizeDelta = new Vector2(414f, 14f);
                p.fills[i] = Box(bar, "Valor", MobileFlowSetup.Cream);
                p.changes[i] = Box(bar, "Muda", Color.green);
            }
            // a tela é ancorada num ponto do canvas: posiciona pelo próprio canvas
            RectTransform canvas = (RectTransform)root.GetComponentInParent<Canvas>(true).rootCanvas.transform;
            Vector3[] c = new Vector3[4]; canvas.GetWorldCorners(c);
            r.position = Vector3.Lerp(c[2], c[3], height) - new Vector3(70f * canvas.lossyScale.x, 0f, 0f);
        }

        private static RectTransform Box(Transform parent, string name, Color color)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            Image i = go.GetComponent<Image>(); i.color = color; i.raycastTarget = false;
            return (RectTransform)go.transform;
        }

        private static TextMeshProUGUI Text(Transform parent, string name, float size, float x, float y, float w, float h, TextAlignmentOptions align)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            RectTransform r = (RectTransform)go.transform;
            r.SetParent(parent, false);
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0f, 1f);
            r.anchoredPosition = new Vector2(x, -y); r.sizeDelta = new Vector2(w, h);
            TextMeshProUGUI t = go.AddComponent<TextMeshProUGUI>();
            t.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/UI/coolvetica condensed rg SDF.asset");
            t.fontSize = size; t.alignment = align; t.color = MobileFlowSetup.Cream; t.raycastTarget = false;
            t.enableAutoSizing = true; t.fontSizeMax = size; t.fontSizeMin = size * 0.5f; t.textWrappingMode = TextWrappingModes.NoWrap;
            return t;
        }
    }
}
