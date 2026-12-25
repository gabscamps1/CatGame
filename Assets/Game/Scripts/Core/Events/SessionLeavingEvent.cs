using CatGame.Core.Interfaces;

namespace CatGame.Core.Events
{
    /// <summary>
    /// Disparado quando o jogador desta máquina escolhe sair, logo antes de a sessão ser encerrada.
    /// </summary>
    public struct SessionLeavingEvent : IGlobalEvent
    {
    }
}
