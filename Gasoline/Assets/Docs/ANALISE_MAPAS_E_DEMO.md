# Análise dos 3 mapas e cena de demo

Data: 15/12/2026 · Autor: agente level-designer · Base: medições reais do carro em
[`METRICAS_CARRO.md`](METRICAS_CARRO.md).

## Resumo

- **Mapa escolhido para a demo: Circuito Centro (GS_Map_01_Downtown).** Tem o melhor
  espetáculo (o Colosso derruba o viaduto e abre um desvio) e o melhor visual. O traçado,
  que era o pior para drift, foi refeito no blueprint e regerado.
- **Demo pronta em `Assets/Scenes/GS_Demo.unity`**, no Build Settings. Corrida completa de
  3 voltas com 6 carros testada em play mode, com o piloto automático no carro do jogador.
  O evento disparou na hora certa, o desvio abriu e foi usado, a corrida terminou e mostrou o
  resultado. **Nenhum erro ou warning no console.**

## O carro (resumo das métricas)

O Hatchback chega a **~86 m/s (310 km/h)** e faz 0–90 % em 3 s. Ele desliza de lado em qualquer
curva abaixo de **~80 m de raio**. Acima de **~150 m** de raio a curva é feita de pé
embaixo, ou seja, é uma reta. A faixa boa de drift é **R 25–60 m**. O freio de mão é um
cavalo de pau de 90° que para o carro. Ele não serve para manter drift.

## Análise das 3 cenas

Notas de 1 a 5. Valem para o estado em que as cenas estavam **antes** das mudanças.

| Cena | Traçado | Drift | Leitura | Espetáculo | Prontidão |
|---|---|---|---|---|---|
| GS_Map_01_Downtown (Circuito Centro) | 2 | 1 | 4 | 4 | 2 |
| GS_Map_02_Harbor (Porto) | 4 | 4 | 2 | 3 | 2 |
| GS_Map_03_Overpass (Rodovia) | 3 | 2 | 3 | 2 | 4 |

### GS_Map_01_Downtown — Circuito Centro (antes)

![topo antigo](Screenshots/downtown_topo.png)

- **Traçado e ritmo:** um anel quase circular para a esquerda, com 1.272 m e 21 m de
  largura. A subida para o viaduto e a descida dão variação de altura. Todas as curvas
  tinham raio entre 133 e 458 m, então a volta inteira se fazia de pé embaixo, **sem
  nenhum drift**.
- **Leitura:** a melhor das três. Tem prédios, skyline, viaduto e calçadas, e o caminho
  é óbvio.
- **Evento (Colosso):** é a melhor ideia do jogo, mas tinha quatro problemas.
  1. O impacto acontecia uns 20 s depois de começar a volta 2, e a essa altura todos já
     tinham passado.
  2. A entrada do desvio ficava no meio da rampa (y≈9) e apontava para trás.
  3. As paredes invisíveis da pista principal eram contínuas, então o desvio aberto
     ficava murado.
  4. A zona de respawn do buraco (120 × 120 m) cobria o desvio, e o gatilho "entrou no
     desvio" disparava já na volta 1.
- **Quebrado:** a IA ficava presa fora do muro depois da descida do viaduto
  ([print](Screenshots/downtown_ia_presa.png)). O respawn de "preso" nunca disparava,
  porque o tremor do carro zerava o cronômetro. O "km/h" do HUD aparecia cortado e o texto
  branco sumia contra o céu.

### GS_Map_02_Harbor — Porto

![topo](Screenshots/harbor_topo.png)

- **Traçado e ritmo:** o mais técnico dos três. Tem 1.582 m e 18 m de largura, uma
  chicane de R 34–44 m e curvas de R 84–97 m. É o único dos três que já pedia drift.
- **Leitura:** a neblina é pesada e os contêineres são todos parecidos. O público aparece
  em T-pose ([print](Screenshots/harbor_largada_camera.png)).
- **Evento:** a carga do guindaste cai e abre um atalho na volta 2. Funciona, mas é menos
  marcante que o Colosso.
- **Quebrado:** no ponto onde o desvio sai da pista, as paredes do desvio, o portão
  (GateBlocks) e as barreiras ficavam **em cima da pista principal**. A IA se empilhava ali
  em toda volta ([print](Screenshots/harbor_ia_presa.png)). A causa está no gerador e foi
  corrigida (ver abaixo), mas **o Porto não foi regerado**.

### GS_Map_03_Overpass — Rodovia

![topo](Screenshots/overpass_topo.png)

- **Traçado e ritmo:** tem 1.527 m e 24 m de largura. Quase tudo é R 200–800 m, com um S
  de R 58 m e um salto de 15 m. É rápido e fácil.
