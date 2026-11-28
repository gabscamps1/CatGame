using CatGame.Core;
using CatGame.Core.Interfaces;
using CatGame.Core.Data;
using System;
using System.Collections;
using TMPro;
using UnityEngine;

public class TimerUI : MonoBehaviour
{
    [Serializable]
    public struct WaveColorPair
    {
        public Color colorA;
        public Color colorB;
    }

    [SerializeField] private TextMeshProUGUI timerText;
    [SerializeField] private Color textColor;
    [SerializeField] private float timePulseDefeatText;

    [Header("Wave Stripes (fundo)")]
    [SerializeField] private UIWaveStripesDriver waveStripes;

    [Header("Troca aleatória de cores")]
    [Tooltip("Paletas (Cor A + Cor B) sorteadas durante a partida.")]
    [SerializeField] private WaveColorPair[] randomPalettes;
    [Tooltip("Intervalo aleatório (min, max) em segundos entre as trocas.")]
    [SerializeField] private Vector2 randomIntervalRange = new Vector2(4f, 10f);
    [Tooltip("Duração (s) da transição gradual de cada troca aleatória.")]
    [SerializeField] private float randomFadeDuration = 2f;

    [Header("Últimos segundos (cor obrigatória)")]
    [SerializeField] private Color lastSecondsColorA = new Color(0.45f, 0.05f, 0.05f, 1f);
    [SerializeField] private Color lastSecondsColorB = new Color(0.12f, 0.01f, 0.01f, 1f);
    [Tooltip("Duração (s) da transição gradual para as cores dos últimos segundos.")]
    [SerializeField] private float colorFadeDuration = 5f;

    private IAudioService audioService;
    private bool is20SecondsRemaining;
    private bool isRunningLastCoroutine;
    private int currentTime;

    private Vector3 initialLocalSize;
    private Vector3 toLocalSize;

    // Cores atuais do shader (para as transições partirem sempre do ponto certo).
    private Color currentA;
    private Color currentB;
    private Coroutine randomRoutine;
    private Coroutine fadeRoutine;

    [Header("Sounds")]
    [SerializeField] private AudioData UI_REMAINING;
    [SerializeField] private AudioData UI_BEEP;


    private void Awake()
    {
        initialLocalSize = timerText.transform.localScale;
        toLocalSize = timerText.transform.localScale * 1.3f;
    }

    private void Start()
    {
        audioService = ServiceLocator.Get<IAudioService>();

        if (waveStripes != null)
        {
            currentA = waveStripes.BaseColorA;
            currentB = waveStripes.BaseColorB;

            if (randomPalettes != null && randomPalettes.Length > 0)
                randomRoutine = StartCoroutine(RandomColorLoop());
        }
    }

    private void Update()
    {
        UpdateText();
        CheckTimeRemaining();
    }
 
    private void UpdateText()
    {
        TimeSpan time = TimeSpan.FromSeconds(Timer.CurrentTimer);
        string timerString = time.ToString(@"mm\:ss");
        timerText.text = timerString;  
    }

    private void CheckTimeRemaining()
    {
        if (GameManager.Instance.GetGameState() != GameManager.GameState.Playing)
            return;

        if (Timer.CurrentTimer <= 20)
        {
            if (!is20SecondsRemaining)
            {
                is20SecondsRemaining = true;
                timerText.color = Color.red;
                audioService.PlaySFXClip(UI_REMAINING, false);

                // Efeito de pulso.
                LeanTween.scale(timerText.gameObject, toLocalSize, timePulseDefeatText).setOnComplete(
                    () =>
                    {
                        LeanTween.scale(timerText.gameObject, initialLocalSize, timePulseDefeatText);
                    });

                
            }
        }

        if (Timer.CurrentTimer <= 20)
        {
            if (!isRunningLastCoroutine)
                StartCoroutine(StartLastSeconds());
        } 
    }

    private IEnumerator StartLastSeconds()
    {
        isRunningLastCoroutine = true;

        // Cor obrigatória: cancela a troca aleatória e qualquer transição em andamento,
        // e vai gradualmente (a partir da cor atual) para as cores dos últimos segundos.
        if (waveStripes != null)
        {
            if (randomRoutine != null) StopCoroutine(randomRoutine);
            if (fadeRoutine != null) StopCoroutine(fadeRoutine);
            randomRoutine = null;
            fadeRoutine = StartCoroutine(FadeWaveColors(lastSecondsColorA, lastSecondsColorB, colorFadeDuration));
        }

        while (Timer.CurrentTimer > 0)
        {
            yield return new WaitUntil(() => currentTime != Timer.CurrentTimer);
            currentTime = Timer.CurrentTimer;

            audioService.PlaySFXClip(UI_BEEP, false);

            // Efeito de pulso.
            LeanTween.scale(timerText.gameObject, toLocalSize, timePulseDefeatText).setOnComplete(
                () =>
                {
                    LeanTween.scale(timerText.gameObject, initialLocalSize, timePulseDefeatText);
                });

            yield return null;
        }
    }

