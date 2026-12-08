using CatGame.Core;
using CatGame.Core.Data;
using CatGame.Core.Interfaces;

namespace CatGame.Features.Settings
{
    public class GameplaySettingsModel
    {
        public int SelectedLanguageIndex { get; private set; }
        public string SelectedLanguage => GetLanguageOfIndex(SelectedLanguageIndex);

        private readonly ILocalizationService localizationService;

        public GameplaySettingsModel()
        {
            localizationService = ServiceLocator.Get<ILocalizationService>();         
        }

        public void LoadSettings(SettingsData settingsData)
        {
            SetLanguage(GetIndexOfLanguage(settingsData.Language));
        }

        public void SetLanguage(int index)
        {
            string language = GetLanguageOfIndex(index);

            if (string.IsNullOrEmpty(language))
            {
                Logger.LogError("Não foi possível selecionar o idioma");
                return;
            }

            SelectedLanguageIndex = index;

            // Não aplica a configuração se já for o mesmo valor.
            if (localizationService.CurrentLanguage == language)
                return;            

            localizationService.ChangeLanguage(language);
        }

        private string GetLanguageOfIndex(int value)
        {
            string language = value switch
            {
                0 => "English",
                1 => "Portuguese",
                2 => "Spanish",
                3 => "Japanese",
                4 => "Korean",
                5 => "Chinese",
                _ => "English"
            };

            return language;
        }

        private int GetIndexOfLanguage(string language)
        {
            int value = language switch
            {
                "English" => 0,
                "Portuguese" => 1,
                "Spanish" => 2,
                "Japanese" => 3,
                "Korean" => 4,
                "Chinese" or "ChineseSimplified" or "ChineseTraditional" => 5,
                _ => 0,
            };

            return value;
        }
    }
}