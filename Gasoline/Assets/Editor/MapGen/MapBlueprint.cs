using System;
using System.Collections.Generic;
using UnityEngine;

namespace Gasoline.EditorTools
{
    /// <summary>
    /// Trecho do traçado expresso em frações da volta (0..1). Usar fração em vez de
    /// índice deixa o blueprint independente do espaçamento de nós.
    /// </summary>
    public class SegmentRange
    {
        public float fromT;
        public float toT;

        public SegmentRange(float fromT, float toT)
        {
            this.fromT = fromT;
            this.toT = toT;
        }
    }

    /// <summary>Rota alternativa: sai do traçado em entryT e volta em exitT.</summary>
    public class DetourSpec
    {
        public string routeId = "detour";
        public float entryT = 0.3f;
        public float exitT = 0.45f;

        /// <summary>Pontos no meio do desvio. As pontas são ligadas aos nós do traçado.</summary>
        public Vector3[] controlPoints = new Vector3[0];

        public float width = 14f;
        public bool openAtStart = false;

        /// <summary>Quantos checkpoints criar ao longo do desvio.</summary>
        public int checkpoints = 2;

        /// <summary>Cria um portão/tapume na entrada, removido quando a rota abre.</summary>
        public bool gateAtEntry = true;

        /// <summary>Rota sempre aberta, paralela à principal (ver <see cref="Gasoline.Track.TrackBranch.alternate"/>).</summary>
        public bool alternate = false;
    }

    /// <summary>Regra de decoração: espalha prefabs ao longo da pista.</summary>
    public class DecorSpec
    {
        public string name = "Decor";
        public string[] prefabs = new string[0];

        /// <summary>Metros entre instâncias.</summary>
        public float spacing = 24f;

        /// <summary>Distância a partir da BORDA da pista (metros).</summary>
        public float offsetFromEdge = 6f;

        public bool leftSide = true;
        public bool rightSide = true;

        public float yOffset = 0f;

        /// <summary>Giro aleatório em torno de Y (graus). 360 = totalmente aleatório.</summary>
        public float randomYaw = 0f;

        /// <summary>Se verdadeiro, o prefab é girado para encarar a pista.</summary>
        public bool faceTrack = true;

        /// <summary>Gira 180 graus (prédios que precisam dar a frente para a rua).</summary>
        public bool flip = false;

        [Range(0f, 1f)] public float skipChance = 0f;

        public Vector2 scaleRange = new Vector2(1f, 1f);

        /// <summary>Limita a regra a um trecho da volta. Nulo = toda a pista.</summary>
        public SegmentRange onlyBetween = null;

        /// <summary>Jitter lateral aleatório, em metros.</summary>
        public float lateralJitter = 0f;
    }

    /// <summary>
    /// Fileira contínua de prédios colada na pista, montada com o kit modular de 5 m.
    /// É o que o piloto vê de perto: sem ela a rua não tem parede e o mapa parece vazio.
    /// </summary>
    public class StreetWallSpec
    {
        public string name = "StreetWall";

        /// <summary>Metros entre a borda da calçada e a fachada.</summary>
        public float setback = 3f;

        /// <summary>Largura da calçada, para a fachada começar atrás dela.</summary>
        public float sidewalkWidth = 6f;

        /// <summary>Altura da laje em que os prédios se apoiam (igual à da calçada).</summary>
        public float slabHeight = 0.22f;

        /// <summary>Graus acumulados antes de quebrar o quarteirão e virar a esquina.</summary>
        public float maxTurnPerRun = 11f;

        /// <summary>Módulos de 5 m por prédio.</summary>
        public int minModules = 2;
        public int maxModules = 5;

        /// <summary>Blocos de 9 m (3 andares) acima do térreo.</summary>
        public int minStacks = 1;
        public int maxStacks = 3;

        /// <summary>Chance de o térreo ser comércio em vez de residencial.</summary>
        public float shopChance = 0.45f;

        /// <summary>Chance de abrir uma rua transversal entre dois prédios.</summary>
        public float gapChance = 0.22f;

