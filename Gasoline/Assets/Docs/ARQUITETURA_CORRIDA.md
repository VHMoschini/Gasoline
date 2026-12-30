# Gasoline — Arquitetura modular de corrida

Sistema para sustentar mapas jogáveis, mais jogadores, IA melhor e eventos
grandiosos no estilo *Jogador Nº 1*.

- Runtime: `Assets/Scripts/Race/`
- Geração de mapas (Editor): `Assets/Editor/MapGen/`
- Assets de configuração gerados: `Assets/Generated/Config/`
- Malhas e materiais gerados: `Assets/Generated/Maps/`

O código antigo (`CarPhysics`, `InputManager`, `SceneLoader`, garagem, menu)
continua funcionando — as cenas `Map`, `MapOnline` e `GS_Level_00` não foram tocadas.

---

## Começando

As três cenas **já estão geradas** em `Assets/Scenes/`. Ao abrir o Unity:

1. Deixe o Unity importar os scripts novos (olhe o Console).
2. Menu **Gasoline > Mapas > Preparar projeto (layers + configs + build settings)** —
   um clique, cria as layers `Drivable`/`Vehicle` e registra as três cenas no Build
   Settings. (Isso não pôde ser feito de fora porque o Unity estava aberto e é ele
   quem manda nos arquivos de ProjectSettings.)
3. Abra `Assets/Scenes/GS_Map_01_Downtown.unity` e dê **Play**.

Para regerar uma pista depois de mexer no blueprint:
**Gasoline > Mapas > Gerar os 3 mapas** (ou um item por mapa).

| Cena | Pista | Evento grandioso |
|---|---|---|
| `GS_Map_01_Downtown` | Circuito Centro | **O Colosso** derruba o viaduto na volta 2 e o traçado muda |
| `GS_Map_02_Harbor` | Doca Sul | Guindaste derruba a carga, corredor bloqueia, atalho abre |
| `GS_Map_03_Overpass` | Rodovia Industrial | Caminhão-tanque explode; **tempestade** na última volta |

---

## 1. Princípio central: o carro não sabe quem o dirige

`CarPhysics` ganhou um campo `inputProvider` que aceita qualquer componente que
implemente `IVehicleInputProvider` (`Horizontal`, `Vertical`, `Handbrake`):

| Provider | Quem usa | Arquivo |
|---|---|---|
| `LocalPlayerInputProvider` | jogador local (teclado + joystick virtual) | `Core/IVehicleInputProvider.cs` |
| `ScriptedInputProvider` | IA e, no futuro, players de rede | `Core/IVehicleInputProvider.cs` |
| `LegacyInputBridge` (interno) | fallback automático: cenas antigas não mudam nada | `Gameplay/CarPhysics.cs` |

**Trocar IA por humano (ou por um player remoto) é trocar o provider.** Nada no
resto do sistema muda — é o que destrava o multiplayer depois.

Outras mudanças no `CarPhysics` (todas retrocompatíveis):

- `speedBoostMultiplier` — usado por `BoostPad`
- `gripMultiplier` — usado por `SurfaceZone` (óleo, grama) e pela fase de tempestade
- `EffectiveMaxSpeed` — velocidade máxima já com os modificadores
- input zerado quando `canMove == false` (antes o carro guardava o último input durante a contagem regressiva)

---

## 2. Três máquinas de estado, um único motor

`Core/StateMachine.cs` é genérico: `StateMachine<TContext>`, `IState<TContext>`,
`DelegateState<TContext>`. Os três usos:

### a) Ciclo da corrida — `Core/RaceDirector.cs`
`Loading → Intro → Countdown → Racing → Finished → Results`

Dono do registro de participantes, voltas, posições, respawn por queda/travamento e
resultados. Publica tudo em `RaceSignals`.

### b) Estados do mapa — `MapFlow/MapStateMachine.cs`
O **roteiro do espetáculo**, e é dado, não código. Cada `MapPhaseDefinition` tem:

- `enterActions` / `exitActions` — listas de `TrackAction`
- `activateOnEnter` / `deactivateOnEnter` — objetos
- `gripMultiplier` — condição da pista naquela fase
- `transitions` — `Immediate`, `LapCompleted`, `RaceTime`, `TimeInPhase`, `TrackEvent`, `RaceEnded`

Roteiros gerados: Centro e Doca usam `Clean → Chaos → Aftermath`; a Rodovia usa
`Clean → Explosion → Aftermath → Storm`.

### c) Cérebro da IA — `AI/AIDriver.cs`
Estados: `Waiting`, `Racing`, `Avoiding`, `Recovering`.
Para IA mais inteligente, registre estados novos (`Overtaking`, `Blocking`,
`UsingItem`) — a condução atual não precisa ser reescrita.

A IA já faz: mira com look-ahead proporcional à velocidade, frenagem pela curvatura
pré-calculada do traçado, drift com freio de mão em curva fechada, desvio por
`SphereCast`, recuperação em ré quando trava, erros humanos aleatórios e
**rubber banding**. Tudo configurável por `AIDriverProfile`.

---

## 3. Comunicação: `Core/RaceSignals.cs`

Barramento estático de eventos. HUD, IA, eventos de mapa, áudio e rede escutam sem
conhecer o `RaceDirector`.

`PhaseChanged`, `CountdownTick`, `RaceStarted`, `RaceEnded`,
`ParticipantRegistered/Unregistered`, `LapCompleted`, `CheckpointPassed`,
`ParticipantFinished`, `ParticipantRespawned`, `MapPhaseChanged`, `TrackEventFired`,
`CameraShakeRequested`, `RouteStateChanged`.

Reseta sozinho a cada carga de cena (`RuntimeInitializeOnLoadMethod`), então não
sobra handler órfão com domain reload desligado.

---

## 4. O mapa como dado — `Track/TrackDefinition.cs`

- `nodes` — traçado ideal (loop fechado) de `TrackNode` (posição, direção, largura, distância, curvatura)
- `branches` — `TrackBranch`: rotas alternativas com `routeId`, `entryNode`, `exitNode`, `openAtStart`
- `checkpoints` — validação de volta e pontos de respawn
- `gridSlots` — grid de largada
- `killPlaneY` — abaixo disso o carro volta ao último checkpoint

**A peça-chave dos eventos:** `SetRouteOpen(routeId, bool)` recalcula o caminho ativo
substituindo o trecho principal pelo desvio. IA, posições e checkpoints se
reorganizam sozinhos. É assim que "a ponte caiu, todo mundo pelo desvio" funciona
sem gambiarra.

Checkpoints seguem rotas por convenção de id: `"viaduto_desvio"` fica ativo quando a
rota abre; `"viaduto_desvio_main"` fica ativo enquanto ela está fechada.

A validação de volta é tolerante de propósito: fechar a volta exige ter passado por
60% dos checkpoints habilitados, então trocar de rota no meio da corrida não
invalida ninguém.

