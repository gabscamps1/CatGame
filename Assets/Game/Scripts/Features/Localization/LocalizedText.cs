using CatGame.Core;
using CatGame.Core.Interfaces;
using TMPro;
using UnityEngine;

namespace CatGame.Features.Localization
{
    public class LocalizedText : MonoBehaviour
    {
        [SerializeField] private string id;
        [SerializeField] TMP_Text text;

        private ILocalizationService localizationService;

        private void Start()
        {
            if (text == null)
                return;

            localizationService = ServiceLocator.Get<ILocalizationService>();
            localizationService.OnLocalizationChanged += LocalizationManager_OnLocalizationChanged;
            LocalizationManager_OnLocalizationChanged();
        }

        private void OnDestroy()
        {
            if (localizationService != null)
                localizationService.OnLocalizationChanged -= LocalizationManager_OnLocalizationChanged;
        }

        private void LocalizationManager_OnLocalizationChanged()
        {
            text.text = localizationService.GetTextByID(id);
        }
    }
}