using CatGame.Core.Enums;
using CatGame.Core.Interfaces;

namespace CatGame.Core.Events
{
    /// <summary>
    /// Disparado para avisar o jogador sobre uma tentativa de conexão, sem que uma sessão tenha terminado.
    /// </summary>
    public struct SessionNoticeEvent : IGlobalEvent
    {
        /// <summary>
        /// O que aconteceu na tentativa de conexão.
        /// </summary>
        public SessionCallbackReason Reason { get; private set; }

        /// <summary>
        /// Cria o aviso com o motivo que será mostrado.
        /// </summary>
        public SessionNoticeEvent(SessionCallbackReason reason)
        {
            Reason = reason;
        }
    }
}
