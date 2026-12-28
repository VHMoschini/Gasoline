using System;
using UnityEngine;

namespace Gasoline.Track
{
    /// <summary>
    /// Um ponto do traçado ideal. É o dado mais básico do mapa: a IA segue esses nós,
    /// o respawn usa eles, e a posição na corrida é medida por distância percorrida neles.
    /// </summary>
    [Serializable]
    public struct TrackNode
    {
        public Vector3 position;
        /// <summary>Direção normalizada de corrida nesse nó.</summary>
        public Vector3 forward;
        /// <summary>Largura total da pista nesse nó (usada para offsets laterais da IA).</summary>
        public float width;
        /// <summary>Distância acumulada do início do traçado até aqui.</summary>
        public float distance;
        /// <summary>0 = reta, 1 = curva fechada. Pré-calculado para a IA frear.</summary>
        public float curvature;

        public TrackNode(Vector3 position, Vector3 forward, float width)
        {
            this.position = position;
            this.forward = forward.sqrMagnitude > 0.0001f ? forward.normalized : Vector3.forward;
            this.width = width;
            this.distance = 0f;
            this.curvature = 0f;
        }

        public Vector3 Right
        {
            get { return Vector3.Cross(Vector3.up, forward).normalized; }
        }

        /// <summary>Ponto deslocado lateralmente. offset -1..1 vai de borda a borda.</summary>
        public Vector3 PointAt(float lateralOffset01)
        {
            return position + Right * (lateralOffset01 * width * 0.5f);
        }
    }

    /// <summary>
    /// Trecho alternativo do traçado (atalho, desvio ou rota que um evento abre/fecha).
    /// Quando aberto, substitui os nós do traçado principal entre entryNode e exitNode.
    /// </summary>
    [Serializable]
    public class TrackBranch
    {
        [Tooltip("Id usado pelos eventos de mapa para abrir/fechar esta rota.")]
        public string routeId = "detour";

        [Tooltip("Começa fechado? Eventos grandiosos normalmente abrem o desvio na hora do caos.")]
        public bool openAtStart;

        [Tooltip("Índice no traçado principal onde o desvio começa.")]
        public int entryNode;

        [Tooltip("Índice no traçado principal onde o desvio volta.")]
        public int exitNode;

        public TrackNode[] nodes = new TrackNode[0];

        [Tooltip("Rota sempre aberta ao lado da principal: quem está nela conta posição e não é 'fora da pista'.")]
        public bool alternate;

        [NonSerialized] public bool isOpen;
    }
}
