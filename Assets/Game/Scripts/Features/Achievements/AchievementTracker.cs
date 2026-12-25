using CatGame.Core;
using CatGame.Core.Data;
using CatGame.Core.Events;
using CatGame.Core.Interfaces;
using Unity.Netcode;
using UnityEngine;

namespace CatGame.Features.Achievements
{
    /// <summary>
    /// Escuta os eventos da partida e libera as conquistas dos jogadores deste client.
    /// </summary>
    public class AchievementTracker : MonoBehaviour
    {
        [SerializeField] private AchievementData wonInFirstPlaceAchievement;
        [SerializeField] private AchievementData cookLastCandyAchievement;

        private IAchievementService achievementService;

        private void Start()
        {
            achievementService = ServiceLocator.Get<IAchievementService>();

            EventBus.Subscribe<PlayerWonEvent>(WonInFirstPlaceCheck);
            EventBus.Subscribe<FruitMergedEvent>(CookLastCandyCheck);
        }

        /// <summary>
        /// Remove as inscrições nos eventos.
        /// </summary>
        private void OnDestroy()
        {
            EventBus.Unsubscribe<PlayerWonEvent>(WonInFirstPlaceCheck);
            EventBus.Unsubscribe<FruitMergedEvent>(CookLastCandyCheck);
        }

        #region Match Result

        /// <summary>
        /// Libera a conquista de primeiro lugar se o vencedor for um jogador deste client.
        /// </summary>
        private void WonInFirstPlaceCheck(PlayerWonEvent e)
        {
            if (e.Players == null || e.Players.Length == 0)
            {
                Core.Logger.LogWarning($"<color=#FF0000>{nameof(AchievementTracker)}</color> Nenhum player foi registrado no evento de vitória da partida.");
                return;
            }

            UnlockForLocalPlayer(wonInFirstPlaceAchievement, e.Players[0].PlayerId);
        }

        #endregion

        #region Candies

        /// <summary>
        /// Libera a conquista do último doce se ele foi feito por um jogador deste client.
        /// </summary>
        private void CookLastCandyCheck(FruitMergedEvent e)
        {
            if (e.IsMaxTier)
                UnlockForLocalPlayer(cookLastCandyAchievement, e.PlayerId);
        }

        #endregion

        #region Unlock

        /// <summary>
        /// Libera a conquista se o jogador for uma pessoa jogando neste client.
        /// </summary>
        private void UnlockForLocalPlayer(AchievementData achievement, PlayerId playerId)
        {
            if (achievement == null)
            {
                Core.Logger.LogWarning($"<color=#FF0000>{nameof(AchievementTracker)}</color> Há uma conquista que não foi definida no Inspector.");
                return;
            }

            // Não prossegue se o achievement já estiver liberado.
            if (achievementService.IsUnlocked(achievement.AchievementID))
                return;

            if (!ServiceLocator.Get<IPlayerRegistry>().TryGetPlayerInfo(playerId, out PlayerInfo player))
                return;

            // A IA usa o ClientId do servidor, então também precisa ser descartada.
            // Além disso, o achievement só deveria ser liberado mesmo se for um jogador (fica mais legal e mais dificil).
            if (!player.IsAI && player.ClientId == NetworkManager.Singleton.LocalClientId)
                achievementService.Unlock(achievement.AchievementID);
        }

        #endregion
    }
}
