using System;
using Unity.Netcode;

namespace CatGame.Features.Events
{
    /// <summary>
    /// Evento atual da partida. O server envia uma vez quando o evento começa, e cada máquina calcula o efeito a partir da seed e do horário de início.
    /// </summary>
    public struct MatchEventState : INetworkSerializable, IEquatable<MatchEventState>
    {
        public MatchEventType type;
        public int seed;
        public double startTime; // Tempo do server em que o evento começou.
        public float duration;

        public static MatchEventState None => default;

        public bool IsActive => type != MatchEventType.None;

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref type);
            serializer.SerializeValue(ref seed);
            serializer.SerializeValue(ref startTime);
            serializer.SerializeValue(ref duration);
        }

        public bool Equals(MatchEventState other)
        {
            return type == other.type && seed == other.seed && startTime == other.startTime && duration == other.duration;
        }

        public override bool Equals(object obj)
        {
            return obj is MatchEventState other && Equals(other);
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(type, seed, startTime, duration);
        }
    }
}
