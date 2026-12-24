using UnityEngine;
#if STEAMWORKS_NET
using Steamworks;
#endif

namespace CatGame.Services.Steam
{
    /// <summary>
    /// Inicia a Steam, processa os callbacks e encerra a conexão ao fechar o jogo.
    /// </summary>
    public class SteamService : MonoBehaviour
    {
        // App ID do jogo na Steam. Com zero o jogo não é reaberto pela Steam quando aberto direto pelo executável.
        [SerializeField] private uint appId;

        public bool IsInitialized { get; private set; }

        #region Initialization

        /// <summary>
        /// Inicia a Steam. Fora do Editor, se o jogo não foi aberto pela Steam, fecha e reabre por ela.
        /// </summary>
        public void Initialize()
        {
#if STEAMWORKS_NET
            if (IsInitialized)
                return;

#if !UNITY_EDITOR
            if (appId != 0 && SteamAPI.RestartAppIfNecessary(new AppId_t(appId)))
            {
                Application.Quit();
                return;
            }
#endif

            IsInitialized = SteamAPI.Init();

            if (!IsInitialized)
                Core.Logger.LogError($"[{nameof(SteamService)}] Não foi possível iniciar a Steam. Confira se a Steam está aberta e se o steam_appid.txt está na raiz do projeto.");
#endif
        }

        #endregion

        #region Unity

        /// <summary>
        /// Processa os callbacks da Steam.
        /// </summary>
        private void Update()
        {
#if STEAMWORKS_NET
            if (IsInitialized)
                SteamAPI.RunCallbacks();
#endif
        }

        /// <summary>
        /// Encerra a conexão com a Steam.
        /// </summary>
        private void OnDestroy()
        {
#if STEAMWORKS_NET
            if (!IsInitialized)
                return;

            SteamAPI.Shutdown();
            IsInitialized = false;
#endif
        }

        #endregion
    }
}
