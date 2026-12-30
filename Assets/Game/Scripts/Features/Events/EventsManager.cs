using CatGame.Core;
using CatGame.Core.Interfaces;
using System;
using System.Collections;
using Unity.Netcode;
using UnityEngine;

namespace CatGame.Features.Events
{
    /// <summary>
    /// Sorteia e controla os eventos da partida.
    /// </summary>
    public class EventsManager : NetworkBehaviour
    {
        [Serializable]
        public class MatchEventSettings
        {
            public MatchEventType eventType;
            [Min(0.1f)] public float eventDuration;
        }

        [Header("Stats")]
        [Tooltip("Tempo de espera depois que a partida começa, antes do primeiro sorteio.")]
        [SerializeField, Min(0f)] private float startDelay;
        [SerializeField, Min(0f)] private float timeToEventMin;
        [SerializeField, Min(0f)] private float timeToEventMax;
        [SerializeField] private MatchEventSettings[] eventsEntry;

        private readonly NetworkVariable<MatchEventState> currentEvent = new();

        private Coroutine eventsLoop;
        private bool isSubscribedToGameState;

        public static EventsManager Instance { get; private set; }

        public MatchEventState CurrentEvent => IsSpawned ? currentEvent.Value : MatchEventState.None;

        /// <summary>
        /// Tempo do server, usado para os efeitos ficarem sincronizados entre as máquinas.
        /// </summary>
        public double ServerTime => NetworkManager.Singleton != null ? NetworkManager.Singleton.ServerTime.Time : 0d;

        public event Action<MatchEventState> OnGameEventChanged;

        #region Unity

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else if (Instance != this)
            {
                Core.Logger.LogWarning("[EventsManager] Objeto duplicado.");
                Destroy(this);
                return;
            }
        }

        public override void OnDestroy()
        {
            UnsubscribeFromGameState();

            if (Instance == this)
                Instance = null;

            base.OnDestroy();
        }

        private void OnValidate()
        {
            if (timeToEventMax < timeToEventMin)
                timeToEventMax = timeToEventMin;
        }

        #endregion

        #region Network

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();

            currentEvent.OnValueChanged += CurrentEvent_OnValueChanged;

            if (IsServer)
                SubscribeToGameState();

            // Avisa o estado atual para quem se inscreveu antes do spawn.
            OnGameEventChanged?.Invoke(currentEvent.Value);
        }

        public override void OnNetworkDespawn()
        {
            currentEvent.OnValueChanged -= CurrentEvent_OnValueChanged;

            if (IsServer)
            {
                UnsubscribeFromGameState();
                StopEventsLoop();
            }

            // Encerra os efeitos mesmo se a sessão cair no meio de um evento.
            OnGameEventChanged?.Invoke(MatchEventState.None);

            base.OnNetworkDespawn();
        }

        #endregion

        #region Server

        private void SubscribeToGameState()
        {
            if (isSubscribedToGameState || GameManager.Instance == null)
                return;

            GameManager.Instance.OnGameStateChanged += GameManager_OnGameStateChanged;
            isSubscribedToGameState = true;

            GameManager_OnGameStateChanged(GameManager.Instance.GetGameState());
        }

        private void UnsubscribeFromGameState()
        {
            if (!isSubscribedToGameState)
                return;

            if (GameManager.Instance != null)
                GameManager.Instance.OnGameStateChanged -= GameManager_OnGameStateChanged;

            isSubscribedToGameState = false;
        }

        private void GameManager_OnGameStateChanged(GameManager.GameState gameState)
        {
            switch (gameState)
            {
                case GameManager.GameState.Playing:
                    StartEvents();
                    break;

                case GameManager.GameState.NotInit:
                case GameManager.GameState.Ending:
                case GameManager.GameState.GameOver:
                    StopEvents();
                    break;
            }
        }

        private void StartEvents()
        {
            if (eventsLoop != null) // Os eventos já foram iniciados.
                return;

            if (!ServiceLocator.Get<IMatchSettingsService>().Current.HasEvents)
                return;

            if (eventsEntry == null || eventsEntry.Length == 0)
            {
                Core.Logger.LogWarning("[EventsManager] Nenhum evento configurado no Inspector.");
                return;
            }

            eventsLoop = StartCoroutine(EventsLoop());
        }

        private IEnumerator EventsLoop()
        {
            if (startDelay > 0f)
                yield return new WaitForSeconds(startDelay);

            while (true)
            {
                float delay = UnityEngine.Random.Range(timeToEventMin, timeToEventMax);
                yield return new WaitForSeconds(delay);

                MatchEventSettings eventSettings = eventsEntry[UnityEngine.Random.Range(0, eventsEntry.Length)];

                if (eventSettings == null || eventSettings.eventType == MatchEventType.None)
                    continue;

                currentEvent.Value = new MatchEventState
                {
                    type = eventSettings.eventType,
                    seed = UnityEngine.Random.Range(int.MinValue, int.MaxValue),
                    startTime = ServerTime,
                    duration = eventSettings.eventDuration
                };

                yield return new WaitForSeconds(eventSettings.eventDuration);

                currentEvent.Value = MatchEventState.None;
            }
        }

        private void StopEvents()
        {
            StopEventsLoop();

            if (IsSpawned)
                currentEvent.Value = MatchEventState.None;
        }

        private void StopEventsLoop()
        {
            if (eventsLoop == null)
                return;

            StopCoroutine(eventsLoop);
            eventsLoop = null;
        }

        #endregion

        #region Client

        private void CurrentEvent_OnValueChanged(MatchEventState previousEvent, MatchEventState newEvent)
        {
            OnGameEventChanged?.Invoke(newEvent);
        }

        public bool IsEventInProgress()
        {
            return CurrentEvent.IsActive;
        }

        #endregion
    }
}
