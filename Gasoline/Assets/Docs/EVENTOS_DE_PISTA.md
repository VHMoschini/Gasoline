# Eventos de pista: referência do sistema

Data: 15/12/2026 · Autor: agente level-designer · Leitura relacionada:
[`ARQUITETURA_CORRIDA.md`](ARQUITETURA_CORRIDA.md) §2 e §5,
[`TECHART_GAMEFEEL_EVENTOS.md`](TECHART_GAMEFEEL_EVENTOS.md) §3 e §6,
[`METRICAS_CARRO.md`](METRICAS_CARRO.md).

Este documento explica como um evento grande (o Colosso derrubando o viaduto, a carga do
guindaste, o caminhão-tanque, a tempestade) é disparado, encadeado e mostrado ao jogador, e
como criar um evento novo. Tudo o que está aqui foi medido em play mode; os números estão na
seção 7.

---

## 1. Visão geral

Um evento tem quatro peças, cada uma num componente diferente:

| Peça | Componente | Onde | Responde a |
|---|---|---|---|
| **Quando** | `TrackEventTrigger` | `Scripts/Race/Events/TrackEventTrigger.cs` | volta, tempo, zona, fase ou **distância no traçado** |
| **Roteiro** | `MapStateMachine` (fases `Clean → Chaos → Aftermath …`) | `Scripts/Race/MapFlow/MapStateMachine.cs` | `TrackEventFired(eventId)`, volta, tempo |
| **O que acontece** | `TrackAction` e filhas | `Scripts/Race/Events/*Action.cs`, `Scripts/FX/Events/*Action.cs` | `Fire()` com `delay` |
| **Consequência** | `TrackDefinition.SetRouteOpen`, `RespawnZone`, `SurfaceZone`, aderência da fase | `Scripts/Race/Track/` | as ações |

```
                    ┌────────────────────────────────────────────────────────────┐
 RaceDirector       │ TrackEventTrigger (modo OnTrackDistance, alvo = líder)      │
 (Progress de cada  │  remaining = (lap + f_evento − Progress_alvo) × L           │
  carro, Leader) ──►│  remaining ≤ max(d, v·s)  →  Fire()                         │
                    └───────────────┬───────────────────────────┬────────────────┘
                                    │ actions[i].Fire()          │ RaceSignals.TrackEventFired(eventId)
                                    ▼                            ▼
                         ┌─────────────────────┐     ┌──────────────────────────────┐
                         │ TrackAction(s)      │     │ MapStateMachine              │
                         │ (delay → Execute)   │     │ transição TrackEvent(eventId)│
                         └─────────┬───────────┘     │ Clean → Chaos → Aftermath    │
                                   │                 │ enterActions / exitActions    │
                                   │                 │ activate/deactivate, grip     │
                                   │                 └──────────────┬───────────────┘
                                   ▼                                ▼
       ┌──────────────────────────────────────────────────────────────────────────┐
       │ Telégrafo/FX/câmera: TelegraphAction (anéis, pisca, CameraMoments.       │
       │ FocusDanger), PlayFXAction, LightPulseAction, CameraImpulseAction,       │
       │ AudioCueAction, AnnounceAction (banner do HUD)                            │
       │ Espetáculo: GiantRampageAction, CollapseStructureAction, MoveObjectAction,│
       │ SpawnHazardAction, WeatherAction                                          │
       └──────────────────────────────────┬───────────────────────────────────────┘
                                          ▼
       ┌──────────────────────────────────────────────────────────────────────────┐
       │ Consequência na pista: ToggleRouteAction → TrackDefinition.SetRouteOpen   │
       │ (caminho ativo, checkpoints, IA e posições se reorganizam), barreiras,    │
       │ RespawnZone ligada, aderência da fase (gripMultiplier)                    │
       └──────────────────────────────────────────────────────────────────────────┘
```

Regras que valem para todo evento:

- **Gatilho e ação são separados.** Um gatilho só decide a hora; ele executa a sua lista
  `actions` e publica `RaceSignals.TrackEventFired(eventId, hudMessage)`. Fases do mapa que
  têm uma transição `TrackEvent` com esse `eventId` mudam de fase e executam as `enterActions`.
- **Duas formas de encadear:** (a) ações direto na lista do gatilho (bom para o telégrafo e
  o impacto, que precisam de hora exata) e (b) uma fase nova no `MapStateMachine` (bom para
  estado que dura: "Aftermath" com aderência 0,95, objetos ligados, a tempestade).