---

## 5. Eventos grandiosos: gatilho + ação

**Quando** acontece e **o que** acontece são peças separadas, então o espetáculo pode
ser remontado pelo Inspector.

> **Referência completa do sistema de eventos:** [`EVENTOS_DE_PISTA.md`](EVENTOS_DE_PISTA.md)
> (fluxo, cada modo de gatilho, fórmula de tempo de reação, roteiro em 4 tempos, medições
> dos 3 mapas, passo a passo para criar um evento novo, orçamento e multiplayer).

### Gatilho — `Events/TrackEventTrigger.cs`
Modos: `OnLap`, `OnRaceTime`, `OnZoneEnter`, `OnMapPhase`, `Manual` e **`OnTrackDistance`**.

`OnTrackDistance` é o modo dos eventos grandes: dispara quando o carro-alvo (padrão: o
**líder**; opção: o jogador local) está a N metros, ou N segundos pela velocidade atual, do
nó do traçado mais próximo de `eventPoint`, na volta `lap`. Os três mapas usam três gatilhos
desse tipo por evento (aviso, telégrafo e impacto), de modo que o impacto cai 1,5–2,5 s antes
de o líder passar pelo evento, a ~150–200 m à frente e dentro da tela. A demo (`GS_Demo`)
aponta esses gatilhos para o jogador local, porque nela só há um humano.

### Ações — `Events/*Action.cs`
Herdam de `TrackAction`, com `delay` e `repeatable`.

| Ação | O que faz |
|---|---|
| `GiantRampageAction` | **O Colosso**: gigante caminha por waypoints, treme o chão a cada passo e dispara as `impactActions` no ponto de impacto. O prefab do gigante é campo — troque por qualquer modelo. |
| `CollapseStructureAction` | Solta pedaços como rigidbodies, **desliga o colisor da pista** (o buraco é real), revela escombros, poeira, som, tremor. |
| `ToggleRouteAction` | Abre/fecha rota no `TrackDefinition` + liga/desliga barreiras físicas. |
| `SpawnHazardAction` | Despeja contêineres/barris/escombros em sequência. |
| `MoveObjectAction` | Lança de guindaste despencando, pórtico caindo, portão fechando. |
| `WeatherAction` | Chuva, luz, névoa e aderência global. |
| `AnnounceAction` | Aviso no HUD + voz. |
| `ActivateObjectsAction` | Liga/desliga objetos. |
| `PlayTimelineAction` | Dispara uma Timeline (cutscene coreografada). |

Para criar um evento novo: herde `TrackAction` e implemente `Execute()`. Ele aparece
sozinho na lista de qualquer gatilho e de qualquer fase de mapa.

---

## 6. Grid e multiplayer — `Spawn/RaceSpawner.cs`

É o **único** lugar que distingue jogador de IA:

- lê `gridSize` / `humanSlots` do `RaceConfig` (ou os overrides de `RaceSession`)
- instancia do `VehicleCatalog`
- carro do jogador: `LocalPlayerInputProvider`
- carros de IA: `ScriptedInputProvider` + `AIDriver`, e **desliga a câmera Cinemachine que vem no prefab** (detecção por nome de tipo, sem dependência de compilação)
- reserva os slots humanos extras (`humanSlots > 1`) sem spawnar nada — gancho para rede

Para multiplayer: aumente `humanSlots` e plugue um provider de rede nos slots
reservados. `RaceDirector`, voltas, posições e HUD não mudam.

---

## 7. Assets de configuração

Gerados em `Assets/Generated/Config/` (idempotente — ajustes à mão são preservados):

| Asset | Para quê | Menu de criação manual |
|---|---|---|
| `RaceConfig_Default` | voltas, contagem, grid, dificuldade, regras de respawn | `Create > Gasoline > Race Config` |
| `AI_Easy/Normal/Hard/Insane` | personalidade e dificuldade dos pilotos | `Create > Gasoline > AI Driver Profile` |
| `VehicleCatalog` | carros jogáveis e de IA, cores, nomes | `Create > Gasoline > Vehicle Catalog` |
| `TrackCatalog` | lista de mapas do jogo | `Create > Gasoline > Track Catalog` |

Adicionar um carro ou um mapa é adicionar uma linha num asset.

---

## 8. Ligação com menu/garagem

`Core/RaceSession.cs` (estático, atravessa cenas) guarda pista escolhida,
dificuldade, voltas e tamanho do grid.

Para ligar a seleção de pista na Garagem:

1. Num botão, adicione `UI/TrackSelectButton`.
2. Arraste o `TrackCatalog` e escolha `trackId` (ou `trackIndex`).
3. No `OnClick` do botão, chame `TrackSelectButton.SelectAndLoad()`.

Ele reaproveita o `SceneLoader` com fade que o projeto já usa, se existir na cena.
`UI/RaceMenuActions` traz reiniciar / menu / garagem para a tela de resultado.

### O fluxo atual Menu → Garagem → Map

A cena `Garage` tem um botão que chama `SceneLoader.FadeToLevel("Map")` — a cena de
demonstração antiga. **Isso não foi alterado**, para não tirar o acesso à sua demo.

Duas formas de levar esse botão para os mapas novos:

- **Rápida:** no `OnClick` do botão, troque o argumento de texto `Map` por
  `GS_Map_01_Downtown`.
- **Completa:** ponha três botões com `TrackSelectButton` (um por pista, apontando
  para o `TrackCatalog`) e chame `SelectAndLoad()` em cada um. Aí o jogador escolhe,
  e `RaceSession` leva voltas, dificuldade e tamanho do grid para a cena da corrida.

---

## 9. Módulos de pista jogáveis

- `Track/BoostPad.cs` — rampa de impulso estilo kart (funciona igual para a IA)
- `Track/SurfaceZone.cs` — óleo/grama/poça alterando aderência e velocidade
- `Track/RespawnZone.cs` — volume que devolve o carro ao checkpoint (usado embaixo do viaduto destruído)
- `Util/CameraShaker.cs` — tremor aditivo na Main Camera, roda **depois** do Cinemachine (`DefaultExecutionOrder(2000)`)
- `UI/RaceHUD.cs` — posição, volta, tempo, velocidade, contagem, banner de evento, resultado. Só escuta `RaceSignals`; todo campo é opcional.

---

## 10. Gerador de mapas (Editor)

### Decisão de design
A pista dirigível é uma **fita procedural** gerada a partir de poucos pontos de
controle (`Util/TrackSpline.cs`, Catmull-Rom fechado); a decoração vem dos prefabs
Synty. Motivo: os tiles de rua do PolygonCity são todos retos — não dão curvas lisas
de kart. A fita dá curvas boas, elevação, viadutos e rampas, e o `TrackDefinition`
sai pronto do mesmo dado.

### Arquivos

