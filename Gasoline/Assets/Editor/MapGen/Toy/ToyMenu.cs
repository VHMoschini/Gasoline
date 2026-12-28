using UnityEditor;

namespace Gasoline.EditorTools
{
    /// <summary>A ponte da Unity repete o pedido quando a resposta demora: aqui o segundo pedido seguido não faz nada.</summary>
    public static class ToyMenu
    {
        public static string Once(string key, System.Action a)
        {
            float last = SessionState.GetFloat("ToyOnce_" + key, -999f), now = (float)EditorApplication.timeSinceStartup;
            if (now - last < 45f) return "já rodou há " + (now - last) + " s";
            a();
            SessionState.SetFloat("ToyOnce_" + key, (float)EditorApplication.timeSinceStartup);
            return "ok em " + ((float)EditorApplication.timeSinceStartup - now) + " s";
        }
    }
}
