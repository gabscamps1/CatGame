using Unity.Netcode;
using UnityEngine;

namespace CatGame.Features.Gameplay
{
    /// <summary>
    /// Replica para todas as máquinas o tempo que o jogador já passou na zona de derrota.
    /// </summary>
    [DisallowMultipleComponent]
    public class PlayerDanger : NetworkBehaviour
    {
        private readonly NetworkVariable<PlayerDangerState> state = new();

        public PlayerDangerState State => IsSpawned ? state.Value : default;

        #region Public Methods

        /// <summary>
        /// Tempo de perigo já passado, em segundos.
        /// </summary>
        public float GetElapsed()
        {
            PlayerDangerState current = State;

            if (current.phase != PlayerDangerPhase.Counting)
                return current.elapsed;

            double timeSinceChange = NetworkManager.ServerTime.Time - current.changeTime;
            return current.elapsed + Mathf.Max(0f, (float)timeSinceChange);
        }

        #endregion

        #region Server

        /// <summary>
        /// Inicia ou retoma a contagem a partir do tempo informado.
        /// </summary>
        public void ServerCount(float elapsed, bool isRightSide)
        {
            ServerSetPhase(PlayerDangerPhase.Counting, elapsed, isRightSide);
        }

        /// <summary>
        /// Congela a contagem no tempo informado.
        /// </summary>
        public void ServerPause(float elapsed)
        {
            ServerSetPhase(PlayerDangerPhase.Paused, elapsed, State.isRightSide);
        }

        /// <summary>
        /// Encerra o perigo sem completar o tempo.
        /// </summary>
        public void ServerClear()
        {
            ServerSetPhase(PlayerDangerPhase.Safe, 0f, false);
        }

        /// <summary>
        /// Encerra o perigo porque o tempo acabou.
        /// </summary>
        public void ServerCompleteLap()
        {
            if (!IsSpawned || !IsServer)
                return;

            state.Value = new PlayerDangerState
            {
                completedLaps = unchecked((byte)(state.Value.completedLaps + 1))
            };
        }

        /// <summary>
        /// Envia a nova fase mantendo a contagem de voltas.
        /// </summary>
        private void ServerSetPhase(PlayerDangerPhase phase, float elapsed, bool isRightSide)
        {
            if (!IsSpawned || !IsServer)
                return;

            state.Value = new PlayerDangerState
            {
                phase = phase,
                elapsed = elapsed,
                changeTime = NetworkManager.ServerTime.Time,
                isRightSide = isRightSide,
                completedLaps = state.Value.completedLaps
            };
        }

        #endregion
    }
}
