using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Gasoline.Cars;
using Object = UnityEngine.Object;

namespace Gasoline.EditorTools
{
    /// <summary>
    /// Confere a personalização: quantas opções cada carro tem por categoria (sem contar "De série", "Sem ..." e peça igual à
    /// que o carro já traz), se compras antigas continuam valendo, e a compra feita dentro da garagem, com fotos.
    /// Apaga o progresso salvo: rode numa cópia com outro productName. Sem -quit:
    /// Unity -batchmode -projectPath . -executeMethod Gasoline.EditorTools.PartsProbe.Batch -shots pasta
    /// </summary>
    [InitializeOnLoad]
    public static class PartsProbe
    {
        private const string Key = "gasoline.partsProbe", SaveKey = "gasoline.player";
        private const string OldSave = "{\"coins\":5000,\"owned\":[\"Bumper_Rali\",\"Wheel_Two_Data\",\"Carro_marmita\"],\"equipped\":[\"Bumper_Rali\",\"Wheel_Two_Data\",\"Carro_marmita\"]}";
        private static readonly StringBuilder Report = new StringBuilder();
        private static RenderTexture _screen;
        private static bool _failed;

        static PartsProbe()
        {
            if (!Application.isBatchMode || !SessionState.GetBool(Key, false)) return;
            EditorApplication.playModeStateChanged += s =>
            {
                if (s != PlayModeStateChange.EnteredPlayMode) return;
                SessionState.SetBool(Key, false);
                Object.FindFirstObjectByType<CarModel>().StartCoroutine(Guard(Steps()));
            };
        }

        public static void Batch()
        {
            if (PlayerSettings.productName == "Gasoline") { Debug.LogError("[PartsProbe] Rode numa cópia com outro productName."); EditorApplication.Exit(2); return; }
            PlayerPrefs.SetString(SaveKey, OldSave); PlayerPrefs.Save();
            EditorSceneManager.OpenScene("Assets/Scenes/Garage.unity");
            SessionState.SetBool(Key, true);
            EditorApplication.EnterPlaymode();
        }

        private static IEnumerator Guard(IEnumerator steps)
        {
            while (true)
            {
                bool more;
                try { more = steps.MoveNext(); }
                catch (Exception e) { Debug.LogError("[PartsProbe] " + e); EditorApplication.Exit(1); yield break; }
                if (!more) break;
                yield return steps.Current;
            }
            Debug.Log("[PartsProbe]\n" + Report + (_failed ? "FALHOU" : "TUDO CERTO"));
            EditorApplication.Exit(_failed ? 1 : 0);
        }

        private static ItemData[] Items(CarrouselComponent c)
        {
            SerializedProperty list = new SerializedObject(c).FindProperty("items");
            return Enumerable.Range(0, list.arraySize).Select(i => (ItemData)list.GetArrayElementAtIndex(i).FindPropertyRelative("data").objectReferenceValue).ToArray();
        }

        private static void Check(bool ok, string what) { Report.AppendLine((ok ? "ok    " : "ERRO  ") + what); if (!ok) _failed = true; }