| Arquivo | Papel |
|---|---|
| `MapBlueprint.cs` | a receita de um mapa: pontos de controle, largura, checkpoints, trechos destrutíveis, desvios, regras de decoração, delegates `dressSet` e `buildEvents` |
| `MapBuildContext.cs` | estado vivo da geração + atalhos (`NodeAt(t)`, `SidePoint`, `Place`, `NewAction<T>`, aleatório determinístico por semente) |
| `MeshKit.cs` | malhas: asfalto + acostamento (2 submeshes), trecho isolado destrutível, paredes de borda, calçada com meio-fio, lajes de quarteirão, chão, caixas |
| `RoadArt.cs` | texturas geradas por código: asfalto com faixas, calçada, chão de cidade |
| `TrackRuns.cs` | as duas maneiras de acompanhar o traçado: trechos quase retos (`Split`) e fita colada na borda (`Walk`); mais a distância de um retângulo até a pista |
| `CityKit.cs` | muro de rua, quarteirões em grade e fundo de horizonte (kit modular de 5 m) |
| `IndustryKit.cs` | fileiras de peças inteiras medidas, pátios em grade e borda de cais (porto e zona industrial) |
| `MapAssets.cs` | resolve prefab por caminho com fallback por nome; cria materiais e salva malhas |
| `MapBuilder.cs` | orquestra a cena inteira |
| `GasolineProjectSetup.cs` | layers + assets de configuração + registro no catálogo |
| `GasolineMapMenu.cs` | itens de menu (e `GenerateAllBatch` para linha de comando) |
| `Blueprints/Blueprint*.cs` | os três mapas |

### O que o `MapBuilder` monta
Cena nova → luz/ambiente/névoa → chão → amostragem do traçado → asfalto + paredes
(pulando os vãos destrutíveis) → `TrackDefinition` com os nós → desvios (pista
própria, nós, checkpoints de rota e portão) → checkpoints + pórtico de largada →
grid → boost pads → sistemas (`RaceDirector`, `RaceSpawner`, `MapStateMachine`,
Main Camera com `CinemachineBrain` por reflexão + `CameraShaker`) → UI (HUD em TMP +
joystick e `InputManager` reaproveitados dos prefabs do projeto + `EventSystem`) →
decoração → `dressSet` → `buildEvents` → salva a cena e registra no Build Settings.

### Como o cenário é montado — `CityKit.cs`

O ponto que não é óbvio: **o PolygonCity é um kit modular de grade de 5 m**, não um
catálogo de prédios prontos. `SM_Bld_Apartment_01` tem 5 × 3 × 5 metros — é *um
andar*, com a fachada no **+Z local** e o pivô no canto da célula. Espalhar essas
peças soltas ao longo da pista, cada uma girada para encarar a curva, dá caixas de
3 m de altura perdidas num plano cinza. Foi exatamente o que a primeira versão do
Centro fazia, e por isso o mapa parecia vazio e sem lógica visual.

O kit usado como kit tem três camadas:

| Camada | O que é | Spec no blueprint |
|---|---|---|
| **Muro de rua** | fileira contínua colada na pista: térreo (3 m) + blocos de 9 m + telhado, empilhados | `StreetWallSpec` |
| **Quarteirões** | grade alinhada aos eixos do mundo atrás do muro, com prédios inteiros, praças e lotes vazios | `CityDistrictSpec` |
| **Horizonte** | `SM_Env_Skyline_01` escalado + anel de nuvens | `SkylineSpec` |

Duas regras fazem a diferença entre "cidade" e "colar de caixas":

- **Uma rotação por trecho.** `SplitRuns` quebra a volta onde a curva acumula mais
  que `maxTurnPerRun` graus. Todos os prédios de um trecho compartilham a rotação da
  corda daquele trecho — é isso que alinha as fachadas. Numa curva a corda passa por
  dentro do arco, então a fileira inteira é empurrada para fora até o nó mais crítico
  ficar livre da pista.
- **Nada nasce em cima do asfalto.** `MapBuildContext.roadPolylines` guarda o traçado
  principal **e os desvios**; muro e quarteirões consultam a distância antes de
  construir. Por isso a rota alternativa do viaduto continua limpa mesmo só abrindo
  na volta 2.

Prédios inteiros (escritórios de pedra, estações) entram no muro via `PlaceFacade`,
que mede o prefab **sem rotação**, encosta a frente na linha de fachada e apoia a
base na laje — cada prefab Synty tem profundidade e pivô diferentes, então centrar
pelo ponto jogaria metade do prédio na rua.

### Porto e zona industrial — `IndustryKit.cs`

O PolygonStreetRacer **não é modular como o PolygonCity**: contêiner, galpão, silo e
cerca são peças inteiras, de tamanhos irregulares (uma pilha de contêiner vai de 6 a
30 m) e com pivôs em lugares diferentes. Não dá para empilhar em grade de 5 m, e
chutar tamanho abre fenda. Então o kit **mede cada prefab no asset** antes de
posicionar (`IndustryKit.Measure`, com cache) e encaixa uma peça na outra pela caixa
medida.

| Camada | O que é | Spec no blueprint |
|---|---|---|
| **Fileiras** | peças inteiras ao longo da pista, encostadas: contêiner, galpão, cerca, guarda-corpo, mastro de 30 m | `PropRowSpec` |
| **Pátios** | grade de lotes com laje de concreto, cada lote preenchido com fileiras internas alinhadas | `YardSpec` |
| **Cais** | a terra termina numa parede de concreto e depois é água | `QuaySpec` |

#### A escolha que importa: trecho ou fita

`PropRowSpec.follow` decide como a fileira acompanha a pista, e escolher errado é o
que transforma cenário em entulho:

- **`Runs`** — trechos quase retos, UMA rotação por trecho. Para coisa grande e
  quadrada: contêiner e galpão têm que estar alinhados com a vizinha, não com a
  tangente da curva. Mesma correção para fora do muro de rua, para a corda não
  invadir o asfalto na curva.
- **`Ribbon`** — fita percorrida metro a metro, cada peça na tangente local. Para
  coisa fina e comprida: guarda-corpo, cerca e borda de concreto têm que colar na
  curva, e um grau de erro por painel de 10 m não aparece.

As duas saem do mesmo arquivo, `TrackRuns.cs`, que também serve o `CityKit`.

#### Detalhes que custaram uma iteração

- **Sortear às cegas deixa a fileira rala.** Uma pilha de contêiner tem 30 m; num
  trecho de 26 m o primeiro sorteio ruim encerrava o trecho inteiro. `PickFitting`
  tenta de novo e, no fim, oferece a peça mais curta do conjunto.
- **Teto de peças por lote.** Sem `maxPiecesPerLot`, um silo de 4,5 m enchia um lote
  de 56 m com cinquenta cópias.
- **Lote distante não é preenchido**, recebe um agrupamento curto no meio. De longe
  o que vale é a silhueta, não a quantidade.
