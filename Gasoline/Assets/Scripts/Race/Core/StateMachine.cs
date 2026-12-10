using System;
using System.Collections.Generic;

namespace Gasoline.Core
{
    /// <summary>
    /// Contrato de um estado genérico. Usado pela corrida, pelo mapa e pela IA.
    /// </summary>
    public interface IState<TContext>
    {
        string Id { get; }
        void Enter(TContext context);
        void Tick(TContext context, float deltaTime);
        void Exit(TContext context);
    }

    /// <summary>
    /// Estado baseado em delegates, para montar máquinas de estado sem criar classes novas.
    /// </summary>
    public class DelegateState<TContext> : IState<TContext>
    {
        public string Id { get; private set; }

        private readonly Action<TContext> _enter;
        private readonly Action<TContext, float> _tick;
        private readonly Action<TContext> _exit;

        public DelegateState(string id,
                             Action<TContext> enter = null,
                             Action<TContext, float> tick = null,
                             Action<TContext> exit = null)
        {
            Id = id;
            _enter = enter;
            _tick = tick;
            _exit = exit;
        }

        public void Enter(TContext context) { if (_enter != null) _enter(context); }
        public void Tick(TContext context, float dt) { if (_tick != null) _tick(context, dt); }
        public void Exit(TContext context) { if (_exit != null) _exit(context); }
    }

    /// <summary>
    /// Máquina de estados genérica e reutilizável.
    /// Registre os estados por id, chame Change para transicionar e Tick a cada frame.
    /// </summary>
    public class StateMachine<TContext>
    {
        private readonly Dictionary<string, IState<TContext>> _states =
            new Dictionary<string, IState<TContext>>(StringComparer.Ordinal);

        private readonly TContext _context;

        public IState<TContext> Current { get; private set; }
        public string CurrentId { get { return Current != null ? Current.Id : null; } }
        public float TimeInState { get; private set; }

        /// <summary>Disparado depois do Enter do novo estado. (idAnterior, idNovo)</summary>
        public event Action<string, string> OnStateChanged;

        public StateMachine(TContext context)
        {
            _context = context;
        }

        public StateMachine<TContext> Register(IState<TContext> state)
        {
            if (state == null) return this;
            _states[state.Id] = state;
            return this;
        }

        public bool Has(string id)
        {
            return id != null && _states.ContainsKey(id);
        }

        public IState<TContext> Get(string id)
        {
            IState<TContext> s;
            return id != null && _states.TryGetValue(id, out s) ? s : null;
        }

        public bool Change(string id)
        {
            IState<TContext> next;
            if (id == null || !_states.TryGetValue(id, out next))
                return false;

            if (Current == next)
                return true;

            string previousId = CurrentId;

            if (Current != null)
                Current.Exit(_context);

            Current = next;
            TimeInState = 0f;
            Current.Enter(_context);

            if (OnStateChanged != null)
                OnStateChanged(previousId, id);

            return true;
        }

        public void Tick(float deltaTime)
        {
            if (Current == null) return;
            TimeInState += deltaTime;
            Current.Tick(_context, deltaTime);
        }

        public void Clear()
        {
            if (Current != null)
                Current.Exit(_context);
            Current = null;
            _states.Clear();
        }
    }
}
