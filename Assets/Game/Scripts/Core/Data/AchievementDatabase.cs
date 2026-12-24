using System.Collections.Generic;
using UnityEngine;

namespace CatGame.Core.Data
{
    [CreateAssetMenu(fileName = "AchievementDatabase", menuName = "CatGame/Achievements/Achievement Database")]
    public class AchievementDatabase : ScriptableObject
    {
        [SerializeField] private List<AchievementData> achievements = new();

        public IReadOnlyList<AchievementData> Achievements => achievements;

        #region Search

        /// <summary>
        /// Busca uma conquista pelo id interno.
        /// </summary>
        public bool TryGet(string achievementId, out AchievementData achievement)
        {
            foreach (AchievementData data in achievements)
            {
                if (data != null && data.AchievementID == achievementId)
                {
                    achievement = data;
                    return true;
                }
            }

            achievement = null;
            return false;
        }

        #endregion

#if UNITY_EDITOR
        #region Validation

        /// <summary>
        /// Avisa no Editor quando há conquistas vazias ou com id repetido.
        /// </summary>
        private void OnValidate()
        {
            HashSet<string> ids = new();

            foreach (AchievementData data in achievements)
            {
                if (data == null)
                    continue;

                if (string.IsNullOrWhiteSpace(data.AchievementID))
                    Debug.LogWarning($"[{nameof(AchievementDatabase)}] {data.name} está sem AchievementID.", data);
                else if (!ids.Add(data.AchievementID))
                    Debug.LogWarning($"[{nameof(AchievementDatabase)}] AchievementID repetido \"{data.AchievementID}\".", data);
            }
        }

        #endregion
#endif
    }
}
