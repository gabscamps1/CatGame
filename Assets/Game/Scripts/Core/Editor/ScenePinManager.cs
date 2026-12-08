using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CatGame.Core.EditorTools
{
    [InitializeOnLoad]
    public static class ScenePinManager
    {
        private static bool isRestoringPins;
        private static string pinnedActiveScenePath;

        /// <summary>
        /// Registra os callbacks do editor usados pelo pin de cenas.
        /// </summary>
        static ScenePinManager()
        {
            SceneHierarchyHooks.addItemsToSceneHeaderContextMenu -= OnSceneHeaderContextMenu;
            SceneHierarchyHooks.addItemsToSceneHeaderContextMenu += OnSceneHeaderContextMenu;

            EditorSceneManager.sceneOpening -= OnSceneOpening;
            EditorSceneManager.sceneOpening += OnSceneOpening;

            EditorSceneManager.sceneOpened -= OnSceneOpened;
            EditorSceneManager.sceneOpened += OnSceneOpened;

            EditorSceneManager.newSceneCreated -= OnNewSceneCreated;
            EditorSceneManager.newSceneCreated += OnNewSceneCreated;

            EditorSceneManager.sceneClosed -= OnSceneClosed;
            EditorSceneManager.sceneClosed += OnSceneClosed;
        }

        public static bool HasPinnedScenes => GetPinnedGuids().Count > 0;

        /// <summary>
        /// Retorna se a cena está fixada.
        /// </summary>
        public static bool IsPinned(Scene scene)
        {
            string guid = GetSceneGuid(scene);
            return !string.IsNullOrEmpty(guid) && GetPinnedGuids().Contains(guid);
        }

        /// <summary>
        /// Fixa a cena. Cenas sem arquivo salvo são ignoradas.
        /// </summary>
        public static void Pin(Scene scene)
        {
            string guid = GetSceneGuid(scene);

            if (string.IsNullOrEmpty(guid))
                return;

            List<string> guids = GetPinnedGuids();

            if (guids.Contains(guid))
                return;

            guids.Add(guid);
            SavePinnedGuids(guids);
        }

        /// <summary>
        /// Remove o pin da cena.
        /// </summary>
        public static void Unpin(Scene scene)
        {
            UnpinGuid(GetSceneGuid(scene));
        }

        /// <summary>
        /// Adiciona Pin/Unpin ao menu de contexto da cena na Hierarchy.
        /// </summary>
        private static void OnSceneHeaderContextMenu(GenericMenu menu, Scene scene)
        {
            menu.AddSeparator(string.Empty);

            if (string.IsNullOrEmpty(GetSceneGuid(scene)))
            {
                menu.AddDisabledItem(new GUIContent("Pin Scene (save the scene first)"));
                return;
            }

            if (IsPinned(scene))
                menu.AddItem(new GUIContent("📌 Unpin Scene"), true, () => Unpin(scene));
            else
                menu.AddItem(new GUIContent("📌 Pin Scene"), false, () => Pin(scene));
        }

        /// <summary>
        /// Com cena fixada, abre a cena como aditiva, fecha as não fixadas e mantém a ActiveScene quando ela continua aberta.
        /// </summary>
        [OnOpenAsset]
        public static bool OnOpenAsset(EntityId entityId, int line)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || !HasPinnedScenes)
                return false;

            if (EditorUtility.EntityIdToObject(entityId) is not SceneAsset sceneAsset)
                return false;

            string path = AssetDatabase.GetAssetPath(sceneAsset);
            Scene activeScene = SceneManager.GetActiveScene();
            List<Scene> scenesToClose = new();

            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene loadedScene = SceneManager.GetSceneAt(i);

                if (!IsPinned(loadedScene) && loadedScene.path != path)
                    scenesToClose.Add(loadedScene);
            }

            if (!EditorSceneManager.SaveModifiedScenesIfUserWantsTo(scenesToClose.ToArray()))
                return true;

            bool isActiveSceneClosing = scenesToClose.Contains(activeScene);
            Scene openedScene = SceneManager.GetSceneByPath(path);

            if (!openedScene.IsValid() || !openedScene.isLoaded)
                openedScene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);

            foreach (Scene sceneToClose in scenesToClose)
                EditorSceneManager.CloseScene(sceneToClose, true);

            OpenMissingPinnedScenes();

            if (!isActiveSceneClosing && activeScene.IsValid() && activeScene.isLoaded)
                SceneManager.SetActiveScene(activeScene);
            else if (openedScene.IsValid() && openedScene.isLoaded)
                SceneManager.SetActiveScene(openedScene);

            return true;
        }

        /// <summary>
        /// Guarda a ActiveScene fixada antes de uma abertura Single.
        /// </summary>
        private static void OnSceneOpening(string path, OpenSceneMode mode)
        {
            if (mode != OpenSceneMode.Single || EditorApplication.isPlayingOrWillChangePlaymode)
                return;

            Scene activeScene = SceneManager.GetActiveScene();
            pinnedActiveScenePath = IsPinned(activeScene) ? activeScene.path : null;
        }

        /// <summary>
        /// Agenda a reabertura das cenas fixadas após uma abertura Single.
        /// </summary>
        private static void OnSceneOpened(Scene scene, OpenSceneMode mode)
        {
            if (mode == OpenSceneMode.Single)
                ScheduleRestorePins(scene);
        }

        /// <summary>
        /// Agenda a reabertura das cenas fixadas após criar uma cena Single.
        /// </summary>
        private static void OnNewSceneCreated(Scene scene, NewSceneSetup setup, NewSceneMode mode)
        {
            if (mode == NewSceneMode.Single)
                ScheduleRestorePins(scene);
        }

        /// <summary>
        /// Agenda RestorePins para o próximo update do editor.
        /// </summary>
        private static void ScheduleRestorePins(Scene openedScene)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || !HasPinnedScenes)
                return;

            isRestoringPins = true;
            string openedPath = openedScene.path;

            EditorApplication.delayCall += () => RestorePins(openedPath);
        }

        /// <summary>
        /// Reabre as cenas fixadas e restaura a ActiveScene.
        /// </summary>
        private static void RestorePins(string openedPath)
        {
            try
            {
                Scene firstScene = SceneManager.GetSceneAt(0);

                OpenMissingPinnedScenes();

                Scene sceneToActivate = string.IsNullOrEmpty(pinnedActiveScenePath)
                    ? (string.IsNullOrEmpty(openedPath) ? firstScene : SceneManager.GetSceneByPath(openedPath))
                    : SceneManager.GetSceneByPath(pinnedActiveScenePath);

                if (sceneToActivate.IsValid() && sceneToActivate.isLoaded)
                    SceneManager.SetActiveScene(sceneToActivate);
            }
            finally
            {
                isRestoringPins = false;
                pinnedActiveScenePath = null;
            }
        }

        /// <summary>
        /// Abre como aditivas as cenas fixadas que não estão na Hierarchy, remove pins de cenas apagadas e move as fixadas para o topo.
        /// </summary>
        private static void OpenMissingPinnedScenes()
        {
            List<string> guids = GetPinnedGuids();
            List<Scene> pinnedScenes = new();
            bool hasInvalidGuids = false;

            foreach (string guid in guids.ToArray())
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);

                if (string.IsNullOrEmpty(path) || AssetDatabase.LoadAssetAtPath<SceneAsset>(path) == null)
                {
                    guids.Remove(guid);
                    hasInvalidGuids = true;
                    continue;
                }

                Scene pinnedScene = SceneManager.GetSceneByPath(path);

                if (!pinnedScene.IsValid())
                    pinnedScene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);

                if (pinnedScene.IsValid())
                    pinnedScenes.Add(pinnedScene);
            }

            if (hasInvalidGuids)
                SavePinnedGuids(guids);

            Scene firstUnpinnedScene = default;

            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene scene = SceneManager.GetSceneAt(i);

                if (!pinnedScenes.Contains(scene))
                {
                    firstUnpinnedScene = scene;
                    break;
                }
            }

            if (!firstUnpinnedScene.IsValid())
                return;

            foreach (Scene pinnedScene in pinnedScenes)
                EditorSceneManager.MoveSceneBefore(pinnedScene, firstUnpinnedScene);
        }

        /// <summary>
        /// Remove o pin quando a cena fixada é removida da Hierarchy pelo usuário.
        /// </summary>
        private static void OnSceneClosed(Scene scene)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                return;

            string guid = GetSceneGuid(scene);

            if (string.IsNullOrEmpty(guid) || !GetPinnedGuids().Contains(guid))
                return;

            string path = scene.path;

            EditorApplication.delayCall += () =>
            {
                if (isRestoringPins || EditorApplication.isPlayingOrWillChangePlaymode)
                    return;

                if (!SceneManager.GetSceneByPath(path).IsValid())
                    UnpinGuid(guid);
            };
        }

        /// <summary>
        /// Remove o GUID da lista de pins.
        /// </summary>
        private static void UnpinGuid(string guid)
        {
            if (string.IsNullOrEmpty(guid))
                return;

            List<string> guids = GetPinnedGuids();

            if (guids.Remove(guid))
                SavePinnedGuids(guids);
        }

        /// <summary>
        /// Retorna o GUID do asset da cena, ou null se ela não tiver arquivo.
        /// </summary>
        private static string GetSceneGuid(Scene scene)
        {
            if (!scene.IsValid() || string.IsNullOrEmpty(scene.path))
                return null;

            return AssetDatabase.AssetPathToGUID(scene.path);
        }

        /// <summary>
        /// Retorna uma cópia dos GUIDs fixados.
        /// </summary>
        private static List<string> GetPinnedGuids()
        {
            return ScenePinSettings.instance.PinnedGuids;
        }

        /// <summary>
        /// Salva os GUIDs fixados em UserSettings.
        /// </summary>
        private static void SavePinnedGuids(List<string> guids)
        {
            ScenePinSettings.instance.SetPinnedGuids(guids);
        }
    }
}