- **`delay` de ação conta a partir do `Fire()`** do gatilho ou da entrada na fase, em
  `WaitForSeconds` (tempo local de cada cliente; ver seção 9).
- Um `TrackEventTrigger` com `hudMessage` vazio não mostra nada; o banner vem de
  `AnnounceAction`.

---

## 2. Modos do `TrackEventTrigger`

Campos comuns: `eventId` (publicado no `TrackEventFired`), `hudMessage`, `actions`,
`oneShot` (dispara uma vez; desligue para avisos que se repetem, como "SALTO!").

| Modo | Campos | Quando dispara | Quando usar |
|---|---|---|---|
| `OnLap` | `lap`, `followPlayerLap` | quando o piloto entra na volta `lap` (`LapCompleted`); com `followPlayerLap` só conta o jogador | marcos de corrida sem lugar físico ("última volta"). Evite para evento com lugar: a hora em que o carro cruza a linha não diz nada sobre onde ele estará quando o evento acontecer |
| `OnRaceTime` | `raceTime` | `RaceDirector.RaceTime ≥ raceTime` | coisas globais por relógio (clima, iluminação). Ruim para evento com lugar: depende do ritmo da corrida |
| `OnZoneEnter` | collider `isTrigger` no mesmo objeto, `zoneRequiresPlayer` | quando um carro entra no collider | avisos locais de HUD para o próprio jogador ("SALTO!", "DESVIO!"). Para eventos grandes não é recomendado: é física (não determinística entre clientes), depende de caixa no lugar certo, e com `zoneRequiresPlayer` cada cliente dispara numa hora |
| `OnMapPhase` | `mapPhaseId` | quando o `MapStateMachine` entra na fase | encadear um gatilho a uma fase |
| `Manual` | — | só por `Fire()` (Timeline, UnityEvent, código) | cutscene, debug |
| **`OnTrackDistance`** | `target`, `lap`, `eventPoint`, `distanceBeforeEvent`, `secondsBeforeEvent` | quando o carro-alvo está a uma distância do traçado **antes** do nó do evento, na volta `lap` | **todo evento com lugar físico**: aviso, telégrafo e impacto |

`ResetTrigger()` rearma o gatilho e as ações dele. Em `OnTrackDistance`, o Inspector mostra
em "Debug" a distância atual do alvo até o evento (`DistanceToEvent`) e o nome do alvo; com
o objeto selecionado, o gizmo desenha uma esfera no ponto do evento.

---

## 3. O gatilho por distância no traçado (`OnTrackDistance`)

### 3.1 Como funciona

1. `eventPoint` (ou a posição do próprio objeto) é convertido no **nó ativo** do traçado
   mais próximo (`TrackDefinition.ClosestActiveNodeFull`). Quando uma rota abre ou fecha
   (`RouteStateChanged`), o nó é recalculado: um ponto colocado no desvio passa a cair no
   desvio assim que ele abre.
2. O progresso do evento é `P_evento = lap + f_nó`, na mesma escala de
   `RaceParticipant.Progress` (`volta + fração do caminho ativo`).
3. A cada quadro, durante `Racing`:

```
remaining = (P_evento − Progress_alvo) × L_ativo          // metros até o nó do evento
lead      = max(distanceBeforeEvent, v_alvo × secondsBeforeEvent)
dispara se remaining ≤ lead
```

- `target = Leader` (padrão): o carro com maior `Progress` entre os que ainda correm
  (`RaceDirector.Leader`). `target = LocalPlayer`: o jogador deste aparelho.
- Se a antecedência atravessa a linha de chegada, o gatilho dispara no fim da volta
  anterior (é a mesma conta, não precisa de caso especial).
- Se o alvo já passou do ponto (entrou atrasado, respawn, rota trocada), o gatilho dispara
  na hora: a consequência na pista tem que acontecer de qualquer jeito.
- `secondsBeforeEvent = 0` desliga a parte de velocidade (só distância, totalmente
  previsível). Com ela ligada, um carro mais rápido que o medido recebe o aviso mais cedo
  e nunca chega ao evento antes do tempo previsto.

### 3.2 Fórmula do tempo de reação

Com `v` a velocidade do alvo perto do evento (meça, não chute: seção 7 e
[`METRICAS_CARRO.md`](METRICAS_CARRO.md)):

```
t_reação ≈ lead / v                       (lead em metros)
distância_ao_impacto ≈ v × t_impacto       (ao longo do traçado)
distância_em_linha_reta ≤ distância_ao_impacto  (mais curta se o traçado faz curva)
```

