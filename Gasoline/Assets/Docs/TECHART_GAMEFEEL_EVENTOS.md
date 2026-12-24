# Gasoline: análise de tech art (game feel e eventos grandiosos)

Data: 15/12/2026. Autor: agente tech-artist. Escopo: **só leitura**. Nenhuma cena, prefab, material ou script foi alterado. O código e os assets foram lidos no disco, e o Editor (instância `Gasoline@41b39b41`, cena ativa `GS_Map_01_Downtown`) só foi consultado.

Como ler: cada achado cita arquivo e campo. Na seção 2, cada item diz de quem é o trabalho: **[TA]** para tech art (prefab, material, VFX, câmera, pós) e **[CÓDIGO-Ian]** para o gancho que o programador expõe. A regra para o código é sempre a mesma: o tech art só **lê** estado. Física, rede e lógica de corrida ficam com o Ian.

---

## 0. Resumo em 5 linhas

1. **O drift tem um bug de física que nenhum efeito resolve:** todos os carros escrevem no **mesmo** `PhysicsMaterial` (`Assets/Materials/Friction.physicMaterial`, via `CarPhysics.frictionMaterial`, linha 183). A aderência do jogador muda conforme o último carro da IA que rodou o `FixedUpdate`.
2. **Os mapas gerados não têm pós-processamento.** As três cenas `GS_Map_0x` têm 0 `PostProcessLayer`. O perfil da vcam (`Assets/Profiles/Virtual Camera Profile.asset`) não aparece nelas, e nas cenas antigas (`Map`, `GS_Level_00`) ele liga **AO MSVO, chromatic aberration, lens distortion e bloom 1.71**. Isso não serve para celular.
3. **Os eventos estão mudos e quase sem VFX.** O gerador não liga nenhum `AudioSource`, `dust`, `stepDust` nem `BoostPad.vfx/sfx`. A "explosão" do caminhão revela `FX_Bomb_01`, que é **uma malha de bomba de pickup**, sem nenhuma partícula. O Colosso é um personagem escalado 28x que desliza sem animação.
4. **O jogador não vê os eventos acontecerem.** Todos disparam quando o jogador **entra** na volta 2, mas acontecem a 350–800 m dele: o viaduto cai uns 10 s depois de ele passar, e a carga do porto e a explosão caem do outro lado do mapa. O impacto não tem aviso que proteja quem está no lugar, e eles usam `Random` e o **lap do jogador local** como gatilho. Isso quebra no multiplayer.
5. **A câmera não passa velocidade:** FOV fixo em 80, `CinemachineTransposer` sem damping de posição (câmera presa ao carro), nenhum efeito de boost, aterrissagem ou impacto além do `CameraShaker` global. O projeto tem **3 arquivos de áudio** (motor, skid e trilha).

---

## 1. Diagnóstico de game feel

### 1.1 O que existe de fato

| Sistema | Onde | O que faz hoje | Problema |
|---|---|---|---|
| Velocidade do carro | `CarPhysics.cs`, `carVelocity` (local, calculada no `FixedUpdate`), `MaxSpeed` = 100 no `Hatchback car.prefab`, `EffectiveMaxSpeed` | Exposta como campo público | Não há `SpeedNormalized`, `IsGrounded` em cache nem eventos |
| Inclinação de carroceria | `CarPhysics.Visuals()`: pitch até −5° pela velocidade, roll `BodyTilt`=10 × input | Pouco, mas já dá algo | Usa o **input**, não a força lateral. Em drift, o carro inclina para o lado errado ou nem inclina. Sem squash na aterrissagem nem mergulho na frenagem |
| Drift | Sem estado próprio. O "drift" é `|carVelocity.x| > 10` (m/s laterais) em `TiresFX.cs` e em `CarPhysics.AudioManager()` | Liga e desliga o efeito num limiar | Não há quantidade (0..1), ângulo nem duração. O efeito é binário |
| Aderência | `CarPhysics.FixedUpdate` linha 183: `frictionMaterial.dynamicFriction = ...` | Curva de atrito pela velocidade lateral | **Bug:** `frictionMaterial` aponta para o asset `Assets/Materials/Friction.physicMaterial`, o mesmo para todos os carros (Hatchback e Sedan), e também é o material do `SphereCollider` do `SphereRB`. Cada carro sobrescreve o valor dos outros. O asset já está salvo com `m_DynamicFriction: 1.0000011`, sinal de que o play mode o altera no disco |
| Marcas de pneu | `TiresFX.cs` (classe `SkidMarks`), 4 `TrailRenderer` (`Skid marks FL/FR/RL/RR`), `m_Time: 5`, `m_MinVertexDistance: 0.1` | Trail preto que some depois de 2 s | `skidMark.materials[0].color` dentro do `FixedUpdate` **instancia material e aloca array** em toda chamada, nas 4 rodas de cada carro. Material `SkidMark.mat` = **Standard** (iluminado) com alpha blend, quando bastaria um shader unlit. A marca some inteira de uma vez (`Clear()`) em vez de desbotar pelo comprimento |
| Fumaça de pneu | Mesmo objeto, `ParticleSystem` com `rateOverTime` 50, `maxNumParticles` 1000, `startSize` ≈ 3, material `ParticleSmokeWhite.mat` (shader legado de partícula) | `smoke.Play()` e `Stop()` a cada `FixedUpdate` | Quatro emissores por carro e partículas de 3 m: **muito overdraw** (≈200 partículas grandes por carro em drift). A quantidade não depende do ângulo de drift |
| Áudio do motor | `CarPhysics.AudioManager()`, `engineSound` (`engine-loop-1.wav`), `minPitch` 0.3, `MaxPitch` **3** | Pitch linear pela velocidade | Divide por `MaxSpeed`, não por `EffectiveMaxSpeed`, então o boost não sobe o motor. Pitch 3x soa como esquilo. Sem marchas, sem carga do acelerador e sem camada de rotação alta |
| Áudio do skid | `SkidSound` (`skid loop.wav`), volume 0.1, `mute` liga e desliga | Liga e desliga | Sem volume nem pitch proporcional ao drift, e corte seco |
| Câmera | `CM vcam1` no prefab do carro: `CinemachineTransposer` com `m_BindingMode` 1 e `X/Y/ZDamping` = **0**, `YawDamping` 1.5, `CinemachineHardLookAt`, lente `FieldOfView` **80** fixo | Câmera presa atrás do carro | Sem damping de posição, a câmera não "fica para trás" ao acelerar. Com FOV fixo e já largo, não há faixa para variar com a velocidade. Na prática a velocidade só aparece pelo cenário passando |
| Tremor | `Race/Util/CameraShaker.cs` na Main Camera dos mapas gerados (só neles; `GS_Level_00` e `Map` não têm) | Perlin, decaimento **linear**, global | Não usa trauma², então tremor pequeno e grande parecem iguais. Não atenua pela distância do epicentro (o passo do Colosso a 600 m sacode igual a um a 20 m). Sem opção de reduzir tremor. Usa `Time.time` |
| Pós-processamento | `Virtual Camera Profile.asset` via `CinemachinePostProcessing` na vcam | Em `Map`, `GS_Level_00` e `Garage` há `PostProcessLayer` (AA desligado) | **Nos 3 mapas novos não há `PostProcessLayer`** (`MapBuilder.CreateCamera` não cria), então nada roda. Onde roda, o perfil tem **AmbientOcclusion MSVO intensidade 0.84** (caro e com compute), ChromaticAberration sem `fastMode`, LensDistortion −15 e Bloom 1.71 sem `fastMode` |
| Boost | `Track/BoostPad.cs`: `speedBoostMultiplier` 1.6 por 1.6 s, `instantPush` 12 m/s | Funciona na física | `vfx` e `sfx` ficam **nulos** (o gerador não liga). A placa é uma caixa de cor sólida (`MapAssets.SolidMaterial("BoostPad")`). Sem FOV, sem chama no escapamento, sem som |
| Impacto em muro | Nada | | Não existe `OnCollisionEnter` no carro. Sem faísca, som ou tremor |
| Aterrissagem | Nada | | `grounded()` existe, mas ninguém detecta a transição de ar para chão |
| Ultrapassagem | `RaceHUD` mostra `positionText` "3/6" | Texto atualizado a cada quadro | Sem evento `PositionChanged`, sem pop nem som. O `RaceHUD.Update` monta strings a cada quadro (lixo para o GC no celular) |
| HUD | `Race/UI/RaceHUD.cs`: posição, volta, tempo, km/h em texto, banner de evento | Funcional | Sem velocímetro gráfico, contador de drift, indicador de boost, seta de perigo nem marcador de evento na borda da tela |