        /// <summary>
        /// Chance de, em vez de uma fileira modular, entrar um prédio inteiro
        /// (escritório de pedra, estação). Quebra a monotonia de tijolo vermelho
        /// do kit de apartamentos bem na altura dos olhos do piloto.
        /// </summary>
        public float landmarkChance = 0.3f;

        /// <summary>Distância mínima de qualquer pista (inclusive desvios).</summary>
        public float roadClearance = 16f;

        /// <summary>Não constrói onde a pista sobe mais que isso (viaduto).</summary>
        public float maxHeightAboveGround = 3f;

        public bool leftSide = true;
        public bool rightSide = true;

        /// <summary>Trechos sem muro: largada com arquibancada, viaduto, etc.</summary>
        public List<SegmentRange> skipRanges = new List<SegmentRange>();
    }

    /// <summary>
    /// Quarteirões em grade alinhada aos eixos do mundo, atrás do muro de rua.
    /// Dá profundidade e silhueta sem custar um prefab por metro quadrado.
    /// </summary>
    public class CityDistrictSpec
    {
        public string name = "CityDistrict";

        /// <summary>Centro da área coberta (XZ do mundo).</summary>
        public Vector2 center = Vector2.zero;

        /// <summary>Tamanho da área coberta (XZ do mundo).</summary>
        public Vector2 size = new Vector2(900f, 900f);

        public float blockSize = 58f;
        public float streetWidth = 22f;
        public float slabHeight = 0.22f;

        /// <summary>
        /// Cor da laje do quarteirão. Mais escura que a calçada da pista de propósito:
        /// laje clara demais vira um tapete branco visível de longe.
        /// </summary>
        public Color slabColor = new Color(0.52f, 0.52f, 0.50f);

        /// <summary>Quarteirão que chegar mais perto que isso de uma pista é descartado.</summary>
        public float roadClearance = 42f;

        /// <summary>A partir dessa distância da pista os quarteirões viram torres altas.</summary>
        public float highRiseDistance = 190f;

        /// <summary>Lotes por eixo no quarteirão. Perto da pista é mais denso.</summary>
        public int nearDivisions = 3;
        public int farDivisions = 2;

        public float parkChance = 0.12f;
        public float emptyLotChance = 0.18f;
    }

    /// <summary>Como uma fileira de peças acompanha o traçado.</summary>
    public enum RowFollow
    {
        /// <summary>
        /// Trechos retos, uma rotação por trecho. Para coisa grande e quadrada
        /// (contêiner, galpão): tem que estar alinhada com a vizinha.
        /// </summary>
        Runs,

        /// <summary>
        /// Fita colada na borda, cada peça na tangente local. Para coisa fina e
        /// comprida (guarda-corpo, cerca): tem que colar na curva.
        /// </summary>
        Ribbon
    }

    /// <summary>
    /// Fileira de peças INTEIRAS ao longo da pista, medidas no momento da montagem e
    /// encaixadas uma na outra. É o irmão do muro de rua para os kits que não são
    /// modulares de 5 m: contêiner, galpão, cerca, guarda-corpo, mastro de luz.
    /// </summary>
    public class PropRowSpec
    {
        public string name = "PropRow";
        public string[] prefabs = new string[0];

        public RowFollow follow = RowFollow.Ribbon;

        /// <summary>Distância a partir da BORDA da pista (asfalto + acostamento).</summary>
        public float offsetFromEdge = 6f;

        /// <summary>Folga entre peças. 0 = encaixadas, para fila contínua.</summary>
        public float gap = 0f;

        /// <summary>
        /// Passo fixo entre peças, em metros. 0 = passo medido na peça (fila
        /// contínua). Usar passo fixo para coisa espaçada: mastro, placa, silo.
        /// </summary>
        public float pitch = 0f;

        /// <summary>Gira a peça para o eixo mais comprido dela ficar ao longo da fila.</summary>
        public bool alignLongAxis = true;

        /// <summary>Ajuste fino de fachada, em graus, depois do alinhamento.</summary>
        public float yawOffset = 0f;