| Fase | Tempo antes de o alvo passar pelo evento | A ~65–75 m/s (medido nos 3 mapas) |
|---|---|---|
| AVISO | 6–9 s (ou distância fixa de 400–900 m) | 420–600 m |
| TELÉGRAFO | 3,5–4,5 s | 235–330 m |
| IMPACTO | 1,7–2,2 s | 115–165 m |

Para o impacto ficar a **80–250 m à frente e na tela**, o nó do evento deve ser o ponto em
que o carro **passa pelo perigo** (ou ao lado dele), e esse trecho deve ser uma reta ou uma
saída de curva com o perigo dentro de ±40° da direção do carro. A câmera do carro tem FOV
vertical 64–78° (16:9 → ±50–57° na horizontal); o look-at do telégrafo gira no máximo 14°.

### 3.3 Duração do telégrafo

`TelegraphAction.duration ≈ (s_telégrafo − s_impacto)` do par de gatilhos, e
`cameraAssistExtra` cobre o impacto (1,5–2,5 s), para a câmera continuar olhando o perigo
quando ele acontece. O telégrafo chama `CameraMoments.FocusDanger(ponto, duração + extra)`,
que só vira a câmera se o ponto estiver a menos de 80° da frente e a menos de 450 m.

---

## 4. Roteiro em 4 tempos

Padrão do tech art ([`TECHART_GAMEFEEL_EVENTOS.md`](TECHART_GAMEFEEL_EVENTOS.md) §3.2),
agora com um gatilho `OnTrackDistance` por tempo:

| Tempo | Gatilho (alvo = líder) | O que tem que acontecer | Ações típicas |
|---|---|---|---|
| **T-AVISO** (6–10 s) | `Trigger_<Evento>Warning` → fase `Chaos` | sinal distante, banner, **a rota alternativa abre e a principal fecha** aqui, não no impacto | `AnnounceAction`, `ToggleRouteAction`, `ActivateObjectsAction`, `GiantRampageAction` (a caminhada é o aviso), `AudioCueAction` |
| **T-TELÉGRAFO** (3,5–4,5 s) | `Trigger_<Evento>Telegraph` | marca exata do perigo, câmera olha para ele | `TelegraphAction` (anéis, pisca, `cameraFocus`) |
| **T-0 IMPACTO** (1,5–2,5 s) | `Trigger_<Evento>Impact` | flash, VFX, impulso de câmera, som | `CollapseStructureAction`, `PlayFXAction`, `LightPulseAction`, `CameraImpulseAction`, `SpawnHazardAction`, `MoveObjectAction`, `AnnounceAction` |
| **T+CONSEQUÊNCIA** | fase `Aftermath` (transição `TrackEvent`) | pista muda de vez, estado persistente | `RespawnZone` ligada, entulho, `gripMultiplier` da fase |

Por que a rota troca no AVISO: o impacto acontece 1,5–2,5 s antes de o líder passar pelo
perigo, e a bifurcação do desvio fica antes do perigo. Se a rota trocasse no impacto, o líder
já teria passado da bifurcação e cairia no buraco.

---

## 5. Os eventos dos 3 mapas (como estão agora)

### 5.1 Circuito Centro — o Colosso (`BlueprintDowntown.BuildEvents`)

| Objeto | Papel |
|---|---|
| `Event_DetourFork` | nó da bifurcação do desvio (`DetourEntry`, ~252 m da largada) |
| `Event_ViaductPass` | ponto do desvio mais perto do vão (o líder passa ~60 m ao lado dele) |
| `Event_ViaductGapFocus` | meio do vão, a 12 m de altura: alvo da câmera |
| `Trigger_ColossusWake` | volta 2, 420 m / 6 s antes da bifurcação → `colossus_wake` → fase `Chaos`: banner "O COLOSSO ESTÁ VINDO! VIADUTO FECHADO, DESVIO À ESQUERDA!", desvio abre, tapumes fecham a rampa, rugido, o gigante começa a andar (16 m/s, ~7 s até o vão) e **espera** no ponto de impacto |
| `Trigger_ViaductTelegraph` | volta 2, 235 m / 3,6 s antes de `Event_ViaductPass` → `Action_ViaductTelegraph` (1,9 s, anéis no vão, pilares piscando, câmera no vão por mais 2 s) |
| `Trigger_ColossusStrike` | volta 2, 115 m / 1,7 s antes → `colossus_strike` → `GiantRampageAction.releaseImpactOnEventId` libera o soco: colapso, poeira, flash, impulso, `RespawnZone` do vão, banner `bridge_down` → fase `Aftermath` |
| `Trigger_DetourEntered` | zona, só jogador: banner local "DESVIO!" |