- **Leitura:** boa, porque a pista larga se lê bem ([print](Screenshots/overpass_camera.png)).
- **Evento:** a explosão na volta 2 (fase Aftermath) funciona, e a tempestade chega na
  volta 3. O entulho é pequeno e a sensação de catástrofe é fraca
  ([print](Screenshots/overpass_explosao_depois.png)).
- **Prontidão:** era a única que rodava as 3 voltas sem travar. As voltas levavam
  22–34 s e não houve erros.

## Por que o Circuito Centro

O Porto tem o melhor traçado. Só que traçado se corrige mudando pontos de controle no
blueprint e regerando. Espetáculo e visual custam muito mais para criar. O Centro já tinha
as duas coisas: um gigante que derruba o viaduto à frente do jogador e uma cidade
legível. Por isso ele foi a aposta para demo. Faltava dar ao Centro curvas de drift e
consertar o fluxo do evento.

## O que foi feito

### 1. Novo traçado do Circuito Centro (`BlueprintDowntown.cs`)

![topo novo](Screenshots/downtown_v2_topo.png)

O traçado passou a ter 17 pontos de controle, 1.358 m por volta e 194 nós. O ritmo agora é:

1. **Largada** numa reta com boost.
2. **Rampa** em curva longa (rápida) até o viaduto, a 12 m de altura.
3. **Descida reta** com o segundo boost.
4. **Cotovelo NO**, R 46 m, onde entra o drift.
5. **Chicane em S**, R 43 m para a direita e R 48 m para a esquerda, com troca de lado no
   drift.
6. **Reta curta** antes do **cotovelo SO**, R 58–70 m, que leva de volta à largada.

A volta leva ~23–28 s.

O evento foi reorganizado:

- **Gatilho por zona (`Trigger_ColossusWake`):** quando o jogador passa pelo cotovelo SO na
  volta 1, o mapa entra em Chaos. O Colosso nasce e anda até o viaduto. Antes, a fase
  Chaos começava na volta 2.
- **No teste:** o despertar foi aos 20,6 s, ainda na volta 1. O viaduto caiu aos 24,4 s,
  logo **depois** de o jogador cruzar a largada e **antes** de ele chegar à bifurcação.
  Assim o jogador vê o gigante derrubar o viaduto à frente.
- **Desvio:** sai da pista no pé da rampa, na direção certa. Tem 448 m (o trecho principal
  que ele substitui tem 546 m) e uma curva de R 68 m. Reencontra a pista no fim da descida.
- **Barricada:** cobre a rampa de parede a parede, com 5 blocos.
- **Respawn do buraco:** agora é uma caixa alinhada ao vão e não cobre mais o desvio.
- **Gatilho "entrou no desvio":** agora fica dentro do desvio.

![desvio](Screenshots/downtown_v2_bifurcacao.png)
![viaduto caído](Screenshots/demo_viaduto_caido.png)

A parede invisível passou de 2,6 m para 8 m. A 80 m/s o carro decola na crista da rampa
e passava por cima da parede.

### 2. A cena de demo (`GS_Demo.unity`)

Ela é gerada pelo menu **Gasoline › Mapas › Montar cena de demo (GS_Demo)**
(`Assets/Editor/MapGen/DemoSceneBuilder.cs`). O menu faz quatro coisas:

1. Regera o Circuito Centro.
2. Copia a cena para `GS_Demo.unity`, sem tocar na cena gerada.
3. Acrescenta o `DemoAutopilot`: **F1** liga e desliga o piloto automático no carro do
   jogador, útil para apresentar ou gravar sem as mãos.
4. Acrescenta uma legenda de controles no HUD e põe a cena no Build Settings.

A cena traz o grid de 6 carros (jogador em 6º, 5 IAs no nível Normal), 3 voltas, 14
checkpoints, o HUD com posição, volta, tempo e velocidade, a câmera Cinemachine do
prefab, o evento completo e a tela de resultado.

![largada](Screenshots/demo_largada.png)

### 3. Correções de código