- **Laje só em lote cheio e perto.** Lajear lote vazio desenhava um tabuleiro de
  quadrados claros na planície inteira, visível de qualquer altura.
- **`groundY` em −0,3 m** nos dois mapas, perto da cota da pista. Com o chão meio
  metro abaixo, tudo que fica além do apron flutuava.

#### O chão pode terminar de propósito

`MapBlueprint.groundSizeXZ` faz o plano de chão ser retangular em vez de quadrado. É
o que permite a terra da Doca Sul acabar em `z = −210` e dali para o sul ser água —
um quadrado gigante centrado na origem cobria o mar inteiro, e era por isso que o
mapa do porto não tinha água visível. A parede do cais cresce para o lado da terra
(`QuaySpec.landDirection`) justamente para tapar a borda do plano.

### Texturas da pista — `RoadArt.cs`

O asfalto, a calçada e o chão da cidade são texturas geradas em código, com semente
fixa. O asfalto sai com faixas de bordo, divisórias tracejadas e eixo amarelo duplo,
alinhados ao UV que o `MeshKit` já produz (`u` = 0..1 na largura, `v` = distância / 12 m).

> **Não use `Assets/Materials/Asphalt.mat` na pista.** Ele é um placeholder do demo
> antigo: aponta para a textura xadrez embutida da Unity com tiling 30×30. Em um
> plano pequeno passa despercebido; numa fita de 1272 m vira um tabuleiro roxo. O
> `MapBuilder` deixou de preferir esse material de propósito.

### Criar um mapa novo

```csharp
// Assets/Editor/MapGen/Blueprints/BlueprintMeuMapa.cs
public static MapBlueprint Create()
{
    MapBlueprint bp = new MapBlueprint();
    bp.trackId = "meumapa";
    bp.sceneName = "GS_Map_04_MeuMapa";
    bp.controlPoints = new Vector3[] { /* 8 a 16 pontos, loop fechado */ };
    bp.roadWidth = 20f;
    bp.laps = 3;
    bp.buildEvents = ctx => { /* fases e ações */ };
    return bp;
}
```

Depois acrescente uma linha em `GasolineMapMenu.AllBlueprints()`.

Regenerar um mapa **sobrescreve a cena inteira** — é de propósito, para o blueprint
continuar sendo a fonte da verdade. Ajustes finos feitos à mão devem virar dados no
blueprint (ou um mapa feito à mão, fora do gerador).

### Linha de comando

```
Unity.exe -batchmode -quit -projectPath . -executeMethod Gasoline.EditorTools.GasolineMapMenu.GenerateAllBatch
```

---

## 11. Prefab do Colosso

Não existe modelo de criatura gigante no projeto, então o gerador usa um
**placeholder**: `Character_Male_Hoodie_01` escalado 28x (lê bem em silhueta no
estilo low-poly). Está na cena como
`EVENTS > COLOSSO (placeholder - troque o modelo aqui)`, desativado até o evento.

Para trocar: substitua esse objeto (ou preencha `giantPrefab` no
`Action_ColossusRampage`) por qualquer modelo — King Kong, um mech, um guindaste
ambulante. Nada no código muda.

---

## 12. Validação feita

- Ambos os assemblies compilam com o Roslyn do Unity 6000.3.10f1 — zero erros, zero
  avisos nos scripts novos.
- As três cenas foram geradas pelo próprio Unity em batch mode: 182 / 243 / 191 nós
  e 1272 / 1582 / 1527 m por volta.
- Conteúdo conferido na cena do Centro: 11 pedaços destrutíveis do viaduto, 15
  checkpoints (12 principais + 3 do desvio), 8 posições de grid, todas as ações do
  evento, o desvio com portão, a zona de respawn e o placeholder do Colosso.
- Todos os GUIDs referenciados pelas três cenas resolvem para assets do projeto ou
  dos pacotes (nenhum script faltando).

### Conferência visual

O cenário foi revisado **olhando**, não no escuro: um script de editor roda em batch
mode, abre a cena, posiciona uma câmera na altura do piloto em 8 pontos da volta mais
3 aéreas, e salva PNGs via `RenderTexture`. Foi assim que apareceram o asfalto xadrez
e as peças modulares de 3 m — e assim que a densidade dos quarteirões foi calibrada.

Além das aberturas de piloto e das aéreas, o script tira **vistas laterais** da
beira da pista — é nelas que se vê se a fileira está alinhada ou se tem peça torta.

Estado das três cenas depois da revisão:

| Mapa | Renderers | Cenário construído |
|---|---|---|
| Circuito Centro | 2.555 | 754 peças de muro de rua em 18 trechos, 164 quarteirões |
| Doca Sul | 3.089 | 2.600 m de cais, 380 peças de borda, 47 mastros, 104 peças de contêiner e galpão em fileira, 121 lotes com 894 peças |
| Rodovia Industrial | 4.443 | 360 peças de guarda-corpo, 197 de cerca, 23 mastros, 18 outdoors, 159 lotes com 1.124 peças |

Uma varredura de materiais nas três cenas não achou nenhum shader quebrado, e todos
os GUIDs referenciados resolvem (fora os dois de recurso embutido da Unity, que o
motor resolve em tempo de execução).

> **O rosa/magenta da Rodovia Industrial foi embora.** Não era material quebrado: as
> barreiras `SM_Prop_Barrier_Futuristic_*` e `Barrier_Cone_Futuristic_*` do pack são
> neon magenta emissivo, e marcavam o salto. Num deserto industrial de meio-dia elas
> saltavam da cena inteira, então o salto passou a ser marcado com concreto listrado
> e seta. Se o rosa voltar, procure por `Futuristic` no blueprint.

### Medição em Play Mode

As três cenas **rodaram em Play Mode** (batch mode com Game View, `DisableDomainReload`),
120 quadros medidos em cada uma depois de descartar o aquecimento. **Zero erro de código
de jogo** nas três. O único erro capturado é do indexador do Quick Search da própria
Unity (`SearchDatabase.GetDefaultSearchDatabase`), que não tem nada a ver com o jogo.

| | Centro | Doca Sul | Rodovia |
|---|---|---|---|
| renderers | 2.555 | 3.089 | 4.443 |
| triângulos na cena | 4.440.592 | 1.946.582 | 3.210.142 |
| materiais | 15 | 23 | 25 |
| colliders (malha / convexos) | 4.057 / 4.045 | 2.552 / 1.912 | 2.455 / 1.905 |
| abrir a cena | 621 ms | 443 ms | 452 ms |
| entrar em Play | 1.027 ms | 598 ms | 672 ms |
| quadro (mediana) | 3,01 ms | 3,59 ms | 4,06 ms |
| quadro (p95) | 4,05 ms | 4,44 ms | 4,98 ms |
| render da câmera | 2,13 ms | 2,66 ms | 3,21 ms |
| memória alocada | 573 MB | 476 MB | 548 MB |

