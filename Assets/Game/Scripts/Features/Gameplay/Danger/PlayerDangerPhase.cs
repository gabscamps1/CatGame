namespace CatGame.Features.Gameplay
{
    /// <summary>
    /// Situação do jogador em relação à zona de derrota.
    /// </summary>
    public enum PlayerDangerPhase : byte
    {
        Safe,
        Counting,
        Paused // A zona esvaziou, mas o tempo ainda não zerou.
    }
}
