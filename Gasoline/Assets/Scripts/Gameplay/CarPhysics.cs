using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Gasoline.Core;


public class CarPhysics : MonoBehaviour
{
    [Header("Entrada modular")]
    [Tooltip("Componente que implementa IVehicleInputProvider (jogador local, IA ou rede). " +
             "Vazio = usa o InputManager legado (teclado + joystick virtual).")]
    public MonoBehaviour inputProvider;

    private IVehicleInputProvider _input;
    private IVehicleInputProvider Input_
    {
        get
        {
            IVehicleInputProvider candidate = inputProvider as IVehicleInputProvider;
            if (candidate != null) return candidate;

            if (_input == null)
                _input = new LegacyInputBridge();

            return _input;
        }
    }

    /// <summary>Fallback: lê direto do InputManager, preservando o comportamento antigo.</summary>
    private class LegacyInputBridge : IVehicleInputProvider
    {
        public float Horizontal { get { return InputManager.Instance != null ? InputManager.Instance.GetHorizontal() : 0f; } }
        public float Vertical { get { return InputManager.Instance != null ? InputManager.Instance.GetVertical() : 0f; } }
        public float Handbrake { get { return InputManager.Instance != null ? InputManager.Instance.GetJump() : 0f; } }
    }

    public enum groundCheck { rayCast, sphereCaste };
    public enum MovementMode { Velocity, AngularVelocity };
    public MovementMode movementMode;
    public groundCheck GroundCheck;
    public LayerMask drivableSurface;

    public float MaxSpeed, accelaration, turn, gravity = 7f, downforce = 5f;
    public bool AirControl = false;
    public Rigidbody rb, carBody;

    [HideInInspector]
    public RaycastHit hit;
    public AnimationCurve frictionCurve;
    public AnimationCurve turnCurve;
    public PhysicsMaterial frictionMaterial;
    [Header("Visuals")]
    public Transform BodyMesh;
    public Transform[] FrontWheels = new Transform[2];
    public Transform[] RearWheels = new Transform[2];
    [HideInInspector]
    public Vector3 carVelocity;

    [Range(0, 10)]
    public float BodyTilt;
    [Header("Audio settings")]
    public AudioSource engineSound;
    [Range(0, 1)]
    public float minPitch;
    [Range(1, 3)]
    public float MaxPitch;
    public AudioSource SkidSound;

    [HideInInspector]
    public float skidWidth;


    private float radius, horizontalInput, verticalInput, handbrakeInput;

    [Header("Modificadores de pista (boost pads, óleo, grama)")]
    [Tooltip("1 = normal. Boost pads sobem isso temporariamente.")]
    public float speedBoostMultiplier = 1f;
    [Tooltip("1 = normal. Óleo/grama reduzem a aderência.")]
    public float gripMultiplier = 1f;

    /// <summary>
    /// Boost do medidor (1 = desligado). Canal separado de speedBoostMultiplier de propósito: só o
    /// CarBoost escreve aqui, então zona de superfície e boost pad não "salvam" o boost por engano.
    /// </summary>
    [System.NonSerialized] public float nitroMultiplier = 1f;

    /// <summary>Multiplicador final de velocidade: pista e medidor não se somam, vale o maior.</summary>
    public float SpeedMultiplier
    {
        get
        {
            return nitroMultiplier > 1.001f && speedBoostMultiplier >= 1f
                ? Mathf.Max(speedBoostMultiplier, nitroMultiplier)
                : speedBoostMultiplier * nitroMultiplier;
        }
    }

    /// <summary>Velocidade máxima já com os modificadores de pista e o boost aplicados.</summary>
    public float EffectiveMaxSpeed { get { return MaxSpeed * Mathf.Max(0.1f, SpeedMultiplier); } }

    /// <summary>
    /// Volante mínimo ao acelerar quase parado (0 = desligado). A curva do volante vale zero com o carro
    /// parado: de bico no muro ele não virava e só saía de ré. O RoadAssist liga para o jogador.
    /// </summary>
    [System.NonSerialized] public float crawlSteer;
    private Vector3 origin;