`GiantRampageAction` ganhou `releaseImpactOnEventId` e `maxHoldSeconds` (20 s): a caminhada
do gigante vira o aviso e o impacto cai na hora do gatilho, não na hora em que ele chega.

### 5.2 Doca Sul — carga do guindaste (`BlueprintHarbor.BuildEvents`)

Mudança de cenário: guindaste em 0,53 (era 0,49), pontos de queda em 0,505–0,553 (eram
0,45–0,51) e tapumes em 0,49 (era 0,435). Antes, os dois primeiros pontos de queda e os
tapumes ficavam no trecho em que o atalho ainda corre colado ao corredor (até ~0,48): o
primeiro contêiner podia cair no próprio atalho e os tapumes fechavam as duas pistas.

| Objeto | Papel |
|---|---|
| `Event_CargoPass` | ponto do atalho mais perto do centro da zona de queda |
| `Event_CargoFocus` | centro da zona de queda, 12 m acima: alvo da câmera |
| `Trigger_CraneWarning` | volta 2, 420 m / 7 s → `crane_loose` → fase `Chaos`: banner "…ATALHO PELO GALPÃO À DIREITA!", lança balança, atalho abre, tapumes fecham o corredor |
| `Trigger_CargoTelegraph` | volta 2, 260 m / 4,3 s → `Action_CargoTelegraph` (2,2 s, 5 anéis nos pontos de queda, guindaste pisca, câmera na zona) |
| `Trigger_CargoDrop` | volta 2, 130 m / 2,2 s → `cargo_drop` → 9 contêineres caem (0,35 s entre eles) + banner → fase `Aftermath` |
| `Trigger_CorridorEntered` | zona, só jogador, volta 1: banner local |

### 5.3 Rodovia Industrial — tanque e tempestade (`BlueprintOverpass.BuildEvents`)

| Objeto | Papel |
|---|---|
| `Event_TankerNode` | nó 0,77 do traçado, ao lado do tanque |
| `Trigger_TankerArmed` | volta 2, 900 m → `tanker_armed` → fase `Armed`: fogo e coluna de fumaça, banner |
| `Trigger_TankerTelegraph` | volta 2, 330 m / 4,4 s → banner, `Action_TankerTelegraph` (2,3 s, anéis, tanque piscando, labareda, câmera no epicentro), chiado |
| `Trigger_TankerBlast` | volta 2, 165 m / 2,2 s → `tanker_detonate` → fase `Explosion`: explosão, flash, impulso, som; banner +0,2 s, entulho +0,4 s, pórtico +0,5 s → `Aftermath` em 6 s |
| `Event_JumpCrest` | crista do salto |
| `Trigger_StormFront` | volta 3, 330 m / 4,5 s antes da crista → `storm_front` → fase `Storm` (escurece e chove em 4 s, aderência 0,72) |
| `Trigger_StormLightning` | volta 3, 150 m / 2 s antes da crista → relâmpago (`LightPulseAction` azulado) + trovão |
| `Trigger_JumpApproach` | zona, só jogador, toda volta: banner "SALTO!" |

### 5.4 Demo (`GS_Demo`)

É uma cópia do Circuito Centro feita por `DemoSceneBuilder`. Como só há um humano e ele larga
em 6º, o builder troca o alvo de todos os gatilhos `OnTrackDistance` para `LocalPlayer`
(log `[Demo] Gatilhos de evento por distância apontados para o jogador local: 3`). Nos mapas
gerados o alvo continua sendo o líder.

---

## 6. Como medir (ferramenta)

`Scripts/Race/Util/EventTimelineProbe.cs` (ferramenta de level design, não vai para o jogo).
Em play mode, crie um GameObject com ela e preencha `watchPoints` com nomes de objetos do
evento (`Event_ViaductGapFocus`, `Event_CargoFocus`, `BlastEpicenter`, `Event_JumpCrest`). Ela
escreve `[EventProbe]` no Console a cada ação executada, `TrackEventFired` e troca de fase:

```
[EventProbe] t=31.9 EVENT bridge_down | player=Você lap=2 prog=2.272 v=71m/s pos=(194,43) P2
  | leader=Vitor … || Event_ViaductGapFocus: dP=191 trkP=147 frustum=SIM vp=(0.55,0.69) ang=8 LOS=livre
```