| Arquivo | Correção |
|---|---|
| `Scripts/Race/Core/RaceDirector.cs` | **Respawn de carro preso:** agora decide pelo deslocamento (se o carro andou menos de 4 m em `stuckSeconds`) em vez da velocidade instantânea. O tremor contra uma árvore zerava o cronômetro e o carro nunca voltava. **Respawn de fora da pista (novo):** o carro volta se ficar a mais de largura/2 + 7 m de lado do nó, ou 5 m abaixo dele, por 2 s. |
| `Scripts/Race/AI/AIDriver.cs` | **Limite de velocidade por raio de curva:** a IA mede o menor raio à frente (raio de três pontos sobre os nós) e limita a velocidade pela tabela medida do carro, escalada pelo `MaxSpeed`. Antes ela entrava nas curvas de R 40 m a 300 km/h e voava para fora. |
| `Editor/MapGen/MapBuildContext.cs` | Guarda os corredores dos desvios. Ganhou `InsideDetour` e `InsideMainRoad`, para o gerador não pôr parede nem decoração no caminho do outro. |
| `Editor/MapGen/MeshKit.cs` | `BuildWalls` ganhou um filtro que pula os segmentos de parede dentro de outro corredor. |
| `Editor/MapGen/MapBuilder.cs` | (a) As paredes da pista principal se abrem onde há desvio, e as do desvio se abrem onde há pista principal. **Isso corrige o bloqueio do Porto.** (b) O portão do desvio vai para o primeiro ponto fora da pista principal e cobre de parede a parede. (c) A decoração que caía em cima dos desvios é removida; foram 13 peças no Centro. (d) O texto do HUD ganhou contorno (material Outline) para ser lido contra o céu. |
| `Scripts/Race/Util/DemoAutopilot.cs` (novo) | Piloto automático no F1 para demo e playtest. |
| `Scripts/Race/Util/CarMetricsProbe.cs` (novo) | Ferramenta que mede o carro em play mode (ver METRICAS_CARRO.md). |
| `Editor/MapGen/DemoSceneBuilder.cs` (novo) | Monta a cena GS_Demo. |

`CarPhysics.cs` e `MultiplayerValidate/` não foram tocados.

## Teste da demo (play mode, IA dirigindo o jogador)

| Momento | Evento |
|---|---|
| 0,6–0,9 s | Os 6 carros cruzam a largada e entram na volta 1 |
| 20,6 s | `colossus_wake`, aviso no HUD, fase **Chaos** |
| 23,6 s | Jogador fecha a volta 1 (melhor volta: 22,7 s) |
| 24,4 s | `bridge_down`: "O VIADUTO CAIU! DESVIO ABERTO!", fase **Aftermath** |
| 24,7 s | Rota `viaduto_desvio` aberta; checkpoints do viaduto desligados e os do desvio ligados |
| 29,3 s | `detour_entered`: os carros pegam o desvio |
| 82–94 s | Os 6 terminam; fase Finished e depois a tela de resultado |

![resultado](Screenshots/demo_resultado.png)

Erros e warnings no console durante a corrida inteira: **0**.

Houve 4 respawns na corrida, contra mais de 15 na versão anterior:

- 3 na volta 1, de IAs que decolam na crista do viaduto.
- 1 na volta 2, perto da barricada.

## Como abrir e jogar

1. Abra `Assets/Scenes/GS_Demo.unity` e aperte **Play**.
2. Use WASD ou as setas para dirigir. **Espaço** é o freio de mão; o volante já faz o carro
   derrapar. **F1** liga ou desliga o piloto automático.
3. Na volta 1, ao passar pelo último cotovelo antes da largada, o Colosso acorda. Na volta
   2 a rampa está bloqueada e o caminho é o desvio da rua de baixo, à direita.
4. Para refazer a demo depois de mexer no blueprint, use **Gasoline › Mapas › Montar cena de
   demo (GS_Demo)**.

## Problemas restantes e próximos passos

1. **O carro é rápido demais para os mapas.** Com 310 km/h e voltas de ~25 s, o celular
   dá pouco tempo de leitura. A sugestão para o programador está em METRICAS_CARRO.md
   (topo de 55–65 m/s).
2. **O freio de mão não faz drift:** é cavalo de pau. Mudar isso é decisão de mecânica, no
   `CarPhysics`.
3. **O `PhysicsMaterial` "Friction" é compartilhado:** todos os carros escrevem no mesmo
   asset, que por isso aparece modificado no git.
4. **A IA ainda decola na crista do viaduto** (2–3 respawns na volta 1). A crista precisa
   ser suavizada no blueprint (ponto (262, 8, 80)) ou a IA precisa frear antes de mudar de
   inclinação.
5. **Os pedaços que caem (DestructibleChunks)** ficam no vão do viaduto, a ~60 m do desvio.
   Ninguém dirige perto deles depois da queda. Dá para pôr destroços no desvio, para o
   caminho novo ser "sujo".
6. **O Colosso é provisório** (placeholder). O despertar depende do **jogador local**; no
   multiplayer deveria ser o líder.
7. **O Porto e a Rodovia não foram regerados** depois das correções do gerador. Regerar o
   Porto deve acabar com o bloqueio da IA na junção; precisa ser testado.
8. **O público fica em T-pose** no Porto e no Centro. Falta um Animator com idle (tarefa de
   tech art).
9. **Próximo mapa:** usar o Porto como segundo cenário. O traçado dele já é o melhor;
   falta regerar, testar o evento do guindaste e clarear a neblina.
