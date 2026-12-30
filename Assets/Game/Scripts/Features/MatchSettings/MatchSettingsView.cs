using CatGame.Capabilities.UISystem;
using CatGame.Core;
using CatGame.Core.Data;
using CatGame.Core.Enums;
using CatGame.Core.Interfaces;
using System;
using UnityEngine;

namespace CatGame.Features.MatchSettings
{
    /// <summary>
    /// Popup das configurações da partida. Somente o jogador local 0 navega.
    /// </summary>
    public class MatchSettingsView : BasePanel
    {
        [SerializeField] private DropdownElement botDifficultDropdown;
        [SerializeField] private SliderElement numberOfBotsSlider;
        [SerializeField] private ToggleElement gameOverWithBotsToggle;
        [SerializeField] private ToggleElement hasEventsToggle;
        [SerializeField] private ToggleElement hasItensToggle;

        [Header("Sounds")]
        [SerializeField] private AudioData popupSound;

        [Header("Localization")]
        [SerializeField] private string easyID = "MATCH_DIFFICULTY_EASY";
        [SerializeField] private string mediumID = "MATCH_DIFFICULTY_MEDIUM";
        [SerializeField] private string hardID = "MATCH_DIFFICULTY_HARD";
        [SerializeField] private string veryHardID = "MATCH_DIFFICULTY_VERY_HARD";

        public event Action<int> OnBotDifficultyChanged;
        public event Action<int> OnNumberOfBotsChanged;
        public event Action<bool> OnGameOverValueChanged;
        public event Action<bool> OnHasEventsValueChanged;
        public event Action<bool> OnHasItensValueChanged;

        private readonly PlayerId playerId = new PlayerId(0);

        private INavigationGroup navigationGroup;
        private ILocalizationService localizationService;

        private void Awake()
        {
            localizationService = ServiceLocator.Get<ILocalizationService>();
            localizationService.OnLocalizationChanged += LocalizationService_OnLocalizationChanged;

            botDifficultDropdown.OnValueChanged += BotDifficultDropdown_OnValueChanged;
            numberOfBotsSlider.OnValueChanged += NumberOfBotsSlider_OnValueChanged;
            gameOverWithBotsToggle.OnValueChanged += GameOverWithBotsToggle_OnValueChanged;
            hasEventsToggle.OnValueChanged += HasEventsToggle_OnValueChanged;
            hasItensToggle.OnValueChanged += HasItensToggle_OnValueChanged;

            navigationGroup = new NavigationGroup(NavigationMode.Shared);
            navigationGroup.Register(botDifficultDropdown, true);
            navigationGroup.Register(numberOfBotsSlider);
            navigationGroup.Register(gameOverWithBotsToggle);
            navigationGroup.Register(hasEventsToggle);
            navigationGroup.Register(hasItensToggle);
            navigationGroup.OnCancelRequested += NavigationGroup_OnCancelRequested;

            // O idioma pode ter mudado antes de a popup começar a ouvir o serviço.
            LocalizationService_OnLocalizationChanged();
        }

        /// <inheritdoc/>
        protected override void OnDestroy()
        {
            base.OnDestroy();

            navigationGroup.OnCancelRequested -= NavigationGroup_OnCancelRequested;
            localizationService.OnLocalizationChanged -= LocalizationService_OnLocalizationChanged;

            botDifficultDropdown.OnValueChanged -= BotDifficultDropdown_OnValueChanged;
            numberOfBotsSlider.OnValueChanged -= NumberOfBotsSlider_OnValueChanged;
            gameOverWithBotsToggle.OnValueChanged -= GameOverWithBotsToggle_OnValueChanged;
            hasEventsToggle.OnValueChanged -= HasEventsToggle_OnValueChanged;
            hasItensToggle.OnValueChanged -= HasItensToggle_OnValueChanged;
        }

        #region Show And Hide

        /// <inheritdoc/>
        protected override void OnAfterShow()
        {
            ServiceLocator.Get<IAudioService>().PlaySFXClip(popupSound);
            ServiceLocator.Get<IUINavigationService>().PushGroup(playerId, navigationGroup, false);
        }

