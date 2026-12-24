# Gasoline: mecânicas que valem a pena desenvolver

*Relatório do agente mechanics-inventor (15/12/2026). Só leitura: nada no projeto foi alterado pelo agente. Fontes no final.*

---

## 1. O que já existe e o que cada sistema permite

### 1.1 Física e drift (`Gameplay/CarPhysics.cs`)

- Carro de esfera: um `Rigidbody` esférico empurra o corpo. Prefabs com `movementMode: 0` (Velocity), `MaxSpeed 100`, `accelaration 20`, `turn 10`.
- **O drift surge da física, não é um estado.** Não existe variável "estou derrapando", ângulo de drift nem carga. O único sinal é `Mathf.Abs(carVelocity.x) > 10`, usado para som e marca de pneu. No modo Velocity o freio de mão só corta a aceleração.
- Pontos de extensão prontos: `speedBoostMultiplier`, `gripMultiplier`, `EffectiveMaxSpeed`, `canMove`, `inputProvider`.
- **Problema 1 (bloqueia mecânicas por carro):** todos os prefabs de carro usam o mesmo asset `Assets/Materials/Friction.physicMaterial`, e o `FixedUpdate` escreve `frictionMaterial.dynamicFriction` todo tick. Com vários carros, vale o atrito do último processado para todos, e no Editor isso altera o asset em disco durante o Play.
- **Problema 2 (bloqueia o drift no celular):** `InputManager.GetJump()` só lê `Input.GetAxis("Jump")` e o `VirtualJoystick` só dá direção e aceleração (com `snap8Directions = true`). No toque não há como acionar o freio de mão.

### 1.2 Boost e superfícies (`Race/Track/`)

- `BoostPad`: `instantPush` + `speedBoostMultiplier = 1.6` por 1,6 s. Cooldown declarado e não usado.
- `SurfaceZone`: guarda `[grip, speed]` ao entrar e restaura ao sair.
- **Problema 3 (conflito de escrita):** `BoostPad`, `SurfaceZone`, `WeatherAction`, as fases do `MapStateMachine` e qualquer mecânica nova escrevem direto nos mesmos dois floats. Exemplo: boost pad (1,6) → entra na grama (salva 1,6) → boost termina (1,0) → sai da grama e restaura 1,6: **boost permanente**. O mesmo com a chuva e as poças.

### 1.3 Corrida (`Race/Core/`)

- `RaceDirector`: `Loading → Intro → Countdown → Racing → Finished → Results`, posições, respawn, resultados.
- `RaceParticipant` não sabe se é humano, IA ou rede.
- `RaceSignals` não tem sinais de mecânica (drift, boost, batida, nitro): é o lugar natural para criá-los.
- `IVehicleInputProvider` tem só `Horizontal`, `Vertical`, `Handbrake`; ações novas pedem campos novos ou uma interface irmã.
- `StateMachine<T>` serve para estado de drift, medidor de nitro e modo de jogo.

### 1.4 Pista e eventos

- `TrackDefinition` tem nós com curvatura e distância, `EvaluateProgress`, `ClosestActiveNode`, rotas alternativas e grid.
- `TrackEventTrigger` tem modo `Manual`: gancho perfeito para evento disparado pelo jogador.
- **Para multiplayer:** `SpawnHazardAction` usa `Random` sem semente e `OnZoneEnter` dispara com qualquer participante local. Cada cliente veria um espetáculo diferente; eventos precisam de dono (host) e semente compartilhada.

### 1.5 IA (`Race/AI/`)

Estados `Waiting`, `Racing`, `Avoiding`, `Recovering`; look-ahead, freio por curvatura, drift acima de `driftAngle`, erros e rubber banding. Toda mecânica de input nova precisa de um estado novo na IA. O `catchUpBoost` quase não tem efeito porque o carro é limitado por `EffectiveMaxSpeed`.

### 1.6 Garagem e loja

`ItemData` (Wheel, Bumper, Spoiler, Color) só muda o visual. `PlayerDatabase` usa listas `static`, sem persistência. Não há moeda nem preço.