**Assets de FX da Synty que já estão no projeto e não são usados** (`Assets/External Assets/PolygonStreetRacer/Prefabs/FX/`): `FX_Skid_Smoke_White_01` / `_Dark_01` (200 partículas, emite por distância), `FX_Exhaust_Nos_01`, `FX_Exhaust_Backfire_01`, `FX_Impact_Sparks_Flat_01` / `_Sphere_01` (burst, 200 máx.), `FX_Direction_Arrows_Fast_01`, `FX_Confetti_Shot_01`, `FX_Engine_Smoke_01`, `FX_Vent_Steam_01`. Eles bastam para 70% do juice sem criar nada do zero.

### 1.2 O que falta para o drift e a velocidade parecerem épicos

- **Sensação de velocidade:** FOV que abre com a velocidade, câmera que recua um pouco ao acelerar e volta ao frear, linhas de velocidade e partículas de vento acima de ~70% da velocidade máxima, motor com marchas e vibração mínima constante em alta velocidade (trauma 0.05). Hoje nenhum desses existe.
- **Feedback de drift:** a quantidade de drift (ângulo entre a direção do carro e a velocidade) precisa guiar tudo de forma contínua: fumaça, volume e pitch do pneu, largura e opacidade da marca e rolagem da carroceria **para fora** da curva. Hoje tudo é ligado e desligado em 10 m/s laterais. Falta também a recompensa: contador de drift no HUD e um "estalo" ao fechar um drift longo (mini-boost, se o Ian quiser fazer a mecânica).
- **Boost:** chama azul no escapamento, FOV +8° em 0.15 s, chromatic aberration em pulso (só no perfil alto), whoosh, linhas de velocidade fortes e tremor curto (0.2). Hoje o boost acontece em silêncio.
- **Impacto:** faísca no ponto de contato, som metálico pela força do impulso, tremor por trauma e um "punch" de câmera. Sem hit-stop: em multiplayer não se para o tempo, então o impacto fica só na câmera local.
- **Aterrissagem:** mergulho da carroceria (squash de 3–5° no `BodyMesh`), poeira nas rodas, batida grave e tremor pela velocidade vertical. O salto da Rodovia Industrial pede isso mais que tudo.
- **Ultrapassagem:** pop "+1" no HUD com escala elástica, whoosh com doppler (o `AudioSource` já tem `DopplerLevel` 1) e, opcionalmente, linhas de vácuo (slipstream) atrás do carro da frente.

---

## 2. Plano de juice priorizado (impacto ÷ esforço)

Perfis de qualidade em `ProjectSettings/QualitySettings.asset`: Android e iPhone abrem em **Medium (índice 2)**. Uso três faixas abaixo: **Baixo** (Very Low, Low), **Médio** (Medium, High), **Alto** (Very High, Ultra).

### P0: consertos e ganchos (antes de qualquer efeito)

| # | O quê | Onde | Dono | Custo celular |
|---|---|---|---|---|
| 0.1 | **Material de atrito por carro**: no `Start`, `frictionMaterial = Instantiate(frictionMaterial)` e atribuir ao `SphereCollider` do `rb`. Sem isso, o drift de cada carro depende dos outros, e as configurações dos efeitos ficam erradas | `CarPhysics.cs` linhas 51 e 183 | **[CÓDIGO-Ian]** | zero |
| 0.2 | **API de estado para efeitos** em `CarPhysics` (ou num `CarFeelState` irmão), derivada só de estado observável para funcionar em IA e carro remoto: `bool IsGrounded` (cache de 1 raycast por `FixedUpdate`; hoje `grounded()` roda 3x por quadro, com `GetComponent` a cada chamada), `float Speed01` (sobre `EffectiveMaxSpeed`), `float SlipAngleDeg`, `float Drift01`, `bool IsBoosting` e `float Throttle` | `CarPhysics.cs` | **[CÓDIGO-Ian]** | ~0 (menos raycasts que hoje) |
| 0.3 | **Eventos em C#** no carro: `event Action<float> Landed` (velocidade vertical), `event Action<Vector3 point, Vector3 normal, float impulse> Impact` (de `OnCollisionEnter` no `SphereRB` e na carroceria), `event Action BoostStarted / BoostEnded`, `event Action<float> DriftEnded` (duração) | `CarPhysics.cs`, `BoostPad.cs` (chamar `car.NotifyBoost()`) | **[CÓDIGO-Ian]** | zero |
| 0.4 | **Sinais de corrida novos** em `RaceSignals`: `PositionChanged(participant, old, new)` e `CameraImpulse(Vector3 origem, float força, float raio)` para substituir o shake global | `Core/RaceSignals.cs`, `RaceDirector` | **[CÓDIGO-Ian]** | zero |
| 0.5 | Tirar `skidMark.materials[0]` do `FixedUpdate` (usar `sharedMaterial` mais o `colorGradient` do trail, ou `MaterialPropertyBlock`), e chamar `smoke.Play()` só na transição | `Gameplay/TiresFX.cs` | **[TA]** (é script de FX) | remove alocação por quadro × 4 rodas × N carros |
| 0.6 | Decidir o pós dos mapas: adicionar `PostProcessLayer` em `MapBuilder.CreateCamera` com um **perfil mobile novo** (sem AO, sem lens distortion; bloom em `fastMode`; color grading LDR por LUT), e deixar o perfil atual só no Alto | `Editor/MapGen/MapBuilder.cs` (`CreateCamera`), novo `Assets/Profiles/Race_Mobile.asset` | **[TA]** | Bloom fast ≈ 1–1.5 ms numa GPU intermediária; LUT ≈ 0.3 ms |

### P1: maior impacto, custo quase zero