    [Header("Aderência e drift (modo Velocity)")]
    [Tooltip("Liga a aderência lateral e o estado de drift. Desligado = física antiga (o carro desliza em toda curva).")]
    public bool arcadeHandling = true;
    [Tooltip("Aderência normal: quanto do deslize lateral some por segundo. Maior = mais preso ao chão.")]
    public float gripRate = 7f;
    [Tooltip("Aderência durante o drift. Menor = a traseira abre mais.")]
    public float driftGripRate = 2.2f;
    [Tooltip("Força do volante fora do drift (1 = a do campo turn).")]
    [Range(0.2f, 1.5f)] public float gripSteer = 0.6f;
    [Tooltip("Força do volante durante o drift.")]
    [Range(0.2f, 1.5f)] public float driftSteer = 0.9f;
    [Tooltip("Quanto da velocidade lateral perdida volta como velocidade para a frente no drift. Mantém o embalo.")]
    [Range(0f, 1f)] public float driftCarry = 0.6f;
    [Tooltip("Velocidade que o carro busca com o drift aberto (fração da máxima).")]
    [Range(0.4f, 1f)] public float driftSpeed = 0.75f;
    [Tooltip("Volante a partir do qual a curva vira drift sozinha (o celular não tem botão de freio de mão).")]
    [Range(0.5f, 1f)] public float driftSteerThreshold = 0.85f;
    [Tooltip("Tempo (s) de volante cheio até o drift começar sem freio de mão.")]
    public float driftSteerDelay = 0.3f;
    [Tooltip("Velocidade mínima (m/s) para entrar em drift.")]
    public float driftMinSpeed = 16f;
    [Tooltip("Quão rápido a aderência cai ao entrar e volta ao sair do drift (por segundo).")]
    public float driftBlendIn = 5f, driftBlendOut = 2.5f;
    [Tooltip("Freio com a ré cheia (m/s²).")]
    public float brakeDecel = 45f;

    private float _driftBlend, _fullSteerTime;

    // ---- gelo e óleo ----
    /// <summary>Quanto do atrito do pneu sobra no piso totalmente liso.</summary>
    private const float SlickGrip = 0.1f;
    /// <summary>Quanto do volante, da aceleração e do freio sobra no piso totalmente liso.</summary>
    private const float SlickSteer = 0.7f, SlickAccel = 0.12f, SlickBrake = 0.2f;
    /// <summary>Ângulo (graus) de escorregão em que o volante para de abrir mais o carro: ele desliza sem rodar.</summary>
    private const float SlickOpenFrom = 12f, SlickOpenTo = 32f;

    private float _slick, _slickGoal, _slickUntil;

    /// <summary>Quanto o carro está escorregando agora: 0 normal, 1 óleo puro.</summary>
    public float Slipperiness { get { return _slick; } }

    /// <summary>
    /// O carro está em cima de gelo ou óleo. Chamar a cada passo da física enquanto estiver; depois de sair o pneu
    /// ainda fica liso por um instante e o atrito volta aos poucos. Só tira atrito: nada empurra nem gira o carro.
    /// Ele segue na direção em que já ia, e volante, acelerador e freio rendem menos.
    /// </summary>
    public void Slick(float amount, float linger)
    {
        _slickGoal = Mathf.Clamp01(amount);
        _slickUntil = Mathf.Max(_slickUntil, Time.time + linger);
    }

    /// <summary>Volta ao normal na hora (carro recolocado na pista).</summary>
    public void DrySlick() { _slick = 0f; _slickUntil = -1f; }

    /// <summary>Atualiza o quanto o piso está liso e devolve o volante que vale neste passo.</summary>
    private float UpdateSlick(float dt)
    {
        bool on = Time.time < _slickUntil;
        _slick = Mathf.MoveTowards(_slick, on ? _slickGoal : 0f, (on ? 9f : 1.6f) * dt);
        if (_slick <= 0f) return horizontalInput;

        float hold = Mathf.Lerp(1f, SlickSteer, _slick);
        // virar para o lado que abre ainda mais o escorregão perde força; virar contra ele continua valendo
        if (horizontalInput * carVelocity.x < 0f && carVelocity.z > 0f)
        {
            float open = Mathf.Atan2(Mathf.Abs(carVelocity.x), carVelocity.z) * Mathf.Rad2Deg;
            hold *= 1f - _slick * Mathf.InverseLerp(SlickOpenFrom, SlickOpenTo, open);
        }
        return horizontalInput * hold;
    }

    /// <summary>
    /// O atrito da esfera com o chão também cai. Sem isso o contato continuava segurando o carro e puxando o movimento
    /// de volta para o bico, mesmo com o pneu liso.
    /// </summary>
    private void SlickContact()
    {
        if (_ownFriction == null) return;
        bool slick = _slick > 0f;
        if (slick)
        {
            // a combinação normal pega o maior atrito dos dois, e aí o do chão valeria sempre
            _ownFriction.frictionCombine = PhysicsMaterialCombine.Minimum;
            float left = Mathf.Pow(SlickGrip, _slick);
            _ownFriction.dynamicFriction *= left;
            _ownFriction.staticFriction = _dryStatic * left;
        }
        else if (_slickContact)
        {
            _ownFriction.frictionCombine = _dryCombine;
            _ownFriction.staticFriction = _dryStatic;
        }
        _slickContact = slick;
    }

