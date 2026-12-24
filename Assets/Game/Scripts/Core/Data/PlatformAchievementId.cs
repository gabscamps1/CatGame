using System;
using CatGame.Core.Enums;
using UnityEngine;

namespace CatGame.Core.Data
{
    /// <summary>
    /// Id de uma conquista em uma plataforma. Fica em string porque cada plataforma usa um formato diferente.
    /// </summary>
    [Serializable]
    public struct PlatformAchievementId
    {
        [SerializeField] private AchievementPlatform platform;
        [SerializeField] private string externalId;

        // Stat da plataforma ligada à barra de progresso. Vazio quando a conquista não tem progresso.
        [SerializeField] private string progressStatId;

        public readonly AchievementPlatform Platform => platform;
        public readonly string ExternalId => externalId;
        public readonly string ProgressStatId => progressStatId;
    }
}