### 1.7 Protótipo de rede (`MultiplayerValidate/`)

- `WSSampleConn`: `ClientWebSocket` com JSON contra um relay genérico.
- `NetworkCarSync`: envia posição, rotação e velocidade a 20 Hz; o remoto faz `Lerp` para o último pacote.
- **O sync de carro não funciona hoje:** `NetworkManager.ProcessNetworkMessage` só repassa `type == "move"` (o `car_sync` é descartado), e `RaceNetworkManager.OnNetworkMessageReceived` remonta o JSON só com `from` e `to`, então `carId` chega vazio.
- Limitações: o carro remoto mantém física ativa enquanto o `Update` escreve posição (os dois brigam); sem buffer de interpolação (o `timestamp` é ignorado); sem relógio de servidor nem autoridade sobre a corrida; o carro remoto não vira `RaceParticipant`; o `RaceSpawner` só reserva slots humanos; não há pacote de Netcode.

**Resumo:** a arquitetura modular é boa, mas quatro coisas vêm antes de qualquer mecânica nova: drift acionável no toque, material de atrito por carro, pilha de modificadores e um detector de drift que publique sinais.

---

## 2. O que os jogos de referência ensinam

**[verificado]** = lido numa fonte; **[lembrança]** = memória geral.

| Jogo | Princípio | Para o Gasoline |
|---|---|---|
| Mario Kart | [verificado] Contador escondido que cresce mais rápido virando para dentro e solta o maior estágio; 3 estágios com cores. | A carga vem do ângulo e do tempo de deslizamento real, com faíscas por estágio. |
| Mario Kart Tour | [verificado] Drift no toque com gesto de segurar; modo manual libera estágio maior. | Botão de drift no polegar direito e modo assistido com teto menor. |
| CTR Nitro-Fueled | [lembrança] Turbos por timing de um segundo botão. | Variante de habilidade para depois. |
| Burnout 3 | [verificado] Boost por direção imprudente; takedown estende o medidor; Aftertouch. | O medidor de boost como economia; batida como recurso. |
| Split/Second | [verificado] Medidor em segmentos; Level 1 e Level 2 que muda a pista; IA também dispara. | O pipeline de eventos já existe; falta pôr o gatilho na mão do jogador. |
| Asphalt 9 / Legends | [verificado] Nitro em níveis com um botão; Shockwave com tanque cheio. | Gasto em camadas com um botão. |
| NFS Heat | [resumo] Multiplicador até 5x, perdido no erro. | Combo de drift com teto, perdido ao bater. |
| VDrift | [verificado] Regras de pontuação de drift: velocidade > 10 m/s, ângulo 11,5° a 90°, termina abaixo de 5,7°. | Especificação pronta para o detector, com histerese. |
| Rocket League | [resumo] Física a 120 Hz pensada para rede. | PhysX não é determinístico: orienta a escolha de autoridade. |
| Gaffer on Games / Gambetta | [verificado] Interpolação por snapshots com atraso de ~3× o intervalo de envio; Hermite > lerp. | Corrige o `NetworkCarSync`. |

---

## 3. Mecânicas candidatas

### Pré-requisito: "chassi honesto" (2 a 3 dias)

1. **Botão de drift no toque** (`InputManager.cs`, `VirtualJoystick.cs`; reavaliar `snap8Directions`).
2. **Material de atrito por carro** (instanciar o `PhysicsMaterial` no `Start` do `CarPhysics`).
3. **Pilha de modificadores** (`car.AddModifier(source, speed, grip, duration)` no lugar da escrita direta). Resolve o boost eterno.
4. **`DriftState` + sinais** (`DriftStarted`, `DriftTick`, `DriftEnded` em `RaceSignals`, regras do VDrift com histerese).

Aprende: estado mutável compartilhado, modifier stack, asset vs instância. Teste: dois carros, só um no óleo; só ele escorrega.

