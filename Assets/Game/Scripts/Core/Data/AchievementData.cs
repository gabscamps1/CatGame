using System.Collections.Generic;
using CatGame.Core.Enums;
using UnityEngine;

namespace CatGame.Core.Data
{
    [CreateAssetMenu(fileName = "AchievementData", menuName = "CatGame/Achievements/Achievement Data")]
    public class AchievementData : ScriptableObject
    {
        [SerializeField] private string achievementID;
        [SerializeField] private string achievementNameID;
        [SerializeField] private string achievementDescID;
        [SerializeField] private Sprite achievementLockedSprite;
        [SerializeField] private Sprite achievementUnlockedSprite;

        [Tooltip("Deixa a conquista secreta quando ativado.")]
        [SerializeField] private bool isHidden;

        [Tooltip("Valor necessário para desbloquear. Zero para conquistas sem progresso.")]
        [SerializeField, Min(0)] private int targetValue;

        [SerializeField] private List<PlatformAchievementId> platformIds = new();

        public string AchievementID => achievementID;
        public string AchievementNameID => achievementNameID;
        public string AchievementDescID => achievementDescID;
        public Sprite AchievementLockedSprite => achievementLockedSprite;
        public Sprite AchievementUnlockedSprite => achievementUnlockedSprite;
        public bool IsHidden => isHidden;
        public int TargetValue => targetValue;
        public bool HasProgress => targetValue > 0;

        #region PlatformIds

        /// <summary>
        /// Busca o id da conquista na plataforma. Retorna false se a conquista não existir nela.
        /// </summary>
        public bool TryGetPlatformId(AchievementPlatform platform, out PlatformAchievementId platformId)
        {
            foreach (PlatformAchievementId id in platformIds)
            {
                if (id.Platform == platform)
                {
                    platformId = id;
                    return true;
                }
            }

            platformId = default;
            return false;
        }

        #endregion
    }
}