`dP`/`dL` = distância em linha reta do jogador/líder; `trkP`/`trkL` = metros pelo traçado
até o nó mais próximo do ponto; `frustum` = o ponto está dentro da câmera principal;
`vp` = posição na tela (0..1); `ang` = ângulo horizontal em relação à frente da câmera;
`LOS` = linha de visão livre ou bloqueada (e por quê). Em `shots`, cada regra tira um
screenshot quando uma ação com aquele nome executa (com atraso opcional).

Para rodar com piloto automático num mapa gerado: adicione também `DemoAutopilot` com
`autopilotOnStart = true` (na demo é F1). Com o perfil `AI_Insane` o jogador costuma liderar
na volta 2, o que mede o caso "alvo = líder" pela câmera do jogador.

---

## 7. Medições antes e depois

Método: play mode no Editor, 6 carros, piloto automático no jogador, `EventTimelineProbe`.
"Visível" = o ponto do evento dentro do frustum da câmera do jogador (`frustum=SIM`) e com
linha de visão livre. "Antes" = cenas como estavam (gatilhos por zona do jogador ou por volta
do jogador). "Depois" = gatilhos `OnTrackDistance`.

Distâncias: "reta / traçado" do jogador até o ponto do evento (vão do viaduto, centro da
zona de queda, epicentro, crista do salto).

### 7.1 Antes

| Evento | Gatilho antigo | Momento | Jogador | Visível? | Líder |
|---|---|---|---|---|---|
| Colosso (demo/Centro) | zona do jogador antes da curva (volta 2); impacto = gigante chegar ao vão | telégrafo = acorda (t 31,6) | 420 m / 704 m | **não** (−115°, prédio na frente) | 60 m, já em cima do viaduto |
| | | impacto (t 35,4) | 416 m / 581 m | **não** (fora da tela) | já tinha passado do vão (178 m) |
| Carga (Doca) | volta 2 do jogador (`LapCompleted`); queda +1,2 s | aviso (t 46,0), sem telégrafo | 538 m / 708 m | borda, galpão na frente | já tinha passado |
| | | impacto (t 47,2) | 487 m / 643 m | na tela, mas galpão na frente | já tinha passado |
| Tanque (Rodovia) | volta 2 do jogador arma; zona do jogador a 0,55 | telégrafo (t 36,8) | 334 m / 341 m | sim, livre | 278 m |
| | | impacto (t ~39,5) | 163 m / 160 m | sim | 104 m |
| Tempestade (Rodovia) | volta 3 (`LapCompleted`) | início (t 48,2) na linha de chegada | crista a ~770 m | sem ponto de foco | — |

Resumo do antes: Colosso e carga aconteciam **fora da tela e longe** do jogador, e o líder
já tinha passado pelo perigo quando ele aconteceu (no multiplayer, ninguém via). O tanque
já funcionava para o jogador, mas dependia da zona dele.

### 7.2 Depois (gatilho `OnTrackDistance`)

| Evento | Alvo na medição | Momento | Jogador | Visível? |
|---|---|---|---|---|
| Colosso, **Centro** (alvo líder; jogador era o líder, perfil Insane) | líder | aviso `colossus_wake` (t 23,2) | 402 m / 728 m (420 m até a bifurcação) | não (ainda atrás do quarteirão; o banner faz o aviso) |
| | | telégrafo (t 30,8) | 274 m / 235 m | **sim**, vp (0,26 0,88), livre; gigante na tela |
| | | impacto `colossus_strike` (t 33,1) | **163 m / 119 m** | **sim, centro** (0,50 0,67), livre |
| Colosso, **demo** (alvo jogador, P1) | jogador | telégrafo (t 28,3) | 275 m / 235 m | sim, vp (0,21 0,91) |
| | | impacto (t 30,3) | **165 m / 125 m** | **sim, centro** (0,54 0,68), livre |
| Carga, Doca (jogador P5–P6; alvo trocado para o jogador só na medição) | jogador | aviso `crane_loose` (t 45,2) | 364 m / 598 m | não (−73°) |
| | | telégrafo (t 57,1) | 225 m / 260 m | sim, vp 0,32; straddle carrier na frente |
| | | impacto `cargo_drop` (t 58,8) | **137 m / 156 m** | **sim** (0,38 0,71), livre |
| Carga, Doca, 2ª rodada (alvo líder, como gerado; medido no **líder**, Rosa) | líder | aviso (t 31,6) | líder a 319 m / 500 m | — |
| | | telégrafo (t 35,0) | líder a 241 m / 290 m | — |
| | | impacto (t 37,4) | líder a **134 m / 159 m** | mesmo ângulo do jogador da 1ª rodada; sem erros de console na queda |
| Tanque, Rodovia (alvo líder; jogador era o líder) | líder | armado (t 27,6) | 896 m pelo traçado | — |
| | | telégrafo (t 35,8) | 325 m / 328 m | sim, vp 0,40, livre |
| | | impacto `tanker_detonate` (t 38,4) | **170 m / 164 m** | **sim, centro** (0,54 0,69), livre |
| Tempestade, Rodovia (alvo líder; jogador em 4º, 135 m atrás do líder) | líder | `storm_front` (t 56,3) | 462 m / 533 m (líder: 318 / 328) | sim, vp (0,12 0,80), livre |
| | | relâmpago `storm_lightning` (t 59,6) | 328 m / 343 m (líder: **149 / 150**) | sim (0,29 0,82), livre |

