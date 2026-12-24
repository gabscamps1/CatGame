using CatGame.Core.Data;
using CatGame.Core.Enums;
using CatGame.Core.Interfaces;
#if STEAMWORKS_NET
using Steamworks;
#endif

namespace CatGame.Services.Achievements
{
    /// <summary>
    /// Lê e envia conquistas para a Steam. Sem a Steam inicializada, ignora a leitura e os envios.
    /// </summary>
    public class SteamAchievementPlatform : IAchievementPlatform
    {
        private const string OFFLINE_ACCOUNT_ID = "local";

        private readonly bool isSteamInitialized;

        public string AccountId { get; } = OFFLINE_ACCOUNT_ID;

        public SteamAchievementPlatform(bool isSteamInitialized)
        {
            this.isSteamInitialized = isSteamInitialized;

#if STEAMWORKS_NET
            if (isSteamInitialized)
                AccountId = SteamUser.GetSteamID().m_SteamID.ToString();
#endif
        }

        #region Read

        /// <inheritdoc/>
        public bool TryGetState(AchievementData achievement, out bool isUnlocked, out int progress)
        {
            isUnlocked = false;
            progress = 0;

            if (!isSteamInitialized || !TryGetSteamId(achievement, out PlatformAchievementId steamId))
                return false;

#if STEAMWORKS_NET
            if (!SteamUserStats.GetAchievement(steamId.ExternalId, out isUnlocked))
                return false;

            if (!string.IsNullOrEmpty(steamId.ProgressStatId))
                SteamUserStats.GetStat(steamId.ProgressStatId, out progress);

            return true;
#else
            return false;
#endif
        }

        #endregion

        #region Send

        /// <inheritdoc/>
        public void Unlock(AchievementData achievement)
        {
            if (!isSteamInitialized || !TryGetSteamId(achievement, out PlatformAchievementId steamId))
                return;

#if STEAMWORKS_NET
            SteamUserStats.SetAchievement(steamId.ExternalId);
#endif
        }

        /// <inheritdoc/>
        public void SetProgress(AchievementData achievement, int value)
        {
            if (!isSteamInitialized || !TryGetSteamId(achievement, out PlatformAchievementId steamId) || string.IsNullOrEmpty(steamId.ProgressStatId))
                return;

#if STEAMWORKS_NET
            SteamUserStats.SetStat(steamId.ProgressStatId, value);
#endif
        }

        /// <inheritdoc/>
        public void Store()
        {
            if (!isSteamInitialized)
                return;

#if STEAMWORKS_NET
            SteamUserStats.StoreStats();
#endif
        }

        #endregion

        #region Helpers

        /// <summary>
        /// Busca o id Steam da conquista. Retorna false se a conquista não existir na Steam.
        /// </summary>
        private static bool TryGetSteamId(AchievementData achievement, out PlatformAchievementId steamId)
        {
            return achievement.TryGetPlatformId(AchievementPlatform.Steam, out steamId);
        }

        #endregion
    }
}
