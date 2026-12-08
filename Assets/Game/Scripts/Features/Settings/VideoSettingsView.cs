using CatGame.Capabilities.UISystem;
using CatGame.Core;
using CatGame.Core.Interfaces;
using System;
using UnityEngine;

namespace CatGame.Features.Settings
{
    public class VideoSettingsView : MonoBehaviour
    {
        [Header("UI")]
        [SerializeField] private DropdownElement resolutionDropdown;
        [SerializeField] private DropdownElement windowModeDropdown;
        [SerializeField] private ToggleElement vSyncToggle;

        [Header("Localization")]
        [SerializeField] private string exclusiveFullScreenID;
        [SerializeField] private string fullScreenID;
        [SerializeField] private string windowID;

        public event EventHandler<DropdownElement.ValueChangedEvent> OnResolutionValueChanged;
        public event EventHandler<DropdownElement.ValueChangedEvent> OnWindowModeChanged;
        public event EventHandler<ToggleElement.ValueChangedEvent> OnVSyncValueChanged;

        private ILocalizationService localizationService;
        private FullScreenMode[] windowModes;

        private void Awake()
        {
            localizationService = ServiceLocator.Get<ILocalizationService>();
            localizationService.OnLocalizationChanged += LocalizationService_OnLocalizationChanged;

            resolutionDropdown.OnValueChanged += ResolutionDropdown_OnValueChanged;
            windowModeDropdown.OnValueChanged += WindowModeDropdown_OnValueChanged;
            vSyncToggle.OnValueChanged += VSyncToggle_OnValueChanged;
        }

        private void OnDestroy()
        {
            localizationService.OnLocalizationChanged -= LocalizationService_OnLocalizationChanged;

            resolutionDropdown.OnValueChanged -= ResolutionDropdown_OnValueChanged;
            windowModeDropdown.OnValueChanged -= WindowModeDropdown_OnValueChanged;
            vSyncToggle.OnValueChanged -= VSyncToggle_OnValueChanged;
        }

        #region Events

        private void ResolutionDropdown_OnValueChanged(object sender, DropdownElement.ValueChangedEvent e)
        {
            OnResolutionValueChanged?.Invoke(this, e);
        }

        private void WindowModeDropdown_OnValueChanged(object sender, DropdownElement.ValueChangedEvent e)
        {
            OnWindowModeChanged?.Invoke(this, e);
        }

        private void VSyncToggle_OnValueChanged(object sender, ToggleElement.ValueChangedEvent e)
        {
            OnVSyncValueChanged?.Invoke(this, e);
        }

        private void LocalizationService_OnLocalizationChanged()
        {
            if (windowModes == null)
                return;

            int selectedIndex = windowModeDropdown.Value;
            UpdateWindowModeOptions();
            windowModeDropdown.SetValue(selectedIndex);
        }

        #endregion

        #region UpdateView

        public void SetWindowModeOptions(in FullScreenMode[] windowModes)
        {
            this.windowModes = windowModes;
            UpdateWindowModeOptions();
        }

        private void UpdateWindowModeOptions()
        {
            windowModeDropdown.ClearOptions();
            foreach (FullScreenMode windowMode in windowModes)
            {
                string id = windowMode switch
                {
                    FullScreenMode.ExclusiveFullScreen => exclusiveFullScreenID,
                    FullScreenMode.FullScreenWindow => fullScreenID,
                    _ => windowID
                };

                windowModeDropdown.AddOptions($"< {localizationService.GetTextByID(id)} >");
            }
        }

        public void SetResolutionOptions(in Resolution[] resolutions)
        {
            // Adiciona as resoluções no dropdown.
            resolutionDropdown.ClearOptions();
            foreach (Resolution res in resolutions)
                resolutionDropdown.AddOptions($"< {res.width} x {res.height} >");
        }

        public void SetResolutionAndWindowModeView(int windowIndex, int currentResolutionIndex, int nativeResolutionIndex, bool isFullscreenWindow)
        {
            windowModeDropdown.SetValue(windowIndex);
            resolutionDropdown.SetValue(isFullscreenWindow ? nativeResolutionIndex : currentResolutionIndex);
            resolutionDropdown.SetOptionInteractable(!isFullscreenWindow);
        }

        public void SetVSyncView(bool isOn)
        {
            vSyncToggle.SetActivate(isOn);
        }

        #endregion
    }
}