Esses tempos são de **desktop**. Servem para comparar as três cenas entre si, não para
prever celular. O que atravessa para o celular é a contagem, e ela foi medida à parte:
um censo de frustum em 8 pontos de vista do piloto, em edit mode (em Play Mode o
batching estático troca a malha e a conta perde sentido).

| de um ponto de vista do piloto | Centro | Doca Sul | Rodovia |
|---|---|---|---|
| renderers visíveis | 646 | 833 | 1.053 |
| submeshes visíveis (teto de draw call) | 638 | 1.256 | 1.304 |
| materiais visíveis (piso de SetPass) | 11 | 18 | 22 |
| triângulos visíveis | 1.129.671 | 520.323 | 780.093 |
| pior ponto de vista | 871 sub / 1,43 M tri | 2.044 sub / 738 k tri | 1.536 sub / 812 k tri |

A largada funciona: os 5 carros de IA andam 245–331 m em 8 s nas três cenas. O carro do
jogador fica parado porque **em batch mode não há input**, não porque esteja preso —
ele está na altura certa (y ≈ 1,0) e sobre o asfalto.

### O que a medição deixou na mesa

Três alavancas, nenhuma delas aplicada ainda:

1. **Todo renderer lança sombra** — 100 % nas três cenas, com uma luz direcional com
   sombra. Na Doca Sul 1.193 props menores que 3 m (cone, caixote, pneu, placa) somam
   509.956 triângulos de sombra que ninguém vê; na Rodovia, 1.899 props e 414.186
   triângulos. `ShadowCastingMode.Off` em peça pequena é de graça.
2. **A flag de Batching Static está só na raiz do prefab.** Aplicada na árvore inteira,
   entrariam no batch 1.001 renderers a mais na Doca Sul e 2.090 na Rodovia (154 no
   Centro). No Centro há ainda 1.307 renderers sem nenhum ancestral estático — são as
   peças de muro de rua, que o `CityKit.PlaceTower` coloca sem marcar.
3. **4.045 colliders convexos de malha no cenário do Centro.** Prédio é caixa; collider
   de caixa custa menos que malha convexa e o carro não sente diferença.

### O que ainda não foi testado

**Ajuste fino pede jogar com as mãos:**

- dificuldade e agressividade da IA → `Assets/Generated/Config/AI_*.asset`
- voltas, tamanho do grid, regras de respawn → `RaceConfig_Default.asset`
- tempo de volta, raio das curvas, altura do salto → pontos de controle nos blueprints
- força do colapso, velocidade do Colosso, timing dos eventos → componentes em
  `EVENTS` nas cenas, ou os blueprints se você for regerar

**Nenhuma das três rodou em celular.** Se precisar aliviar antes disso, as três
alavancas acima vêm primeiro; depois delas, os parâmetros que mais rendem são
`YardSpec.emptyLotChance`, `maxPiecesPerLot` e o `spacing` do `Scrub`.

**O `DecorSpec` continua existindo, e deve.** Ele é o espalhamento solto: miudeza de
doca, mato, placa, torcida. O que saiu dele foi o que precisa de alinhamento —
prédio, contêiner, galpão, guarda-corpo — e virou `StreetWallSpec`, `PropRowSpec` ou
`YardSpec`. Essa é a linha: **se a peça tem que estar alinhada com a vizinha, não é
decoração.**

---

## Fluxo no celular (menu até a volta ao menu)

`Menu` → `Garage` → `StageSelect` → pista → resultado → de novo, outra fase ou menu.

- **Peças:** `Assets/Editor/MobileFlow/MobileFlowSetup.cs` monta a tela de fase, a pausa e os botões de
  resultado. O gerador de mapas chama `InstallRaceMenus` sozinho; numa cena já pronta, use
  **Gasoline > Fluxo mobile > Instalar pausa e resultado no mapa aberto**.
- **Liberar mais uma fase:** abra `StageSelect`, acrescente o id da pista em `Track Ids` do objeto `UI`,
  preencha `preview` no `TrackCatalog` e ligue a cena nas Build Settings. As setas aparecem com 2 fases ou mais.
  Recriar a tela pelo menu volta a lista para só `neontouge`.
- **Build:** só Menu, Garage, StageSelect e Neon Touge estão ligadas; as outras cenas continuam na lista, desligadas.
- **Toque:** a diagonal do joystick vale 1 em cada eixo, como W+D no teclado. O joystick cobre a tela inteira,
  então todo botão da corrida precisa vir depois dele no Canvas.
- **Teste sem aparelho:** `TouchProbe.Tap("caminho/do/botão")` toca no que estiver por cima naquele ponto.

---

## Opções de direção

- **Onde:** botão OPÇÕES no menu e na pausa. Um prefab só (`Prefabs/UI Structure/SettingsPanel.prefab`), montado por
  `MobileFlowSetup.BuildSettingsPanel`. Para refazer tudo: **Gasoline > Fluxo mobile > Recriar as opções e instalar no menu e nas fases**.
- **Dados:** `Gameplay/GameSettings.cs` (`PlayerPrefs` `gasoline.autoThrottle`, `gasoline.steering`, `gasoline.jump`, `gasoline.jumpPush` e `gasoline.motionBlur`). Valem na hora.
  Padrão: automática, sensibilidade 3, altura e impulso do pulo no NORMAL.
- **Regras:** `Gameplay/DriveInput.cs`, usado só pelo `LocalPlayerInputProvider`. A IA e as cenas antigas não mudam.
- **Aceleração automática:** toque em DRIFT virando derrapa; segurar mais de 0,35 s freia e, parado, dá ré. No teclado, Espaço faz o mesmo e S freia.
- **Sensibilidade 1 a 4:** volante proporcional (130 unidades do Canvas até o fim, `steerRange`), com curva e velocidade de resposta que
  ficam mais suaves de 10 a 45 m/s. Devagar e em drift a resposta é direta. **5** é a resposta original (8 direções, volante cheio).
- **Medido a 160 km/h, dedo a 60 unidades por 0,4 s:** sensibilidade 5 vira 35° e entra em drift; 3 vira 8°; 1 vira 4°.
- **Teste em Play:** `DriveOptionsProbe.Run(pasta)`, com a corrida carregada (~30 s).

### Motion blur da câmera

- Opção MOTION BLUR (LIGADO/DESLIGADO) no mesmo painel: `GameSettings.MotionBlur`, `PlayerPrefs` `gasoline.motionBlur`, padrão ligado.
- `FX/CameraBlur.cs` + `Art/FX/Shaders/Resources/CameraBlur.shader`: efeito do PPv2 numa passada, 5 amostras no Médio e 9 no Alto, sem
  textura de profundidade nem de movimento. A distância vem de um corredor imaginário (chão, paredes, teto).
