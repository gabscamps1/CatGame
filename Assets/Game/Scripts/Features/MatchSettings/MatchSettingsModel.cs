using CatGame.Core;
using CatGame.Core.Interfaces;
using System;
using UnityEngine;

namespace CatGame.Features.MatchSettings
{
    public class MatchSettingsModel : IDisposable
    {
        public AIDIfficulty BotDifficulty { get; private set; }
        public int NumberOfBots { get; private set; }
        public int MaxNumberOfBots => matchSettingService.MaxNumberOfBots;
        public bool GameOverWithBots { get; private set; }
        public bool HasEvents { get; private set; }
        public bool HasItens { get; private set; }

        /// <summary>
        /// Evento disparado quando as configurações do serviço são diferentes das configurações deste Model.
        /// </summary>
        public event Action OnModelUnsynced;

        public event Action<int> OnMaxNumberOfBotsChanged;

        private readonly IMatchSettingsService matchSettingService;

        public MatchSettingsModel()
        {
            matchSettingService = ServiceLocator.Get<IMatchSettingsService>();
            matchSettingService.OnSettingsChanged += MatchSettingsModel_OnSettingsChanged;
            matchSettingService.OnMaxNumberOfBotsChanged += MatchSettingService_OnMaxNumberOfBotsChanged;

            SyncModelWithService();
        }

        public void Dispose()
        {
            matchSettingService.OnSettingsChanged -= MatchSettingsModel_OnSettingsChanged;
            matchSettingService.OnMaxNumberOfBotsChanged -= MatchSettingService_OnMaxNumberOfBotsChanged;
        }

        private void MatchSettingService_OnMaxNumberOfBotsChanged(int amount)
        {
            if (NumberOfBots > amount)
            {
                NumberOfBots = amount;
            }

            OnMaxNumberOfBotsChanged?.Invoke(amount);
        }

        private void MatchSettingsModel_OnSettingsChanged(MatchSettingsData settings)
        {
            SyncModelWithService();
        }

        public void SetBotDifficulty(AIDIfficulty difficulty)
        {
            BotDifficulty = difficulty;
            ApplySettings();
        }

        /// <summary>
        /// Muda o número de bots, sempre entre zero e o limite da partida.
        /// </summary>
        public void SetNumberOfBots(int value)
        {
            int amount = Mathf.Clamp(value, 0, MaxNumberOfBots);

            if (NumberOfBots == amount)
                return;

            NumberOfBots = amount;
            ApplySettings();
        }

        public void SetGameOverWithBots(bool isActive)
        {
            GameOverWithBots = isActive;
            ApplySettings();
        }

        public void SetHasEvents(bool isActive)
        {
            HasEvents = isActive;
            ApplySettings();
        }

        public void SetHasItens(bool isActive)
        {
            HasItens = isActive;
            ApplySettings();
        }

        private void ApplySettings()
        {
            MatchSettingsData settings = new()
            {
                BotDifficulty = this.BotDifficulty,
                NumberOfBots = this.NumberOfBots,
                GameOverWithBots = this.GameOverWithBots,
                HasEvents = this.HasEvents,
                HasItens = this.HasItens
            };

            matchSettingService.Apply(settings);
        }

        private void SyncModelWithService()
        {
            MatchSettingsData settings = matchSettingService.Current;

            bool equals = BotDifficulty == settings.BotDifficulty
                && NumberOfBots == settings.NumberOfBots
                && GameOverWithBots == settings.GameOverWithBots
                && HasEvents == settings.HasEvents
                && HasItens == settings.HasItens;

            // Somente sincroniza se as opções forem diferentes das atuais.
            if (equals)
                return;

            BotDifficulty = settings.BotDifficulty;
            NumberOfBots = settings.NumberOfBots;
            GameOverWithBots = settings.GameOverWithBots;
            HasEvents = settings.HasEvents;
            HasItens = settings.HasItens;

            OnModelUnsynced?.Invoke();
        }
    }
}