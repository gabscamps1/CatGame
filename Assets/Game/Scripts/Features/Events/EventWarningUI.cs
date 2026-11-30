using System;
using CatGame.Core;
using CatGame.Core.Data;
using CatGame.Core.Interfaces;
using TMPro;
using UnityEngine;

namespace CatGame.Features.Events
{
    public class EventWarningUI : MonoBehaviour
    {
        [Serializable]
        public class EventName
        {
            public MatchEventType eventType;
            public string nameId;
        }

        [Header("Display")]
        [Tooltip("Tempo na tela a partir do início do evento, contando a animação de saída.")]
        [SerializeField, Min(0f)] private float displayDuration = 2f;

        [Header("Components")]
        [Tooltip("Objeto do aviso. Fica desligado fora do aviso.")]
        [SerializeField] private GameObject warningObject;
        [SerializeField] private TMP_Text eventNameText;
        [Tooltip("Vazio tenta pegar do Warning Object.")]
        [SerializeField] private Animator warningAnimator;

        [Header("Exit Animation")]
        [Tooltip("Duração da animação de saída em segundos (use o tamanho do clip).")]
        [SerializeField, Min(0f)] private float exitAnimationDuration = 0.53f;
        private const string EXIT_TRIGGER_NAME = "ExitStart";

        [Header("Sound")]
        [SerializeField] private AudioData warningAudio;

        [Header("Localization")]
        [Tooltip("ID de localização do nome de cada evento.")]
        [SerializeField] private EventName[] eventNames;

        private EventsManager eventsManager;
        private ILocalizationService localizationService;
        private IAudioService audioService;
        private int exitTriggerHash;

        private MatchEventState shownState;
        private double hideServerTime; // Tempo do server em que o aviso termina de sumir.
        private bool isShowing;
        private bool isExiting;
        private float exitEndTime;

        #region Unity

        private void Awake()
        {
            if (warningAnimator == null && warningObject != null)
                warningAnimator = warningObject.GetComponent<Animator>();

            exitTriggerHash = Animator.StringToHash(EXIT_TRIGGER_NAME);

            localizationService = ServiceLocator.Get<ILocalizationService>();

            if (localizationService != null)
                localizationService.OnLocalizationChanged += LocalizationService_OnLocalizationChanged;

            if (warningObject != null)
                warningObject.SetActive(false);
        }

        private void Start()
        {
            audioService = ServiceLocator.Get<IAudioService>();
            eventsManager = EventsManager.Instance;

            if (eventsManager == null)
            {
                Core.Logger.LogWarning("[EventWarningUI] EventsManager não encontrado na cena.");
                return;
            }

            eventsManager.OnGameEventChanged += EventsManager_OnGameEventChanged;
            EventsManager_OnGameEventChanged(eventsManager.CurrentEvent);
        }

        private void Update()
        {
            if (!isShowing)
                return;

            if (isExiting)
            {
                if (Time.unscaledTime >= exitEndTime)
                    Hide();

                return;
            }

            // A saída começa antes do fim, para o aviso terminar de sumir exatamente no tempo combinado.
            double timeToHide = hideServerTime - eventsManager.ServerTime;

            if (timeToHide <= exitAnimationDuration)
                BeginExit();
        }

        private void OnDestroy()
        {
            if (eventsManager != null)
                eventsManager.OnGameEventChanged -= EventsManager_OnGameEventChanged;

            if (localizationService != null)
                localizationService.OnLocalizationChanged -= LocalizationService_OnLocalizationChanged;
        }

        #endregion

        #region Event

        private void EventsManager_OnGameEventChanged(MatchEventState state)
        {
            if (state.IsActive)
            {
                if (!isShowing || !shownState.Equals(state))
                    Show(state);

                return;
            }

            // O evento acabou (ou a partida terminou) com o aviso ainda na tela.
            if (isShowing && !isExiting)
                BeginExit();
        }

        private void LocalizationService_OnLocalizationChanged()
        {
            if (isShowing)
                RefreshText();
        }

        #endregion

        #region Warning

        private void Show(MatchEventState state)
        {
            if (warningObject == null)
                return;

            shownState = state;
            hideServerTime = state.startTime + displayDuration;
            isShowing = true;
            isExiting = false;

            RefreshText();

            // Religar o objeto reinicia o Animator na animação de entrada.
            warningObject.SetActive(false);
            warningObject.SetActive(true);

            if (audioService != null && warningAudio != null)
                audioService.PlaySFXClip(warningAudio, false);
        }

        private void BeginExit()
        {
            isExiting = true;
            exitEndTime = Time.unscaledTime + exitAnimationDuration;

            if (warningAnimator != null && warningAnimator.isActiveAndEnabled)
                warningAnimator.SetTrigger(exitTriggerHash);
        }

        private void Hide()
        {
            isShowing = false;
            isExiting = false;

            if (warningObject != null)
                warningObject.SetActive(false);
        }

        private void RefreshText()
        {
            if (eventNameText == null || localizationService == null)
                return;

            string nameId = GetNameId(shownState.type);

            if (string.IsNullOrEmpty(nameId))
            {
                Core.Logger.LogWarning($"[EventWarningUI] Evento {shownState.type} sem ID de localização no Inspector.");
                return;
            }

            eventNameText.text = localizationService.GetTextByID(nameId);
        }

        private string GetNameId(MatchEventType eventType)
        {
            if (eventNames == null)
                return null;

            for (int i = 0; i < eventNames.Length; i++)
            {
                if (eventNames[i] != null && eventNames[i].eventType == eventType)
                    return eventNames[i].nameId;
            }

            return null;
        }

        #endregion
    }
}