| # | O quê | Onde | Gancho | Custo | Versão barata por perfil |
|---|---|---|---|---|---|
| 1 | **FOV pela velocidade e kick de boost**: base 64°, 78° na velocidade máxima, +8° em 0.15 s no boost e volta em 0.6 s (ease-out). Componente `SpeedCameraFX` na vcam escrevendo em `m_Lens.FieldOfView` (CM2: `CinemachineVirtualCamera.m_Lens`) | `Hatchback car.prefab` e `Sedan car.prefab` → `CM vcam1`; script novo em `Assets/Scripts/FX/` | `Speed01`, `BoostStarted` | zero | igual em todos (pode ser desligado com "reduzir movimento") |
| 2 | **Câmera com peso**: `ZDamping` 0.35, `YDamping` 0.2 e `YawDamping` 1.0 no Transposer, mais um offset lateral leve na direção do drift (`Drift01 × sinal × 0.6 m`) para a câmera "abrir" a curva | `CM vcam1` → componente `CinemachineTransposer` | `Drift01`, `SlipAngleDeg` | zero | igual |
| 3 | **Fumaça proporcional ao drift**: um sistema por eixo traseiro (2 em vez de 4), espaço World, `emission.rateOverTime = 40 × Drift01`, `startSize` 1.2–2, material em atlas com o shader `Mobile/Particles/Alpha Blended`. Partir de `FX_Skid_Smoke_White_01` | `Skid marks RL/RR` nos prefabs; `TiresFX.cs` | `Drift01`, `IsGrounded` | Médio: ≈60 partículas/carro | Baixo: 15 partículas e só no carro local. Médio: 40. Alto: 80 |
| 4 | **Áudio do motor e do pneu contínuos**: pitch por "marcha" (dente de serra em 5 faixas de `Speed01`, 0.8→1.6), volume pela carga (`Throttle`) e skid com `volume = Drift01²` e `pitch = 0.9 + 0.3 × Drift01`, com fade de 80 ms em vez de `mute` | `CarPhysics.AudioManager()` (ou `CarAudio` separado lendo o estado) | `Speed01`, `Throttle`, `Drift01` | zero | IA distante: limitar a 3 motores audíveis (prioridade pela distância) |
| 5 | **Boost visível**: `FX_Exhaust_Nos_01` no escapamento durante `IsBoosting`, flash nas placas com `FX_Direction_Arrows_Fast_01` no lugar da caixa sólida, whoosh one-shot | `BoostPad` gerado em `MapBuilder.BuildBoostPads`; escapamento no prefab do carro | `BoostStarted/Ended` | ~2 draw calls | Baixo: só a chama (10 partículas). Alto: mais pulso de chromatic aberration e radial blur |
| 6 | **Tremor por trauma e por distância**: `CameraShaker` passa a acumular `trauma` (0..1), usa `shake = trauma²`, decai com `Time.unscaledDeltaTime` e atenua por `1 − dist/raio`. Adicionar `ShakeScale` (0–1) para a opção de acessibilidade | `Race/Util/CameraShaker.cs` | `RaceSignals.CameraImpulse` (0.4) | zero | igual (escala do jogador) |

### P2: impacto alto, esforço médio

| # | O quê | Onde | Gancho | Custo | Versão barata |
|---|---|---|---|---|---|
| 7 | **Faíscas de raspada e batida**: pool de 4 `FX_Impact_Sparks_Flat_01` por cena, posicionados no `point` do impacto; som metálico com volume pelo impulso; trauma 0.15–0.5 | script `ImpactFX` no carro, pool em `Systems` | `Impact` (0.3) | burst de 20–40 partículas aditivas, ~1 draw | Baixo: 8 partículas, só no carro local |
| 8 | **Aterrissagem**: squash do `BodyMesh` (pitch −4° e volta com overshoot em 0.25 s) **num filho visual**, nunca no collider; poeira (8 partículas) e batida grave; trauma por `vy` | `Body` / `BodyMesh` no prefab | `Landed(vy)` | ~0 | igual, sem poeira no Baixo |
| 9 | **Linhas de velocidade**: um `ParticleSystem` preso à câmera, render Stretched Billboard, 20–40 partículas aditivas finas nas bordas da tela, emissão = `max(0, Speed01 − 0.7) × k`, mais forte no boost | filho da Main Camera | `Speed01`, `IsBoosting` | 1 draw call; overdraw baixo (finas, nas bordas) | Baixo: 10 partículas. Alto: mais o radial blur |
| 10 | **Marcas de pneu com pool**: trocar 4 `TrailRenderer` por carro por um `SkidMarkManager` global com malha em anel (ring buffer de ~1000 quads, 1 draw call para todos os carros) e alpha pela `Drift01`. O desbotamento fica pela idade do segmento, e não um `Clear()` geral | script novo em `Assets/Scripts/FX/`, material unlit | `Drift01`, ponto de contato da roda | 1 draw call total (hoje 4 por carro) | Baixo: 300 quads. Alto: 1500 |
| 11 | **HUD de feel**: velocímetro em arco (Image fill), contador de drift ("DRIFT 2.4s ×3"), pop "+1"/"−1" na posição, ícone de boost e **seta de perigo na borda da tela** para os eventos (ver seção 3) | `Race/UI/RaceHUD.cs` mais o canvas gerado em `MapBuilder` | `PositionChanged`, `DriftEnded`, eventos de aviso | Canvas: atualizar só ao mudar; separar textos dinâmicos num canvas próprio | igual |
| 12 | **Rolagem e pitch físicos da carroceria**: rolar por `carVelocity.x` (força lateral), não pelo input; mergulhar na frenagem | `CarPhysics.Visuals()` (visual) | já existe `carVelocity` | zero | igual |

### P3: polimento caro (só no perfil Alto)

| # | O quê | Custo | Observação |
|---|---|---|---|
| 13 | Motion blur do PPv2 | alto (2–4 ms no celular) | Só no Ultra. No Médio, preferir o radial blur próprio |
| 14 | Radial blur próprio (shader Built-in GLES3/Metal, 4–6 amostras, metade da resolução, intensidade por `Speed01`) | ~0.8–1.2 ms | Só no Alto e durante o boost |
| 15 | Chromatic aberration em pulso (boost, impacto grande) | ~0.5 ms com `fastMode` | Só no Alto |
| 16 | Reflexo molhado e spray de água na tempestade | ver seção 3.4 | |

### O que é de quem

- **Código do Ian (mecânica):** 0.1–0.4, a lógica de mini-boost por drift (se quiser), a pontuação de drift, `PositionChanged` e o agendamento determinístico dos eventos (seção 3.6).
- **Tech art:** todos os componentes de FX que **só leem** estado (`SpeedCameraFX`, `CarFXController`, `ImpactFX`, `SkidMarkManager`, `CarAudio`), os prefabs, materiais, perfis de pós, shaders e as mudanças de VFX nos blueprints.
- **Áudio (falta fonte):** o projeto precisa de pelo menos 12 one-shots (boost, impacto leve e forte, aterrissagem, whoosh, explosão, desmoronamento, passo do gigante, rugido, sirene, trovão, chuva em loop, metal caindo). Nenhum existe hoje.

---

## 3. Eventos grandiosos

### 3.1 Avaliação dos eventos existentes

Velocidade de referência: a IA percorre 245–331 m em 8 s logo após a largada (`ARQUITETURA_CORRIDA.md` §12), então uso ~40 m/s de cruzeiro.

