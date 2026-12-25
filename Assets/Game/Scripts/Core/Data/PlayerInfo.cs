using CatGame.Core.Enums;

namespace CatGame.Core.Data
{
    /// <summary>
    /// Informações sobre um participante da partida (Jogador ou IA).
    /// </summary>
    public readonly struct PlayerInfo
    {
        public readonly PlayerId PlayerId;
        public readonly ulong ClientId; // Jogador: client dono do input. IA: o server.
        public readonly byte LocalIndex; // Jogador: índice do jogador dentro do client. IA: sem significado.
        public readonly PlayerControlType ControlType;
        public readonly ushort CharacterId; // Personagem escolhido (CharacterCatalog).

        public bool IsAI => ControlType == PlayerControlType.AI;

        public PlayerInfo(PlayerId playerId, ulong clientId, byte localIndex, PlayerControlType controlType, ushort characterId)
        {
            PlayerId = playerId;
            ClientId = clientId;
            LocalIndex = localIndex;
            ControlType = controlType;
            CharacterId = characterId;
        }
    }
}