- O carro do jogador e a pista à frente ficam nítidos; o borrão cresce para as bordas. Não depende do FPS e zera em corte de câmera.
- Quem liga é o `PostFXQuality`, numa cópia do perfil (nada nas cenas). Desligado na qualidade Baixa e com "reduzir movimento".
- **Ajustar:** `shutter` (força) e `maxLength` (tamanho máximo) em `CameraBlur.cs`.
- **Teste sem abrir a janela da Unity:** `BlurProbe.Batch` (comando no topo do arquivo) grava fotos com e sem, e a tela de opções.

### Qualidade, resolução e contador de quadros

- Opção QUALIDADE (AUTO, BAIXA, MÉDIA, ALTA) e botão VER QUADROS no mesmo painel. `GameSettings.Quality` e `ShowFps`, `PlayerPrefs`
  `gasoline.quality`, `gasoline.qualityStep` e `gasoline.showFps`. Padrão: AUTO, contador desligado. Quem aplica é o `FX/GraphicsTuner.cs`.
- **Baixa:** perfil Low, até 720 linhas. **Média:** Medium, até 1080. **Alta:** Very High (sombras), tela cheia. A resolução só muda em celular.
- **AUTO:** aparelho com menos de 3,5 GB ou até 4 núcleos começa na Baixa, os outros na Média. Mede a corrida (20 s ou mais) e, abaixo de
  50 quadros, desce um degrau (dois abaixo de 35) quando a próxima cena abre. Nunca sobe sozinha: tocar em AUTO de novo recomeça.
- **Teste:** `QualityProbe.Batch` toca nos botões, confere o perfil e fotografa o painel.

### Occlusion culling e blocos do cenário

- `OcclusionTool.Batch` (comando no topo do arquivo) divide os blocos grandes do cenário em quadrados de 45 m e calcula o occlusion.
  Sem dividir, o ganho é pequeno: um bloco de 130 m quase sempre tem alguma ponta à vista.
- Só tampa a visão o que é opaco, parado e não pertence a nenhum script. Peça de evento, andar que some e transparente nunca tampam.
- **Gerar o mapa de novo apaga os dois:** rodar a ferramenta outra vez na cena e conferir com `OcclusionProbe.Batch`, que corre a fase e
  compara o mesmo quadro com e sem occlusion.
- Os pedaços ficam em `Generated/Blocos/<cena>`, os dados em `Scenes/<cena>/OcclusionCullingData.asset`.

### Ícone do app

- `ArtSource/Icone/icone.py` (Blender) gera parede e carro; `monta.ps1` junta e faz a folha de conferência. Copiar os PNGs para
  `Assets/Textures/Icone` e rodar **Gasoline > Fluxo mobile > Aplicar o ícone do app**.

---

## Visual noturno e efeitos cartoon

- **Carro:** `CarLook` troca o material por `Gasoline/ToonCar` só na corrida (a garagem não muda), recebe a luz da rua,
  põe sombra e brilho no asfalto e dá uma cor a cada rival. `CarLightTrails` faz o rastro das lanternas.
  `CarToonFeel` cuida da lataria de borracha, dos balões, das estrelas e da fuligem.
- **Cidade:** `CITY GLOW` na cena guarda os halos das placas e a luz assada a cada 4 m de pista. Mapa sem esse
  objeto é tratado como dia: sem farol, sem brilho embaixo do carro.
- **Refazer:** `Gasoline > FX > Aplicar visual cartoon` (materiais, efeitos e prefabs dos carros) e
  `Gasoline > FX > Acender letreiros` (com o Neon Touge aberto; o gerador do mapa já chama sozinho).
- **Ajustar no olho:** força do halo e do rastro das luzes no material `Assets/Materials/FX/NeonGlow`; comprimento em
  `CityGlow.shutter`; brilho do carro em `ToonCar`; tamanho dos efeitos em `NightLookSetup.cs`.
- **Textos dos balões:** `ArtSource/comic.ps1` gera `FX_ComicWords.png` (CABUM, POU, CRÁS, TUM).
- "Reduzir movimento" encurta os rastros e segura a borracha.

### Luz da noite: HDR, ACES, bloom e fachos

- `PostFXQuality.hdr` ligado (só no Neon Touge) usa os perfis `Race_Night_Mobile` / `Race_Night_High`: câmera HDR em
  R11G11B10, ACES e bloom. Mapas de dia seguem com `Race_Mobile` / `Race_High`, sem HDR. Qualidade baixa: tudo desligado.
- O neon passa de 1 por `PostFXQuality.emissive` (global `_GasEmissive`, lido por `NeonCity` e `ToonCar`): é isso que o
  bloom pega. Força do bloom e exposição: `NightProfile` em `GasolineFXSetup.cs` (o gerador regrava os perfis).
- Os fachos são cartões na mesma malha dos halos (tipo 2 do shader `NeonGlow`), sem draw call a mais. Força: `_Shaft`
  no material `NeonGlow`.
- Com HDR, qualquer NaN de shader vira um borrão branco na tela: `saturate` antes de `sqrt`/`pow`.
- Mapa noturno novo: chamar `GasolineFXSetup.UseNightLook(postFXQuality)`.

## Reset de quem trava

- `RaceDirector.ResetToTrack(p)` é a entrada única: automático, botão, tecla R e `RespawnZone`. `TrackReset` escolhe o lugar, nunca à
  frente, e deixa o carro fantasma (pisca e atravessa os outros) por 1,6 s.
- **Jogador (`RoadAssist`):** volta ao andar menos de 2 m em 0,6 s, ou 0,8 s com o bico contra a pista (mais de 107°) sem estar avançando.
  Só conta acelerando: freio e ré não. Opção VOLTAR À PISTA SOZINHO: 0,6, 1 ou 2 s (`gasoline.autoReset`).
- **Onde o jogador volta:** meio da pista, virado para ela, com 36 m de reta livre, rolando a 80 km/h (rival: 50 km/h, pode ser fora do meio).
- **`RaceParticipant.PlaceAt` gira a esfera junto com a carroceria.** Sem isso a dobradiça torcia o carro e ele renascia virado.
- **De bico no muro com o volante virado** o `RoadAssist` descola o carro e gira. **Beirada:** o acostamento segura o que passa de 80 km/h; opção
  FREIO NA BEIRADA (`gasoline.edgeSlow`): 180 km/h viram uns 158 (NORMAL) ou 132 (FORTE) em 0,7 s. Só o jogador.
- Bot travado: raio de 22 m sem avançar 12 m no traçado por `stuckSeconds` (4 s), para pegar quem fica indo e voltando contra o muro.
- **Teste:** `ResetProbe.Batch` (comando no topo do arquivo), nos cinco mapas.
- Bot que trava três vezes seguidas volta alguns nós à frente, para passar do obstáculo.
- `ResetCarButton` fica embaixo da pausa e mostra "PRESO?" quando o carro está quase parado. Vem com
  `MobileFlowSetup.InstallRaceMenus`; mapas antigos sem esse menu só têm o reset automático.

## Neon Kaiju (mapa 6)

