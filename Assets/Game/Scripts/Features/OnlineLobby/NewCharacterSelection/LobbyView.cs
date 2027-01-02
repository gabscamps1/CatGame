using CatGame.Capabilities.UISystem;
using CatGame.Core;
using CatGame.Core.Enums;
using CatGame.Core.Interfaces;
using System;
using TMPro;
using UnityEngine;

namespace CatGame.Features.CharacterSelection
{
    public class LobbyView : BaseUIScreen, ILobbyView
    {
        [SerializeField] private LobbySlotView[] slotViews;
        [SerializeField] private ButtonElement startButton;
        [SerializeField] private MenuController menuController;
        [SerializeField] private TextMeshProUGUI socketTMP;
        private string port;

        [Header("Match Settings")]
        [SerializeField] private GameObject settingsPrompt;

        [Header("Localization")]
        [SerializeField] private string portID;

        public int SlotCount => slotViews.Length;

        public event Action<int, int> CyclePressed;
        public event Action<int> ConfirmPressed;
        public event Action<int> CancelPressed;
        public event Action StartPressed;

        public event Action OnCloseLobbyPressed;

        private ILocalizationService localizationService;

        private void Awake()
        {
            for (int i = 0; i < slotViews.Length; i++)
            {
                int index = i;
                slotViews[i].Cycled += direction => CyclePressed?.Invoke(index, direction);
                slotViews[i].Confirmed += () => ConfirmPressed?.Invoke(index);
                slotViews[i].Cancelled += () => CancelPressed?.Invoke(index);
            }

            startButton.OnSubmittedEvent += (_,_) => StartPressed?.Invoke();
        }

        private void Start()
        {
            localizationService = ServiceLocator.Get<ILocalizationService>();
            localizationService.OnLocalizationChanged += LocalizationService_OnLocalizationChanged;
            LocalizationService_OnLocalizationChanged();
        }

        private void OnDestroy()
        {
            localizationService.OnLocalizationChanged -= LocalizationService_OnLocalizationChanged;
        }

        #region Events

        private void LocalizationService_OnLocalizationChanged() => RefreshText();

        #endregion


        public override bool CanHide()
        {
            OnCloseLobbyPressed?.Invoke();
            return false;
        }

        protected override void OnBeforeHide()
        {
            IUIService uiService = ServiceLocator.Get<IUIService>();

            // Garante que a pop de fechar o lobby esteja fechada quando o lobby for finalizado.
            if (uiService.IsVisible(PanelType.QuitLobbyPopup))
            {
                uiService.Close(PanelType.QuitLobbyPopup);   
            }
        }

        public void SetStartInteractable(bool interactable)
        {
            startButton.SetInteractable(interactable);
        }

        public void ShowEmptySlot(int index, bool isJoining)
        {
            slotViews[index].ShowEmpty(isJoining);
        }

        public void ShowSlot(int index, LobbySlot slot, bool editable)
        {
            slotViews[index].Show(slot, editable);
        }

        public LobbySlotView GetSlotView(int index) => slotViews[index];

        /// <summary>
        /// Mostra ou esconde a dica do botão que abre as configurações da partida.
        /// </summary>
        public void SetSettingsPromptVisible(bool visible)
        {
            settingsPrompt.SetActive(visible);
        }

        public void CloseMenu()
        {
            // Fecha antes de voltar, para a navegação do lobby estar no topo quando o menu trocar.
            ServiceLocator.Get<IUIService>().Close(PanelType.MatchSettingsPopup);

            menuController.ReturnMenu(true);
        }

        public void ShotSocket(string socket)
        {
            port = socket;
            RefreshText();
        }

        private void RefreshText()
        {
            if (localizationService == null) return;
            socketTMP.text = $"{localizationService.GetTextByID(portID)} {port}";
        }
    }
}