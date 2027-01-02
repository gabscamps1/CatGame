using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace CatGame.Features.Localization.EditorTools
{
    public class FontCharacterCollector : EditorWindow
    {
        [Serializable]
        private class CollectorSettings
        {
            public string jsonFolder = "";
            public string outputFolder = "";
            public string ignoredFields = "key";
            public string fixedCharacters = DEFAULT_FIXED_CHARACTERS;
        }

        private class LanguageResult
        {
            public string name;
            public string characters;
            public int count;
        }

        private const string DEFAULT_FIXED_CHARACTERS =
            " !\"#$%&'()*+,-./0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ[\\]^_`abcdefghijklmnopqrstuvwxyz{|}~" +
            "ÀÁÂÃÇÉÊÍÑÓÔÕÚÜàáâãçéêíñóôõúü¡¿ªº–—‘’“”…";

        // Textos entre aspas e números soltos do JSON. O segundo grupo indica que o texto é o nome de um campo.
        private static readonly Regex jsonValueRegex = new(@"""((?:[^""\\]|\\.)*)""(\s*:)?|-?\d[\d.eE+-]*", RegexOptions.Singleline);

        // Tags de rich text e marcadores entre chaves, que não aparecem na tela.
        private static readonly Regex hiddenTextRegex = new(@"</?[a-zA-Z][^<>]*>|<#[0-9a-fA-F]+>|\{[^{}]*\}");

        private readonly List<LanguageResult> results = new();
        private CollectorSettings settings = new();
        private Vector2 scrollPosition;

        private static string SettingsKey => "FontCharacterCollector." + Application.dataPath;

        /// <summary>
        /// Abre a janela.
        /// </summary>
        [MenuItem("Tools/Font Character Collector")]
        public static void ShowWindow()
        {
            GetWindow<FontCharacterCollector>("Font Characters");
        }

        private void OnEnable()
        {
            LoadSettings();
        }

        /// <summary>
        /// Relê os arquivos ao voltar para a janela, para a lista acompanhar os textos atuais.
        /// </summary>
        private void OnFocus()
        {
            CollectAll();
        }

        private void OnGUI()
        {
            DrawSettings();
            EditorGUILayout.Space();
            DrawResults();
        }

        #region Drawing

        /// <summary>
        /// Desenha as opções. Qualquer mudança é salva e refaz as listas.
        /// </summary>
        private void DrawSettings()
        {
            EditorGUI.BeginChangeCheck();

            EditorGUILayout.BeginHorizontal();
            settings.jsonFolder = EditorGUILayout.DelayedTextField("JSON Folder", settings.jsonFolder);

            if (GUILayout.Button("...", GUILayout.Width(30)))
            {
                string folder = EditorUtility.OpenFolderPanel("JSON Folder", GetStartFolder(settings.jsonFolder), "");

                if (!string.IsNullOrEmpty(folder))
                {
                    settings.jsonFolder = folder;
                    ApplySettings();
                }

                GUIUtility.ExitGUI();
            }

            EditorGUILayout.EndHorizontal();

            settings.ignoredFields = EditorGUILayout.DelayedTextField(
                new GUIContent("Ignored Fields", "Campos do JSON que não são texto do jogo, separados por vírgula."),
                settings.ignoredFields);

            EditorGUILayout.LabelField(new GUIContent("Fixed Characters", "Entram na lista de todos os idiomas."));
            settings.fixedCharacters = EditorGUILayout.TextArea(settings.fixedCharacters, EditorStyles.textArea, GUILayout.MinHeight(50));

            if (GUILayout.Button("Reset Fixed Characters"))
            {
                GUI.FocusControl(null);
                settings.fixedCharacters = DEFAULT_FIXED_CHARACTERS;
                GUI.changed = true;
            }

            if (EditorGUI.EndChangeCheck())
            {
                ApplySettings();
                GUIUtility.ExitGUI();
            }
        }

        /// <summary>
        /// Salva as opções e refaz as listas.
        /// </summary>
        private void ApplySettings()
        {
            SaveSettings();
            CollectAll();
            Repaint();
        }

        /// <summary>
        /// Desenha a lista de cada idioma e os botões de copiar e salvar.
        /// </summary>
        private void DrawResults()
        {
            if (results.Count == 0)
            {
                EditorGUILayout.HelpBox("Escolha a pasta com os arquivos JSON dos idiomas.", MessageType.Info);
                return;
            }

            if (GUILayout.Button("Save TXT Files", GUILayout.Height(30)))
            {
                SaveFiles();
                GUIUtility.ExitGUI();
            }

            scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition);

            foreach (LanguageResult result in results)
            {
                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.LabelField($"{result.name} ({result.count})", EditorStyles.boldLabel);

                if (GUILayout.Button("Copy", GUILayout.Width(60)))
                {
                    EditorGUIUtility.systemCopyBuffer = result.characters;
                    ShowNotification(new GUIContent($"{result.name} copiado"));
                }

                EditorGUILayout.EndHorizontal();
                EditorGUILayout.LabelField(result.characters, EditorStyles.wordWrappedLabel);
                EditorGUILayout.Space();
            }

            EditorGUILayout.EndScrollView();
        }

        #endregion

        #region Collecting

        /// <summary>
        /// Monta a lista de cada JSON da pasta. Cada arquivo é um idioma.
        /// </summary>
        private void CollectAll()
        {
            results.Clear();

            if (!Directory.Exists(settings.jsonFolder))
                return;

            HashSet<string> ignoredFields = new();

            foreach (string field in settings.ignoredFields.Split(','))
                ignoredFields.Add(field.Trim());

            string[] paths = Directory.GetFiles(settings.jsonFolder, "*.json");
            Array.Sort(paths, StringComparer.OrdinalIgnoreCase);

            foreach (string path in paths)
            {
                SortedSet<int> characters = new();
                AddCharacters(settings.fixedCharacters, characters);
                AddJsonCharacters(File.ReadAllText(path), ignoredFields, characters);

                results.Add(new LanguageResult
                {
                    name = Path.GetFileNameWithoutExtension(path),
                    characters = BuildText(characters),
                    count = characters.Count
                });
            }
        }

        /// <summary>
        /// Adiciona as letras dos valores do JSON, com as maiúsculas, pois um texto pode ser exibido em caixa alta.
        /// </summary>
        private static void AddJsonCharacters(string json, HashSet<string> ignoredFields, SortedSet<int> characters)
        {
            string currentField = "";

            foreach (Match match in jsonValueRegex.Matches(json))
            {
                string text = match.Groups[1].Success ? Regex.Unescape(match.Groups[1].Value) : match.Value;

                if (match.Groups[2].Success)
                {
                    currentField = text;
                    continue;
                }

                if (ignoredFields.Contains(currentField))
                    continue;

                text = hiddenTextRegex.Replace(text, "");
                AddCharacters(text, characters);
                AddCharacters(text.ToUpperInvariant(), characters);
            }
        }

        /// <summary>
        /// Adiciona cada caractere visível do texto, sem repetir.
        /// </summary>
        private static void AddCharacters(string text, SortedSet<int> characters)
        {
            for (int i = 0; i < text.Length; i++)
            {
                if (char.IsSurrogatePair(text, i))
                {
                    characters.Add(char.ConvertToUtf32(text, i));
                    i++;
                }
                else if (!char.IsControl(text[i]) && !char.IsSurrogate(text[i]))
                {
                    characters.Add(text[i]);
                }
            }
        }

        /// <summary>
        /// Junta os caracteres em um único texto.
        /// </summary>
        private static string BuildText(SortedSet<int> characters)
        {
            StringBuilder builder = new(characters.Count);

            foreach (int character in characters)
                builder.Append(char.ConvertFromUtf32(character));

            return builder.ToString();
        }

        #endregion

        #region Saving

        /// <summary>
        /// Salva um TXT por idioma na pasta escolhida.
        /// </summary>
        private void SaveFiles()
        {
            string folder = EditorUtility.SaveFolderPanel("Save TXT Files", GetStartFolder(settings.outputFolder), "");

            if (string.IsNullOrEmpty(folder))
                return;

            settings.outputFolder = folder;
            SaveSettings();

            foreach (LanguageResult result in results)
                File.WriteAllText(Path.Combine(folder, result.name + "_characters.txt"), result.characters);

            AssetDatabase.Refresh();
            ShowNotification(new GUIContent($"{results.Count} arquivos salvos"));
        }

        /// <summary>
        /// Retorna a última pasta usada ou a pasta Assets.
        /// </summary>
        private static string GetStartFolder(string folder)
        {
            return Directory.Exists(folder) ? folder : Application.dataPath;
        }

        /// <summary>
        /// Carrega as opções deste projeto.
        /// </summary>
        private void LoadSettings()
        {
            JsonUtility.FromJsonOverwrite(EditorPrefs.GetString(SettingsKey, "{}"), settings);
        }

        /// <summary>
        /// Guarda as opções no computador do usuário, fora dos arquivos do projeto.
        /// </summary>
        private void SaveSettings()
        {
            EditorPrefs.SetString(SettingsKey, JsonUtility.ToJson(settings));
        }

        #endregion
    }
}
