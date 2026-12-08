using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace CatGame.Core.EditorTools
{
    [FilePath("UserSettings/ScenePinSettings.asset", FilePathAttribute.Location.ProjectFolder)]
    public class ScenePinSettings : ScriptableSingleton<ScenePinSettings>
    {
        [SerializeField] private List<string> pinnedGuids = new();

        public List<string> PinnedGuids => new(pinnedGuids);

        /// <summary>
        /// Substitui os GUIDs fixados e salva o arquivo.
        /// </summary>
        public void SetPinnedGuids(List<string> guids)
        {
            pinnedGuids = new List<string>(guids);
            Save(true);
        }
    }
}
