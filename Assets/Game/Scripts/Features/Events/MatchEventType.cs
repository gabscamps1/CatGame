namespace CatGame.Features.Events
{
    /// <summary>
    /// Eventos que podem acontecer durante a partida.
    /// </summary>
    public enum MatchEventType : byte
    {
        None,
        Fog,
        Darkness,
        FruitSwap
    }
}