| Evento | Aviso antes do impacto | Espetáculo visual | Som | Justiça | Custo e risco |
|---|---|---|---|---|---|
| **Colosso** (`BlueprintDowntown.BuildEvents`, `GiantRampageAction` + `CollapseStructureAction`) | Banner "ALGO ENORME ESTÁ VINDO..." + tremor 0.4, **ao mesmo tempo** que o gigante surge. O gigante anda ~350 m a 17 m/s (≈21 s) até `WP_1_IMPACT` | Placeholder `Character_Male_Hoodie_01` ×28 **sem animação**: desliza. `stepDust` = nulo, `collapse.dust` = vazio. Os pedaços caem como rigidbody, sem poeira nem flash | `stepSound` e `collapse.sound` = nulos. **Silêncio total** | O jogador cruza o viaduto (~0.30 da volta, ≈380 m) uns 10 s depois da largada da volta 2, **antes** da queda, e não vê o impacto. Quem vem ~10 s atrás (IA ou outro humano) está **em cima do viaduto** quando `removeColliders` desliga o chão; o `RespawnZone` só liga depois, e a barreira só aparece 0.3 s depois. Ninguém tem tempo de reagir | 11 rigidbodies de 2.600 kg, congelados em 8 s (ok). `Random.insideUnitSphere` no torque: não determinístico |
| **Carga solta** (`BlueprintHarbor`, `MoveObjectAction` + `SpawnHazardAction`) | Banner "O GUINDASTE ESTÁ PERDENDO A CARGA!" no mesmo quadro da queda. Não há sombra nem marca de onde cai | O guindaste inteiro gira −7° (a lança não se move sozinha). Os contêineres surgem a 34 m por `Instantiate` | Nenhum | Dispara na entrada da volta 2, mas o corredor fica em 0.45–0.51 da volta (≈710–810 m): a queda termina em ~4 s, com o jogador a ~150 m da largada. **Ninguém vê.** Um líder da IA ou humano dentro do corredor leva contêiner de 2.200 kg com impulso 2.600, sem aviso | `Instantiate` + `AddComponent<BoxCollider>` + `AddComponent<Rigidbody>` em tempo de jogo = **hitch** no celular. `Random.Range`, `Random.insideUnitCircle` e `Random.rotation`: posições diferentes em cada cliente |
| **Explosão do tanque** (`BlueprintOverpass`, `CollapseStructureAction` + `MoveObjectAction` + `SpawnHazardAction`) | Banner "EXPLOSÃO NO SETOR OESTE!" junto com a explosão | `revealObjects = FX_Bomb_01`, que é **uma malha (MeshRenderer) de bomba de pickup**, sem partícula. O caminhão de 900 kg é empurrado com força 3.200 (≈3.5 m/s, um empurrãozinho). Sem fogo, fumaça, flash, luz ou onda de choque | Nenhum | Fica em 0.77 da volta (≈1.180 m) e o jogador acabou de passar por ali; quando volta, só vê o entulho. O pórtico cai (`rotationOffset` −82° em 1.3 s) sem aviso | 10 `Instantiate` em 2 s (hitch). `Random` |
| **Tempestade** (mesmo blueprint, `WeatherAction`, última volta) | Banner "TEMPESTADE!" + tremor 0.6 | `FX_Rain_01` **parado em (120, 40, 150)** e escalado 12x: não segue a câmera, então a chuva só existe num canto do mapa. Escurece o sol para 0.45 em 4 s e liga névoa ExpSquared 0.012 (≈76% de névoa a 100 m) | Nenhum | Justo (vale para todos e avisa), mas a aderência cai para 0.72 sem nenhum feedback no carro (spray, reflexo, som) | `FX_Rain_01` = 2 sistemas com **1.200 + 8.000 partículas/s**, limite de 2.000 cada. Escalado 12x, é o pior caso de overdraw do projeto. Não tem versão por perfil |

**Conclusão:** a arquitetura de gatilho mais ação é boa e dá para reaproveitar tudo. O que falta é **(a)** um aviso que dê de 3 a 8 s ao piloto, **(b)** o espetáculo (VFX, som, luz, câmera), **(c)** um momento de disparo que coloque o jogador **diante** do evento e **(d)** determinismo.

### 3.2 Padrão comum a todos os eventos novos: o roteiro em 4 tempos

```
T-AVISO (5–10 s)  sinal distante: som grave, luz piscando, silhueta, seta no HUD
T-TELEGRAFO (2–3 s)  marca exata do perigo no chão + barreira fecha a entrada
T-0 IMPACTO       flash de luz (sol/ambiente), burst de VFX, impulso de câmera atenuado, som com duck da música
T+CONSEQUÊNCIA    pista muda (rota, entulho estático, zona de superfície), fumaça persistente barata
```

Ações novas sugeridas (herdam `TrackAction`, ficam em `Assets/Scripts/Race/Events/`):

| Ação | Faz | Dono |
|---|---|---|
| `TelegraphAction` | Liga um decal pulsante no chão (quad unlit aditivo com `_Time` no shader, 1 draw), uma luz emissiva piscando (sem luz real: material emissivo com bloom) e a seta na borda da tela no HUD por N segundos | TA (visual) + Ian (sinal para o HUD) |
| `PlayFXAction` | Toca um `ParticleSystem` de um **pool** pré-aquecido num ponto, com variante por perfil de qualidade | TA |
| `LightPulseAction` | Curva de intensidade e cor no sol (`Light`) e em `RenderSettings.ambientLight` (flash de explosão ou relâmpago). Limite de 3 flashes por segundo (WCAG 2.3.1) e opção de reduzir flashes | TA |
| `CameraImpulseAction` | `RaceSignals.CameraImpulse(origem, força, raio)`, com atenuação pela distância à câmera local | TA (depende de 0.4) |
| `AudioCueAction` | One-shot 3D com rolloff, mais duck da música por 1–2 s | TA |
| `AnimateRigAction` ou **`PlayTimelineAction` (já existe)** | Coreografia cosmética (gigante, guindaste, caminhão voando) feita em **Timeline/Animator**, sem rigidbody | TA |
| `ScheduledPhaseAction` | Dispara as ações num **tempo de corrida absoluto** (ver 3.6) | **Ian** |

### 3.3 Eventos propostos

#### E1. O Colosso derruba o viaduto (Downtown): versão justa e visível

**Gatilho:** em vez de "jogador entra na volta 2", usar "o **líder** entra na zona Z" (`OnZoneEnter`, ~900 m antes do viaduto na volta 2) ou um `RaceTime` fixo calculado. O impacto deve cair quando o líder estiver a ~250 m do viaduto, para que ele **veja de frente**.

| Tempo | O que acontece | VFX / luz / câmera / som |
|---|---|---|
| T−20 s | O gigante surge no horizonte (já existe `Spawn` em 520,400) | Passo: `stepDust` (12 partículas de poeira em atlas) + batida grave 3D (rolloff até 800 m) + trauma 0.08 atenuado. Seta "!" na borda da tela apontando para ele. **Animação de caminhada** (Mixamo ou mech Synty) no lugar do deslize |
| T−8 s | Ele para diante do viaduto e ruge | Rugido (duck da música). Sirene na rua. `LightPulseAction` leve (céu 10% mais escuro, como uma sombra) |
| T−4 s | **Telegrafo:** o portão do desvio abre e a barreira do viaduto **fecha a entrada** (move `ToggleRouteAction` para antes do impacto) | `TelegraphAction`: faixa vermelha pulsante na entrada do viaduto + luzes de obra piscando. Banner "VIADUTO VAI CAIR! DESVIO →". Poeira caindo dos pilares (2 emissores × 10 partículas) |
| T−4…0 s | Quem já está sobre o viaduto tem 4 s para sair (vão de ~100 m a 40 m/s ≈ 2.5 s) | Rachaduras: troca do material do tabuleiro por uma variante com textura rachada (o gerador `MapAssets` cria a variante) |
| T0 | Soco do gigante; o vão desaba | **Timeline** com a queda animada dos 11 pedaços (cosmética, sem colisão com carros). Flash de poeira: 1 sistema de 30 partículas grandes, mas **poucas camadas** (2–3 de profundidade). Impulso de câmera 0.8, raio 400 m. Estrondo mais estalo de concreto. Luz: o sol cai 15% por 0.2 s |
| T+1…8 s | Nuvem de poeira assenta | 1 sistema de 8 partículas lentas (fumaça persistente), apagado depois de 20 s. Escombros finais = malha estática já presente (`revealObjects`) |
| Consequência | Desvio pela rua de baixo pelo resto da corrida | `RespawnZone` ligado já em T−4 (não depois) |