        /// <summary>
        /// Inverte a fila da esquerda em 180°, para a MESMA face da peça olhar a pista
        /// nos dois lados. Sem isso, galpão de um lado mostra a porta e do outro mostra
        /// o fundo.
        /// </summary>
        public bool mirrorSides = true;

        /// <summary>
        /// Apoia a peça no plano de chão em vez de na cota da pista. Verdadeiro para
        /// tudo que fica além da calçada/apron: a pista corre acima do chão, e seguir a
        /// cota dela deixaria a peça flutuando.
        /// </summary>
        public bool snapToGround = false;

        /// <summary>Peça montada no topo de cada item (luminária no mastro, placa no poste).</summary>
        public string[] topPrefabs = new string[0];
        public float topYawOffset = 0f;

        /// <summary>Desce a peça de topo, para ela cravar no item em vez de encostar.</summary>
        public float topDrop = 0f;

        /// <summary>Chance de abrir um vão na fila (rua transversal, portão).</summary>
        [Range(0f, 1f)] public float gapChance = 0f;
        public float gapLength = 14f;

        /// <summary>Chance de simplesmente não colocar a peça deste slot.</summary>
        [Range(0f, 1f)] public float skipChance = 0f;

        public float yOffset = 0f;
        public Vector2 scaleRange = new Vector2(1f, 1f);

        /// <summary>Distância mínima de qualquer pista, inclusive desvios.</summary>
        public float roadClearance = 0f;

        /// <summary>Não constrói onde a pista sobe mais que isso (viaduto, rampa).</summary>
        public float maxHeightAboveGround = 3f;

        /// <summary>Só em modo Runs: graus acumulados antes de quebrar o trecho.</summary>
        public float maxTurnPerRun = 12f;

        /// <summary>Só em modo Runs: trecho curto demais para a peça é descartado.</summary>
        public float minRunLength = 12f;

        public bool leftSide = true;
        public bool rightSide = true;

        /// <summary>Limita a fila a um trecho da volta. Nulo = toda a pista.</summary>
        public SegmentRange onlyBetween = null;

        /// <summary>Trechos sem fila.</summary>
        public List<SegmentRange> skipRanges = new List<SegmentRange>();
    }

    /// <summary>
    /// Pátio industrial: grade de lotes alinhada aos eixos do mundo, cada lote com
    /// laje de concreto e preenchido com fileiras alinhadas (contêiner) ou uma peça
    /// grande (galpão, silo). É o equivalente portuário/industrial do bairro em grade.
    /// </summary>
    public class YardSpec
    {
        public string name = "Yard";

        public Vector2 center = Vector2.zero;
        public Vector2 size = new Vector2(900f, 900f);

        public float lotSize = 56f;
        public float aisleWidth = 16f;
        public float slabHeight = 0.18f;
        public Color slabColor = new Color(0.46f, 0.46f, 0.45f);

        /// <summary>Lote que chegar mais perto que isso de uma pista é descartado.</summary>
        public float roadClearance = 34f;

        /// <summary>Peças em fileira dentro do lote (pilhas de contêiner, toras).</summary>
        public string[] rowPrefabs = new string[0];

        /// <summary>Uma peça grande ocupando o lote (galpão, oficina, abrigo).</summary>
        public string[] bigPrefabs = new string[0];

        /// <summary>Peças de longe: silo, tanque, torre — silhueta no fundo.</summary>
        public string[] farPrefabs = new string[0];

        /// <summary>Miudezas espalhadas pelos lotes (palete, caixote, pneu).</summary>
        public string[] clutterPrefabs = new string[0];

        [Range(0f, 1f)] public float bigLotChance = 0.35f;
        [Range(0f, 1f)] public float emptyLotChance = 0.16f;

        /// <summary>A partir dessa distância da pista o pátio usa farPrefabs e rareia.</summary>
        public float farDistance = 220f;
        [Range(0f, 1f)] public float farEmptyBonus = 0.25f;

