using System;
using System.Collections.Generic;
using CatGame.Core.Data;
using CatGame.Core.Interfaces;
using UnityEngine;

namespace CatGame.Services.Achievements
{
    /// <summary>
    /// Mantém o estado das conquistas da conta e sincroniza com a plataforma ao abrir o jogo.
    /// </summary>
    public class AchievementService : IAchievementService
    {
        private readonly AchievementDatabase database;
        private readonly IAchievementPlatform platform;
        private readonly AchievementStorage storage;
        private readonly AchievementSaveData saveData;
        private readonly Dictionary<string, AchievementSaveEntry> entries = new();

        public event Action<AchievementData> OnAchievementUnlocked;

        public IReadOnlyList<AchievementData> Achievements => database.Achievements;

        public AchievementService(AchievementDatabase database, IAchievementPlatform platform, AchievementStorage storage)
        {
            this.database = database;
            this.platform = platform;
            this.storage = storage;

            saveData = storage.Load(platform.AccountId);

            foreach (AchievementSaveEntry entry in saveData.Entries)
                entries[entry.AchievementID] = entry;

            SyncWithPlatform();
            Application.quitting += OnApplicationQuitting;
        }

        #region Queries

        /// <inheritdoc/>
        public bool IsUnlocked(string achievementId)
        {
            return entries.TryGetValue(achievementId, out AchievementSaveEntry entry) && entry.IsUnlocked;
        }

        /// <inheritdoc/>
        public int GetProgress(string achievementId)
        {
            return entries.TryGetValue(achievementId, out AchievementSaveEntry entry) ? entry.Progress : 0;
        }

        #endregion

        #region Unlock and Progress

        /// <inheritdoc/>
        public void Unlock(string achievementId)
        {
            if (!TryGetAchievement(achievementId, out AchievementData achievement))
            {
                Core.Logger.LogError($"[{nameof(AchievementService)}] Achievement não foi adicionado ao AchievementDatabase");
                return;
            }

            AchievementSaveEntry entry = GetOrCreateEntry(achievementId);

            if (entry.IsUnlocked)
                return;

            entry.IsUnlocked = true;

            if (achievement.HasProgress)
                entry.Progress = achievement.TargetValue;

            platform.Unlock(achievement);
            Save();

            OnAchievementUnlocked?.Invoke(achievement);
        }

        /// <inheritdoc/>
        public void AddProgress(string achievementId, int amount)
        {
            if (amount <= 0)
                return;

            SetProgress(achievementId, GetProgress(achievementId) + amount);
        }

        /// <inheritdoc/>
        public void SetProgress(string achievementId, int value)
        {
            if (!TryGetAchievement(achievementId, out AchievementData achievement))
                return;

            if (!achievement.HasProgress)
            {
                Core.Logger.LogWarning($"[{nameof(AchievementService)}] \"{achievementId}\" não tem progresso. Use Unlock.");
                return;
            }

            AchievementSaveEntry entry = GetOrCreateEntry(achievementId);

            if (entry.IsUnlocked || value <= entry.Progress)
                return;

            entry.Progress = Mathf.Min(value, achievement.TargetValue);

            if (entry.Progress >= achievement.TargetValue)
            {
                Unlock(achievementId);
                return;
            }

            platform.SetProgress(achievement, entry.Progress);
        }

        #endregion

        #region Save

        /// <inheritdoc/>
        public void Save()
        {
            storage.Save(platform.AccountId, saveData);
            platform.Store();
        }

        /// <summary>
        /// Salva ao fechar o jogo.
        /// </summary>
        private void OnApplicationQuitting()
        {
            // Remove a inscrição, que continuaria ativa no Editor sem o Domain Reload
            Application.quitting -= OnApplicationQuitting;
            Save();
        }

        #endregion

        #region Sync

        /// <summary>
        /// Junta o save local com a plataforma. Fica desbloqueado o que estiver desbloqueado em qualquer um dos dois, e o progresso fica com o maior valor.
        /// Depois envia para a plataforma o que só existia no save, como desbloqueios feitos sem conexão.
        /// </summary>
        private void SyncWithPlatform()
        {
            foreach (AchievementData achievement in database.Achievements)
            {
                if (achievement == null)
                    continue;

                if (platform.TryGetState(achievement, out bool isUnlockedOnPlatform, out int platformProgress))
                    ImportFromPlatform(achievement, isUnlockedOnPlatform, platformProgress);

                UnlockIfCompleted(achievement);
                ExportToPlatform(achievement);
            }

            Save();
        }

        /// <summary>
        /// Traz para o save local o estado da conquista na plataforma sem disparar o OnAchievementUnlocked.
        /// </summary>
        private void ImportFromPlatform(AchievementData achievement, bool isUnlocked, int progress)
        {
            if (!isUnlocked && progress <= GetProgress(achievement.AchievementID))
                return;

            AchievementSaveEntry entry = GetOrCreateEntry(achievement.AchievementID);

            if (isUnlocked)
            {
                entry.IsUnlocked = true;

                if (achievement.HasProgress)
                    entry.Progress = achievement.TargetValue;
            }
            else if (achievement.HasProgress)
            {
                entry.Progress = Mathf.Min(progress, achievement.TargetValue);
            }
        }

        /// <summary>
        /// Desbloqueia a conquista que já tem o progresso completo, o que acontece quando o TargetValue diminui em uma atualização.
        /// </summary>
        private void UnlockIfCompleted(AchievementData achievement)
        {
            if (achievement.HasProgress && GetProgress(achievement.AchievementID) >= achievement.TargetValue)
                GetOrCreateEntry(achievement.AchievementID).IsUnlocked = true;
        }

        /// <summary>
        /// Envia para a plataforma o estado da conquista no save local.
        /// </summary>
        private void ExportToPlatform(AchievementData achievement)
        {
            if (!entries.TryGetValue(achievement.AchievementID, out AchievementSaveEntry entry))
                return;

            if (entry.IsUnlocked)
                platform.Unlock(achievement);
            else if (achievement.HasProgress && entry.Progress > 0)
                platform.SetProgress(achievement, entry.Progress);
        }

        #endregion

        #region Helpers

        /// <summary>
        /// Busca a conquista no database e avisa quando o id não existe.
        /// </summary>
        private bool TryGetAchievement(string achievementId, out AchievementData achievement)
        {
            if (database.TryGet(achievementId, out achievement))
                return true;

            Core.Logger.LogError($"[{nameof(AchievementService)}] Conquista \"{achievementId}\" não existe no {nameof(AchievementDatabase)}.");
            return false;
        }

        /// <summary>
        /// Retorna a entrada da conquista no save, criando se ainda não existir.
        /// </summary>
        private AchievementSaveEntry GetOrCreateEntry(string achievementId)
        {
            if (entries.TryGetValue(achievementId, out AchievementSaveEntry entry))
                return entry;

            entry = new AchievementSaveEntry { AchievementID = achievementId };
            entries[achievementId] = entry;
            saveData.Entries.Add(entry);

            return entry;
        }

        #endregion
    }
}
