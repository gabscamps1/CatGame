using CatGame.Capabilities.UISystem;
using CatGame.Core;
using CatGame.Core.Interfaces;
using System;
using UnityEngine;

namespace CatGame.Features.MatchSettings
{

    public class MatchSettingsView : BaseUIScreen
    {
        [SerializeField] private DropdownElement botDifficultDropdown;
        [SerializeField] private SliderElement numberOfBotsSlider;
        [SerializeField] private ToggleElement gameOverWithBotsToggle;
        [SerializeField] private ToggleElement hasEventsToggle;
        [SerializeField] private ToggleElement hasItensToggle;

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
        }

        private void OnDestroy()
        {
            localizationService.OnLocalizationChanged -= LocalizationService_OnLocalizationChanged;

            botDifficultDropdown.OnValueChanged -= BotDifficultDropdown_OnValueChanged;
            numberOfBotsSlider.OnValueChanged -= NumberOfBotsSlider_OnValueChanged;
            gameOverWithBotsToggle.OnValueChanged -= GameOverWithBotsToggle_OnValueChanged;
            hasEventsToggle.OnValueChanged -= HasEventsToggle_OnValueChanged;
            hasItensToggle.OnValueChanged -= HasItensToggle_OnValueChanged;
        }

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
            // O Presenter pode ser criado antes do Awake, com a tela ainda desativada.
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