Todos os impactos medidos ficaram a 119–170 m do carro-alvo, dentro do frustum e quase no
centro da tela. Screenshots em `Assets/Docs/Screenshots/`:
`gatilho_downtown_{telegrafo,impacto}.png`, `gatilho_demo_{telegrafo,impacto}.png`,
`gatilho_harbor_{telegrafo,impacto}.png`, `gatilho_overpass_{telegrafo,impacto}.png`,
`gatilho_overpass_tempestade_{telegrafo,impacto}.png`.

### 7.3 Valores atuais por mapa

| Mapa | Gatilho | Volta | Ponto | Distância / segundos |
|---|---|---|---|---|
| Centro | `Trigger_ColossusWake` | 2 | `Event_DetourFork` | 420 m / 6 s |
| | `Trigger_ViaductTelegraph` | 2 | `Event_ViaductPass` | 235 m / 3,6 s |
| | `Trigger_ColossusStrike` | 2 | `Event_ViaductPass` | 115 m / 1,7 s |
| Doca | `Trigger_CraneWarning` | 2 | `Event_CargoPass` | 420 m / 7 s |
| | `Trigger_CargoTelegraph` | 2 | `Event_CargoPass` | 260 m / 4,3 s |
| | `Trigger_CargoDrop` | 2 | `Event_CargoPass` | 130 m / 2,2 s |
| Rodovia | `Trigger_TankerArmed` | 2 | `Event_TankerNode` | 900 m / 0 |
| | `Trigger_TankerTelegraph` | 2 | `Event_TankerNode` | 330 m / 4,4 s |
| | `Trigger_TankerBlast` | 2 | `Event_TankerNode` | 165 m / 2,2 s |
| | `Trigger_StormFront` | 3 | `Event_JumpCrest` | 330 m / 4,5 s |
| | `Trigger_StormLightning` | 3 | `Event_JumpCrest` | 150 m / 2 s |

Atenção à parte em segundos: numa reta rápida ela domina. Na Doca, a 86 m/s, o aviso de 7 s
virou 598 m. Isso é intencional (o aviso cobre o tempo real de reação), mas, se o aviso
começar a "vazar" para antes de uma curva cega, baixe `secondsBeforeEvent`.

### 7.4 Correção encontrada durante a medição

`RaceParticipant.Progress` saltava quase uma volta logo depois da largada: a linha fica um
pouco à frente do nó 0, então um carro que acabou de cruzar a linha estava na volta 1 com o
nó mais próximo ainda sendo o último do traçado (fração ~0,99 → Progress ≈ 1,99). O líder
calculado era errado nos primeiros segundos e o `Trigger_ColossusWake` (volta 2) disparou em
t = 0,7 s. Agora, sem nenhum checkpoint na volta atual, uma fração acima de 0,5 é tratada
como "ainda antes da linha" (`fraction − 1`). Isso também corrige posições na HUD logo após
cruzar a linha.

---

## 8. Como criar um evento novo (pelo blueprint)

Exemplo: "a torre de energia cai na reta norte do Circuito Centro, na volta 3".

1. **Escolha o lugar pela visão, não pela história.** O perigo tem que ficar numa reta ou
   na saída de uma curva, a menos de ±40° da direção do carro nos 150 m antes dele. Se
   houver rota alternativa, a bifurcação vem **antes** do perigo, com pelo menos 3 s de
   distância do aviso.
2. **Meça a velocidade** do líder naquele trecho (piloto automático + `EventTimelineProbe`,
   ou `METRICAS_CARRO.md`).
