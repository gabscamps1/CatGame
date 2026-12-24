using System;
using System.Collections.Generic;

namespace CatGame.Core.Data
{
    /// <summary>
    /// Save local das conquistas. É a única fonte da verdade do menu de conquistas.
    /// </summary>
    [Serializable]
    public class AchievementSaveData
    {
        public List<AchievementSaveEntry> Entries = new();
    }

    [Serializable]
    public class AchievementSaveEntry
    {
        public string AchievementID;
        public int Progress;
        public bool IsUnlocked;
    }
}
