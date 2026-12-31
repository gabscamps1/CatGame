using CatGame.Core;
using CatGame.Core.Interfaces;
using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CatGame.Features.InputManagement
{
    public class LocalizedInputText : MonoBehaviour
    {
        public const string KEY_MARKER = "{KeyName}";

        [SerializeField] private string id;
        [SerializeField] TMP_Text text;
        [SerializeField] private InputActionReference actionReference;

        [SerializeField, Tooltip("Ajuste de altura do ícone, em relação ao tamanho da fonte.")]
        private float iconOffset;

        private ILocalizationService localizationService;
        
        private void Start()
        {
            if (text == null)
                return;

            localizationService = ServiceLocator.Get<ILocalizationService>();
            localizationService.OnLocalizationChanged += LocalizationService_OnLocalizationChanged;
            InputIconsManager.Instance.OnIconsChanged += InputIconsManager_OnIconsChanged;

            Refresh();
        }

        private void OnDestroy()
        {
            if (localizationService != null)
                localizationService.OnLocalizationChanged -= LocalizationService_OnLocalizationChanged;

            if (InputIconsManager.Instance != null)
                InputIconsManager.Instance.OnIconsChanged -= InputIconsManager_OnIconsChanged;
        }

        private void LocalizationService_OnLocalizationChanged() => Refresh();
        private void InputIconsManager_OnIconsChanged(InputDevice device) => Refresh();

        [ContextMenu("Refresh Text")]
        private void Refresh()
        {
            string localizedText = localizationService.GetTextByID(id);
            text.text = localizedText.Replace(KEY_MARKER, GetIconTag());
        }

        /// <summary>
        /// Retorna a tag do ícone referente ao dispositivo em uso.
        /// </summary>
        private string GetIconTag()
        {
            InputIconsManager icons = InputIconsManager.Instance;
            string devicePath = icons.CurrentDevice is Gamepad ? "<Gamepad>" : "<Keyboard>";

            foreach (InputBinding binding in actionReference.action.bindings)
            {
                if (!binding.effectivePath.StartsWith(devicePath))
                    continue;

                // Sem ícone, mostra o nome da tecla.
                Sprite icon = icons.GetIcon(binding.effectivePath);
                return icon != null
                    ? FormattableString.Invariant($"<voffset={iconOffset}em><sprite name=\"{icon.name}\"></voffset>")
                    : binding.ToDisplayString();
            }

            return string.Empty;
        }

    }
}