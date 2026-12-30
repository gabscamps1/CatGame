using UnityEngine;

namespace CatGame.Features.MatchSettings
{
    /// <summary>
    /// Cria e libera as configurações da partida.
    /// </summary>
    public class MatchSettingsRoot : MonoBehaviour
    {
        [SerializeField] private MatchSettingsView matchSettingsView;

        private MatchSettingsModel matchSettingsModel;
        private MatchSettingsPresenter matchSettingsPresenter;

        /// <summary>
        /// Liga a popup às configurações da partida.
        /// </summary>
        private void Awake()
        {
            matchSettingsModel = new MatchSettingsModel();
            matchSettingsPresenter = new MatchSettingsPresenter(matchSettingsModel, matchSettingsView);
        }

        /// <summary>
        /// Para de ouvir a tela e o serviço, que continua vivo entre as cenas.
        /// </summary>
        private void OnDestroy()
        {
            matchSettingsPresenter?.Dispose();
            matchSettingsModel?.Dispose();
        }
    }
}
