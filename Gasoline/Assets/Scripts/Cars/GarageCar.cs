using UnityEngine;

namespace Gasoline.Cars
{
    /// <summary>Mostra na garagem o carro e as peças que o jogador está usando.</summary>
    [RequireComponent(typeof(CarModel))]
    public class GarageCar : MonoBehaviour
    {
        private void Start() { GetComponent<CarModel>().ApplyPlayer(); }
    }
}