        /// <inheritdoc/>
        protected override void OnAfterHide()
        {
            IUINavigationService uiNavigationService = ServiceLocator.Get<IUINavigationService>();

            if (uiNavigationService.GetActiveGroup(playerId) == navigationGroup)
            {
                uiNavigationService.PopGroup(playerId, navigationGroup);
            }
            else
            {
                // Outra popup abriu por cima (ex: a sessão caiu).
                uiNavigationService.ForceRemoveGroup(playerId, navigationGroup);
                navigationGroup.Exit(playerId);
            }

            navigationGroup.ResetFocusToDefault(playerId);
        }

        /// <summary>
        /// Fecha a popup ao cancelar, se ela for o foco atual.
        /// </summary>
        private void NavigationGroup_OnCancelRequested(object sender, PlayerId e)
        {
            IUIService uiService = ServiceLocator.Get<IUIService>();

            if (uiService.CurrentPanelType == PanelType)
                uiService.Pop();
        }

        #endregion

        #region Events

        private void BotDifficultDropdown_OnValueChanged(object sender, DropdownElement.ValueChangedEvent e)
        {
            OnBotDifficultyChanged?.Invoke(e.Index);
        }

        private void NumberOfBotsSlider_OnValueChanged(object sender, SliderElement.ValueChangedEvent e)
        {
            OnNumberOfBotsChanged?.Invoke((int)e.Value);
        }

        private void GameOverWithBotsToggle_OnValueChanged(object sender, ToggleElement.ValueChangedEvent e)
        {
            OnGameOverValueChanged?.Invoke(e.IsOn);
        }

        private void HasEventsToggle_OnValueChanged(object sender, ToggleElement.ValueChangedEvent e)
        {
            OnHasEventsValueChanged?.Invoke(e.IsOn);
        }
        private void HasItensToggle_OnValueChanged(object sender, ToggleElement.ValueChangedEvent e)
        {
            OnHasItensValueChanged?.Invoke(e.IsOn);
        }

        /// <summary>
        /// Traduz as opções de dificuldade mantendo a que está selecionada.
        /// </summary>
        private void LocalizationService_OnLocalizationChanged()
        {
            if (botDifficultDropdown.Count == 0)
                return;

            int selectedIndex = botDifficultDropdown.Value;
            SetBotDifficultyOptions();
            botDifficultDropdown.SetValue(selectedIndex);
        }

        #endregion

        #region Update UI

        /// <summary>
        /// Preenche o dropdown com as dificuldades, na mesma ordem do enum.
        /// </summary>
        public void SetBotDifficultyOptions()
        {
            // O Presenter pode ser criado antes do Awake, com a popup ainda não iniciada.
            localizationService ??= ServiceLocator.Get<ILocalizationService>();

            botDifficultDropdown.ClearOptions();
            foreach (AIDIfficulty difficulty in Enum.GetValues(typeof(AIDIfficulty)))
            {
                string id = difficulty switch
                {
                    AIDIfficulty.Easy => easyID,
                    AIDIfficulty.Medium => mediumID,
                    AIDIfficulty.Hard => hardID,
                    _ => veryHardID
                };

                botDifficultDropdown.AddOptions($"< {localizationService.GetTextByID(id)} >");
            }
        }

        public void SetBotDifficultyView(AIDIfficulty difficulty)
        {
            int difficultyIndex = (int)difficulty;

            if (botDifficultDropdown.Count <= difficultyIndex)
            {
                Core.Logger.LogError("Dificuldade inválida");
                return;
            }

            botDifficultDropdown.SetValue(difficultyIndex);
        }

        public void SetNumberOfBotsView(int amount)
        {
            numberOfBotsSlider.SetValue(amount);
        }

        public void SetMaxNumberOfBotsView(int amount)
        {
            numberOfBotsSlider.SetMaxValue(amount);
        }

        public void SetGameOverWithBotsToggleView(bool isActive)
        {
            gameOverWithBotsToggle.SetActivate(isActive);
        }

        public void SetHasEventsView(bool isActive)
        {
            hasEventsToggle.SetActivate(isActive);
        }

        public void SetHasItensView(bool isActive)
        {
            hasItensToggle.SetActivate(isActive);
        }

        #endregion

    }

}