        /// <summary>
        /// Teto de peças por lote. Sem ele uma peça pequena (silo de 4,5 m) enche um
        /// lote de 56 m com cinquenta cópias e o pátio vira um tapete de repetição.
        /// </summary>
        public int maxPiecesPerLot = 22;

        /// <summary>Peças no agrupamento de um lote distante (uma fileira curta só).</summary>
        public int farClusterMin = 1;
        public int farClusterMax = 4;

        /// <summary>Folga entre peças dentro de uma fileira do lote.</summary>
        public float rowGap = 1.5f;

        /// <summary>Folga entre fileiras do lote (corredor de empilhadeira).</summary>
        public float laneGap = 3.5f;
    }

    /// <summary>
    /// Borda de cais: parede de concreto reta com apron em cima e água depois.
    /// Feita em malha e não com peça do kit porque a cota tem que fechar exatamente
    /// com o chão — peça do kit tem pivô em altura arbitrária e sobra ou falta.
    /// </summary>
    public class QuaySpec
    {
        public string name = "Quay";

        /// <summary>Pontas da linha do cais (XZ do mundo).</summary>
        public Vector2 from = new Vector2(-400f, -170f);
        public Vector2 to = new Vector2(400f, -170f);

        /// <summary>
        /// Para que lado, a partir da linha, está a terra (XZ). A água vai para o lado
        /// oposto, e é por aqui que a parede sabe de que lado crescer para cobrir a
        /// borda do plano de chão.
        /// </summary>
        public Vector2 landDirection = new Vector2(0f, 1f);

        /// <summary>Quanto a parede desce abaixo do chão.</summary>
        public float wallDepth = 7f;
        public float wallThickness = 2.5f;

        /// <summary>Altura da mureta acima do chão.</summary>
        public float lipHeight = 0.35f;

        public Color concrete = new Color(0.55f, 0.55f, 0.52f);

        /// <summary>Cabeços e pneus de atracação ao longo da borda.</summary>
        public string[] bollardPrefabs = new string[0];
        public float bollardSpacing = 18f;

        /// <summary>Prefab de água do kit. Vazio = caixa lisa com a cor abaixo.</summary>
        public string waterPrefab = "";

        /// <summary>Nível da água e cor, para o mar aparecer depois da borda.</summary>
        public float waterY = -3.5f;
        public Color waterColor = new Color(0.14f, 0.30f, 0.40f);
        public float waterSize = 3000f;
    }

    /// <summary>Fundo de horizonte: fecha a vista para o mapa não terminar no nada.</summary>
    public class SkylineSpec
    {
        public Vector2 center = Vector2.zero;
        public float scale = 2.4f;
        public float heightScale = 1.6f;
        public bool clouds = true;
        public float cloudHeight = 260f;
    }

    /// <summary>
    /// Receita completa de um mapa. É só dado: para criar um mapa novo, escreva um
    /// blueprint novo e rode o gerador. Nada do runtime precisa mudar.
    /// </summary>
    public class MapBlueprint
    {
        // ---- Identidade ----
        public string trackId = "map";
        public string displayName = "Pista";
        public string sceneName = "GS_Map";
        public string signatureEvent = "";
        public string description = "";

        // ---- Traçado ----
        public Vector3[] controlPoints = new Vector3[0];
        public float roadWidth = 20f;
        public float nodeSpacing = 7f;
        public float shoulderWidth = 2.5f;
        public float shoulderDrop = 0.25f;
        public float wallHeight = 2.4f;
        public bool visibleWalls = false;
        public int checkpointCount = 12;

        /// <summary>Trechos sem checkpoint (onde existe uma rota alternativa).</summary>
        public List<SegmentRange> checkpointSkips = new List<SegmentRange>();

        /// <summary>Pista aberta, sem voltas: larga a startMeters do início e chega a finishMeters do fim.</summary>
        public bool pointToPoint = false;
        public float startMeters = 0f;
        public float finishMeters = 0f;

        // ---- Regras ----
        public int laps = 3;
        public int gridSize = 6;