`TrackAction` reaproveitadas: `GiantRampageAction` (só o caminho, ou trocar por `PlayTimelineAction`), `CollapseStructureAction` (só `removeColliders`, `hide/reveal`; desligar a física dos chunks ou usá-la em layer sem colisão com `Vehicle`), `ToggleRouteAction`, `ActivateObjectsAction`, `AnnounceAction`. Novas: `TelegraphAction`, `PlayFXAction`, `CameraImpulseAction`, `AudioCueAction`, `LightPulseAction`.

**Orçamento:** pico de +6 draw calls e ≤ 80 partículas vivas; o gigante skinned com ≤ 8k triângulos e 1 material; 0 luzes em tempo real. Baixo: sem rachadura, poeira pela metade e queda com 5 pedaços.

#### E2. Chuva de contêineres (Harbor): slalom telegrafado

**Gatilho:** o líder entra a ~600 m do corredor na volta 2.

| Tempo | O que acontece | VFX / luz / câmera / som |
|---|---|---|
| T−8 s | O guindaste **gira a lança** sobre a pista (Animator na lança, não no guindaste inteiro) | Rangido metálico 3D, alarme. Seta de perigo no HUD |
| T−3 s | **Telegrafo:** 5 círculos vermelhos pulsantes no asfalto, nas posições **fixas** de queda, deixando um caminho em zigue-zague livre | `TelegraphAction` × 5 (1 material, instanciado: 1 draw com GPU instancing). Sombra fake crescendo (quad preto alfa que aumenta conforme o contêiner desce) |
| T0…T+2 s | Os contêineres caem um a um (0.35 s entre eles) em pontos pré-definidos | Animação **cinemática** por curva (queda com aceleração) até a posição final. No toque: anel de poeira (10 partículas), faísca (12), clang, impulso 0.4 atenuado |
| Consequência | Corredor vira slalom; o atalho do galpão abre | Contêineres já existem na cena desativados (sem `Instantiate`); o collider estático liga no toque |

Reaproveitar `MoveObjectAction` (a lança), `ToggleRouteAction` e `AnnounceAction`. **Trocar** `SpawnHazardAction` por uma `DropPlacedAction` nova (objetos pré-colocados, posição final fixa, curva de queda, sem `Random`). Assim fica justo (o piloto vê onde cai) e determinístico.

**Orçamento:** +7 draw calls no pico, ≤ 60 partículas, zero alocação em tempo de jogo.

#### E3. Explosão do caminhão-tanque (Overpass): da bomba de pickup a uma explosão de verdade

| Tempo | O que acontece | VFX / luz / câmera / som |
|---|---|---|
| T−10 s | O tanque está vazando e pegando fogo no acostamento | Coluna de fumaça preta **visível de longe** (6 partículas grandes e lentas; 1 draw). Faíscas (8). Chama em flipbook (atlas 4×4, 1 quad). Alarme de caminhão |
| T−3 s | **Telegrafo** | Chama cresce, o material do tanque pisca vermelho emissivo, chiado de pressão subindo de pitch, círculo de perigo no asfalto onde o pórtico vai cair |
| T0 | Explosão | Bola de fogo em **flipbook aditivo** (2–3 quads com atlas 8×8, ~0.8 s), anel de choque no chão (1 quad que escala), 20 detritos pequenos, `LightPulseAction`: sol e ambiente laranja por 0.3 s (substitui luz pontual real). Impulso de câmera 1.0, raio 300 m. Explosão com cauda longa e duck da música. O caminhão voa num **arco animado** (Timeline) até o ponto final |
| T+0.5 s | O pórtico cai na faixa marcada | `MoveObjectAction` existente; poeira e faísca no toque |
| Consequência | Destroço do caminhão em chamas (fogo barato contínuo: 1 flipbook + 4 partículas de fumaça) e entulho estático. `SurfaceZone` com óleo (aderência 0.6) ao redor | Decal de mancha queimada no asfalto (1 quad) |

Substituir `FX_Bomb_01` por um prefab novo `FX_Explosion_Tanker` (em `Assets/Prefabs/FX/`). Reaproveitar `CollapseStructureAction` (só hide/reveal), `MoveObjectAction` e `SurfaceZone` (via `ActivateObjectsAction`). Trocar `SpawnHazardAction` por entulho pré-colocado.

**Orçamento:** pico de 8 draw calls, ≤ 50 partículas (os flipbooks dão o volume sem overdraw de muitas camadas), 0 luzes reais. Baixo: bola de fogo em 1 quad, sem anel e com 8 detritos.

#### E4. Tempestade com relâmpagos (Overpass, última volta)

| Tempo | O que acontece | VFX / luz / câmera / som |
|---|---|---|
| T−15 s | Nuvens escuras chegam | `WeatherAction` atual (sol, ambiente, névoa) começa antes. Trovão distante. A névoa sobe **gradualmente** (hoje entra de uma vez) |
| T0 | Começa a chuva | **Chuva presa à câmera**: 1 sistema em espaço local, volume de 30×20×30 m à frente da câmera, stretched billboard fino. Baixo 150, Médio 400, Alto 800 partículas vivas (hoje o limite é 4.000 e a escala 12x). Respingos no asfalto: 1 sistema com 30 partículas perto da câmera. **Spray dos pneus** reaproveitando a fumaça de drift com tinta cinza-azulada e `rate = Speed01` |
| T+periódico | Relâmpagos em horários **fixos** (semente = id do evento) | `LightPulseAction` (2 picos em 0.15 s, no máximo 3 flashes/s), raio como quad emissivo de 0.1 s no céu, trovão com atraso proporcional à distância |
| T+40 s (opcional) | Raio atinge um outdoor ou torre, que cai numa faixa | `TelegraphAction` com 2 s de faíscas e zumbido antes; `MoveObjectAction` para a queda |
| Consequência | Pista molhada, aderência 0.72 | Propriedade global de shader `_Wetness` no asfalto gerado: escurece o albedo e sobe o specular (variante do material em `MapAssets.cs`/`RoadArt.cs`, sem textura nova). Poças = `SurfaceZone` + quad de reflexo falso (matcap) |

**Ponto de performance:** com névoa de densidade 0.012 nada fica visível além de ~150 m, então **reduzir o `farClipPlane` da vcam de 1000 para 250 durante a tempestade** corta grande parte dos ~650–1.050 renderers visíveis. A tempestade pode sair **mais barata** que a pista seca.

#### E5. O salto épico (Overpass, toda volta): evento de pilotagem

O `Trigger_JumpApproach` já existe (`oneShot = false`, banner "SALTO!").

| Tempo | O que acontece | Efeito |
|---|---|---|
| Rampa | Placas de seta piscando (`FX_Direction_Arrows_Fast_01`) e asfalto listrado | já marcado com concreto listrado |
| Decolagem | `IsGrounded` passa a falso acima de 60% da velocidade | FOV +6°, câmera sobe 0.5 m e recua (damping), motor sobe 10% de pitch (roda livre), vento |
| No ar | **Sem câmera lenta global** (quebra o multiplayer). No máximo uma "câmera lenta" local só da câmera: FOV estreitando 4° e vinheta, ou nada | linhas de velocidade suspensas |
| Aterrissagem | `Landed(vy)` | squash da carroceria, poeira, batida, trauma 0.35, faísca se `vy` for grande. Pop no HUD "SALTO 42 m" (opcional, mecânica do Ian) |

