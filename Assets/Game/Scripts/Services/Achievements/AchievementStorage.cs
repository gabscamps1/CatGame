using System.IO;
using CatGame.Core.Data;
using UnityEngine;

namespace CatGame.Services.Achievements
{
    /// <summary>
    /// Grava e lê o save das conquistas, com uma pasta por conta.
    /// </summary>
    public class AchievementStorage
    {
        private const string SAVE_FILE = "achievements_state.json";

        #region Save and Load

        /// <summary>
        /// Salva as conquistas da conta.
        /// </summary>
        public void Save(string accountId, AchievementSaveData data)
        {
            try
            {
                string folder = GetFolder(accountId);

                if (!Directory.Exists(folder))
                    Directory.CreateDirectory(folder);

                File.WriteAllText(Path.Combine(folder, SAVE_FILE), JsonUtility.ToJson(data));
            }
            catch (System.Exception e)
            {
                Core.Logger.LogError($"[{nameof(AchievementStorage)}] Não foi possível salvar as conquistas. {e.Message}");
            }
        }

        /// <summary>
        /// Carrega as conquistas da conta. Retorna um save vazio se não existir ou estiver corrompido.
        /// </summary>
        public AchievementSaveData Load(string accountId)
        {
            string filePath = Path.Combine(GetFolder(accountId), SAVE_FILE);

            if (!File.Exists(filePath))
                return new AchievementSaveData();

            try
            {
                return JsonUtility.FromJson<AchievementSaveData>(File.ReadAllText(filePath)) ?? new AchievementSaveData();
            }
            catch
            {
                return new AchievementSaveData();
            }
        }

        #endregion

        #region Helpers

        /// <summary>
        /// Pasta do save da conta dentro do persistentDataPath.
        /// </summary>
        private static string GetFolder(string accountId)
        {
            return Path.Combine(Application.persistentDataPath, accountId);
        }

        #endregion
    }
}
