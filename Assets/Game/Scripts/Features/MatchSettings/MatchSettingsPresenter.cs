using System;
using System.Collections;
using UnityEngine;

namespace CatGame.Features.MatchSettings
{
    public class MatchSettingsPresenter : IDisposable
    {
        private readonly MatchSettingsView view;
        private readonly MatchSettingsModel model;
       
        public MatchSettingsPresenter(MatchSettingsModel model, MatchSettingsView view)
        {
            this.model = model;
            this.view = view;

            view.SetBotDifficultyOptions();
            view.SetMaxNumberOfBotsView(model.MaxNumberOfBots);
            SyncViewWithModel();

            model.OnModelUnsynced += Model_OnSettingsChanged;
            model.OnMaxNumberOfBotsChanged += Model_OnMaxNumberOfBotsChanged;

            view.OnBotDifficultyChanged += View_OnBotDifficultyChanged;
            view.OnNumberOfBotsChanged += View_OnNumberOfBotsChanged;
            view.OnGameOverValueChanged += View_OnGameOverValueChanged;
            view.OnHasEventsValueChanged += View_OnHasEventsValueChanged;
            view.OnHasItensValueChanged += View_OnHasItensValueChanged;
        }

        public void Dispose()
        {
            model.OnModelUnsynced -= Model_OnSettingsChanged;
            model.OnMaxNumberOfBotsChanged -= Model_OnMaxNumberOfBotsChanged;

            view.OnBotDifficultyChanged -= View_OnBotDifficultyChanged;
            view.OnNumberOfBotsChanged -= View_OnNumberOfBotsChanged;
            view.OnGameOverValueChanged -= View_OnGameOverValueChanged;
            view.OnHasEventsValueChanged -= View_OnHasEventsValueChanged;
            view.OnHasItensValueChanged -= View_OnHasItensValueChanged;
        }

        private void Model_OnSettingsChanged()
        {
            SyncViewWithModel();
        }

        private void Model_OnMaxNumberOfBotsChanged(int amount)
        {
            view.SetMaxNumberOfBotsView(amount);
        }

        private void View_OnBotDifficultyChanged(int value)
        {
            model.SetBotDifficulty((AIDIfficulty)value);
        }

        private void View_OnNumberOfBotsChanged(int value)
        {
            model.SetNumberOfBots(value);
        }

        private void View_OnGameOverValueChanged(bool isActive)
        {
            model.SetGameOverWithBots(isActive);
        }

        private void View_OnHasEventsValueChanged(bool isActive)
        {
            model.SetHasEvents(isActive);
        }

        private void View_OnHasItensValueChanged(bool isActive)
        {
            model.SetHasItens(isActive);
        }

        #region Update View

        private void SyncViewWithModel()
        {
            view.SetBotDifficultyView(model.BotDifficulty);
            view.SetNumberOfBotsView(model.NumberOfBots);
            view.SetGameOverWithBotsToggleView(model.GameOverWithBots);
            view.SetHasEventsView(model.HasEvents);
            view.SetHasItensView(model.HasItens);
        }

        #endregion
    }
}