Ações: o `TrackEventTrigger` existente; o resto é juice do carro (itens 1, 8 e 9).

### 3.4 Orçamento consolidado dos eventos (celular, perfil Médio)

| | Draw calls extras no pico | Partículas vivas no pico | Luzes reais | Alocação em tempo de jogo |
|---|---|---|---|---|
| E1 Colosso | +6 | 80 | 0 | 0 (pool e Timeline) |
| E2 Contêineres | +7 | 60 | 0 | 0 |
| E3 Explosão | +8 | 50 | 0 | 0 |
| E4 Tempestade | +3 (chuva, respingo, raio) | 400 + 30 | 0 | 0 |
| E5 Salto | +2 | 40 | 0 | 0 |

Regra: **pré-aquecer** todos os sistemas de partícula e shaders do evento no `Loading` (tocar uma vez fora da tela ou usar `ShaderVariantCollection.WarmUp`), senão o primeiro disparo dá hitch no celular.

### 3.5 Áudio dos eventos

Nenhum evento tem som hoje. Mínimo por evento: 1 aviso distante, 1 telegrafo e 1 impacto, com duck da trilha (`GasolineTheme.mp3`) por 1.5 s e rolloff 3D longo (300–800 m). Uma `AudioMixer` com grupos Música, Motores, SFX e Eventos faz o duck sem código (snapshot).

### 3.6 Determinismo para o multiplayer (código do Ian)

Problemas atuais:
1. `MapStateMachine.EvaluateTransitions` com `LapCompleted` usa `director.LocalPlayer`, e o `TrackEventTrigger.OnLap` usa `followPlayerLap = true`: **cada cliente dispara o evento numa hora diferente.** O viaduto cai às 1:10 num aparelho e às 1:25 no outro.
2. `WaitForSeconds` e `Time.deltaTime` nos `delay` e corrotinas acumulam desvio entre aparelhos.
3. `Random.*` em `CollapseStructureAction` (linha 80 do arquivo) e `SpawnHazardAction` (linhas 54, 58, 61, 80).
4. Rigidbodies de entulho com colisão em carros = física divergente por cliente.

Proposta:
- **O host decide e transmite** `EventScheduled(eventId, raceTimeT0)`, ou o evento é **fixado no `RaceTime`** a partir de um gatilho do líder calculado pelo host. Cada cliente agenda tudo relativo a `T0` no relógio de corrida sincronizado (`RaceDirector.RaceTime`), e não por `WaitForSeconds`.
- `TrackAction` ganha `Fire(double t0)` e um `ScheduledPhaseAction` que executa cada ação em `t0 + delay`. Se o cliente entrou atrasado, **pula** o cosmético que já passou e aplica o estado final (rota, colisores).
- **Duas camadas por evento:** *jogo* (colisores, rota, barreiras, zonas), aplicado em tempos exatos e idêntico em todos; *cosmético* (pedaços caindo, poeira, fogo, câmera), local, em layer sem colisão com `Vehicle`, podendo variar por perfil de qualidade.
- Toda aleatoriedade cosmética usa `new System.Random(hash(eventId))`, e tudo que tem colisão fica em posição **pré-definida no blueprint**.

---

## 4. Pontos de performance mobile que já ameaçam o projeto

Medições: as do `ARQUITETURA_CORRIDA.md` §12 (desktop e censo de frustum) mais a leitura direta de assets e configurações nesta análise. **Nada rodou em celular.** No Editor, o `stats_get` em edit mode devolveu 0 draw calls (sem render ativo), então não há número de GPU novo. As render textures carregadas somam 270 MB (9 RTs), valor do Editor que não vale para o aparelho.

| # | Ameaça | Evidência | Severidade | Ação |
|---|---|---|---|---|
| 1 | **Draw calls e triângulos muito acima do orçamento** (alvo < 150 DC, < 300k tri) | Censo de frustum: 638–1.304 submeshes visíveis (pior: 2.044 na Doca Sul) e 0.52–1.43 M triângulos visíveis | **Crítica** | As três alavancas do doc (sombra off em props pequenos, Batching Static na árvore inteira, box collider), mais LOD e culling por distância (`Camera.layerCullDistances` para props pequenos a 120 m) e far clip de 1000 para ~400 m com névoa |
| 2 | **Sombras em tempo real Soft em tudo** | `MapBuilder.cs` linha 143: `light.shadows = LightShadows.Soft`; o Medium (padrão do Android e iOS) tem `shadows: 1`, distância 20; 100% dos renderers projetam sombra | Alta | Sombras só no Alto. No Médio, blob shadow (quad) sob os carros. Cenário baked ou sem sombra |
| 3 | **Perfil de pós caro** onde há `PostProcessLayer` | `Virtual Camera Profile.asset`: AO MSVO 0.84, CA sem fast, LensDistortion, Bloom 1.71 sem fast (em `Map`, `GS_Level_00`, `Garage`) | Alta (se for para os mapas) | Perfil mobile: Bloom fast + LUT, nada mais. AO nunca no celular |
| 4 | **Chuva com overdraw extremo** | `FX_Rain_01`: 1.200 + 8.000 partículas/s, `maxNumParticles` 2.000 ×2, escalado 12x | Alta (última volta da Rodovia) | Chuva presa à câmera, 150/400/800 por perfil (seção 3.3, E4) |
| 5 | **Fumaça e trails por carro** | 4 sistemas × 50/s × `startSize` ~3 por carro (6 carros), 4 `TrailRenderer` com shader **Standard** iluminado por carro (24 trails) | Média→Alta em drift coletivo | 2 sistemas por carro, World, rate pela `Drift01`, tamanho menor, shader mobile. Skid marks num único ring buffer |
| 6 | **Alocação por quadro (GC)** | `TiresFX.FixedUpdate`: `skidMark.materials[0]` (aloca array e instancia material) × 4 × N carros; `RaceHUD.Update`: concatenação de strings em 4 textos por quadro; `CarPhysics.grounded()`: `GetComponent<SphereCollider>()` 2x por chamada, ~3 chamadas por quadro por carro | Média (picos de GC = travadas) | itens 0.2 e 0.5; o HUD só atualiza o texto quando o valor muda |
| 7 | **Hitch de `Instantiate` nos eventos** | `SpawnHazardAction`: até 10 `Instantiate` + `AddComponent` em 2–4 s; partículas e shaders de evento sem aquecimento | Média | objetos pré-colocados e pool; warm-up no loading |
| 8 | **Frame rate não definido** | Não há `Application.targetFrameRate` no código (busca no projeto), e o Medium tem `vSyncCount: 1`. No celular o jogo trava em 30 fps | Decisão de produto | Confirmar com o Ian: 60 no Médio/Alto e 30 no Baixo. Isso dobra o orçamento de CPU de qualquer efeito |
| 9 | **Áudio** | 6 carros × 2 loops 3D (motor e skid, `MaxDistance` 500, skid tocando mudo o tempo todo), `engine-loop-1.wav` de 2.3 MB em WAV | Baixa | Limitar vozes (`AudioSettings` 24), `Compressed In Memory` ou Vorbis no celular, parar o skid em vez de mutar |
| 10 | **Colisores** | 4.045 convexos de malha no Centro (doc §12) | Média (CPU de física) | box colliders (trabalho do gerador) |