### Carta 1: Mini-turbo de drift em 3 estágios (núcleo)
- **Pitch:** quanto mais fundo e longo o drift, mais forte o tiro na saída.
- **Toque:** segura o drift, direção para dentro, solta para disparar; faíscas azul, laranja, roxo.
- **Multiplayer:** carga local; só um evento cosmético para os outros. Justa.
- **Reaproveita:** `DriftState`, modificador de velocidade, `StateMachine`, `instantPush` do `BoostPad`, `TiresFX`, `CameraShaker`.
- **Tamanho:** 2 a 3 dias + 1 de ajuste. **Aprende:** máquina de estados de gameplay, tuning em ScriptableObject, game feel.
- **Riscos:** zigue-zague em reta (exigir ângulo mínimo e curvatura); modo assistido para o toque; IA precisa de estado novo.
- **Teste de 1 dia:** carga por tempo, 3 limiares, boost fixo; o drift tem que ser mais rápido numa curva fechada.

### Carta 2: Nitro alimentado por risco, gasto em camadas (núcleo)
- **Pitch:** tudo que é arriscado enche o tanque; gastar agora ou guardar para a onda de choque.
- **Toque:** um botão; toque = tiro curto, segurar = contínuo, toque duplo cheio = onda de choque.
- **Multiplayer:** medidor é estado do jogador; a onda de choque precisa de autoridade do host, com telégrafo de 0,3 s.
- **Reaproveita:** sinais da carta 1, `RaceSignals`, `RaceParticipant`, empurrão do `BoostPad`, `RaceHUD`.
- **Tamanho:** 3 a 4 dias. **Aprende:** design guiado por eventos, primeira ação com autoridade.
- **Riscos:** botões demais no polegar direito; rubber banding de nitro é mais honesto que de velocidade.

### Carta 3: Vácuo com estilingue (interação)
- Sem botão; calculado localmente; compensar o atraso de interpolação alongando o cone. 1 a 1,5 dia.
- Aprende: consultas espaciais baratas e compensação de latência. Pede retas de 150 m+.

### Carta 4: Combo de drift com multiplicador (núcleo + meta)
- Encadear drifts sobe até ×5; batida zera. Ótimo para multiplayer assíncrono. 2 dias + 1 para modo Drift Attack.
- Risco: conflito com o objetivo de ganhar; a pontuação deve alimentar o nitro.

### Carta 5: Batida lateral e takedown (interação)
- Gesto de "ombro" com cooldown; takedown enche o nitro.
- **A mais difícil de rede:** autoridade da vítima sobre o impulso, host arbitra o takedown. Sem hit-stop global em multiplayer.
- 3 dias offline + 4 a 6 em rede. Para depois da rede básica.

### Carta 6: Power Play, o jogador detona a pista (eventos)
- Com medidor cheio, botão contextual dispara o evento à frente.
- **Multiplayer:** pedir → host valida → difunde `powerplay_fired(id, tick, seed)`. Todas as `TrackAction` precisam de semente compartilhada.
- Reaproveita `TrackEventTrigger` (modo `Manual`), todas as `TrackAction`, `MapStateMachine`, `SetRouteOpen`.
- 3 a 4 dias offline + 3 em rede. **Teste:** caminhão-tanque da Rodovia em `Manual`, ligado a um botão numa caixa-gatilho 120 m antes.

### Carta 7: Salto com aterrissagem perfeita (pista)
- Alinhar no ar e pousar reto dá boost. Local, 1 a 1,5 dia. Usa `grounded()`, `AirControl` e `TrackNode.direction`.

### Carta 8: Largada perfeita (prepara a rede)
- Janela curta no "1"; cedo demais patina. 0,5 dia offline.
- Em rede exige **relógio sincronizado** (`race_start_at = serverTime + 3 s`, offset por ping/pong): a ferramenta que todas as outras mecânicas de rede vão usar.

### Carta 9: Fantasma e contrarrelógio assíncrono (multiplayer assíncrono)
- Gravar snapshots com tick a 20–30 Hz; reproduzir com buffer, atraso e Hermite.
- **O `GhostPlayback` é quase o carro remoto consertado.** 3 dias local + 2 a 3 com upload.
- Aprende: serialização binária, buffer circular, interpolação por snapshots.

