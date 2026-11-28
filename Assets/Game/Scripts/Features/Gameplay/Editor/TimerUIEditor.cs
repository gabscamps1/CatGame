using UnityEditor;
using UnityEngine;

/// <summary>
/// Colocar em uma pasta chamada "Editor" (ex.: Assets/Editor/TimerUIEditor.cs).
/// Adiciona botões de preview das cores no Inspector do TimerUI.
/// </summary>
[CustomEditor(typeof(TimerUI))]
public class TimerUIEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        TimerUI timer = (TimerUI)target;

        EditorGUILayout.Space(8);
        EditorGUILayout.LabelField("Preview das cores", EditorStyles.boldLabel);

        if (!timer.HasWaveStripes)
        {
            EditorGUILayout.HelpBox("Atribua o UIWaveStripesDriver em 'Wave Stripes' para usar o preview.", MessageType.Info);
            return;
        }

        for (int i = 0; i < timer.PaletteCount; i++)
        {
            TimerUI.WaveColorPair pair = timer.GetPalette(i);
            if (DrawRow($"Paleta {i}", pair))
                timer.PreviewPalette(i);
        }

        if (DrawRow("Últimos segundos", timer.LastSecondsPair))
            timer.PreviewLastSeconds();

        EditorGUILayout.Space(4);
        EditorGUILayout.BeginHorizontal();
        using (new EditorGUI.DisabledScope(timer.PaletteCount == 0))
        {
            if (GUILayout.Button("Aleatória"))
            {
                timer.PreviewRandom();
                Refresh();
            }
        }
        if (GUILayout.Button("Limpar preview"))
        {
            timer.ClearPreview();
            Refresh();
        }
        EditorGUILayout.EndHorizontal();
    }

    // Linha com amostra das duas cores + botão. Retorna true quando o botão é clicado.
    private bool DrawRow(string label, TimerUI.WaveColorPair pair)
    {
        EditorGUILayout.BeginHorizontal();

        Rect r = GUILayoutUtility.GetRect(60f, 18f, GUILayout.Width(60f));
        EditorGUI.DrawRect(new Rect(r.x, r.y, r.width * 0.5f, r.height), pair.colorA);
        EditorGUI.DrawRect(new Rect(r.x + r.width * 0.5f, r.y, r.width * 0.5f, r.height), pair.colorB);

        bool clicked = GUILayout.Button($"Preview: {label}");
        EditorGUILayout.EndHorizontal();

        if (clicked) Refresh();
        return clicked;
    }

    private static void Refresh()
    {
        UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
    }
}