    // Sorteia uma paleta (diferente da anterior) em intervalos aleatórios.
    private IEnumerator RandomColorLoop()
    {
        int lastIndex = -1;

        while (true)
        {
            float wait = UnityEngine.Random.Range(randomIntervalRange.x, randomIntervalRange.y);
            yield return new WaitForSeconds(wait);

            // Só troca durante a partida.
            yield return new WaitUntil(() =>
                GameManager.Instance.GetGameState() == GameManager.GameState.Playing);

            int index = UnityEngine.Random.Range(0, randomPalettes.Length);
            if (randomPalettes.Length > 1)
            {
                while (index == lastIndex)
                    index = UnityEngine.Random.Range(0, randomPalettes.Length);
            }
            lastIndex = index;

            WaveColorPair pair = randomPalettes[index];

            if (fadeRoutine != null) StopCoroutine(fadeRoutine);
            fadeRoutine = StartCoroutine(FadeWaveColors(pair.colorA, pair.colorB, randomFadeDuration));
        }
    }

    // Transição gradual das duas cores, partindo das cores atuais.
    private IEnumerator FadeWaveColors(Color toA, Color toB, float fadeDuration)
    {
        Color fromA = currentA;
        Color fromB = currentB;

        float duration = Mathf.Max(0.01f, fadeDuration);
        float elapsed = 0f;

        while (elapsed < duration)
        {
            // Time.deltaTime: a transição pausa junto com o jogo.
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);

            currentA = Color.Lerp(fromA, toA, t);
            currentB = Color.Lerp(fromB, toB, t);
            waveStripes.SetColors(currentA, currentB);

            yield return null;
        }

        currentA = toA;
        currentB = toB;
        waveStripes.SetColors(currentA, currentB);
    }

    // ---------------------------------------------------------------------
    // Preview das cores (usado pelo TimerUIEditor, mas pode ser chamado por código)
    // ---------------------------------------------------------------------

    public bool HasWaveStripes => waveStripes != null;
    public int PaletteCount => randomPalettes != null ? randomPalettes.Length : 0;
    public WaveColorPair GetPalette(int index) => randomPalettes[index];
    public WaveColorPair LastSecondsPair => new WaveColorPair { colorA = lastSecondsColorA, colorB = lastSecondsColorB };

    private void StopColorRoutines()
    {
        if (randomRoutine != null) StopCoroutine(randomRoutine);
        if (fadeRoutine != null) StopCoroutine(fadeRoutine);
        randomRoutine = null;
        fadeRoutine = null;
    }

    /// <summary>Mostra uma paleta. No Editor é instantâneo; no Play usa a transição gradual real.</summary>
    public void PreviewPalette(int index)
    {
        if (index < 0 || index >= PaletteCount) return;
        PreviewColors(randomPalettes[index].colorA, randomPalettes[index].colorB, randomFadeDuration);
    }

    public void PreviewLastSeconds()
    {
        PreviewColors(lastSecondsColorA, lastSecondsColorB, colorFadeDuration);
    }

    public void PreviewRandom()
    {
        if (PaletteCount > 0)
            PreviewPalette(UnityEngine.Random.Range(0, PaletteCount));
    }

    private void PreviewColors(Color a, Color b, float duration)
    {
        if (waveStripes == null) return;

        if (!Application.isPlaying)
        {
            waveStripes.PreviewColors(a, b);
            return;
        }

        StopColorRoutines();
        fadeRoutine = StartCoroutine(FadeWaveColors(a, b, duration));
    }

    /// <summary>Desfaz o preview. No Play, volta ao comportamento normal (aleatório ou últimos segundos).</summary>
    public void ClearPreview()
    {
        if (waveStripes == null) return;

        if (!Application.isPlaying)
        {
            waveStripes.ClearPreview();
            return;
        }

        StopColorRoutines();
        fadeRoutine = StartCoroutine(ClearPreviewRoutine());
    }

    private IEnumerator ClearPreviewRoutine()
    {
        if (isRunningLastCoroutine)
        {
            yield return FadeWaveColors(lastSecondsColorA, lastSecondsColorB, colorFadeDuration);
            yield break;
        }

        yield return FadeWaveColors(waveStripes.BaseColorA, waveStripes.BaseColorB, randomFadeDuration);

        if (PaletteCount > 0)
            randomRoutine = StartCoroutine(RandomColorLoop());
    }
}