- **Refazer a cena:** `Gasoline > Mapas > Gerar só o Mapa 6 - Neon Kaiju` (ou `BlueprintKaiju.Generate()`). Edição à mão na
  cena se perde. Fontes em `ArtSource/TokyoKaiju`: `track.py` (traçado e folgas), `kit.py` (peças no Blender), `kaiju.py` (o Kaiju), `atlas.ps1`.
- **Código:** `Assets/Editor/MapGen/Kaiju` (gerador) e `Assets/Scripts/Race/Kaiju` (corrida). `KaijuDresser` herda do
  `TokyoDresser`, mas os materiais, o reflexo e a água são próprios (`Assets/Art/TokyoKaiju`): o Neon Touge não muda.
- **Modelo do Kaiju:** segue o conceito do Ian (`ArtSource/TokyoKaiju/conceito`). `kaiju.py` gera `Kaiju.fbx` e a textura
  `KJ_KaijuSkin.png` (alfa = brilho dos cristais); `gera.sh` roda tudo, faz as prévias e copia para `Assets`. Depois, gerar a cena
  de novo. É uma malha só com 17 ossos, montada pelo `KaijuModel` (as juntas de lá têm de bater com `kaiju_joints.txt`) e desenhada
  pelo shader `Gasoline/KaijuToon`. Os braços são superfícies separadas, encaixadas no ombro, para não esticar a pele do tronco.
- **Kaiju:** `KaijuShow` guarda tempos e pontos; `KaijuRig` faz as poses. Ele não tem colisor. O golpe dispara as ações da
  lista `smashActions` (queda da ponte, explosão, som). Gatilhos sempre pelo líder.
- **Atalho do telhado:** `RoofJump` calcula a parábola até o ponto `Landing`; `flightSeconds` muda o tempo de voo.
  A abertura no muro vem de `MapBlueprint.wallGaps`.
- **Faixa do raio:** `EnergyStrip.gainPerSecond` é quanto o medidor enche por segundo em cima dela.

## Mapas de proposta (7 Avalanche, 8 Ferro-Velho, 9 Cozinha)

Nasceram simples, para comparar ideias de jogo. Avalanche e Cozinha já têm o visual completo; o Ferro-Velho segue sem arte final.

- **Refazer as cenas:** `Gasoline > Mapas > Propostas`. Edição à mão na cena se perde. O traçado nasce em
  `ArtSource/NovosMapas/tracks.py`, que confere raio, folga e tempo e escreve `ProposalTrackData.cs` em `out/` (copiar para
  `Assets/Editor/MapGen/Proposals`, onde ficam os três blueprints).
- **Pista sem voltas:** `MapBlueprint.pointToPoint` com `startMeters` e `finishMeters`. O `TrackDefinition` para de dar a volta
  nos índices, a chegada é um segundo checkpoint `isStartLine` e o HUD mostra "DESCIDA x%".
- **Rota sempre aberta:** `DetourSpec.alternate` / `TrackBranch.alternate`. Quem está nela conta posição (interpolada entre
  a entrada e a saída) e não é "fora da pista". `RouteChooser` sorteia quais bots entram. Tirar os checkpoints do trecho
  paralelo com `checkpointSkips`, senão o atalho não fecha a volta.
- **Voltas do mapa:** `TrackDefinition.raceLaps` vale quando a corrida não vem do menu.
- **Ajustes:** `Snowball` (velocidades e distâncias), `JunkMagnet` (raio, velocidade que ele pega, volta turbinada),
  `NitroPuddle`, em `Assets/Scripts/Race/Proposals`. `CarGrab` segura e solta um carro com segurança.
- Colisor de cenário em cima de um desvio vai em `ctx.trackRoot`: o que está em `decorRoot` é apagado de lá.

### Visual completo (Avalanche e Cozinha)

- **Peças e texturas:** `ArtSource/Cozinha` e `ArtSource/Avalanche` (`kit.py`, `textures.py`), com `ArtSource/Comum/kitlib.py` e
  `raster.py`. Rodar no Blender em linha de comando: `blender -b --factory-startup --python kit.py -- saida.fbx saida.blend -` e copiar o FBX
  para `Assets/Art/Cozinha` ou `Assets/Art/Avalanche`. Cor vem do vértice; não há textura por peça.
- **Montagem:** `Assets/Editor/MapGen/Toy` (`KitchenDresser`, `AvalancheDresser`). `ToyBatcher` junta tudo em malhas por célula e
  `ToyBake` grava sol e sombra nelas. O blueprint fica só com colisão, rotas e regras.
- **O que se mexe** (gato, torradas, esquiadores, teleférico) fica em `eventsRoot`: o que está em `decorRoot` vira Batching Static e para.
- **Alcance da câmera na Avalanche:** `AvalancheLife.viewDistance` (560 m), aplicado na câmera do carro ao começar.
- **Peso medido no Editor, qualidade Medium (a do Android):** Avalanche até 128 draw calls e 317 mil triângulos; Cozinha até 139 e 267 mil.
- **Mola da câmera (`CameraMoments`):** integrada em passos de 0,02 s. Num passo só ela divergia abaixo de ~12 fps e a câmera saía do mapa.

## Abertura do mapa

- **O que é:** dois cortes do mapa e um terceiro no carro (5,6 s) antes da contagem. Um toque pula. Quem já largou naquele mapa
  vê só o corte do carro (`PlayerPrefs` `gasoline.introSeen.<trackId>`; apagar a chave mostra a completa de novo).
- **Arquivos:** `Race/UI/MapIntro.cs` (roda os cortes) e `Race/Core/MapIntroShots.cs` (os dados). `RaceDirector.HoldIntro` segura a contagem.
- **Ajustes:** `Assets/Generated/Config/MapIntros.asset` (posição, alvo, tempo, legenda de cada corte; as legendas não aparecem mais na tela). Mapa sem cortes escritos usa cortes
  automáticos tirados do traçado.
- **Instalar em um mapa:** abrir a cena e usar `Gasoline > Fluxo mobile > Instalar abertura e botão de pulo no mapa aberto`.
  Hoje está nos cinco mapas da escolha de fase.

## Moedas e compras

- **Prêmio:** só quem termina a corrida ganha, uma vez por corrida, pela colocação: 500, 350, 250, 180, 130 e 100. `RaceDirector.BuildResults`.
- **Preços e prêmios:** `Assets/Resources/Economia.asset` (`Race/Core/EconomyConfig.cs`). Preço 0 = já vem liberado. `EconomySetup.Build` só
  acrescenta itens novos, nunca troca um preço editado à mão.
- **Salvo no aparelho:** `PlayerDatabase`, em `PlayerPrefs` `gasoline.player` (moedas, comprados e em uso). Apagar a chave zera o jogador.
- **Onde compra:** carros na OFICINA (dá para olhar antes de comprar), peças no VENDEDOR.
- **Frases de evento:** saíram da tela. O sinal `TrackEventFired` continua existindo porque a jogabilidade usa. Ficaram o aviso de volta e os de explosão.

