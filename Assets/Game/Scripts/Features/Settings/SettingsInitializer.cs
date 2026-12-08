using CatGame.Core;
using CatGame.Core.Data;
using CatGame.Core.Interfaces;
using UnityEngine;

namespace CatGame.Features.Settings
{
    public class SettingsInitializer : MonoBehaviour
    {
        public static GameplaySettingsModel GameplayModel { get; private set; }
        public static VideoSettingsModel VideoModel { get; private set; }
        public static AudioSettingsModel AudioModel { get; private set; }

        public static bool IsInitialized => GameplayModel != null && VideoModel != null && AudioModel != null;

        /// <summary>
        /// Carrega o save, cria os models e inicia o ScreenModeWatcher.
        /// </summary>
        private void Start()
        {
            SettingsData settingsData = ServiceLocator.Get<ISaveSettingsService>().Load();

            GameplayModel = new GameplaySettingsModel();
            VideoModel = new VideoSettingsModel();
            AudioModel = new AudioSettingsModel();

            GameplayModel.LoadSettings(settingsData);
            VideoModel.LoadSettings(settingsData);
            AudioModel.LoadSettings(settingsData);

            // Mantém o objeto vivo depois que a cena do Bootstrap é descarregada, para o ScreenModeWatcher continuar rodando.
            DontDestroyOnLoad(gameObject);
            gameObject.AddComponent<ScreenModeWatcher>();
        }

        /// <summary>
        /// Salva as configurações atuais dos models.
        /// </summary>
        public static void SaveSettings()
        {
            if (!IsInitialized)
                return;

            SettingsData settingsData = new()
            {
                WindowMode = (int)VideoModel.CurrentWindowMode,
                ResolutionWidth = VideoModel.SelectedResolution.width,
                ResolutionHeight = VideoModel.SelectedResolution.height,
                Vsync = VideoModel.VSyncValue,

                Language = GameplayModel.SelectedLanguage,

                MasterVolume = AudioModel.MasterVolumePercentage,
                MusicVolume = AudioModel.MusicVolumePercentage,
                SFXVolume = AudioModel.SFXVolumePercentage,
                VoiceVolume = AudioModel.VoiceVolumePercentage,
            };

            ServiceLocator.Get<ISaveSettingsService>().Save(settingsData);
        }

        /// <summary>
        /// Limpa os models quando o Domain Reload está desativado no Enter Play Mode.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetModels()
        {
            GameplayModel = null;
            VideoModel = null;
            AudioModel = null;
        }
    }
}
