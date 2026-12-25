using CatGame.Core;
using CatGame.Core.Data;
using CatGame.Core.Events;
using CatGame.Core.Interfaces;
using CatGame.Services.Achievements;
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

        private IAchievementService achievementService;

        /// <summary>
        /// Fica no Start porque o Bootstrap só registra os serviços depois do Awake deste objeto.
        /// </summary>
        private void Start()
        {
            achievementService = ServiceLocator.Get<IAchievementService>();

            EventBus.Subscribe<PlayerWonEvent>(WonInFirstPlaceCheck);
        }

        /// <summary>
        /// Remove as inscrições nos eventos.
        /// </summary>
        private void OnDestroy()
        {
            EventBus.Unsubscribe<PlayerWonEvent>(WonInFirstPlaceCheck);
        }

        #region Match Result

        /// <summary>
        /// Libera a conquista de primeiro lugar se o vencedor for um jogador deste client.
        /// </summary>
        private void WonInFirstPlaceCheck(PlayerWonEvent e)
        {
            if (wonInFirstPlaceAchievement == null)
            {
                Core.Logger.LogWarning($"<color=#FF0000>{nameof(AchievementTracker)}</color> A conquista de primeiro lugar não foi definida no Inspector.");
                return;
            }

            // Não prossegue se o achievement já estiver liberado.
            if (achievementService.IsUnlocked(wonInFirstPlaceAchievement.AchievementID))
                return;

            if (e.Players == null || e.Players.Length == 0)
            {
                Core.Logger.LogWarning($"<color=#FF0000>{nameof(AchievementTracker)}</color> Nenhum player foi registrado no evento de vitória da partida.");
                return;
            }

            if (!ServiceLocator.Get<IPlayerRegistry>().TryGetPlayerInfo(e.Players[0].PlayerId, out PlayerInfo winner))
                return;

            // A IA usa o ClientId do servidor, então também precisa ser descartada.
            // Além disso, o achievement só deveria ser liberado mesmo se for um jogador vencendo (fica mais legal e mais dificil).
            if (!winner.IsAI && winner.ClientId == NetworkManager.Singleton.LocalClientId)
                achievementService.Unlock(wonInFirstPlaceAchievement.AchievementID);
        }

        #endregion
    }
}