3. **No blueprint** (`BuildEvents`), crie os objetos e o ponto do evento:
   ```csharp
   int node = ctx.NodeNear(new Vector3(-40f, 0f, 276f));
   Transform passPoint = ctx.EventPointOnNode("Event_TowerPass", node);   // ou EventPointOnDetour(...)
   Transform focus = ctx.PlaceEmpty("Event_TowerFocus", ctx.SidePoint(node, 18f, 20f),
                                    Quaternion.identity, ctx.eventsRoot).transform;
   ```
4. **Ações** com `ctx.NewAction<T>("Action_...")`: o telégrafo (`TelegraphAction` com
   `markers`, `flashRenderers`, `cameraFocus = focus`, `duration` = intervalo entre os
   gatilhos) e o impacto (`MoveObjectAction`, `PlayFXAction`, `LightPulseAction`,
   `CameraImpulseAction`, `AnnounceAction`…).
5. **Gatilhos** (alvo = líder por padrão):
   ```csharp
   var warn  = ctx.NewDistanceTrigger("Trigger_TowerWarning",  "tower_warning", 3, passPoint, 450f, 6.5f);
   var tele  = ctx.NewDistanceTrigger("Trigger_TowerTelegraph","tower_tele",    3, passPoint, 270f, 4f);
   var hit   = ctx.NewDistanceTrigger("Trigger_TowerImpact",   "tower_down",    3, passPoint, 140f, 2f);
   warn.actions.Add(announce);
   tele.actions.Add(telegraph);
   hit.actions.Add(fall); hit.actions.Add(flash); hit.actions.Add(impulse);
   ```
6. **Estado persistente** (se houver): uma fase no `MapStateMachine` com transição
   `TrackEvent` no `eventId` do impacto, `gripMultiplier`, `activateOnEnter`.
7. **Rota viável:** `ToggleRouteAction` no AVISO; barreiras como `blockers`, portão como
   `unblockers`; `RespawnZone` para buraco.
8. Regere pelo menu **Gasoline › Mapas** (ou `GasolineMapMenu.GenerateAllBatch`), rode a
   medição e confira: impacto a 80–250 m, `frustum=SIM`, `LOS=livre`; console sem erros.

Ação nova (efeito que não existe): herde `TrackAction`, implemente `Execute()`, documente
os campos públicos com `///`. Ela aparece em qualquer lista de gatilho ou fase.

---

## 9. Orçamento de performance

O gatilho por distância custa, por gatilho armado e por quadro, uma leitura de `Leader`
(laço sobre os participantes, 6–8 carros) e uma conta; o nó do evento é recalculado
(varredura de ~200–250 nós) só quando uma rota troca. Gatilhos disparados (`oneShot`) param
de avaliar. Sem física, sem collider, sem alocação.

O orçamento de VFX por evento continua o do tech art (celular, perfil Médio):

| | Draw calls extras no pico | Partículas vivas | Luzes reais | Alocação em jogo |
|---|---|---|---|---|
| Colosso | +6 | 80 | 0 | 0 (pool) |
| Contêineres | +7 | 60 | 0 | **9 `Instantiate` + rigidbody** (pendente: `DropPlacedAction`) |
| Tanque | +8 | 50 | 0 | 10 `Instantiate` do entulho (pendente) |
| Tempestade | +3 | 400 + 30 | 0 | 0 |

Regras: pré-aquecer FX (`MapFX.AddPrewarm`); anéis e pisca por `MaterialPropertyBlock`;
nada de luz em tempo real (flash por `LightPulseAction`); no máximo 3 flashes por segundo.

---

## 10. Multiplayer

**Use `target = Leader` (padrão).** O líder é o mesmo carro em todos os clientes, então o
evento acontece no mesmo momento de corrida para todos e quem está na frente o vê de frente.
Quem vem atrás vê o evento de mais longe (ou o resultado); na Rodovia, com o jogador em 4º,
a tempestade começou com ele 460 m atrás do ponto. Isso é proposital: o espetáculo é do
pelotão da frente, e a consequência (rota, buraco, aderência) vale para todos.

`LocalPlayer` só serve para single player e demo: em rede cada cliente dispararia numa hora
diferente e a pista ficaria diferente em cada aparelho.

O que **ainda não é determinístico** (código do Ian; ver também tech art §3.6):

1. **O gatilho roda em todo cliente.** Cada cliente calcula o líder a partir do `Progress`
   local. Com posições interpoladas, dois carros lado a lado podem trocar de líder em
   clientes diferentes e o gatilho disparar com alguns quadros de diferença. Proposta: só
   o host avalia `OnTrackDistance` e transmite `EventFired(eventId, raceTime)`; os clientes
   chamam `Fire()` ao receber.
