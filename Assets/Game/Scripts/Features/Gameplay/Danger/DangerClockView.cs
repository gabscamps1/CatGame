using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace CatGame.Features.Gameplay
{
    /// <summary>
    /// Visual do relógio de perigo.
    /// </summary>
    public class DangerClockView : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Canvas canvas;
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private RectTransform body;
        [SerializeField] private Image fill;
        [SerializeField] private RectTransform hand;
        [SerializeField] private RectTransform brokenLeft;
        [SerializeField] private RectTransform brokenRight;

        [Header("Placement")]
        [Tooltip("Distância do centro do pote até o relógio.")]
        [SerializeField, Min(0)] private float sideOffset = 1.7f;

        [Header("Colors")]
        [SerializeField] private Color startColor = new(1f, 0.82f, 0.2f);
        [SerializeField] private Color endColor = new(0.93f, 0.16f, 0.16f);

        [Header("Beat")]
        [SerializeField, Min(0)] private float hopHeight = 14f;
        [SerializeField, Min(0)] private float hopScale = 0.12f;
        [SerializeField, Min(0)] private float tiltAngle = 12f;

        [Header("Transitions")]
        [SerializeField, Min(0.01f)] private float showDuration = 0.15f;
        [SerializeField, Min(0.01f)] private float hideDuration = 0.15f;
        [SerializeField, Min(1)] private float hideScale = 1.4f;

        [Header("Break")]
        [SerializeField, Min(0.01f)] private float breakDuration = 0.5f;
        [SerializeField, Min(0)] private float breakDistance = 45f;
        [SerializeField, Min(0)] private float breakFall = 90f;
        [SerializeField, Min(0)] private float breakAngle = 50f;

        private Coroutine transition;
        private float transitionScale = 1f;
        private float beatScale = 1f;

        public bool IsVisible { get; private set; }
        public bool IsBreaking { get; private set; }

        /// <summary>
        /// Esconde o relógio, porque a coroutine para junto com o objeto.
        /// </summary>
        private void OnDisable()
        {
            HideImmediate();
        }

        #region Visibility

        /// <summary>
        /// Monta o relógio inteiro e o quebrado sem mostrar nada, para a primeira aparição não travar a partida.
        /// </summary>
        public void Prewarm()
        {
            Show(false);
            SetProgress(0f);
            SetBeat(0, 0f, 0f);
            Canvas.ForceUpdateCanvases();

            Break();
            Canvas.ForceUpdateCanvases();

            HideImmediate();
        }

        /// <summary>
        /// Mostra o relógio no lado do pote em que a fruta passou da linha.
        /// </summary>
        public void Show(bool isRightSide)
        {
            StopTransition();

            Vector3 position = transform.localPosition;
            position.x = isRightSide ? sideOffset : -sideOffset;
            transform.localPosition = position;

            IsVisible = true;
            canvas.enabled = true;
            canvasGroup.alpha = 1f;
            SetBroken(false);

            transition = StartCoroutine(PlayShow());
        }

        /// <summary>
        /// Some com o relógio em um puf. Não faz nada se ele já estiver escondido ou quebrando.
        /// </summary>
        public void Hide()
        {
            if (!IsVisible)
                return;

            StopTransition();
            IsVisible = false;
            transition = StartCoroutine(PlayHide());
        }

        /// <summary>
        /// Esconde o relógio sem animação.
        /// </summary>
        public void HideImmediate()
        {
            StopTransition();
            IsVisible = false;
            canvas.enabled = false;
        }

        /// <summary>
        /// Quebra o relógio em duas partes que caem e somem.
        /// </summary>
        public void Break()
        {
            // Sem o relógio na tela não há o que quebrar.
            if (!IsVisible)
                return;

            StopTransition();
            IsVisible = false;
            IsBreaking = true;
            canvasGroup.alpha = 1f;
            SetBroken(true);

            transition = StartCoroutine(PlayBreak());
        }

        /// <summary>
        /// Interrompe a animação de entrada, saída ou quebra.
        /// </summary>
        private void StopTransition()
        {
            if (transition != null)
                StopCoroutine(transition);

            transition = null;
            IsBreaking = false;
        }

        /// <summary>
        /// Alterna entre o relógio inteiro e as partes quebradas.
        /// </summary>
        private void SetBroken(bool isBroken)
        {
            body.gameObject.SetActive(!isBroken);
            brokenLeft.gameObject.SetActive(isBroken);
            brokenRight.gameObject.SetActive(isBroken);
        }

        #endregion

        #region Lap

        /// <summary>
        /// Gira o ponteiro e preenche o caminho por onde ele passou.
        /// </summary>
        public void SetProgress(float progress)
        {
            fill.fillAmount = progress;
            fill.color = Color.Lerp(startColor, endColor, progress);
            hand.localRotation = Quaternion.Euler(0f, 0f, -360f * progress);
        }

        /// <summary>
        /// Aplica o pulo da batida, alternando o lado da inclinação entre tic e tac.
        /// </summary>
        public void SetBeat(int beat, float phase, float intensity)
        {
            // O pulo começa no instante do tic e termina antes do próximo.
            float hop = Mathf.Sin(Mathf.PI * Mathf.Clamp01(phase / 0.6f));
            float strength = Mathf.Lerp(0.6f, 1f, intensity);
            float side = beat % 2 == 0 ? 1f : -1f;

            body.anchoredPosition = new Vector2(0f, hop * hopHeight * strength);
            body.localRotation = Quaternion.Euler(0f, 0f, side * tiltAngle * hop * strength);

            beatScale = 1f + hop * hopScale * strength;
            ApplyScale();
        }

        /// <summary>
        /// Junta a escala da batida com a da entrada ou saída.
        /// </summary>
        private void ApplyScale()
        {
            body.localScale = Vector3.one * (beatScale * transitionScale);
        }

        #endregion

        #region Animations

        /// <summary>
        /// Cresce o relógio até o tamanho normal.
        /// </summary>
        private IEnumerator PlayShow()
        {
            for (float elapsed = 0f; elapsed < showDuration; elapsed += Time.deltaTime)
            {
                transitionScale = Mathf.SmoothStep(0f, 1f, elapsed / showDuration);
                ApplyScale();
                yield return null;
            }

            transitionScale = 1f;
            ApplyScale();
            transition = null;
        }

        /// <summary>
        /// Infla o relógio enquanto ele fica transparente.
        /// </summary>
        private IEnumerator PlayHide()
        {
            float startScale = transitionScale;

            for (float elapsed = 0f; elapsed < hideDuration; elapsed += Time.deltaTime)
            {
                float progress = elapsed / hideDuration;
                transitionScale = Mathf.Lerp(startScale, hideScale, progress);
                canvasGroup.alpha = 1f - progress;
                ApplyScale();
                yield return null;
            }

            canvas.enabled = false;
            transition = null;
        }

        /// <summary>
        /// Separa as duas partes do relógio enquanto elas caem.
        /// </summary>
        private IEnumerator PlayBreak()
        {
            for (float elapsed = 0f; elapsed < breakDuration; elapsed += Time.deltaTime)
            {
                float progress = elapsed / breakDuration;
                SetBrokenPart(brokenLeft, -1f, progress);
                SetBrokenPart(brokenRight, 1f, progress);

                // Só começa a sumir na segunda metade.
                canvasGroup.alpha = Mathf.Clamp01(2f - 2f * progress);
                yield return null;
            }

            canvas.enabled = false;
            IsBreaking = false;
            transition = null;
        }

        /// <summary>
        /// Posiciona uma parte quebrada de acordo com o andamento da queda.
        /// </summary>
        private void SetBrokenPart(RectTransform part, float side, float progress)
        {
            part.anchoredPosition = new Vector2(side * breakDistance * progress, -breakFall * progress * progress);
            part.localRotation = Quaternion.Euler(0f, 0f, -side * breakAngle * progress);
        }

        #endregion
    }
}
