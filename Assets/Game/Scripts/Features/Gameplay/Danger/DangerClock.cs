using CatGame.Core;
using CatGame.Core.Data;
using CatGame.Core.Interfaces;
using Unity.Netcode;
using UnityEngine;

namespace CatGame.Features.Gameplay
{
    /// <summary>
    /// Relógio do pote. Mostra quanto tempo falta para o dono perder uma vida e toca cada tic junto com o pulo.
    /// </summary>
    public class DangerClock : MonoBehaviour
    {
        [SerializeField] private DangerClockView view;

        [Header("Rhythm")]
        [Tooltip("Tics por segundo quando o jogador entra na zona.")]
        [SerializeField, Min(0.1f)] private float startBeatsPerSecond = 2f;

        [Tooltip("Tics por segundo quando o tempo está acabando.")]
        [SerializeField, Min(0.1f)] private float endBeatsPerSecond = 7f;

        [Header("Sounds")]
        [Tooltip("Som curto de um único tic.")]
        [SerializeField] private AudioData tickSound;
        [SerializeField] private AudioData alarmSound;

        [Tooltip("Pitch do tac em relação ao tic.")]
        [SerializeField, Min(0.1f)] private float tockPitch = 0.8f;
        [SerializeField, Range(0, 1)] private float startVolume = 0.4f;
        [SerializeField, Min(0.1f)] private float endPitch = 1.25f;

        [Tooltip("Volume dos potes que não são de um jogador desta máquina. Zero deixa mudo.")]
        [SerializeField, Range(0, 1)] private float otherPlayersVolume = 0.15f;

        private const int noBeat = -1;

        private GlassArea glassArea;
        private IPlayerRegistry playerRegistry;
        private IAudioService audioService;

        private PlayerDanger trackedDanger;
        private byte lastCompletedLaps;
        private int lastBeat = noBeat;

        /// <summary>
        /// Encontra o pote e esconde o relógio.
        /// </summary>
        private void Awake()
        {
            glassArea = GetComponentInParent<GlassArea>();

            if (glassArea == null)
            {
                Core.Logger.LogError($"[DangerClock] {name} não está dentro de um GlassArea.");
                enabled = false;
            }

            view.HideImmediate();
        }

        /// <summary>
        /// Busca os serviços usados pelo relógio e prepara o visual durante o carregamento.
        /// </summary>
        private void Start()
        {
            playerRegistry = ServiceLocator.Get<IPlayerRegistry>();
            audioService = ServiceLocator.Get<IAudioService>();
            view.Prewarm();
        }

        /// <summary>
        /// Acompanha o perigo do dono do pote.
        /// </summary>
        private void Update()
        {
            if (!TryTrackDanger())
            {
                view.HideImmediate();
                return;
            }

            PlayerDangerState state = trackedDanger.State;

            if (state.completedLaps != lastCompletedLaps)
            {
                lastCompletedLaps = state.completedLaps;
                CompleteLap();
            }

            if (!state.IsActive)
            {
                view.Hide();
                return;
            }

            // Espera o relógio terminar de quebrar para começar outra volta.
            if (view.IsBreaking)
                return;

            if (!view.IsVisible)
            {
                lastBeat = noBeat;
                view.Show(state.isRightSide);
            }

            UpdateLap(state);
        }

        #region Danger

        /// <summary>
        /// Encontra o perigo do dono do pote. Retorna false enquanto não houver um participante nele.
        /// </summary>
        private bool TryTrackDanger()
        {
            PlayerDanger danger = null;

            if (playerRegistry.TryGetActor(new PlayerId(glassArea.PlayerIndex), out IPlayerActor actor))
                danger = actor.Danger;

            if (danger == null || !danger.IsSpawned)
            {
                trackedDanger = null;
                return false;
            }

            if (danger != trackedDanger)
            {
                trackedDanger = danger;
                lastCompletedLaps = danger.State.completedLaps;
            }

            return true;
        }

        /// <summary>
        /// Atualiza o ponteiro e o pulo, e toca o tic quando uma nova batida começa.
        /// </summary>
        private void UpdateLap(in PlayerDangerState state)
        {
            float duration = glassArea.MaxHeight.TimeToLose;
            float progress = Mathf.Clamp01(trackedDanger.GetElapsed() / duration);
            float beatPosition = GetBeatPosition(progress, duration);
            int beat = Mathf.FloorToInt(beatPosition);

            view.SetProgress(progress);
            view.SetBeat(beat, beatPosition - beat, progress);

            if (beat <= lastBeat || state.phase != PlayerDangerPhase.Counting)
                return;

            lastBeat = beat;
            PlayBeat(beat, progress);
        }

        /// <summary>
        /// Quantas batidas já passaram, com o ritmo acelerando do início ao fim da volta.
        /// </summary>
        private float GetBeatPosition(float progress, float duration)
        {
            float averageBeats = Mathf.Lerp(startBeatsPerSecond, endBeatsPerSecond, progress * 0.5f);
            return averageBeats * progress * duration;
        }

        /// <summary>
        /// Quebra o relógio e toca o alarme.
        /// </summary>
        private void CompleteLap()
        {
            view.Break();
            PlaySound(alarmSound, 1f, 1f);
        }

        #endregion

        #region Sound

        /// <summary>
        /// Toca o tic ou o tac, mais alto e mais agudo conforme o tempo acaba.
        /// </summary>
        private void PlayBeat(int beat, float progress)
        {
            float pitch = Mathf.Lerp(1f, endPitch, progress);

            if (beat % 2 != 0)
                pitch *= tockPitch;

            PlaySound(tickSound, Mathf.Lerp(startVolume, 1f, progress), pitch);
        }

        /// <summary>
        /// Toca o som com o volume reduzido quando o pote é de outra máquina ou de uma IA.
        /// </summary>
        private void PlaySound(AudioData sound, float volume, float pitch)
        {
            if (!IsLocalPlayer())
                volume *= otherPlayersVolume;

            if (sound == null || volume <= 0f)
                return;

            audioService.PlaySFXClip(sound, volume, pitch);
        }

        /// <summary>
        /// Retorna se o dono do pote é um jogador humano desta máquina.
        /// </summary>
        private bool IsLocalPlayer()
        {
            return playerRegistry.TryGetPlayerInfo(new PlayerId(glassArea.PlayerIndex), out PlayerInfo info)
                && !info.IsAI
                && info.ClientId == NetworkManager.Singleton.LocalClientId;
        }

        #endregion
    }
}
