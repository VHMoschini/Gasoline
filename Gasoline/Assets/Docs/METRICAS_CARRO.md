# Métricas do carro (medidas em play mode)

Medido em 24/12/2026 com `Assets/Scripts/Race/Util/CarMetricsProbe.cs`, num plano liso, com a
física nova do `CarPhysics` (`arcadeHandling` ligado). Física fixa a 50 Hz.
Os números da física antiga (até 15/12/2026) estão no fim, para comparação.

**Carro medido:** `Hatchback car.prefab`: `MaxSpeed` 70 (era 100), `accelaration` 20, `turn` 10.
O `Sedan car` (IA) tem `MaxSpeed` 62 (era 80) e `accelaration` 18.

## O que mudou na física

- **Aderência lateral própria** (`gripRate`): fora do drift o carro segue para onde aponta.
- **Drift é um estado** (`IsDrifting`): começa com freio de mão + volante, ou com volante cheio
  por 0,3 s (o celular não tem botão de freio de mão). Acaba quando o jogador alivia o volante.
- **Freio de mão não trava mais o carro** com o acelerador apertado. Sem acelerador, freia.
- **Freio progressivo** (`brakeDecel`, 45 m/s²) em vez de parada quase instantânea.
- **Atrito por carro:** cada carro usa uma cópia do material `Friction`. O asset não muda mais.
- `gripMultiplier` (chuva, óleo) agora age na aderência lateral, por carro.

## Reta

| Medida | Valor | Antes |
|---|---|---|
| Velocidade máxima | **60 m/s (217 km/h)** | 86 m/s (310 km/h) |
| 0 → 90 % | 2,3 s em 85 m | 3,0 s em 170 m |
| Freio cheio do topo até parar | 31 m em 1,1 s | 20 m em 0,56 s |
| Soltar o acelerador, 58 → 29 m/s | 3,0 s / 131 m | 2,4 s / 151 m (84 → 42) |

## Curva com acelerador cheio

| Volante | Raio | Velocidade | Deriva | Deriva antes |
|---|---|---|---|---|
| 0,15 | 324 m | 57 m/s | 1° | 4° |
| 0,25 | 190 m | 57 m/s | 2° | 12° |
| 0,35 | 132 m | 56 m/s | 2° | 21° |
| 0,50 | 88 m | 55 m/s | 3° | 34° |
| 0,70 | 55 m | 52 m/s | 6° | 44° |
| 1,00 (drift) | 11–26 m | 57 caindo até 29 m/s | 31–34°, pico 41° | ~52° |

Drift com freio de mão a 100 %: 90° em 0,8 s, 180° em 1,4 s, deriva média 33°.

## Tabela usada pela IA

`AIDriver.CornerSpeedForRadius` (raio m → m/s, escalado por `MaxSpeed / 70`):
0→16, 8→20, 13→29, 20→37, 30→44, 55→52, 90→55, 320→58, 600→60.
Se a física mudar, meça de novo e atualize a tabela e este arquivo.

A IA planeja a freada pela distância até cada curva (`SpeedLimitAhead`), usa mais volante que
antes (`angle / 15`), provoca drift em raio menor que 45 m e só aproveita o boost com 110 m de
pista aberta à frente.

## Corridas de teste (piloto automático, 6 carros, melhor volta do Hatchback)

Neon Touge ~30 s, Centro ~27 s, Doca ~29 s, Rodovia ~26 s. Pontos que ainda prendem carros:
o entulho da explosão na Rodovia (já prendia com a física antiga) e a pilha de pneus na borda
externa da Doca em (-298, -5), logo depois do boost.

## Salto da Rodovia

A crista é arredondada: a 50 m/s o carro não decola. O boost pad foi para 0,46 do traçado, logo
antes dela, e o carro passa a ~60–80 m/s, com 0,4 a 0,9 s no ar (parecido com a física antiga).

## Como medir de novo

1. Abra qualquer cena e dê Play.
2. Crie um GameObject, adicione `CarMetricsProbe`, arraste o prefab do carro em `carPrefab`.
3. Chame `Run()` (por código, ou um botão de debug). `sweepOnly = true` roda só a varredura de volante.
4. O relatório sai no Console (`[CarMetricsProbe]`) em ~100 s de jogo.

## Histórico: física antiga (MaxSpeed 100, medida em 15/12/2026)

### Reta

| Medida | Valor |
|---|---|
| Velocidade máxima efetiva | **85–87 m/s (≈ 310 km/h)** |
| 0 → 50 % | 0,8 s |
| 0 → 90 % (≈ 78 m/s) | **3,0 s em ~170 m** |
| 0 → 95 % | 3,6–7,4 s em 216–524 m (a curva achata perto do topo) |
| Frenagem (ré cheia) de 84 m/s até parar | **20 m em 0,56 s** (quase instantâneo) |
| Soltar o acelerador de 84 m/s | cai para 42 m/s em 2,4 s / 151 m |

Volta no Circuito Centro (1.358 m): **~24–28 s**. Na Rodovia (1.527 m): 22–34 s.

### Curva com acelerador cheio (regime, depois de 3 s de volante fixo)

| Volante | Raio | Velocidade | Deriva (ângulo carro × trajetória) |
|---|---|---|---|
| 0,15 | **308 m** | 84 m/s | 4° |
| 0,25 | **145 m** | 78 m/s | 12° |
| 0,35 | **78 m** | 70 m/s | 21° |
| 0,50 | **37 m** | 56 m/s | 34° |
| 0,70 | **21 m** | 44 m/s | 44° |
| 1,00 | **11–15 m** | 33–34 m/s | ~52° |

Volante cheio entrando a 100 %: o carro gira 90° em 0,76 s e 180° em 1,3 s; a trajetória
abre num raio de ~36 m enquanto a velocidade cai de 84 para ~34 m/s.

**O que isso quer dizer para o traçado:**

- O carro desliza de lado em qualquer curva abaixo de ~80 m de raio. **Drift não é um botão,
  é o regime natural do volante** acima de ~0,35.
- Curva acima de ~150 m de raio é feita de pé embaixo com 4–12° de deriva: para o jogador
  é uma reta torta. As três cenas geradas eram quase só curvas de 130–450 m.
- Faixa útil de drift: **R 25–60 m** (deriva 34–44°, 44–56 m/s). Grampo: R 15–25 m.
- Com 34–52° de deriva o carro ocupa mais largura que o próprio comprimento: largura mínima
  de pista em curva de drift **18 m**, confortável no celular **21 m**.

### Freio de mão (Espaço / botão Jump)

| Entrada | Resultado |
|---|---|
| Volante cheio + freio de mão a 84 m/s | gira 90° em ~0,7 s e **para** (34 → 2 m/s em 3 s); deriva 79–92° |
| Idem a 52 m/s | gira 90° em 0,5 s e para |

O freio de mão do `CarPhysics` trava a rotação da esfera e, no modo Velocity, o acelerador
deixa de empurrar enquanto ele está apertado: **é um "cavalo de pau" de 90° que mata a
velocidade, não um drift sustentado.** Serve para grampo fechado, não para curva de drift.
Se a intenção é drift com freio de mão (manter velocidade de lado), isso é mudança de mecânica
no `CarPhysics` (não alterado aqui) — ver "Pedido ao programador" abaixo.
