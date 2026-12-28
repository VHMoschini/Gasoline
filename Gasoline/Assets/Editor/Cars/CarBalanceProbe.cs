using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using Gasoline.AI;
using Gasoline.Cars;
using Gasoline.Core;

namespace Gasoline.EditorTools
{
    /// <summary>
    /// Mede o tempo de volta de vários carros com o mesmo piloto automático, sem batidas entre eles.
    /// Usar com a corrida rodando: Run("tijolo,trovao+Wheel_Copo,...", velocidade, segundos, arquivo).
    /// </summary>
    public static class CarBalanceProbe
    {
        public static string Run(string setup, float timeScale, float seconds, string file)
        {
            if (!EditorApplication.isPlaying) return "precisa estar em Play";
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Car/Hatchback car.prefab");
            CarPhysics zero = prefab.GetComponentInChildren<CarPhysics>(true);
            List<RaceParticipant> cars = Object.FindObjectsByType<RaceParticipant>(FindObjectsSortMode.None)
                .Where(p => !p.IsLocalPlayer && p.GetComponent<CarModel>() != null).ToList();
            string[] names = setup.Split(',');
            if (cars.Count == 0) return "sem rivais";
            AIDriverProfile same = Object.Instantiate(cars[0].GetComponentInChildren<AIDriver>().profile);
            same.rubberBanding = false; same.mistakeChance = 0f; same.preferredLine = 0f; same.steerNoise = 0f; same.avoidDistance = 0.01f; same.speedMultiplier = 1f;
            Collider[][] all = Object.FindObjectsByType<RaceParticipant>(FindObjectsSortMode.None)
                .Select(p => p.GetComponentsInChildren<Collider>(true)).ToArray();
            foreach (Collider[] a in all) foreach (Collider[] b in all)
                if (a != b) foreach (Collider x in a) foreach (Collider y in b) Physics.IgnoreCollision(x, y);
            int n = Mathf.Min(cars.Count, names.Length);
            for (int i = 0; i < n; i++)
            {
                string[] parts = names[i].Split('+');
                CarLoadout l = new CarLoadout { car = Load<CarModelData>("Car_" + parts[0]) };
                foreach (string s in parts.Skip(1)) l = l.With(Load<ItemData>(s));
                cars[i].GetComponent<CarModel>().Apply(l);
                CarPhysics c = cars[i].car;
                c.MaxSpeed = zero.MaxSpeed; c.accelaration = zero.accelaration; c.turn = zero.turn;
                c.driftGripRate = zero.driftGripRate; c.driftSteer = zero.driftSteer; c.driftSpeed = zero.driftSpeed;
                c.rb.mass = zero.rb.mass; c.carBody.mass = zero.carBody.mass;
                l.Stats.ApplyTo(c);
                cars[i].GetComponentInChildren<AIDriver>().profile = same;
            }
            double end = EditorApplication.timeSinceStartup + seconds;
            EditorApplication.CallbackFunction f = null;
            f = delegate
            {
                bool over = EditorApplication.timeSinceStartup > end;
                if (EditorApplication.isPlaying && !over) { if (Time.timeScale > 0.9f) Time.timeScale = timeScale; return; }
                EditorApplication.update -= f;
                Time.timeScale = 1f;
                StringBuilder sb = new StringBuilder();
                for (int i = 0; i < n; i++)
                    if (cars[i] != null)
                        sb.AppendLine(names[i] + ": voltas " + string.Join(" ", cars[i].lapTimes.Select(t => t.ToString("0.00")).ToArray()) + " | progresso " + cars[i].Progress.ToString("0") + " volta " + cars[i].lap);
                File.WriteAllText(file, sb.ToString());
            };
            EditorApplication.update += f;
            return "medindo " + n;
        }

        private static T Load<T>(string id) where T : Object { return AssetDatabase.LoadAssetAtPath<T>("Assets/Generated/Carros/" + id + ".asset"); }
    }
}