### Carta 10: Garagem com efeito real (progressão)
- Peças com stats (velocidade, aderência, drift, nitro) e persistência em JSON. 3 a 4 dias.
- Exige o material de atrito por carro. Risco de pay-to-win: sidegrades ou orçamento de pontos.

### Carta 11: Eliminação por volta (multiplayer em tempo real)
- O último de cada volta explode. Primeiro modo competitivo para treinar autoridade sobre o estado da corrida. 1,5 dia offline + 3 a 4 com host.

---

## 4. Roteiro recomendado

**Fase 0, chassi honesto (2 a 3 dias). Não pule.**

1. **Mini-turbo de drift (carta 1):** é o verbo principal e hoje não recompensa. Maior retorno de sensação por dia, sem rede.
2. **Nitro por risco (carta 2), sem onda de choque no início:** vira a economia única e introduz o primeiro estado sincronizado e a primeira ação com autoridade.
3. **Fantasma e contrarrelógio (carta 9):** prepara o multiplayer. É a versão correta do carro remoto, desenvolvida sem servidor e com dados repetíveis.

| O que fica pronto | Uso na rede |
|---|---|
| `DriftState` e sinais | Eventos cosméticos enviados por um `NetworkEventRelay` |
| Pilha de modificadores | Efeitos vindos da rede entram como modificador com fonte |
| Snapshot binário do fantasma | Vira o pacote de rede (substitui o JSON a 20 Hz) |
| `GhostPlayback` | Substitui o `InterpolateToTarget()`; carro remoto com `Rigidbody` cinemático |

**Sequência de rede depois disso:** consertar o transporte do `car_sync` → carro remoto como `RaceParticipant` → relógio do servidor e largada perfeita → eliminação → vácuo → Power Play em rede → takedown em rede.

**Autoridade:** o cliente manda no próprio movimento; o host ou servidor manda no estado da corrida, nos eventos e nas interações.

**Pedidos a outros agentes:** `level-designer` (retas de 150 m+, rampas, zonas de Power Play), `tech-artist` (faíscas por estágio, chama de nitro, linhas de vácuo, telégrafos), `artist` (ícones de HUD e peças).

---

## Fontes

Lidas: [Mario Wiki: Mini-Turbo](https://www.mariowiki.com/Mini-Turbo) · [iMore: Mario Kart Tour](https://imore.com/mario-kart-tour-how-drift-and-when-you-should-try-it) · [Wikipedia: Split/Second](https://en.wikipedia.org/wiki/Split/Second:_Velocity) · [GDC Vault: Rigged to Blow](https://gdcvault.com/play/1013703/Rigged-to-Blow-Powerplay-Pipeline) · [Wikipedia: Burnout 3](https://en.wikipedia.org/wiki/Burnout_3:_Takedown) · [Mobile Matters: Asphalt nitro](https://mobilematters.gg/asphalt-9/asphalt-legends-unite-guide-to-nitro) · [VDrift: Drift scoring](https://raw.githubusercontent.com/VDrift/vdrift/master/docs/Drift_scoring.md) · [Gaffer: Networked Physics](https://gafferongames.com/post/networked_physics_2004/) · [Gaffer: Snapshot Interpolation](https://gafferongames.com/post/snapshot_interpolation/) · [Gambetta: Entity Interpolation](https://www.gabrielgambetta.com/entity-interpolation.html)

Só pelo resumo da busca: [GDC: Rocket League](https://www.gdcvault.com/play/1024972/) · [Push Square: CTR](https://www.pushsquare.com/news/2019/07/guide_ctr_nitro-fueled_-_how_to_boost) · [Asphalt Wiki: Nitro](https://asphalt.fandom.com/wiki/Nitro) · [NFS Wiki: Heat](https://nfs.fandom.com/wiki/Need_for_Speed:_Heat)
