using CatGame.Core;
using CatGame.Core.Data;
using CatGame.Core.Interfaces;
using UnityEngine;
using CatGame.Core.Enums;

namespace CatGame.Features.Audio
{
    public class MusicPlayer : MonoBehaviour
    {
        [Header("Sounds")]
        [SerializeField] private AudioData MATCH_MUSIC;
        [SerializeField] private AudioData MATCH_LOSE;
        [SerializeField] private AudioData mainMenuMusic;

        private IAudioService audioService;
        private IGameStateService gameStateService;

        private void Awake()
        {
            audioService = ServiceLocator.Get<IAudioService>();
            gameStateService = ServiceLocator.Get<IGameStateService>();

            gameStateService.OnStateChanged += GameStateService_OnStateChanged;

            GameStateService_OnStateChanged(gameStateService.CurrentState, gameStateService.CurrentState);
        }

        private void Start()
        {
            if (GameManager.Instance)
                GameManager.Instance.OnGameStateChanged += GameManager_OnGameStateChanged;
        }

        private void OnDestroy()
        {
            gameStateService.OnStateChanged -= GameStateService_OnStateChanged;

            if (GameManager.Instance)
                GameManager.Instance.OnGameStateChanged -= GameManager_OnGameStateChanged;
        }

        private void GameStateService_OnStateChanged(GameState previous, GameState current)
        {
            switch (current)
            {
                case GameState.MainMenu:
                    if (!audioService.IsPlayingThisMusic(mainMenuMusic))
                    {
                        //audioService.StopMusic();
                        audioService.PlayMusic(mainMenuMusic, true);
                    }
                    break;

                case GameState.Loading:
                    audioService.StopMusic();
                    break;
            }
        }

        private void GameManager_OnGameStateChanged(GameManager.GameState state)
        {
            switch (state)
            {
                case GameManager.GameState.Playing:
                    if (!audioService.IsPlayingThisMusic(MATCH_MUSIC))
                    {
                        audioService.PlayMusic(MATCH_MUSIC, true);
                    }
                    break;

                case GameManager.GameState.GameOver:
                    audioService.StopMusic();
                    audioService.PlaySFXClip(MATCH_LOSE, false);

                    break;
            }
        }
    }

}