    private bool _slickContact;
    private float _dryStatic;
    private PhysicsMaterialCombine _dryCombine;

    /// <summary>O carro está em drift (freio de mão com volante, ou volante cheio sustentado).</summary>
    public bool IsDrifting { get; private set; }

    public bool canMove = false;
    
    [Header("Debug")]
    public bool showDebugLogs = false;

    private PhysicsMaterial _ownFriction;

    private void Awake()
    {
        // Uma cópia do atrito por carro. Antes todos escreviam no mesmo asset: um carro
        // deslizando mudava a aderência dos outros (e o arquivo no disco).
        if (frictionMaterial == null || rb == null) return;
        PhysicsMaterial shared = frictionMaterial;
        _ownFriction = Instantiate(shared);
        foreach (Collider c in rb.GetComponents<Collider>())
            if (c.sharedMaterial == shared) c.sharedMaterial = _ownFriction;
        frictionMaterial = _ownFriction;
        _dryStatic = shared.staticFriction; _dryCombine = shared.frictionCombine;
    }

    private void OnDestroy()
    {
        if (_ownFriction != null) Destroy(_ownFriction);
    }

    private void Start()
    {
        radius = rb.GetComponent<SphereCollider>().radius;
        if (movementMode == MovementMode.AngularVelocity)
        {
            Physics.defaultMaxAngularSpeed = 100;
        }
        
        if (showDebugLogs)
            Debug.Log($"[CarPhysics] Iniciado - canMove: {canMove}");
    }
    private void Update()
    {

        if (canMove)
        {
            // A entrada vem do provider (jogador local, IA ou rede).
            IVehicleInputProvider source = Input_;
            horizontalInput = source.Horizontal;
            verticalInput = source.Vertical;
            handbrakeInput = source.Handbrake;

            // Log apenas quando há input
            if (showDebugLogs && (Mathf.Abs(horizontalInput) > 0.01f || Mathf.Abs(verticalInput) > 0.01f))
            {
                Debug.Log($"[CarPhysics] Input recebido - Horizontal: {horizontalInput:F2}, Vertical: {verticalInput:F2}");
            }
        }
        else
        {
            // Sem controle (contagem regressiva, fim de corrida, cutscene): zera a entrada.
            horizontalInput = 0f;
            verticalInput = 0f;
            handbrakeInput = 0f;
        }
        Visuals();
        AudioManager();

    }
    public void AudioManager()
    {
        engineSound.pitch = Mathf.Lerp(minPitch, MaxPitch, Mathf.Abs(carVelocity.z) / MaxSpeed);
        if (Mathf.Abs(carVelocity.x) > 10 && grounded())
        {
            SkidSound.mute = false;
        }
        else
        {
            SkidSound.mute = true;
        }
    }

    public void ToggleMovent()
    {
        canMove = !canMove;
        if (showDebugLogs)
            Debug.Log($"[CarPhysics] ToggleMovent chamado - canMove agora é: {canMove}");
    }
    
    /// <summary>
    /// Ativa o movimento do veículo (chamado por Timeline/Signals)
    /// </summary>
    public void EnableMovement()
    {
        canMove = true;
        Debug.Log("[CarPhysics] EnableMovement chamado - Movimento ATIVADO");
    }
    
    /// <summary>
    /// Desativa o movimento do veículo
    /// </summary>
    public void DisableMovement()
    {
        canMove = false;
        Debug.Log("[CarPhysics] DisableMovement chamado - Movimento DESATIVADO");
    }
    
    /// <summary>
    /// Define o estado de movimento diretamente
    /// </summary>
    public void SetCanMove(bool value)
    {
        canMove = value;
        if (showDebugLogs)
            Debug.Log($"[CarPhysics] SetCanMove chamado com valor: {value}");
    }

