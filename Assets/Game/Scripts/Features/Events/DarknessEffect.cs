using UnityEngine;
using UnityEngine.UI;

namespace CatGame.Features.Events
{
    /// <summary>
    /// Escuridão com um círculo de luz que vaga pela tela, usando o shader UI/DarknessSpotlight.
    /// O percurso e o tempo vêm da seed e do horário do evento, então todas as máquinas veem igual.
    /// A luz vaga em coordenadas do mundo, assim ilumina a mesma parte do jogo em qualquer proporção de tela.
    /// </summary>
    [RequireComponent(typeof(RawImage))]
    public class DarknessEffect : GameEventEffect
    {
        private static readonly int CenterId = Shader.PropertyToID("_Center");
        private static readonly int RadiusId = Shader.PropertyToID("_Radius");
        private static readonly int AspectId = Shader.PropertyToID("_Aspect");
        private static readonly int IntensityId = Shader.PropertyToID("_Intensity");
        private static readonly int SoftnessId = Shader.PropertyToID("_Softness");

        private const float FADE_START = 0.8f; // Parte do revelar em que o resto da escuridão começa a sumir.
        private const float MIN_EDGE_SOFTNESS = 0.05f;
        private const float REVEAL_MARGIN = 0.05f;

        [Header("References")]
        [Tooltip("Câmera que mostra o jogo. Vazio usa a Camera.main.")]
        [SerializeField] private Camera worldCamera;

        [Header("Timing")]
        [Tooltip("Tempo para a tela escurecer no início do evento.")]
        [SerializeField, Min(0f)] private float entryTime = 1.5f;
        [Tooltip("Tempo para a luz crescer e revelar a tela no fim do evento.")]
        [SerializeField, Min(0f)] private float exitTime = 1.5f;
        [Tooltip("Curva do crescimento da luz no fim do evento.")]
        [SerializeField] private AnimationCurve revealCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

        [Header("Light")]
        [Tooltip("Raio da luz em unidades do mundo.")]
        [SerializeField, Min(0.01f)] private float lightRadius = 2.2f;
        [SerializeField, Range(0f, 0.3f)] private float pulseAmount = 0.03f;
        [SerializeField, Min(0f)] private float pulseSpeed = 2f;
        [SerializeField, Range(0f, 0.2f)] private float flickerAmount = 0.015f;

        [Header("Wander")]
        [Tooltip("Área do mundo por onde o centro da luz vaga. Aparece na Scene com o objeto selecionado.")]
        [SerializeField] private Rect wanderArea = new(-8f, -3f, 16f, 6f);
        [Tooltip("Velocidade da luz em unidades do mundo por segundo.")]
        [SerializeField, Min(0.01f)] private float wanderSpeed = 2f;
        [Tooltip("Distância mínima entre dois pontos do percurso. Evita que a luz fique dando voltas curtas.")]
        [SerializeField, Min(0f)] private float minWanderStep = 3f;

        private RawImage image;
        private RectTransform rectTransform;
        private Material material;

        private MatchEventState eventState;
        private SeededWanderPath wanderPath;
        private Vector2 lightPosition;
        private float softness;

        // Saída local, quando o evento termina antes da saída sincronizada acabar.
        private bool isEnding;
        private float endingStartTime;
        private float endingStartElapsed;
        private float endingStartProgress;

        #region Unity

        private void Awake()
        {
            image = GetComponent<RawImage>();
            rectTransform = (RectTransform)transform;

            if (image.material == null || image.material == image.defaultMaterial)
                Core.Logger.LogWarning($"[DarknessEffect] {name} está sem o material do shader UI/DarknessSpotlight.");

            material = new Material(image.material);
            image.material = material;
            image.raycastTarget = false;

            // Com máscara a UI renderiza uma cópia do material, que não receberia os valores deste script.
            image.maskable = false;
            image.enabled = false;
        }

        private void LateUpdate()
        {
            if (image.enabled)
                UpdateEffect();
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();

            if (material != null)
                Destroy(material);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireCube(wanderArea.center, wanderArea.size);

            Gizmos.color = new Color(1f, 0.85f, 0.55f);
            Gizmos.DrawWireSphere(wanderArea.center, lightRadius);
        }

        #endregion

        #region Event

        protected override void OnEventStarted(MatchEventState state)
        {
            eventState = state;
            wanderPath = new SeededWanderPath(state.seed, wanderArea, wanderSpeed, minWanderStep);
            softness = material.GetFloat(SoftnessId);
            isEnding = false;

            image.enabled = true;
            UpdateEffect();
        }

