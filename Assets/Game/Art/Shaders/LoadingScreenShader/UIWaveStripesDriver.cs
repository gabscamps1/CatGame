using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Opcional. Coloque no mesmo objeto do RawImage que usa o material UI/WaveStripes.
/// - Atualiza _Aspect automaticamente conforme o tamanho do RectTransform.
/// - Alimenta _CustomTime com tempo não escalado (funciona com Time.timeScale = 0, ex.: menu de pausa).
/// - Expõe SetColors/ResetColors para outros scripts (ex.: TimerUI) controlarem _ColorA e _ColorB.
/// - Expõe PreviewColors/ClearPreview para visualizar cores no Editor (fora do Play Mode).
/// </summary>
[ExecuteAlways]
[RequireComponent(typeof(RawImage))]
public class UIWaveStripesDriver : MonoBehaviour
{
    static readonly int AspectId = Shader.PropertyToID("_Aspect");
    static readonly int CustomTimeId = Shader.PropertyToID("_CustomTime");
    static readonly int UseCustomTimeId = Shader.PropertyToID("_UseCustomTime");
    static readonly int ColorAId = Shader.PropertyToID("_ColorA");
    static readonly int ColorBId = Shader.PropertyToID("_ColorB");

    [SerializeField] private bool autoAspect = true;
    [SerializeField] private bool useUnscaledTime = true;

    [Tooltip("Desmarcado: o driver não mexe no material fora do Play Mode (evita o material ficar sendo alterado/sujo no Inspector). " +
             "Marcado: atualiza _Aspect e _CustomTime também no Editor.")]
    [SerializeField] private bool updateInEditMode = false;

    private RawImage image;
    private RectTransform rect;
    private Material instance;
    private Material materialPrefab;

    // Cores controladas externamente (mantidas caso a instância do material seja recriada).
    private bool hasColorOverride;
    private Color overrideA;
    private Color overrideB;

    // Preview no Editor: guarda as cores originais para restaurar (sobrevive a recompilações).
    [SerializeField, HideInInspector] private bool previewActive;
    [SerializeField, HideInInspector] private Color previewBackupA;
    [SerializeField, HideInInspector] private Color previewBackupB;

    /// <summary>Cor A original do material (sem override nem preview).</summary>
    public Color BaseColorA
    {
        get
        {
            if (previewActive) return previewBackupA;
            return materialPrefab != null ? materialPrefab.GetColor(ColorAId) : Color.white;
        }
    }

    /// <summary>Cor B original do material (sem override nem preview).</summary>
    public Color BaseColorB
    {
        get
        {
            if (previewActive) return previewBackupB;
            return materialPrefab != null ? materialPrefab.GetColor(ColorBId) : Color.black;
        }
    }

    private void Awake()
    {
        CacheReferences();
        RestorePreviewColors(); // garante cores originais ao entrar no Play
    }

    private void OnEnable()
    {
        CacheReferences();
        rect = (RectTransform)transform;

        if (Application.isPlaying && image.material != null)
        {
            // Instância própria para não alterar o asset do material
            instance = new Material(materialPrefab);
            image.material = instance;
        }
    }

    private void OnDisable()
    {
        if (instance != null)
        {
            Destroy(instance);
            instance = null;
        }

        if (!Application.isPlaying)
            RestorePreviewColors();
    }

    private void OnDestroy()
    {
        if (!Application.isPlaying)
            RestorePreviewColors();
    }

    private void CacheReferences()
    {
        if (image == null) image = GetComponent<RawImage>();
        if (materialPrefab == null) materialPrefab = image.material;
    }

    private void Update()
    {
        // Fora do Play Mode, só atualiza se a opção estiver ligada.
        if (!Application.isPlaying && !updateInEditMode)
            return;

        Material m = instance != null ? instance : image.materialForRendering;
        if (m == null) return;

        if (autoAspect && rect.rect.height > 0f)
            m.SetFloat(AspectId, rect.rect.width / rect.rect.height);

        m.SetFloat(UseCustomTimeId, useUnscaledTime ? 1f : 0f);
        if (useUnscaledTime)
            m.SetFloat(CustomTimeId, Time.realtimeSinceStartup);

        if (hasColorOverride && instance != null)
        {
            m.SetColor(ColorAId, overrideA);
            m.SetColor(ColorBId, overrideB);
        }
    }

    /// <summary>Define as duas cores das listras (aplicadas também se o material for recriado).</summary>
    public void SetColors(Color a, Color b)
    {
        hasColorOverride = true;
        overrideA = a;
        overrideB = b;

        if (instance != null)
        {
            instance.SetColor(ColorAId, a);
            instance.SetColor(ColorBId, b);
        }
    }

    /// <summary>Volta para as cores originais do material.</summary>
    public void ResetColors()
    {
        hasColorOverride = false;

        if (instance != null && materialPrefab != null)
        {
            instance.SetColor(ColorAId, materialPrefab.GetColor(ColorAId));
            instance.SetColor(ColorBId, materialPrefab.GetColor(ColorBId));
        }
    }

    /// <summary>
    /// Mostra as cores imediatamente. Fora do Play Mode altera o material só temporariamente
    /// (use ClearPreview para voltar ao original).
    /// </summary>
    public void PreviewColors(Color a, Color b)
    {
        if (Application.isPlaying)
        {
            SetColors(a, b);
            return;
        }

        CacheReferences();
        Material m = image.material;
        if (m == null) return;

        if (!previewActive)
        {
            previewBackupA = m.GetColor(ColorAId);
            previewBackupB = m.GetColor(ColorBId);
            previewActive = true;
        }

        m.SetColor(ColorAId, a);
        m.SetColor(ColorBId, b);
    }

    /// <summary>Desfaz o preview e restaura as cores originais.</summary>
    public void ClearPreview()
    {
        if (Application.isPlaying)
        {
            ResetColors();
            return;
        }

        RestorePreviewColors();
    }

    private void RestorePreviewColors()
    {
        if (!previewActive) return;

        CacheReferences();
        Material m = image != null ? image.material : null;
        if (m != null)
        {
            m.SetColor(ColorAId, previewBackupA);
            m.SetColor(ColorBId, previewBackupB);
        }

        previewActive = false;
    }
}
