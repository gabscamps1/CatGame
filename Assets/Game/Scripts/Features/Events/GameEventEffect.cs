using Unity.Netcode;
using UnityEngine;

namespace CatGame.Features.Events
{
    /// <summary>
    /// Base dos efeitos de um evento.
    /// </summary>
    public abstract class GameEventEffect : MonoBehaviour
    {
        [Header("Event")]
        [SerializeField] private MatchEventType eventType;

        private EventsManager eventsManager;
        private MatchEventState activeState;

        public MatchEventType EventType => eventType;
        protected bool IsActive => activeState.IsActive;
        protected MatchEventState ActiveState => activeState;

        /// <summary>
        /// Verdadeiro para efeitos de gameplay, que só rodam no server.
        /// </summary>
        protected virtual bool IsServerOnly => false;

        /// <summary>
        /// Tempo do server, para o efeito ser calculado igual em todas as máquinas.
        /// </summary>
        protected double ServerTime => eventsManager != null ? eventsManager.ServerTime : 0d;

        #region Unity

        // A inscrição fica no Start porque o Awake do EventsManager pode rodar depois do OnEnable deste objeto.
        protected virtual void Start()
        {
            if (eventType == MatchEventType.None)
                Core.Logger.LogWarning($"[{GetType().Name}] {name} está sem evento configurado.");

            eventsManager = EventsManager.Instance;

            if (eventsManager == null)
            {
                Core.Logger.LogWarning($"[{GetType().Name}] EventsManager não encontrado na cena.");
                return;
            }

            eventsManager.OnGameEventChanged += EventsManager_OnGameEventChanged;
            EventsManager_OnGameEventChanged(eventsManager.CurrentEvent);
        }

        protected virtual void OnDestroy()
        {
            if (eventsManager != null)
                eventsManager.OnGameEventChanged -= EventsManager_OnGameEventChanged;

            EndActiveEvent();
        }

        #endregion

        #region Event

        private void EventsManager_OnGameEventChanged(MatchEventState state)
        {
            if (IsServerOnly && !IsServerInstance())
                return;

            bool isThisEvent = state.IsActive && state.type == eventType;

            // O mesmo evento avisado de novo (spawn ou reinscrição) não reinicia o efeito.
            if (isThisEvent && activeState.Equals(state))
                return;

            EndActiveEvent();

            if (!isThisEvent)
                return;

            activeState = state;
            OnEventStarted(state);
        }

        private void EndActiveEvent()
        {
            if (!IsActive)
                return;

            activeState = MatchEventState.None;
            OnEventEnded();
        }

        private static bool IsServerInstance()
        {
            return NetworkManager.Singleton != null && NetworkManager.Singleton.IsServer;
        }

        protected abstract void OnEventStarted(MatchEventState state);
        protected abstract void OnEventEnded();

        #endregion
    }
}