    void FixedUpdate()
    {
        carVelocity = carBody.transform.InverseTransformDirection(carBody.linearVelocity);

        if (Mathf.Abs(carVelocity.x) > 0 || _slickContact)
        {

            frictionMaterial.dynamicFriction =
                frictionCurve.Evaluate(Mathf.Abs(carVelocity.x / 100)) * Mathf.Max(0.05f, gripMultiplier);
        }


        bool onGround = grounded();
        bool arcade = arcadeHandling && movementMode == MovementMode.Velocity;
        if (arcade) UpdateDrift(onGround);
        float steerNow = arcade ? UpdateSlick(Time.fixedDeltaTime) : horizontalInput;
        SlickContact();

        if (onGround)
        {

            float sign = Mathf.Sign(carVelocity.z);
            float TurnMultiplyer = turnCurve.Evaluate(carVelocity.magnitude / MaxSpeed);
            if (arcade)
            {
                // devagar o volante vira por inteiro (manobra, sair do muro)
                float gripped = Mathf.Lerp(1f, gripSteer, Mathf.InverseLerp(8f, 25f, carVelocity.magnitude));
                TurnMultiplyer *= Mathf.Lerp(gripped, driftSteer, _driftBlend);
                if (crawlSteer > 0f && verticalInput > 0.1f && carVelocity.magnitude < 6f)
                {
                    TurnMultiplyer = Mathf.Max(TurnMultiplyer, crawlSteer);
                    sign = 1f;   // encostado no muro a velocidade treme em volta de zero e o volante invertia
                }
            }
            if (verticalInput > 0.1f || carVelocity.z > 1)
            {
                carBody.AddTorque(Vector3.up * steerNow * sign * turn * 100 * TurnMultiplyer);
            }
            else if (verticalInput < -0.1f || carVelocity.z < -1)
            {
                carBody.AddTorque(Vector3.up * steerNow * sign * turn * 100 * TurnMultiplyer);
            }


            // na física nova o freio de mão não trava a esfera (isso matava a velocidade)
            if (handbrakeInput > 0.1f && !arcade)
            {
                rb.constraints = RigidbodyConstraints.FreezeRotationX;
            }
            else
            {
                rb.constraints = RigidbodyConstraints.None;
            }



            if (arcade)
            {
                ApplyArcadeForces(Time.fixedDeltaTime);
            }
            else if (movementMode == MovementMode.AngularVelocity)
            {
                if (Mathf.Abs(verticalInput) > 0.1f)
                {
                    rb.angularVelocity = Vector3.Lerp(rb.angularVelocity, carBody.transform.right * verticalInput * EffectiveMaxSpeed / radius, accelaration * Time.deltaTime);
                }
            }
            else if (movementMode == MovementMode.Velocity)
            {
                if (Mathf.Abs(verticalInput) > 0.1f && handbrakeInput < 0.1f)
                {
                    rb.linearVelocity = Vector3.Lerp(rb.linearVelocity, carBody.transform.forward * verticalInput * EffectiveMaxSpeed, accelaration / 10 * Time.deltaTime);
                }
            }

            rb.AddForce(-transform.up * downforce * rb.mass);

            carBody.MoveRotation(Quaternion.Slerp(carBody.rotation, Quaternion.FromToRotation(carBody.transform.up, hit.normal) * carBody.transform.rotation, 0.12f));
        }
        else
        {
            if (AirControl)
            {
                float TurnMultiplyer = turnCurve.Evaluate(carVelocity.magnitude / MaxSpeed);

                carBody.AddTorque(Vector3.up * horizontalInput * turn * 100 * TurnMultiplyer);
            }

            carBody.MoveRotation(Quaternion.Slerp(carBody.rotation, Quaternion.FromToRotation(carBody.transform.up, Vector3.up) * carBody.transform.rotation, 0.02f));
            rb.linearVelocity = Vector3.Lerp(rb.linearVelocity, rb.linearVelocity + Vector3.down * gravity, Time.deltaTime * gravity);
        }

    }

    private void UpdateDrift(bool onGround)
    {
        float dt = Time.fixedDeltaTime;
        float steer = Mathf.Abs(horizontalInput);
        bool handbrake = handbrakeInput > 0.1f;
        bool fastEnough = carVelocity.z > driftMinSpeed;

        _fullSteerTime = steer >= driftSteerThreshold && fastEnough ? _fullSteerTime + dt : 0f;

        if (!IsDrifting)
        {
            IsDrifting = onGround && fastEnough &&
                         ((handbrake && steer > 0.2f) || _fullSteerTime >= driftSteerDelay);
        }
        else
        {
            // Sai quando o jogador alivia o volante, ou quando o carro já perdeu o embalo.
            // No ar o estado fica como está.
            bool released = steer < 0.35f && !handbrake;
            bool tooSlow = carVelocity.magnitude < driftMinSpeed * 0.6f;
            if (onGround && (released || tooSlow)) IsDrifting = false;
        }

        _driftBlend = Mathf.MoveTowards(_driftBlend, IsDrifting ? 1f : 0f,
                                        (IsDrifting ? driftBlendIn : driftBlendOut) * dt);
    }