Outras observações da leitura do Editor:
- O console tem 6 `NullReferenceException` em `RaceDirector.Update` (linha 111, `_machine` nulo) e `AIDriver.Update` (linha 104), provavelmente ligados à sessão de edição em andamento do level designer. Vale conferir depois que ele terminar: é sinal de `Update` rodando antes de `Awake`/`Start` ter montado a máquina.
- A cena de demo baseada em `GS_Level_00` e a antiga `Map` **não têm `CameraShaker`**: os tremores pedidos por `RaceSignals.RaiseCameraShake` não fazem nada nelas.
- O ambiente da Downtown (ativo): skybox procedural, ambiente Flat, névoa ExpSquared 0.00085 e 1 só luz (a direcional), o que está correto para o celular.

---

## 5. Ordem sugerida de execução

1. **Ian:** 0.1 (atrito por carro), 0.2 e 0.3 (estado e eventos do carro), confirmar o alvo de fps.
2. **TA:** 0.5, 0.6 (perfil mobile), itens 1–6 (FOV, câmera, fumaça, áudio contínuo, boost, trauma). É quase tudo ajuste de prefab mais 2–3 scripts de leitura, e muda a sensação do carro na hora.
3. **TA:** as três alavancas de performance do gerador e a chuva presa à câmera, **antes** de pôr mais VFX nos eventos.
4. **Ian + TA:** agendamento determinístico (3.6), `TelegraphAction` e `PlayFXAction`, e depois E3 (o mais barato e que mais melhora, pois hoje é uma bomba de pickup), E1, E2, E4 e E5.
5. Medir num aparelho intermediário (perfil Médio) antes e depois de cada etapa: draw calls, partículas vivas e ms de GPU no pico de cada evento.

---

## 6. Implementado em 15/12

Tudo do lado do tech art, **sem tocar** em `CarPhysics.cs`, `RaceSignals.cs`, na lógica do `BoostPad.cs`, em `MultiplayerValidate/` nem em `targetFrameRate`. Nada mexe em `Time.timeScale`, física, lógica da corrida ou rede. Não houve commit.

### 6.1 Ponte de leitura (no lugar de 0.2 e 0.3 do Ian)

- `Scripts/FX/CarFeelState.cs` + `CarCollisionRelay.cs`: estado só de leitura do carro, montado a partir do Rigidbody, do transform e dos campos públicos do `CarPhysics`.
  - Propriedades: `IsGrounded`, `Speed01`, `SlipAngleDeg`, `Drift01`, `DriftTime`, `IsBoosting`, `Throttle`, `AirTime`, `Participant`, `IsLocalPlayer`.
  - Eventos: `Landed(vy)`, `Impact(ponto, normal, dv)`, `BoostStarted`, `BoostEnded`, `DriftEnded`.
  - O relay de colisão fica na esfera.
  - **Quando o Ian fizer 0.2 e 0.3**, o corpo dessa classe vira repasse (comentário no topo do arquivo). A API pública não muda e nenhum efeito precisa ser reescrito.
- Todos os efeitos abaixo leem **só** o `CarFeelState`.

### 6.2 P0

- **0.5 `TiresFX.cs` (SkidMarks):**
  - Sem alocação por frame: gradiente fixo e nenhum acesso a `material` no Update.
  - Play e Stop só na transição.
  - Marcas com Drift01 > 0.18 no chão.
- **0.6 Pós-processamento:**
  - Perfis `Profiles/Race_Mobile.asset` (Bloom fastMode 0.85, grading LDR leve, vinheta 0.22) e `Race_High.asset` (Bloom normal e CA para o pulso do boost).
  - `PostProcessLayer` criado em `MapBuilder.CreateCamera` → `Editor/FX/MapFX.SetupCamera`.
  - `Scripts/FX/PostFXQuality.cs` escolhe por faixa: Baixo = sem pós, Médio = Mobile, Alto = High com pulso de CA no boost (0.35).
  - O `CinemachinePostProcessing` antigo da vcam (AO MSVO, distortion) foi desligado.

### 6.3 P1 (itens 1–6)

| # | O quê | Onde |
|---|---|---|
| 1 | FOV 64→78 pela velocidade, mais um kick de 8° no boost | `Scripts/FX/SpeedCameraFX.cs` (na CM vcam1) |
| 2 | Damping do Transposer (X 0.25, Y 0.2, Z 0.35, Yaw 1.0) e offset lateral no drift | `SpeedCameraFX.cs` |
| 3 | Fumaça proporcional ao drift: 2 sistemas por carro (rodas traseiras), shader `Mobile/Particles`, taxa e máximo por faixa (14/30/50 × drift; máx. 10/24/45); no Baixo, só o carro local emite | `TiresFX.cs`, materiais em `Materials/FX` |
| 4 | Áudio contínuo: motor com 5 marchas em dente de serra, pitch e volume por acelerador, e skid ∝ Drift01²; só o carro local e os 3 mais próximos tocam | `Scripts/FX/CarAudio.cs`. O áudio antigo do prefab foi **desligado** (`enabled = false`), não apagado |
| 5 | Boost visível: Synty `FX_Exhaust_Nos_01` duplo no escape, setas Synty ciano no pad e flash | `Scripts/FX/CarBoostFX.cs`, `MapFX.DecorateBoostPad` |
| 6 | `CameraShaker` com trauma², tempo real (unscaled), queda e atenuação por distância (`ImpulseAt`). A API de `RaceSignals.CameraShakeRequested` foi mantida | `Scripts/Race/Util/CameraShaker.cs` |

### 6.4 P2 (itens 7, 8, 9 e 12)

- **7.** Faíscas de batida com pool: `FXPool.cs` + `CarImpactFX.cs` (Synty `FX_Impact_Sparks_Flat_01`, até 90 m; no Baixo só o carro local, com 8 partículas).
- **8.** Squash na aterrissagem: `CarBodyFeel.cs`. É uma mola em pitch e queda no filho **visual** do BodyMesh, com poeira das traseiras.
- **9.** Speed lines presas à câmera: `SpeedLinesFX.cs` + `Prefabs/FX/FX_SpeedLines`. Começam a partir de 70% da velocidade e vão ao máximo no boost; máximo de 10/25/40 partículas por faixa.
- **12.** Body roll (±4°) e mergulho na frenagem (2°) no mesmo `CarBodyFeel`, sem tocar no `CarPhysics`.

### 6.5 Momentos de câmera (pedido extra do Ian)

`Scripts/FX/CameraMoments.cs` é uma `CinemachineExtension` na CM vcam1, ao lado do `SpeedCameraFX`.
- Só cliente: não toca em `Time.timeScale` nem na física.
- Gatilhos: `CarFeelState` + `RaceSignals` (`RaceStarted`, `ParticipantFinished`), só leitura.

| # | Momento | Como |
|---|---|---|
| 1 | Contagem regressiva | vcam extra `CM_Moments_Orbit` (prioridade +50) orbitando o carro a 38°/s; no GO, blend EaseInOut de 0.9 s de volta e zoom-in de 7° |
| 2 | Boost | dolly 1.3 m para trás e 0.3 m para baixo (entra em 0.18 s, sai em 0.9 s), somado ao FOV kick do item 1 |
| 3 | Drift longo | dutch de até 3.5° para o lado da curva depois de 0.45 s de drift, somado ao offset lateral do item 2 |
| 4 | Aterrissagem e batida forte | punch de mola na posição e no FOV (o trauma continua no shaker) |
| 5 | Evento grande | **look-at assist** em vez de tirar o controle. O `TelegraphAction` (novo campo `cameraAssist`, padrão ligado) chama `CameraMoments.FocusDanger()`, e a câmera vira até 14° para o perigo durante o telégrafo, mais 0.8 s. Só vira se o perigo estiver a menos de 80° da frente e a menos de 450 m. Funciona no Colosso (E1) e no tanque (E3) sem gerar as cenas de novo |
| 6 | Ultrapassagem | micro-zoom de 3.5° e "pop" de escala no texto de posição do `RaceHUD` (o HUD só é lido: escala do RectTransform, sem editar o script) |
| 7 | Chegada | órbita de vitória lenta (22°/s) com blend de 1.2 s atrás da tela de resultados |

