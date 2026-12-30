using System.Collections.Generic;
using UnityEngine;
using Gasoline.AI;
using Gasoline.Cars;
using Gasoline.Core;
using Gasoline.Track;

namespace Gasoline.Spawn
{
    /// <summary>
    /// Monta o grid de largada. É o único lugar que sabe a diferença entre
    /// "carro do jogador" e "carro da IA" — todo o resto trata os dois como
    /// RaceParticipant. Para multiplayer, basta reservar mais slots humanos
    /// (humanSlots no RaceConfig) e plugar o provider de rede no lugar do AIDriver.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class RaceSpawner : MonoBehaviour
    {
        [Header("Referências")]
        public TrackDefinition track;
        public RaceConfig config;

        [Header("Override opcional")]
        [Tooltip("Se preenchido, ignora o catálogo e usa este prefab para o jogador.")]
        public GameObject playerPrefabOverride;

        [Tooltip("Posição do jogador no grid. -1 = último (clima de corrida de recuperação).")]
        public int playerGridSlot = -1;

        [Tooltip("Força o LayerMask de chão dos carros para cobrir a pista gerada.")]
        public bool overrideDrivableSurface = true;
        public string[] drivableLayers = new string[] { "Default", "Drivable" };

        [Header("Saída")]
        public Transform spawnRoot;

        private readonly List<GameObject> _spawned = new List<GameObject>();
        public IReadOnlyList<GameObject> Spawned { get { return _spawned; } }

        private void Awake()
        {
            if (track == null) track = FindFirstObjectByType<TrackDefinition>();
            if (config == null)
            {
                RaceDirector director = FindFirstObjectByType<RaceDirector>();
                if (director != null) config = director.config;
            }
            if (spawnRoot == null) spawnRoot = transform;

            SpawnGrid();
        }

        public void SpawnGrid()
        {
            if (track == null)
            {
                Debug.LogError("[RaceSpawner] Sem TrackDefinition na cena. Nada foi spawnado.");
                return;
            }

            int gridSize = config != null ? config.gridSize : 6;
            if (RaceSession.GridSizeOverride > 0) gridSize = RaceSession.GridSizeOverride;
            gridSize = Mathf.Max(1, gridSize);

            int humans = config != null ? Mathf.Clamp(config.humanSlots, 1, gridSize) : 1;
            int playerSlot = playerGridSlot < 0 ? gridSize - 1 : Mathf.Clamp(playerGridSlot, 0, gridSize - 1);

            VehicleCatalog catalog = config != null ? config.vehicleCatalog : null;
            AIDriverProfile profile = config != null ? config.GetProfile(
                RaceSession.Difficulty != AIDifficulty.Normal ? RaceSession.Difficulty : config.difficulty) : null;

            int aiIndex = 0;

            for (int slot = 0; slot < gridSize; slot++)
            {
                bool isPlayer = slot == playerSlot;
                // slots humanos extras ficam reservados para rede: nada é spawnado neles ainda
                bool isReservedHuman = !isPlayer && humans > 1 && slot < humans - 1;
                if (isReservedHuman) continue;

                VehicleEntry entry = isPlayer ? null : ResolveAIEntry(catalog, aiIndex);
                GameObject prefab = entry != null ? entry.prefab : ResolvePlayerPrefab(catalog);
                if (prefab == null)
                {
                    Debug.LogWarning("[RaceSpawner] Prefab ausente para o slot " + slot + ". Configure o VehicleCatalog.");
                    continue;
                }

                Vector3 pos;
                Quaternion rot;
                track.GetGridPose(slot, out pos, out rot);

                GameObject instance = Instantiate(prefab, pos, rot, spawnRoot);
                instance.name = (isPlayer ? "Player_" : "AI_") + slot + "_" + prefab.name;
                _spawned.Add(instance);
                BuildCar(instance, isPlayer, entry, aiIndex);

                ConfigureVehicle(instance, isPlayer, slot, catalog, profile, aiIndex);

                if (!isPlayer) aiIndex++;
            }
        }

        private GameObject ResolvePlayerPrefab(VehicleCatalog catalog)
        {
            if (playerPrefabOverride != null) return playerPrefabOverride;
            VehicleEntry entry = catalog != null ? catalog.GetPlayerDefault() : null;
            return entry != null ? entry.prefab : null;
        }

        private static VehicleEntry ResolveAIEntry(VehicleCatalog catalog, int aiIndex)
        {
            if (catalog == null) return null;
            // cada corrida sorteia por onde começa a lista, sem repetir carro no mesmo grid
            // (no torneio o sorteio é um só: o rival mantém o carro até o fim)
            if (aiIndex == 0) _aiOffset = Tournament.Racing ? Tournament.CarSeed : Random.Range(0, Mathf.Max(1, catalog.vehicles.Count));
            VehicleEntry entry = catalog.GetForAI(_aiOffset + aiIndex);
            return entry != null && entry.prefab != null ? entry : null;
        }
        private static int _aiOffset;

        /// <summary>Monta carroceria, peças e atributos: os da garagem no jogador, os do catálogo na IA.</summary>
        private static void BuildCar(GameObject instance, bool isPlayer, VehicleEntry entry, int aiIndex)
        {
            CarModel model = instance.GetComponent<CarModel>();
            if (model == null || (!isPlayer && (entry == null || entry.model == null))) return;
            CarLoadout loadout;
            if (isPlayer) loadout = CarLoadout.FromPlayer(model.defaultCar);
            else
            {
                loadout = new CarLoadout { car = entry.model };
                if (entry.aiLiveryItems.Length > 0)
                    loadout.livery = entry.aiLiveryItems[(_aiOffset + aiIndex) % entry.aiLiveryItems.Length];
            }
            model.Apply(loadout);
            loadout.Stats.ApplyTo(instance.GetComponentInChildren<CarPhysics>());
        }

        private void ConfigureVehicle(GameObject instance, bool isPlayer, int slot,
                                      VehicleCatalog catalog, AIDriverProfile profile, int aiIndex)
        {
            CarPhysics car = instance.GetComponentInChildren<CarPhysics>();

            RaceParticipant participant = instance.GetComponent<RaceParticipant>();
            if (participant == null) participant = instance.AddComponent<RaceParticipant>();

            participant.car = car;
            participant.gridSlot = slot;
            participant.kind = isPlayer ? ParticipantKind.LocalPlayer : ParticipantKind.AI;
            participant.displayName = isPlayer
                ? "Você"
                : (catalog != null ? catalog.NameForIndex(aiIndex) : "CPU " + (aiIndex + 1));
            participant.liveryColor = isPlayer ? Color.white
                                               : (catalog != null ? catalog.LiveryForIndex(aiIndex) : Color.white);

            if (car != null && overrideDrivableSurface)
                car.drivableSurface = BuildDrivableMask();

            if (isPlayer)
            {
                LocalPlayerInputProvider input = instance.GetComponent<LocalPlayerInputProvider>();
                if (input == null) input = instance.AddComponent<LocalPlayerInputProvider>();
                participant.SetInputProvider(input);
                if (car != null) car.inputProvider = input;
            }
            else
            {
                DisableCameraRig(instance);

                // peças e pintura da garagem são só do jogador
                foreach (CarAttachments parts in instance.GetComponentsInChildren<CarAttachments>(true))
                    parts.enabled = false;

                ScriptedInputProvider input = instance.GetComponent<ScriptedInputProvider>();
                if (input == null) input = instance.AddComponent<ScriptedInputProvider>();
                participant.SetInputProvider(input);
                if (car != null) car.inputProvider = input;

                AIDriver driver = instance.GetComponent<AIDriver>();
                if (driver == null) driver = instance.AddComponent<AIDriver>();
                driver.profile = profile;
                driver.track = track;
                driver.participant = participant;
                driver.car = car;
            }

            participant.Bind(track);
        }

        private LayerMask BuildDrivableMask()
        {
            int mask = 0;
            for (int i = 0; i < drivableLayers.Length; i++)
            {
                int layer = LayerMask.NameToLayer(drivableLayers[i]);
                if (layer >= 0) mask |= 1 << layer;
            }
            if (mask == 0) mask = 1; // Default
            return mask;
        }

        /// <summary>
        /// Carros de IA vêm com a câmera virtual do prefab. Desligamos câmeras,
        /// AudioListener e componentes de Cinemachine para sobrar só a do jogador.
        /// </summary>
        private void DisableCameraRig(GameObject instance)
        {
            Camera[] cameras = instance.GetComponentsInChildren<Camera>(true);
            for (int i = 0; i < cameras.Length; i++) cameras[i].gameObject.SetActive(false);

            AudioListener[] listeners = instance.GetComponentsInChildren<AudioListener>(true);
            for (int i = 0; i < listeners.Length; i++) listeners[i].enabled = false;

            MonoBehaviour[] behaviours = instance.GetComponentsInChildren<MonoBehaviour>(true);
            for (int i = 0; i < behaviours.Length; i++)
            {
                MonoBehaviour mb = behaviours[i];
                if (mb == null) continue;
                string typeName = mb.GetType().Name;
                if (typeName.StartsWith("Cinemachine"))
                    mb.gameObject.SetActive(false);
            }
        }
    }
}