        private static IEnumerator Steps()
        {
            _screen = new RenderTexture(1920, 1080, 24) { antiAliasing = 4 };
            yield return new WaitForSeconds(1f);
            CarModel model = Object.FindFirstObjectByType<CarModel>();
            Transform garage = Object.FindObjectsByType<ObjectProfileController>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .First(x => x.transform.parent != null && x.transform.parent.name == "OficinaUI").transform.parent;
            CarrouselComponent[] all = garage.GetComponentsInChildren<CarrouselComponent>(true);
            ItemData[] cars = Items(all.First(c => Items(c)[0].type == SaveItem.ItemType.Carro));

            Check(PlayerDatabase.Coins == 5000 && model.Car.id == "marmita" && PlayerDatabase.GetEquipedItemsByType(SaveItem.ItemType.Bumper).name == "Bumper_Rali"
                  && PlayerDatabase.GetEquipedItemsByType(SaveItem.ItemType.Wheel).name == "Wheel_Two_Data", "compras e peças em uso de um save antigo continuam valendo");
            foreach (ItemData car in cars)
            {
                StringBuilder line = new StringBuilder(car.Label + ":");
                int least = 99;
                foreach (CarrouselComponent c in all)
                {
                    SaveItem.ItemType type = Items(c)[0].type;
                    if (type == SaveItem.ItemType.Carro) continue;
                    int n = Items(c).Distinct().Count(i => Counts(car.car, i));
                    line.Append(" " + type + " " + n); least = Mathf.Min(least, n);
                }
                Check(least >= 5, line.ToString());
            }

            // compra na garagem, categoria por categoria
            ObjectProfileController menu = garage.GetComponentInChildren<ObjectProfileController>(true);
            string[] want = { null, null, "Bumper_Sorriso", "Wheel_Copo", "Spoiler_Tabua", "Extra_Pato", "Livery_Chamas" };
            for (int k = 2; k < want.Length; k++)
            {
                menu.SetObjProfile(k);
                yield return new WaitForSeconds(0.5f);
                CarrouselComponent c = all.First(x => x.isActiveAndEnabled);
                for (int i = 0; i < 40 && CarrouselComponent.LastItem.name != want[k]; i++) { c.RollItemsPublic(true); yield return null; }
                ItemData item = CarrouselComponent.LastItem;
                yield return new WaitForSeconds(1.2f);
                bool free = PlayerDatabase.Owns(item);
                Transform buy = c.transform.Find("Bt_Buy");
                Check(item.name == want[k] && buy.gameObject.activeSelf == !free, item.Label + ": aparece na garagem, botão de compra " + (free ? "escondido (grátis)" : "à vista"));
                Shot("garagem_" + k + "_" + item.name + ".png");
                if (free) continue;
                ItemData before = PlayerDatabase.GetEquipedItemsByType(item.type);
                Check(before != item, item.Label + ": só olhar não coloca em uso");
                int coins = PlayerDatabase.Coins;
                buy.GetComponent<Button>().onClick.Invoke();
                Check(PlayerDatabase.Owns(item) && PlayerDatabase.GetEquipedItemsByType(item.type) == item && !buy.gameObject.activeSelf && PlayerDatabase.Coins < coins,
                      item.Label + ": comprada por " + (coins - PlayerDatabase.Coins) + " e já em uso");
                c.RollItemsPublic(true);
                yield return null;
                ItemData next = CarrouselComponent.LastItem;
                menu.SetObjProfile(1);
                yield return null;
                Check(PlayerDatabase.Owns(next) || PlayerDatabase.GetEquipedItemsByType(item.type) == item, item.Label + ": sair olhando outra peça mantém a comprada");
            }

            // todos os carros com as peças novas
            menu.SetObjProfile(0);
            ItemData[] items = all.SelectMany(Items).Distinct().ToArray();
            Func<string, ItemData> get = n => items.First(x => x.name == n);
            foreach (Canvas c in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None)) c.enabled = false;
            int at = 0;
            foreach (ItemData car in cars)
            {
                bool odd = at++ % 2 == 1;
                CarLoadout l = new CarLoadout { car = car.car, color = get(odd ? "Color_Yellow" : "Color_Blue") };
                foreach (string n in odd ? new[] { "Bumper_Trem", "Spoiler_Tabua", "Extra_Prancha", "Livery_Xadrez" } : new[] { "Bumper_Sorriso", "Spoiler_Peixe", "Extra_Pato", "Livery_Chamas" })
                    l = l.With(get(n));
                model.Apply(l);
                yield return new WaitForSeconds(0.2f);
                Shot("carro_" + car.car.id + ".png");
            }
        }

        /// <summary>Muda mesmo o carro: tem malha, e ela não é a mesma da peça de série.</summary>
        private static bool Counts(CarModelData car, ItemData i)
        {
            if (i.type == SaveItem.ItemType.Color) return i.colorMaterial != null;
            if (i.type == SaveItem.ItemType.Wheel) return i.wheelMesh != null && i.wheelMesh != car.stockWheel;
            if (i.carObject != null) return false;   // as antigas, feitas para o Clássico, ficam de fora da conta
            Mesh m = car.Part(i.partId), stock = car.Part(i.type == SaveItem.ItemType.Acessorio ? "Extra_Serie" : i.type == SaveItem.ItemType.Adesivo ? "Livery_Serie" : i.type + "_Serie");
            if (m == null || i.partId.EndsWith("_Serie")) return false;
            return stock == null || m.vertexCount != stock.vertexCount || (m.bounds.size - stock.bounds.size).magnitude > 0.01f;
        }

        private static void Shot(string file)
        {
            Camera cam = Camera.main;
            List<Canvas> moved = new List<Canvas>();
            foreach (Canvas c in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
                if (c.isRootCanvas && c.renderMode == RenderMode.ScreenSpaceOverlay) { c.renderMode = RenderMode.ScreenSpaceCamera; c.worldCamera = cam; c.planeDistance = cam.nearClipPlane + 0.05f; moved.Add(c); }
            RenderTexture old = cam.targetTexture;
            cam.targetTexture = _screen;
            Canvas.ForceUpdateCanvases();
            cam.Render();
            cam.targetTexture = old;
            foreach (Canvas c in moved) c.renderMode = RenderMode.ScreenSpaceOverlay;
            RenderTexture.active = _screen;
            Texture2D t = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            t.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
            RenderTexture.active = null;
            string[] a = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(a, "-shots");
            File.WriteAllBytes(Path.Combine(i >= 0 ? a[i + 1] : "Temp", file), t.EncodeToPNG());
            Object.Destroy(t);
        }
    }
}