        // ---- Visual ----
        public Color roadColor = new Color(0.17f, 0.17f, 0.19f);
        public Color shoulderColor = new Color(0.38f, 0.38f, 0.40f);
        public Color groundColor = new Color(0.22f, 0.26f, 0.21f);
        public Color wallColor = new Color(0.55f, 0.55f, 0.58f);
        public float groundSize = 2600f;
        public float groundY = -0.8f;

        /// <summary>
        /// Centro do plano de chão (XZ). Importa quando existe fundo de horizonte:
        /// se o chão não estiver centrado junto com ele, a borda do plano escapa por
        /// um dos lados e aparece como uma faixa no horizonte.
        /// </summary>
        public Vector2 groundCenter = Vector2.zero;

        /// <summary>
        /// Chão retangular em vez de quadrado. Zero = usa groundSize nos dois eixos.
        /// Serve para o chão TERMINAR de propósito em algum lugar — no porto a terra
        /// acaba no cais e depois é água, e um quadrado gigante cobriria o mar.
        /// </summary>
        public Vector2 groundSizeXZ = Vector2.zero;

        public Vector3 sunEuler = new Vector3(48f, -35f, 0f);
        public Color sunColor = new Color(1f, 0.96f, 0.88f);
        public float sunIntensity = 1.15f;
        public Color ambientColor = new Color(0.42f, 0.45f, 0.52f);

        public bool fog = true;
        public Color fogColor = new Color(0.62f, 0.68f, 0.76f);
        public float fogDensity = 0.0025f;

        /// <summary>Caixas onde a parede invisível da pista não é criada (saída secreta, rampa).</summary>
        public List<Bounds> wallGaps = new List<Bounds>();

        // ---- Estrutura destrutível ----
        /// <summary>
        /// Trechos construídos como peças soltas, prontas para desabar.
        /// É o que permite a ponte cair de verdade no meio da corrida.
        /// </summary>
        public List<SegmentRange> chunkedSegments = new List<SegmentRange>();

        /// <summary>Espessura dos pedaços destrutíveis (metros).</summary>
        public float chunkThickness = 1.2f;

        // ---- Rotas ----
        public List<DetourSpec> detours = new List<DetourSpec>();

        // ---- Calçada ----
        /// <summary>Largura da calçada de cada lado da pista. 0 = sem calçada.</summary>
        public float sidewalkWidth = 0f;
        public float curbHeight = 0.22f;
        public Color sidewalkColor = new Color(0.70f, 0.70f, 0.68f);

        // ---- Decoração ----
        public List<DecorSpec> decor = new List<DecorSpec>();

        /// <summary>Muros de rua (fileiras de prédios coladas na pista).</summary>
        public List<StreetWallSpec> streetWalls = new List<StreetWallSpec>();

        /// <summary>Bairros em grade atrás dos muros.</summary>
        public List<CityDistrictSpec> districts = new List<CityDistrictSpec>();

        /// <summary>Fileiras de peças inteiras (contêiner, galpão, cerca, mastro).</summary>
        public List<PropRowSpec> propRows = new List<PropRowSpec>();

        /// <summary>Pátios industriais em grade.</summary>
        public List<YardSpec> yards = new List<YardSpec>();

        /// <summary>Bordas de cais com água depois.</summary>
        public List<QuaySpec> quays = new List<QuaySpec>();

        /// <summary>Fundo de horizonte. Nulo = sem fundo.</summary>
        public SkylineSpec skyline = null;

        // ---- Extras por mapa ----
        /// <summary>Rampas de impulso, em frações da volta.</summary>
        public List<float> boostPads = new List<float>();

        /// <summary>Chamado depois da pista e da decoração: cenário específico do mapa.</summary>
        public Action<MapBuildContext> dressSet;

        /// <summary>Chamado por último: monta os eventos e as fases do mapa.</summary>
        public Action<MapBuildContext> buildEvents;

        /// <summary>Semente do aleatório, para o mapa sair igual a cada geração.</summary>
        public int randomSeed = 1234;
    }
}
