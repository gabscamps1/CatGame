using CatGame.Core.Data;
using CatGame.Core.Interfaces;
using UnityEngine;

/// <summary>
/// Contem os dados dos players na ordem dos vencedores.
/// </summary>
namespace CatGame.Core.Events
{
    public struct PlayerWonEvent : IGlobalEvent
    {
        public struct PlayerEntry
        {
            public Sprite PlayerSprite { get; private set; }
            public PlayerId PlayerId { get; private set; }
            public uint PlayerScore { get; private set; }

            public PlayerEntry(Sprite player, PlayerId playerId, uint score)
            {
                PlayerSprite = player;
                PlayerId = playerId;
                PlayerScore = score;
            }
        }

        public PlayerEntry[] Players { get; private set; }

        public PlayerWonEvent(PlayerEntry[] players)
        {
            Players = players;
        }
    }

}