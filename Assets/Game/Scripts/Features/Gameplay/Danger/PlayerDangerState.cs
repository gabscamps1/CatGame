using System;
using Unity.Netcode;

namespace CatGame.Features.Gameplay
{
    /// <summary>
    /// Perigo atual de um jogador. O server envia só quando algo muda, e cada máquina calcula o tempo a partir do horário da mudança.
    /// </summary>
    public struct PlayerDangerState : INetworkSerializable, IEquatable<PlayerDangerState>
    {
        public PlayerDangerPhase phase;
        public float elapsed; // Tempo de perigo já passado quando a fase mudou.
        public double changeTime; // Tempo do server em que a fase mudou.
        public bool isRightSide; // Lado do pote em que a fruta passou da linha.
        public byte completedLaps; // Quantas vezes o tempo acabou. Pode dar a volta no limite do byte.

        public bool IsActive => phase != PlayerDangerPhase.Safe;

        /// <inheritdoc/>
        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref phase);
            serializer.SerializeValue(ref elapsed);
            serializer.SerializeValue(ref changeTime);
            serializer.SerializeValue(ref isRightSide);
            serializer.SerializeValue(ref completedLaps);
        }

        /// <inheritdoc/>
        public bool Equals(PlayerDangerState other)
        {
            return phase == other.phase
                && elapsed == other.elapsed
                && changeTime == other.changeTime
                && isRightSide == other.isRightSide
                && completedLaps == other.completedLaps;
        }

        /// <inheritdoc/>
        public override bool Equals(object obj)
        {
            return obj is PlayerDangerState other && Equals(other);
        }

        /// <inheritdoc/>
        public override int GetHashCode()
        {
            return HashCode.Combine(phase, elapsed, changeTime, isRightSide, completedLaps);
        }
    }
}
