using System.Collections;
using UnityEngine;

namespace Gasoline.FX
{
    /// <summary>
    /// Aquece os efeitos de evento no carregamento: liga cada um por 2 quadros
    /// longe da vista (500 m abaixo do mapa), para os shaders e buffers de partícula
    /// subirem antes do primeiro disparo real. Sem isso o 1º disparo dá hitch no celular.
    /// Os objetos voltam ao estado (posição e ativo) de antes.
    /// </summary>
    public class FXPrewarm : MonoBehaviour
    {
        public GameObject[] targets = new GameObject[0];

        private IEnumerator Start()
        {
            int n = targets.Length;
            Vector3[] pos = new Vector3[n];
            bool[] wasActive = new bool[n];
            for (int i = 0; i < n; i++)
            {
                GameObject g = targets[i];
                if (g == null) continue;
                wasActive[i] = g.activeSelf;
                pos[i] = g.transform.position;
                g.transform.position = new Vector3(0f, -500f, 0f);
                g.SetActive(true);
                ParticleSystem[] ps = g.GetComponentsInChildren<ParticleSystem>(true);
                for (int k = 0; k < ps.Length; k++) ps[k].Emit(1);
            }

            yield return null;
            yield return null;

            for (int i = 0; i < n; i++)
            {
                GameObject g = targets[i];
                if (g == null) continue;
                ParticleSystem[] ps = g.GetComponentsInChildren<ParticleSystem>(true);
                for (int k = 0; k < ps.Length; k++) ps[k].Clear(true);
                g.transform.position = pos[i];
                g.SetActive(wasActive[i]);
            }
        }
    }
}
