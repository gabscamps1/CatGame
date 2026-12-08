using CatGame.Capabilities.UISystem;
using System;
using UnityEngine;

namespace CatGame.Features.Settings
{
    public class GameplaySettingsView : MonoBehaviour
    {
        [Header("UI")]
        [SerializeField] private DropdownElement languageDropdown;

        public event EventHandler<DropdownElement.ValueChangedEvent> OnLanguageChanged;

        private void Awake()
        {
            languageDropdown.ClearOptions();
            languageDropdown.AddOptions(
                "< English >",
                "< Português (BR) >",
                "< Español (ES) >",
                "< Japanese >",
                "< Korean >",
                "< Chinese >"
                );
        }

        
        #region Events

        private void Start()
        {
            languageDropdown.OnValueChanged += LanguageDropdown_OnValueChanged;
        }

        private void OnDestroy()
        {
            languageDropdown.OnValueChanged -= LanguageDropdown_OnValueChanged;
        }

        private void LanguageDropdown_OnValueChanged(object sender, DropdownElement.ValueChangedEvent e)
        {
            OnLanguageChanged?.Invoke(this, e);
        }

        #endregion

        #region UpdateView

        public void SetLanguageView(int index)
        {
            languageDropdown.SetValue(index);
        }

        #endregion
    }
}