## Pulo e turbo no ar

- **Largada:** o medidor começa vazio para todos (`startMeter` 0 no `BoostCombat.asset`): nem pulo nem boost antes de carregar na pista.
- **Regras:** 4,2 m de altura e 1,05 s no ar no NORMAL (BAIXO 76%, ALTO 135%), gasta 12% do medidor, espera de 1,5 s, sem direção no ar.
  Botão PULO ou tecla E. Muro alto continua segurando o carro. Os rivais não pulam.
- **Impulso para a frente:** SEM, NORMAL (+9 m/s) ou FORTE (+16 m/s), nas opções. Só o jogador.
- **Por cima do rival:** com um rival a até 9 m à frente, os dois carros param de colidir durante o pulo (o para-choque enganchava e
  matava o pulo) e, com impulso, o carro ganha a velocidade que falta para passar. Cair no teto de um rival quica e sai pela frente.
- **Turbo no ar:** `CarBoost.AirThrust` empurra para onde o carro aponta, também em rampas, até o mesmo teto do chão, e a descida fica
  mais lenta (`airFall`). Só o jogador. Com `RoofJump`, ímã ou neve no comando do carro ele não age.
- **Fumaça:** `FX/CarJumpFX.cs`, um anel no chão e um jato embaixo do carro (o jato some na qualidade Low). Montagem: `Editor/FX/JumpSmokeSetup.cs`.
- **Arquivos:** `Race/Combat/CarJump.cs`; os números ficam em `Assets/Generated/Config/BoostCombat.asset` (`jump...`, `roofBounce`, `air...`).
- **Ímã, bola de neve, torradeira, explosão e reset** têm prioridade e encerram o pulo. O ataque de boost erra quem está mais de 0,9 m acima.
- **Medido (`AirProbe`, Neon Touge):** passou por cima do rival parado e andando, a 72 a 144 km/h, com o pulo dado de 4,5 a 34 m antes, nas três
  alturas, com e sem impulso. Pulo de 90 km/h com turbo sai a 209 km/h no pouso; sem turbo nem impulso, a 100 km/h.
- **Testes em Play:** `AirProbe.Run` (pulo sobre rival e turbo no ar), `IntroJumpProbe` (`Intro`, `Jumps`, `Interrupt`) e `IntroTouchProbe`, em `Assets/Editor/MobileFlow`.
- **Falta testar:** pessoa jogando, celular, e regenerar os mapas do zero.

## Carros, peças e status

Ver [CARROS_E_PECAS.md](CARROS_E_PECAS.md): dez carros no mesmo prefab, peças compatíveis com todos, status e como refazer.

## Torneio

- **Regras:** `Economia.asset` guarda o número de corridas (4), os pontos por colocação (10/7/5/3/2/1) e o bônus final (1.500/700/300 moedas).
  Empate: vale quem chegou na frente na última corrida.
- **Pistas:** sorteadas, sem repetir, entre as que a escolha de fase mostra. Mapa novo na lista entra sozinho no sorteio.
- **Estado:** `Race/Core/Tournament.cs`, salvo em `PlayerPrefs` `gasoline.tournament` depois de cada corrida. `Tournament.Racing` diz se a
  corrida da cena vale pontos; uma corrida avulsa no meio do torneio não vale. Sair no meio de uma corrida não a pontua: ela recomeça.
- **Telas:** `TournamentPanel` na escolha de fase (menu *Gasoline > Fluxo mobile > Instalar o torneio na escolha de fase*). O resultado e a pausa
  de cada mapa se adaptam por código no `RaceHUD` e no `RacePauseMenu`, então mapa novo não precisa de nada.
- **Teste:** `TournamentProbe`, numa cópia do projeto com outro `productName` (ele apaga o progresso salvo).

## Ranking online

- **Servidor:** projeto Supabase `jogo-de-perguntas`, schema próprio `gasoline`; o SQL é `Backend/ranking.sql`. Foi aplicado direto, sem
  migration, para não entrar no histórico do outro jogo. O jogo só alcança as funções `public.gasoline_submit`, `gasoline_board` e `gasoline_rename`.
- **Pista nova, ou número de voltas mudado:** acrescentar ou corrigir a linha em `gasoline.tracks`. Sem ela o servidor recusa e a placa não aparece.
  Se o traçado mudar, os tempos antigos não valem mais: apagar os `gasoline.records` daquela pista.
- **Cliente:** `Race/Core/OnlineRanking.cs`. O recorde é salvo antes no aparelho (`gasoline.ranking`) e enviado depois se não houver internet.
  Jogador = id anônimo + segredo criado no aparelho; reinstalar o jogo cria outro jogador.
- **Tela:** `RankingView`, prefab `Resources/Ranking` criado na hora (menu *Gasoline > Fluxo mobile > Recriar o ranking*).
- **Trapaça:** o servidor barra só tempo impossível para o tamanho da pista. O tempo ainda vem do aparelho.
- **Teste:** `RankingProbe`, numa cópia com outro `productName`; apagar o jogador de teste no fim.

## Movimento das telas

- **Motor:** `Scripts/UI/UIMotion.cs` (sem biblioteca). As animações somam um deslocamento ou uma escala ao lugar que a tela montou, no tempo real
  (funcionam na pausa). `Enter`, `Pop`, `Punch`, `Shake`, `Hop` (objeto 3D), `Count`, `OpenPanel`/`ClosePanel`; `Finish(raiz)` leva tudo ao fim.
- **Botões:** `ButtonFeel` entra sozinho em todo botão ao abrir a cena: afunda no toque e balança quando está bloqueado.
- **Troca de tela:** `SceneLoader` escurece em 0,28 s e clareia em 0,4 s, cobrindo qualquer proporção. `Blink` faz o mesmo dentro da cena
  (Oficina para Vendedor). O preto da abertura do menu é o `Overlay`, esticado na tela.
- **Seleção:** moldura dourada e vizinhos apagados em `CarrouselItem`; barra dourada (`marker`) em `ObjectProfileController`.
- **Resultado:** `ResultsReveal`, criado pelo `RaceHUD`: do último ao primeiro, título, moedas. Os botões valem desde o começo e um toque
  mostra o resto na hora. Papel picado para o 1º; a placa entorta para o último.
- **HUD:** o `RaceHUD` troca a letra padrão pela do menu ao abrir a corrida (`Resources/HudText.mat`, com contorno).
- **Refazer nas cenas:** menu *Gasoline > Fluxo mobile > Aplicar os ajustes de animação nas telas* (`MobileFlowSetup.PatchMotion`).
- **Teste:** `UIMotionProbe`, numa cópia com outro `productName`; mede a cobertura do preto e filma as telas (`-only menu,garagem,fase,corrida,podio,proporcoes`).
