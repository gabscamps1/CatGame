using System;
using System.Collections.Generic;
using CatGame.Core.Data;

namespace CatGame.Core.Interfaces
{
    public interface IAchievementService
    {
        public event Action<AchievementData> OnAchievementUnlocked;

        public IReadOnlyList<AchievementData> Achievements { get; }

        /// <summary>
        /// Confere no save local se a conquista foi desbloqueada.
        /// </summary>
        public bool IsUnlocked(string achievementId);

        /// <summary>
        /// Progresso atual da conquista no save local.
        /// </summary>
        public int GetProgress(string achievementId);

        /// <summary>
        /// Desbloqueia a conquista no save local e envia para a plataforma.
        /// </summary>
        public void Unlock(string achievementId);

        /// <summary>
        /// Soma ao progresso da conquista e desbloqueia ao chegar no TargetValue.
        /// </summary>
        public void AddProgress(string achievementId, int amount);

        /// <summary>
        /// Troca o progresso pelo valor recebido se ele for maior que o atual.
        /// </summary>
        public void SetProgress(string achievementId, int value);

        /// <summary>
        /// Salva o progresso local e envia o progresso pendente para a plataforma.
        /// </summary>
        public void Save();
    }
}