    /// <summary>
    /// Separa a velocidade em frente e lado: a frente obedece ao acelerador e ao freio, o lado
    /// é segurado pela aderência. A mesma variação vai para a esfera e para a carroceria, que
    /// têm a mesma massa e são ligadas por uma junta, para a junta não consumir metade dela.
    /// </summary>
    private void ApplyArcadeForces(float dt)
    {
        Transform body = carBody.transform;
        Vector3 local = body.InverseTransformDirection(rb.linearVelocity);
        Vector3 delta = Vector3.zero;

        // lado
        float grip = Mathf.Lerp(gripRate, driftGripRate, _driftBlend) * Mathf.Max(0.05f, gripMultiplier) * Mathf.Pow(SlickGrip, _slick);
        delta.x = -local.x * (1f - Mathf.Exp(-grip * dt));

        // frente
        bool handbrake = handbrakeInput > 0.1f;
        float accelRate = accelaration / 20f * Mathf.Lerp(1f, SlickAccel, _slick), brake = brakeDecel * Mathf.Lerp(1f, SlickBrake, _slick);
        float topSpeed = EffectiveMaxSpeed * Mathf.Lerp(1f, driftSpeed, _driftBlend * (1f - _slick));   // no liso o carro não perde o embalo
        if (verticalInput > 0.1f)
        {
            if (local.z < -1f)
                delta.z = brake * dt;
            else
                delta.z = (verticalInput * topSpeed - local.z) * accelRate * dt;

            // o drift troca velocidade lateral por velocidade para a frente, sem passar do teto
            if (_driftBlend > 0f && local.z > 0f && local.z < topSpeed)
            {
                float lost = Mathf.Abs(local.x) - Mathf.Abs(local.x + delta.x);
                delta.z += lost * driftCarry * _driftBlend;
            }
        }
        else if (verticalInput < -0.1f)
        {
            if (local.z > 1f)
                delta.z = -Mathf.Min(local.z, brake * -verticalInput * dt);
            else
                delta.z = (verticalInput * MaxSpeed * 0.35f - local.z) * accelRate * 2.5f * dt;
        }

        // freio de mão sem drift (reto ou sem acelerador) é só um freio mais fraco
        if (handbrake && (!IsDrifting || verticalInput < 0.1f))
            delta.z = -Mathf.Clamp(local.z, -brake * 0.6f * dt, brake * 0.6f * dt);

        // Acelerando, segura o carro no chão nas cristas (igual à física antiga). Com boost
        // não segura: é o que deixa a rampa da Rodovia virar salto na velocidade menor.
        if (Mathf.Abs(verticalInput) > 0.1f && speedBoostMultiplier < 1.05f)
            delta.y = -local.y * accelRate * dt;

        Vector3 change = body.TransformDirection(delta);
        rb.AddForce(change, ForceMode.VelocityChange);
        carBody.AddForce(change, ForceMode.VelocityChange);
    }

    public void Visuals()
    {
        foreach (Transform FW in FrontWheels)
        {
            FW.localRotation = Quaternion.Slerp(FW.localRotation, Quaternion.Euler(FW.localRotation.eulerAngles.x,
                               30 * horizontalInput, FW.localRotation.eulerAngles.z), 0.1f);
            FW.GetChild(0).localRotation = rb.transform.localRotation;
        }
        RearWheels[0].localRotation = rb.transform.localRotation;
        RearWheels[1].localRotation = rb.transform.localRotation;

        if (carVelocity.z > 1)
        {
            BodyMesh.localRotation = Quaternion.Slerp(BodyMesh.localRotation, Quaternion.Euler(Mathf.Lerp(0, -5, carVelocity.z / MaxSpeed),
                               BodyMesh.localRotation.eulerAngles.y, BodyTilt * horizontalInput), 0.05f);
        }
        else
        {
            BodyMesh.localRotation = Quaternion.Slerp(BodyMesh.localRotation, Quaternion.Euler(0, 0, 0), 0.05f);
        }


    }

    public bool grounded()
    {
        origin = rb.position + rb.GetComponent<SphereCollider>().radius * Vector3.up;
        var direction = -transform.up;
        var maxdistance = rb.GetComponent<SphereCollider>().radius + 0.2f;

        if (GroundCheck == groundCheck.rayCast)
        {
            if (Physics.Raycast(rb.position, Vector3.down, out hit, maxdistance, drivableSurface))
            {
                return true;
            }
            else
            {
                return false;
            }
        }

        else if (GroundCheck == groundCheck.sphereCaste)
        {
            if (Physics.SphereCast(origin, radius + 0.1f, direction, out hit, maxdistance, drivableSurface))
            {
                return true;

            }
            else
            {
                return false;
            }
        }
        else { return false; }
    }



}

