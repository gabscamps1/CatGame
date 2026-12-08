using System;
using UnityEngine;

namespace CatGame.Features.Settings
{
    public class VideoSettingsPresenter : IDisposable
    {
        private readonly VideoSettingsModel model;
        private readonly VideoSettingsView view;

        public VideoSettingsPresenter(VideoSettingsModel model, VideoSettingsView view)
        {
            this.model = model;
            this.view = view;

            if (view)
            {
                view.SetWindowModeOptions(model.WindowModes);
                view.SetResolutionOptions(model.Resolutions);
                UpdateResolutionAndWindowModeView();
                view.SetVSyncView(model.IsVSyncOn);

                view.OnResolutionValueChanged += View_OnResolutionValueChanged;
                view.OnWindowModeChanged += View_OnWindowModeChanged;
                view.OnVSyncValueChanged += View_OnVSyncValueChanged;

                model.OnWindowModeSynced += UpdateResolutionAndWindowModeView;
            }       
        }


        public void Dispose()
        {
            if (view)
            {
                view.OnResolutionValueChanged -= View_OnResolutionValueChanged;
                view.OnWindowModeChanged -= View_OnWindowModeChanged;
                view.OnVSyncValueChanged -= View_OnVSyncValueChanged;

                model.OnWindowModeSynced -= UpdateResolutionAndWindowModeView;
            }
        }

        private void View_OnResolutionValueChanged(object sender, Capabilities.UISystem.DropdownElement.ValueChangedEvent e)
        {
            model.SetResolution(e.Index);
        }

        private void View_OnWindowModeChanged(object sender, Capabilities.UISystem.DropdownElement.ValueChangedEvent e)
        {
            model.SetWindowMode(e.Index);
            UpdateResolutionAndWindowModeView();
        }

        private void View_OnVSyncValueChanged(object sender, Capabilities.UISystem.ToggleElement.ValueChangedEvent e)
        {
            model.SetVSync(e.IsOn);
        }

        private void UpdateResolutionAndWindowModeView()
        {
            view.SetResolutionAndWindowModeView(model.CurrentWindowModeIndex,
                model.SelectedResolutionIndex, model.NativeResolutionIndex,
                model.CurrentWindowMode == FullScreenMode.FullScreenWindow);
        }
    }
}