- **Reduzir movimento:** `FXQuality.ReduceMotion` (salvo em PlayerPrefs `gasoline.reduceMotion`) muda `Motion` para 0.35 e `Shake` para 0.3. Escala o dolly, o dutch, o punch, o zoom, o assist, a velocidade das órbitas e o tremor. A UI de opções só precisa ligar essa propriedade.
- **Fora do escopo:**
  - **Câmera lenta** na chegada: precisaria de `timeScale`, o que quebra o multiplayer.
  - **Picture-in-picture e câmera de evento** que tira o controle: em corrida isso atrapalha. Escolhi o assist.
  - **CinemachineImpulse:** não usei. O `CameraShaker` com trauma já cobre o caso, e um segundo sistema de tremor duplicaria o ajuste.
  - **Ultrapassagem:** implementada, mas não capturei screenshot do momento.

### 6.6 Performance

- **Sombras por qualidade:** níveis 0–3 sem sombras; 4–5 com All e distância de 80.
- **Gerador (`MapFX.OptimizeDecor`):**
  - Sem sombra em renderers menores que 4 m.
  - LOD só de corte (0.012) em props de até 10 m.
  - Batching Static e Occludee Static recursivos.
  - Objetos que os eventos movem ficam de fora.
  - No Overpass: 2139 renderers sem sombra, 1329 LODGroups e 2195 objetos estáticos.
- **Chuva presa à câmera:** `CameraAttachedFX.cs`, com caixa de 34×34 m, até 150/400/800 partículas vivas por faixa e splash desligado no Baixo.
- **Prewarm** dos FX de evento (`FXPrewarm.cs`) para não travar no primeiro uso.
- **Medições** (Editor, demo com 6 carros):
  - **Ultra:** ~780–1000 draw calls (pico de 1684), ~365–480 batches, pico de 411 partículas.
  - **Médio:** 343–538 draw calls, 171–247 batches, 122 SetPass, 0 shadow casters, ~5.5 ms por frame.
  - O cenário continua sendo o gargalo: segue acima da meta de 150 draw calls (ver o item 4 do relatório).

### 6.7 Eventos

- **E3, explosão do tanque (Overpass), em `BlueprintOverpass.cs`:**
  - A FX_Bomb foi removida.
  - Fases: Clean → **Armed** (volta 2: fogo no tanque, aviso e gatilho de aproximação armado) → Explosion.
  - A explosão segue esta sequência:
    1. Telégrafo de 2.6 s: anéis de perigo, tanque piscando em vermelho e flare.
    2. Explosão (`Prefabs/FX/FX_Explosion_Tanker`): flash, fireball, fumaça, detritos e anel de choque.
    3. Pulso de luz.
    4. `CameraImpulse` com atenuação por distância.
    5. O pórtico cai em +0.5 s.
  - Testado em play mode: o telégrafo dispara no gatilho, a explosão vem 2.8 s depois e há 0 erros.
- **E1, Colosso (Downtown), em `BlueprintDowntown.cs`:**
  - Telégrafo de 3.8 s: anéis no vão e pilares condenados piscando.
  - Poeira de passo e de colapso, impulse com raio de 450 e pulso de luz.
  - Fontes de áudio prontas, sem clipes.
- **Ações novas** (`Scripts/FX/Events/`): `TelegraphAction`, `PlayFXAction`, `LightPulseAction`, `CameraImpulseAction` e `AudioCueAction`.

### 6.8 Ferramentas e regeneração

- `Gasoline/FX/Aplicar tech art...` (`Editor/FX/GasolineFXSetup.cs`) gera:
  - texturas procedurais (sem compressão, para não ficar alfa residual nas bordas da fumaça);
  - materiais mobile, perfis e prefabs de FX;
  - a configuração dos prefabs `Prefabs/Car/Hatchback car` e `Sedan car`. São prefabs do projeto, não da Synty, e a variante [Online] herda tudo. Nenhum original da Synty foi editado.
- Downtown, Harbor, Overpass e a Demo foram geradas de novo com 0 erros e 0 avisos.

### 6.9 Teste

- Demo em play mode com piloto automático (Ultra), corrida completa de 3 voltas, mais uma rodada extra só da contagem e do GO: **0 erros e 0 avisos**.
- Overpass até a volta 2 com a explosão: **0 erros**.
- Todos os momentos de câmera dispararam e foram capturados, menos a ultrapassagem (sem screenshot).

### 6.10 Ficou de fora (e por quê)

- **0.1–0.4:** são código do Ian.
- **P2.10, pool de marcas de pneu, e P2.11, HUD:** não deu tempo. O HUD é do Ian; só fiz o "pop" da posição.
- **P3, motion blur e radial blur:** só existe o pulso de CA, porque o resto é caro no celular.
- **E2 e os raios do E4:** não feitos. A chuva já está presa à câmera.
- **Animação de caminhada do Colosso e seta de perigo no HUD:** a seta precisa de sinal do Ian.
- **Passo do Colosso:** o tremor continua global (o `GiantRampageAction` não foi editado).
- **Blob shadow no Médio:** não feito.
- **Cenas antigas (Map, GS_Level_00, Garage):** perdem o pós da vcam, porque o `CinemachinePostProcessing` foi desligado no prefab. Elas não passam pelo `MapFX.SetupCamera`.

### 6.11 Depende do Ian

- **0.1:** material de atrito compartilhado.
- **0.2 e 0.3:** estado e eventos do carro no `CarPhysics`. Com isso o `CarFeelState` vira repasse, e o `BoostPad` passa a avisar o carro (hoje o boost é detectado por `speedBoostMultiplier > 1.01`).
- **0.4:** sinais `CameraImpulse` e `PositionChanged` no `RaceSignals`. Hoje a ultrapassagem é detectada lendo `racePosition`.
- **Alvo de fps:** `targetFrameRate` não foi definido.
- **Determinismo dos eventos para o multiplayer:**
  - gatilho pelo líder e `zoneRequiresPlayer` (o gatilho do tanque usa o jogador local);
  - `Random` no Collapse e no SpawnHazard;
  - agendamento por RaceTime.
- **Sons que faltam** (campos e fontes já prontos, nenhum arquivo foi inventado):
  - carro: boost (whoosh), batida leve, batida pesada, aterrissagem, ultrapassagem (whoosh);
  - tanque e cenário: chiado de pressão do tanque, explosão, desabamento, metal caindo;
  - Colosso: passo e rugido;
  - ambiente: sirene, trovão, loop de chuva.

### 6.12 Screenshots (`Assets/Docs/Screenshots/`)

- **Feel do carro:** `techart_largada.png`, `techart_drift_fumaca.png`, `techart_drift_fumaca_2.png`, `techart_boost.png`
- **E1, Colosso:** `techart_colosso_telegrafo.png`, `techart_colosso_queda.png`
- **E3, tanque:** `techart_E3_telegrafo.png`, `techart_E3_explosao.png`, `techart_E3_depois.png`
- **Momentos de câmera:** `techart_cam_intro_orbita.png`, `techart_cam_go_blend.png`, `techart_cam_boost_dolly.png`, `techart_cam_drift_dutch.png`, `techart_cam_evento_lookat.png`, `techart_cam_vitoria_orbita.png`
