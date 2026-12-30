using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace CatGame.Capabilities.UISystem.EditorTools
{
    /// <summary>
    /// Mostra os elementos direto no menu quando ele não usa abas, e a lista de abas quando usa.
    /// </summary>
    [CustomPropertyDrawer(typeof(GroupMenu))]
    public class GroupMenuDrawer : PropertyDrawer
    {
        private enum MenuLayout
        {
            Simple,
            Tabbed
        }

        private const float spacing = 2f;

        private static readonly GUIContent layoutLabel = new("Layout", "Simple coloca os elementos direto no menu. Tabbed divide os elementos em abas.");
        private static readonly GUIContent elementsLabel = new("Elements", "Elementos do menu.");
        private static readonly GUIContent tabsLabel = new("Tabs", "Abas do menu.");

        private static readonly string[] commonFields =
        {
            "panel",
            "navigationMode",
            "resetOnForwardTransition",
            "resetOnBackwardTransition",
            "canReturnMenu"
        };

        #region Drawer

        /// <inheritdoc/>
        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            float lineHeight = EditorGUIUtility.singleLineHeight + spacing;

            if (!property.isExpanded)
                return lineHeight;

            // Linha do foldout e linha do layout.
            float height = lineHeight * 2f;

            foreach (SerializedProperty field in GetCommonFields(property))
                height += EditorGUI.GetPropertyHeight(field, true) + spacing;

            SerializedProperty list = GetVisibleList(property, out GUIContent listLabel);

            if (list != null)
                height += EditorGUI.GetPropertyHeight(list, listLabel, true) + spacing;

            return height;
        }

        /// <inheritdoc/>
        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            EditorGUI.BeginProperty(position, label, property);

            Rect line = new(position.x, position.y, position.width, EditorGUIUtility.singleLineHeight);
            property.isExpanded = EditorGUI.Foldout(line, property.isExpanded, label, true);
            line.y += line.height + spacing;

            if (property.isExpanded)
            {
                EditorGUI.indentLevel++;

                foreach (SerializedProperty field in GetCommonFields(property))
                    DrawField(ref line, field, null);

                DrawLayout(ref line, property.FindPropertyRelative("groupTab"));

                SerializedProperty list = GetVisibleList(property, out GUIContent listLabel);

                if (list != null)
                    DrawField(ref line, list, listLabel);

                EditorGUI.indentLevel--;
            }

            EditorGUI.EndProperty();
        }

        /// <summary>
        /// Desenha um campo e avança para a próxima linha.
        /// </summary>
        private static void DrawField(ref Rect line, SerializedProperty field, GUIContent label)
        {
            line.height = EditorGUI.GetPropertyHeight(field, label, true);
            EditorGUI.PropertyField(line, field, label, true);
            line.y += line.height + spacing;
        }

        /// <summary>
        /// Desenha a escolha entre menu com ou sem abas.
        /// </summary>
        private static void DrawLayout(ref Rect line, SerializedProperty tabs)
        {
            // Todo menu precisa de pelo menos uma aba para guardar os elementos.
            if (tabs.arraySize == 0)
                AddEmptyTab(tabs);

            line.height = EditorGUIUtility.singleLineHeight;

            MenuLayout current = GetLayout(tabs);
            MenuLayout selected = (MenuLayout)EditorGUI.EnumPopup(line, layoutLabel, current);

            line.y += line.height + spacing;

            if (selected == current)
                return;

            if (selected == MenuLayout.Tabbed)
                AddEmptyTab(tabs);
            else
                RemoveTabs(tabs);
        }

        #endregion

        #region Helpers

        /// <summary>
        /// Retorna os campos que aparecem nos dois layouts.
        /// </summary>
        private static IEnumerable<SerializedProperty> GetCommonFields(SerializedProperty property)
        {
            foreach (string fieldName in commonFields)
                yield return property.FindPropertyRelative(fieldName);
        }

        /// <summary>
        /// Retorna a lista de elementos ou a de abas, conforme o layout.
        /// </summary>
        private static SerializedProperty GetVisibleList(SerializedProperty property, out GUIContent label)
        {
            SerializedProperty tabs = property.FindPropertyRelative("groupTab");

            if (GetLayout(tabs) == MenuLayout.Tabbed)
            {
                label = tabsLabel;
                return tabs;
            }

            label = elementsLabel;
            return tabs.arraySize == 0 ? null : tabs.GetArrayElementAtIndex(0).FindPropertyRelative("groupSelectable");
        }

        /// <summary>
        /// Um menu com uma única aba sem tela funciona como um menu sem abas.
        /// </summary>
        private static MenuLayout GetLayout(SerializedProperty tabs)
        {
            if (tabs.arraySize == 0)
                return MenuLayout.Simple;

            bool hasTabScreen = tabs.GetArrayElementAtIndex(0).FindPropertyRelative("tabScreen").objectReferenceValue != null;
            return tabs.arraySize > 1 || hasTabScreen ? MenuLayout.Tabbed : MenuLayout.Simple;
        }

        /// <summary>
        /// Adiciona uma aba vazia, sem copiar os dados da anterior.
        /// </summary>
        private static void AddEmptyTab(SerializedProperty tabs)
        {
            tabs.arraySize++;

            SerializedProperty tab = tabs.GetArrayElementAtIndex(tabs.arraySize - 1);
            tab.FindPropertyRelative("tabScreen").objectReferenceValue = null;
            tab.FindPropertyRelative("groupSelectable").ClearArray();
        }

        /// <summary>
        /// Mantém só os elementos da primeira aba, pedindo confirmação porque as outras são apagadas.
        /// </summary>
        private static void RemoveTabs(SerializedProperty tabs)
        {
            bool isConfirmed = EditorUtility.DisplayDialog(
                "Remover abas",
                "Só os elementos da primeira aba serão mantidos. As telas de aba e as outras abas serão removidas deste menu.",
                "Remover",
                "Cancelar");

            if (!isConfirmed)
                return;

            tabs.arraySize = 1;
            tabs.GetArrayElementAtIndex(0).FindPropertyRelative("tabScreen").objectReferenceValue = null;
        }

        #endregion
    }
}
