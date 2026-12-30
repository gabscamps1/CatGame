using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CatGame.Capabilities.UISystem.EditorTools
{
    public static class UIElementCreateMenu
    {
        private const string menuPath = "GameObject/CatGame/";
        private const string templatesPath = "Assets/Game/Scripts/Capabilities/UISystem/Navigation/Editor/Templates/";
        private const int menuPriority = 10;

        private static readonly Vector2 referenceResolution = new(1920, 1080);

        #region Menu Items

        /// <summary>
        /// Cria um ButtonElement na cena.
        /// </summary>
        [MenuItem(menuPath + "Button", false, menuPriority)]
        private static void CreateButton(MenuCommand command) => CreateElement<ButtonElement>("Element_Btn", command);

        /// <summary>
        /// Cria um DropdownElement na cena.
        /// </summary>
        [MenuItem(menuPath + "Dropdown", false, menuPriority)]
        private static void CreateDropdown(MenuCommand command) => CreateElement<DropdownElement>("Element_Dropdown", command);

        /// <summary>
        /// Cria um SliderElement na cena.
        /// </summary>
        [MenuItem(menuPath + "Slider", false, menuPriority)]
        private static void CreateSlider(MenuCommand command) => CreateElement<SliderElement>("Element_Slider", command);

        /// <summary>
        /// Cria um ToggleElement na cena.
        /// </summary>
        [MenuItem(menuPath + "Toggle", false, menuPriority)]
        private static void CreateToggle(MenuCommand command) => CreateElement<ToggleElement>("Element_Toggle", command);

        /// <summary>
        /// Cria um InputFieldElement na cena.
        /// </summary>
        [MenuItem(menuPath + "Input Field", false, menuPriority)]
        private static void CreateInputField(MenuCommand command) => CreateElement<InputFieldElement>("Element_IF", command);

        #endregion

        #region Creation

        /// <summary>
        /// Copia o molde para a cena como um objeto comum, sem ligação com o prefab.
        /// </summary>
        private static void CreateElement<T>(string templateName, MenuCommand command) where T : NavigableElement
        {
            string path = $"{templatesPath}{templateName}.prefab";
            T template = AssetDatabase.LoadAssetAtPath<T>(path);

            if (template == null)
            {
                Debug.LogError($"Molde de UI não encontrado em {path}");
                return;
            }

            Transform parent = GetParent(command.context as GameObject);

            GameObject instance = Object.Instantiate(template.gameObject);
            instance.name = templateName;

            GameObjectUtility.SetParentAndAlign(instance, parent.gameObject);
            //GameObjectUtility.EnsureUniqueNameForSibling(instance);

            Undo.RegisterCreatedObjectUndo(instance, $"Create {templateName}");
            Selection.activeGameObject = instance;
        }

        /// <summary>
        /// Retorna onde o elemento será criado, garantindo que esteja dentro de um Canvas.
        /// </summary>
        private static Transform GetParent(GameObject context)
        {
            PrefabStage prefabStage = PrefabStageUtility.GetCurrentPrefabStage();

            if (context == null && prefabStage != null)
                context = prefabStage.prefabContentsRoot;

            if (context == null)
            {
                Canvas sceneCanvas = FindSceneCanvas();
                return sceneCanvas != null ? sceneCanvas.transform : CreateCanvas(null);
            }

            bool isInsideCanvas = context.GetComponentInParent<Canvas>(true) != null;
            return isInsideCanvas ? context.transform : CreateCanvas(context);
        }

        /// <summary>
        /// Procura um Canvas raiz nas cenas abertas, dando preferência à cena ativa.
        /// </summary>
        private static Canvas FindSceneCanvas()
        {
            Scene activeScene = SceneManager.GetActiveScene();
            Canvas fallback = null;

            foreach (Canvas canvas in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.InstanceID))
            {
                if (!canvas.isRootCanvas || canvas.hideFlags != HideFlags.None)
                    continue;

                if (canvas.gameObject.scene == activeScene)
                    return canvas;

                if (fallback == null)
                    fallback = canvas;
            }

            return fallback;
        }

        /// <summary>
        /// Cria um Canvas com a mesma escala usada nas telas do jogo.
        /// </summary>
        private static Transform CreateCanvas(GameObject parent)
        {
            GameObject canvasObject = new("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster))
            {
                layer = LayerMask.NameToLayer("UI")
            };

            canvasObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;

            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = referenceResolution;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            if (parent != null)
                canvasObject.transform.SetParent(parent.transform, false);

            Undo.RegisterCreatedObjectUndo(canvasObject, "Create Canvas");
            return canvasObject.transform;
        }

        #endregion
    }
}
