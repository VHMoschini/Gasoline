# Carros, peças e status

Dez carros no mesmo prefab (`Assets/Prefabs/Car/Hatchback car.prefab`): Clássico (o que já existia), Tijolo, Trovão, Serra, Brutal, Caçamba, Fumaça, Marmita, Cunha e Turbina. Nenhum usa nome, emblema, placa ou texto de marca real.

## Como funciona
- `CarModelData` (`Assets/Generated/Carros/Car_*.asset`): carroceria, medidas, roda de série, pintura, status e a malha de cada peça **já moldada naquele carro**. Por isso toda peça nova serve em todos.
- `CarModel` (no prefab e no carro da garagem) junta carroceria, para-choque, aerofólio, acessório e adesivo numa malha só, com o mesmo material de pintura, e leva rodas, colisor, escapamento, marcas de pneu e lanternas para o lugar.
- `ItemData.partId` diz qual peça do carro usar. `De série` volta para a original e `Sem ...` tira a peça.
- As peças antigas são objetos soltos feitos para o Clássico; o `CarModel` leva cada uma para o ponto equivalente do outro carro. Na van, o que ia no capô vai para a traseira.
- Na corrida, `RaceSpawner.BuildCar` monta o jogador com a garagem e os rivais com o `VehicleCatalog`.

## Status
Quatro atributos (velocidade, aceleração, drift, peso). A soma é zero em todo carro e em toda peça, com teto de 8 pontos por atributo. Cor e adesivo não mudam nada. O valor de cada ponto na pista está em `CarStats.ApplyTo`:

| Atributo | Efeito por ponto |
|---|---|
| Velocidade | 0,6% de velocidade máxima |
| Aceleração | 2% de aceleração |
| Drift | 1,5% menos aderência no drift, 1% mais volante e velocidade no drift, 4% mais boost ganho derrapando |
| Peso | 4% de massa: empurra mais nas batidas (o volante é compensado) |

## Preços

Ficam em `Assets/Resources/Economia.asset`, em moedas. O Clássico, as cores, os adesivos e as peças de série são grátis; carros de 800 (Tijolo) a
3.500 (Turbina); peças de 350 a 450. Detalhes em `ARQUITETURA_CORRIDA.md`, "Moedas e compras". Carro novo precisa rodar `CarSetup` para entrar na lista.

## Refazer ou mudar
- Tabelas de carros e peças: `Assets/Editor/Cars/CarSetup.cs`. Depois de mudar: menu **Gasoline > Carros > Refazer tudo** (com a cena salva; ele abre e salva a `Garage.unity`).
- Modelos: `ArtSource/Carros` (`carros.py`, `corpo.py`, `pecas.py`). `./run.sh <ids>` exporta para `out/`, `--previa --pecas` renderiza. Copiar o FBX para `Assets/Art/Carros` e o JSON para `ArtSource/Carros/medidas`.
- Medir equilíbrio: com a corrida rodando, `CarBalanceProbe.Run("tijolo,trovao+Wheel_Copo", 5, 36, "Temp/bal.txt")`.

## Losango do Clássico
O losango da grade foi tirado numa cópia (`Assets/Generated/Carros/Classico_sem_losango.asset`); o FBX original não mudou. Para voltar: `HideOldEmblem = false` em `CarSetup.cs`, menu Refazer tudo, e copiar `ArtSource/Carros/original/neontouge_com_losango.png` sobre `Assets/Textures/StagePreviews/neontouge.png`.
