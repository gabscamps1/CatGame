using UnityEditor;
using UnityEngine;

namespace CatGame.Capabilities.UISystem.EditorTools
{
    /// <summary>
    /// Mostra a ação só para botões e o destino só para as ações que precisam dele.
    /// </summary>
    [CustomPropertyDrawer(typeof(GroupSelectable))]
    public class MenuController_GroupSelectableEditor : PropertyDrawer
    {
        private const float spacing = 2f;

        private static float LineHeight => EditorGUIUtility.singleLineHeight + spacing;

        #region Drawer

        /// <inheritdoc/>
        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            if (!property.isExpanded)
                return LineHeight;

            int lines = 2;

            if (IsButton(property))
                lines += GetTargetProperty(property) != null ? 2 : 1;

            return lines * LineHeight;
        }

        /// <inheritdoc/>
        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            EditorGUI.BeginProperty(position, label, property);

            Rect line = new(position.x, position.y, position.width, EditorGUIUtility.singleLineHeight);
            property.isExpanded = EditorGUI.Foldout(line, property.isExpanded, label, true);

            if (property.isExpanded)
            {
                EditorGUI.indentLevel++;

                line.y += LineHeight;
                EditorGUI.PropertyField(line, property.FindPropertyRelative("element"));

                if (IsButton(property))
                {
                    line.y += LineHeight;
                    EditorGUI.PropertyField(line, property.FindPropertyRelative("function"));

                    SerializedProperty targetProperty = GetTargetProperty(property);

                    if (targetProperty != null)
                    {
                        line.y += LineHeight;
                        EditorGUI.PropertyField(line, targetProperty);
                    }
                }

                EditorGUI.indentLevel--;
            }

            EditorGUI.EndProperty();
        }

        #endregion

        #region Helpers

        /// <summary>
        /// Retorna se o elemento configurado é um botão.
        /// </summary>
        private static bool IsButton(SerializedProperty property)
        {
            return property.FindPropertyRelative("element").objectReferenceValue is ButtonElement;
        }

        /// <summary>
        /// Retorna o campo de destino da ação, ou null se ela não usar nenhum.
        /// </summary>
        private static SerializedProperty GetTargetProperty(SerializedProperty property)
        {
            return (GroupSelectable.CallFunction)property.FindPropertyRelative("function").enumValueIndex switch
            {
                GroupSelectable.CallFunction.ChangeMenu => property.FindPropertyRelative("numberOfMenu"),
                GroupSelectable.CallFunction.ChangeMenuController => property.FindPropertyRelative("newMenuController"),
                _ => null
            };
        }

        #endregion
    }
}
