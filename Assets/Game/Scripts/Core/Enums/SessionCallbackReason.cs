namespace CatGame.Core.Enums
{
    /// <summary>
    /// Motivos dos erros de conexão para entrar no lobby
    /// </summary>
    public enum SessionCallbackReason
    {
        ConnectionError, // Erro de conexão genérico.
        TryingConnnecting, // Conectando...
        FullLobby, // Lobby está cheio.
        IpError, // Erro de ip.
        PortError, // Erro de porta.
        MatchStarted, // A partida já começou.
        LeftByChoice, // O jogador decidiu sair da sessão, então não é um erro de conexão.
    }
}
