using UnityEngine;
using CatGame.Capabilities.UISystem;

namespace CatGame.Features.Settings
{
    public class SettingsController : BaseUIScreen
    {
        // Gameplay.
        [SerializeField] private GameplaySettingsView gameplayView;
        private GameplaySettingsModel gameplayModel;
        private GameplaySettingsPresenter gameplayPresenter;

        // Video.
        [SerializeField] private VideoSettingsView videoView;
        private VideoSettingsModel videoModel;
        private VideoSettingsPresenter videoPresenter;

        // Audio.
        [SerializeField] private AudioSettingsView audioView;
        private AudioSettingsModel audioModel;
        private AudioSettingsPresenter audioPresenter;

        /// <summary>
        /// Cria os presenters usando os models do SettingsInitializer.
        /// </summary>
        private void Start()
        {
            if (!SettingsInitializer.IsInitialized)
            {
                Core.Logger.LogError($"[{nameof(SettingsController)}] As configurações não foram inicializadas pelo {nameof(SettingsInitializer)}");
                return;
            }

            gameplayModel = SettingsInitializer.GameplayModel;
            gameplayPresenter = new GameplaySettingsPresenter(gameplayModel, gameplayView);

            videoModel = SettingsInitializer.VideoModel;
            videoPresenter = new VideoSettingsPresenter(videoModel, videoView);

            audioModel = SettingsInitializer.AudioModel;
            audioPresenter = new AudioSettingsPresenter(audioModel, audioView);
        }

        /// <summary>
        /// Remove as inscrições dos presenters nos eventos.
        /// </summary>
        private void OnDestroy()
        {
            gameplayPresenter?.Dispose();
            videoPresenter?.Dispose();
            audioPresenter?.Dispose();
        }

        /// <summary>
        /// Salva as configurações ao fechar o menu de opções.
        /// </summary>
        protected override void OnBeforeHide()
        {
            SettingsInitializer.SaveSettings();
        }
    }
}
