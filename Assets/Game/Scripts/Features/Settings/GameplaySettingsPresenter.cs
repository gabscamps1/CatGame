using CatGame.Capabilities.UISystem;
using System;

namespace CatGame.Features.Settings
{
    public class GameplaySettingsPresenter : IDisposable
    {
        private readonly GameplaySettingsModel model;
        private readonly GameplaySettingsView view;

        public GameplaySettingsPresenter(GameplaySettingsModel model, GameplaySettingsView view)
        {
            this.model = model;
            this.view = view;

            if (view)
            {
                view.SetLanguageView(model.SelectedLanguageIndex);

                view.OnLanguageChanged += View_OnLanguageChanged;
            }
        }

        public void Dispose()
        {
            if (view)
            {
                view.OnLanguageChanged -= View_OnLanguageChanged;
            }
        }

        private void View_OnLanguageChanged(object sender, DropdownElement.ValueChangedEvent e)
        {
            model.SetLanguage(e.Index);
        }
    }
}