        protected override void OnEventEnded()
        {
            if (!image.enabled)
                return;

            GetPhaseTimes(out _, out float exit);

            float elapsed = GetSyncedElapsed();
            float progress = GetScheduledExitProgress(elapsed, exit);

            if (exit <= 0f || progress >= 1f)
            {
                Hide();
                return;
            }

            isEnding = true;
            endingStartTime = Time.unscaledTime;
            endingStartElapsed = elapsed;
            endingStartProgress = progress;
        }

        #endregion

        #region Effect

        private void UpdateEffect()
        {
            GetPhaseTimes(out float entry, out float exit);

            float time = isEnding ? endingStartElapsed + (Time.unscaledTime - endingStartTime) : GetSyncedElapsed();
            float exitProgress;

            if (isEnding)
            {
                exitProgress = endingStartProgress + (Time.unscaledTime - endingStartTime) / exit;

                if (exitProgress >= 1f)
                {
                    Hide();
                    return;
                }
            }
            else
            {
                exitProgress = GetScheduledExitProgress(time, exit);

                // A luz fica parada na entrada e na saída, e vaga no meio do evento.
                float wanderDuration = Mathf.Max(0f, eventState.duration - entry - exit);
                lightPosition = wanderPath.Evaluate(Mathf.Clamp(time - entry, 0f, wanderDuration));
            }

            float entryProgress = entry > 0f ? Mathf.Clamp01(time / entry) : 1f;
            float reveal = revealCurve.Evaluate(Mathf.Clamp01(exitProgress));

            // No fim do revelar some o resto da escuridão, para não dar um corte seco.
            float fade = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(FADE_START, 1f, reveal));
            float intensity = Mathf.SmoothStep(0f, 1f, entryProgress) * fade;

            ApplyToMaterial(time, intensity, reveal);
        }

        private void ApplyToMaterial(float time, float intensity, float reveal)
        {
            Camera gameCamera = worldCamera != null ? worldCamera : Camera.main;
            Rect rect = rectTransform.rect;

            if (gameCamera == null || rect.width <= 0f || rect.height <= 0f)
                return;

            float aspect = rect.width / rect.height;
            Camera canvasCamera = GetCanvasCamera();

            Vector2 center = WorldToUV(gameCamera, canvasCamera, lightPosition, rect);
            Vector2 edge = WorldToUV(gameCamera, canvasCamera, lightPosition + Vector2.up * lightRadius, rect);

            // O shader mede o raio em alturas da imagem.
            float radius = Mathf.Abs(edge.y - center.y);

            float flicker = Mathf.Sin(time * 23f) * 0.5f + Mathf.Sin(time * 37f + 1.3f) * 0.5f;
            radius *= 1f + pulseAmount * Mathf.Sin(time * pulseSpeed) + flickerAmount * flicker;

            // Revelar faz o raio crescer até cobrir a imagem inteira a partir do centro atual.
            Vector2 farthest = new(Mathf.Max(center.x, 1f - center.x) * aspect, Mathf.Max(center.y, 1f - center.y));
            float fullRadius = farthest.magnitude / Mathf.Max(1f - softness, MIN_EDGE_SOFTNESS) + REVEAL_MARGIN;
            radius = Mathf.Lerp(radius, Mathf.Max(fullRadius, radius), reveal);

            material.SetVector(CenterId, center);
            material.SetFloat(RadiusId, radius);
            material.SetFloat(AspectId, aspect);
            material.SetFloat(IntensityId, intensity);
        }

        private void Hide()
        {
            isEnding = false;
            image.enabled = false;
            material.SetFloat(IntensityId, 0f);
        }

        /// <summary>
        /// Encolhe a entrada e a saída quando as duas não cabem na duração do evento.
        /// </summary>
        private void GetPhaseTimes(out float entry, out float exit)
        {
            float total = entryTime + exitTime;
            float scale = total > eventState.duration && total > 0f ? eventState.duration / total : 1f;

            entry = entryTime * scale;
            exit = exitTime * scale;
        }

        private float GetScheduledExitProgress(float time, float exit)
        {
            if (exit <= 0f)
                return time >= eventState.duration ? 1f : 0f;

            return Mathf.Clamp01((time - (eventState.duration - exit)) / exit);
        }

        private float GetSyncedElapsed()
        {
            return (float)(ServerTime - eventState.startTime);
        }

        private Vector2 WorldToUV(Camera gameCamera, Camera canvasCamera, Vector2 worldPosition, Rect rect)
        {
            Vector2 screenPoint = RectTransformUtility.WorldToScreenPoint(gameCamera, worldPosition);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, screenPoint, canvasCamera, out Vector2 localPoint);

            return new Vector2((localPoint.x - rect.xMin) / rect.width, (localPoint.y - rect.yMin) / rect.height);
        }

        private Camera GetCanvasCamera()
        {
            Canvas canvas = image.canvas;

            if (canvas == null)
                return null;

            canvas = canvas.rootCanvas;
            return canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        }

        #endregion
    }
}
