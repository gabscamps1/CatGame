using CatGame.Core.Data;
using CatGame.Core.Interfaces;

namespace CatGame.Core.Events
{
    /// <summary>
    /// Disparado em todos os clients quando uma fusão cria um doce novo.
    /// </summary>
    public struct FruitMergedEvent : IGlobalEvent
    {
        public PlayerId PlayerId { get; private set; }
        public byte Tier { get; private set; }
        public bool IsMaxTier { get; private set; }

        public FruitMergedEvent(PlayerId playerId, byte tier, bool isMaxTier)
        {
            PlayerId = playerId;
            Tier = tier;
            IsMaxTier = isMaxTier;
        }
    }
}