2. **Agendamento por tick do host.** Os `delay` das ações usam `WaitForSeconds` no relógio
   local; o certo é agendar em `raceTime_T0 + delay` no relógio de corrida sincronizado e,
   se o cliente chegou atrasado, pular o cosmético e aplicar só o estado final (rota,
   colliders).
3. **`Random` sem semente:** `CollapseStructureAction` (torque dos pedaços),
   `SpawnHazardAction` (prefab, posição e rotação de cada contêiner e entulho). Trocar por
   `new System.Random(hash(eventId))` ou por posições pré-definidas no blueprint.
4. **Rigidbodies com colisão em carros** (contêineres, pedaços do viaduto, entulho) divergem
   entre clientes. Separar camada "jogo" (collider estático na posição final, igual para
   todos) de camada "cosmética" (queda animada sem colisão com `Vehicle`).
5. `MapStateMachine.LapCompleted` ainda usa `director.LocalPlayer`. Nenhum dos 3 mapas usa
   mais essa transição para eventos; se precisar, troque por um gatilho `OnTrackDistance`.

---

## 11. Arquivos tocados nesta mudança

| Arquivo | Mudança |
|---|---|
| `Scripts/Race/Events/TrackEventTrigger.cs` | modo `OnTrackDistance`, enum `TrackTriggerTarget`, campos de distância, debug e gizmo, `///` em tudo |
| `Scripts/Race/Core/RaceDirector.cs` | propriedade `Leader` |
| `Scripts/Race/Core/RaceParticipant.cs` | correção do salto de `Progress` logo após cruzar a linha (seção 7.4) |
| `Scripts/Race/Track/TrackDefinition.cs` | `ClosestActiveNodeFull`, `ActiveNodeFraction`, `DistanceAhead` |
| `Scripts/Race/Events/GiantRampageAction.cs` | `releaseImpactOnEventId`, `maxHoldSeconds`, `ReleaseImpact()` |
| `Scripts/Race/Events/SpawnHazardAction.cs` | `MeshCollider` vira convexo antes do rigidbody (o erro "Concave Mesh Colliders are not supported…" aparecia a cada contêiner) |
| `Scripts/Race/Util/EventTimelineProbe.cs` | ferramenta de medição (nova) |
| `Editor/MapGen/MapBuildContext.cs` | `NewDistanceTrigger`, `EventPointOnDetour`, `EventPointOnNode` |
| `Editor/MapGen/Blueprints/Blueprint*.cs` | eventos dos 3 mapas refeitos com 3 gatilhos por distância |
| `Editor/MapGen/DemoSceneBuilder.cs` | alvo `LocalPlayer` na demo |

`CarPhysics.cs`, `MultiplayerValidate/` e os scripts de `Scripts/FX/` não foram alterados:
o look-at já existia em `TelegraphAction.cameraFocus`, que agora é preenchido pelos blueprints.

## Protótipo: boost, explosão e letreiro do Neon Touge (24/12/2026)

Só no mapa 4 e só offline. O letreiro não cai mais sozinho: os três gatilhos ficaram em modo `Manual` e
quem os dispara é `SignDropInteraction`, quando o jogador atropela o transformador (lado esquerdo da saída
da última curva; vale do meio da volta em diante, nunca na última volta). São 4 s entre a batida e a queda.

- **Ajustar números:** `Assets/Generated/Config/BoostCombat.asset` (ganhos do medidor, força do boost,
  velocidade mínima para explodir, tempo de volta, proteção, `rivalsUseBoost`).
- **Instalar em outra cena gerada:** o blueprint do Neon Touge chama `BoostCombatSetup.Install`; o mesmo
  está no menu "Gasoline/Protótipos". A regeneração completa do mapa ainda não foi testada com o protótipo.
- **Boost:** usa `CarPhysics.nitroMultiplier`, separado do multiplicador dos boost pads. Com o valor 1 o carro
  anda como antes. O conflito antigo entre BoostPad e SurfaceZone nos outros mapas continua existindo.
- **Toque:** botões BOOST e DRIFT. O de DRIFT só aparece em modo mobile (`InputManager.forceMobileInEditor`
  para ver no Editor). A diagonal do joystick já dá volante cheio, como no teclado, então o botão é um atalho.
- **Teste:** `Scripts/Race/Util/BoostCombatProbe.cs` (não fica na cena salva).
