using UnityEngine;

namespace Gasoline.Events
{
    /// <summary>
    /// Bloco de construção de tudo que "acontece" num mapa.
    ///
    /// Uma ação é um componente na cena que sabe fazer uma coisa só: derrubar uma
    /// ponte, abrir um desvio, chacoalhar a câmera, soltar contêineres. Eventos e
    /// fases do mapa só juntam listas dessas ações.
    ///
    /// Para criar um evento novo, herde daqui e implemente Execute(). Ele aparece
    /// na lista de qualquer gatilho automaticamente.
    /// </summary>
    public abstract class TrackAction : MonoBehaviour
    {
        [Header("Ação")]
        [Tooltip("Atraso em segundos depois do gatilho disparar. Permite encadear o espetáculo.")]
        [Min(0f)] public float delay = 0f;

        [Tooltip("Pode executar mais de uma vez?")]
        public bool repeatable = false;

        public bool HasExecuted { get; private set; }

        /// <summary>Dispara a ação respeitando o delay e o controle de repetição.</summary>
        public void Fire()
        {
            if (HasExecuted && !repeatable) return;
            HasExecuted = true;

            if (delay > 0f) StartCoroutine(FireDelayed());
            else Execute();
        }

        private System.Collections.IEnumerator FireDelayed()
        {
            yield return new WaitForSeconds(delay);
            Execute();
        }

        protected abstract void Execute();

        /// <summary>Opcional: desfazer a ação (usado por fases de mapa reversíveis).</summary>
        public virtual void Revert() { }

        public void ResetAction()
        {
            HasExecuted = false;
        }
    }
}
