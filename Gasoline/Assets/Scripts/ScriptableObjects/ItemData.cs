using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static SaveItem;

[CreateAssetMenu(fileName = "ItemData", menuName = "ScriptableObjects/ItemData", order = 1)]
public class ItemData : ScriptableObject
{
    [Space(10)]
    [SerializeField] public ItemType type;

    [Space(10)]
    [SerializeField] internal Color color;

    [Space(10)]
    [SerializeField] internal bool isColor;
    [SerializeField] internal bool isIcon;
    [SerializeField] public Material colorMaterial;

    [Space(10)]
    [SerializeField] public GameObject showcaseObj;
    [SerializeField] public GameObject carObject;

    [Header("Carros e peças novas")]
    [Tooltip("Nome mostrado na garagem. Vazio = nome do arquivo.")]
    public string displayName;
    [Tooltip("Miniatura no carrossel.")]
    public Sprite icon;
    [Tooltip("Id da peça dentro do carro (Bumper_Rua, Extra_Mala...). Um id que não existe no carro = sem a peça.")]
    public string partId;
    [Tooltip("Só para itens do tipo Carro.")]
    public Gasoline.Cars.CarModelData car;
    [Tooltip("Roda: montada nos quatro eixos, na medida de cada carro.")]
    public Mesh wheelMesh;
    public Material wheelMaterial;
    [Tooltip("Pontos percentuais. A soma deve ser zero.")]
    public Gasoline.Cars.CarStats stats;

    public string Label { get { return string.IsNullOrEmpty(displayName) ? name.Replace("Color_", "").Replace("_Data", "").Replace('_', ' ') : displayName; } }

}
