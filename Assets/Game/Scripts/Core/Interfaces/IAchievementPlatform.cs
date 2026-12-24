using CatGame.Core.Data;

namespace CatGame.Core.Interfaces
{
    /// <summary>
    /// Comunicação com as conquistas da plataforma em que o jogo está rodando.
    /// </summary>
    public interface IAchievementPlatform
    {
        // Id da conta na plataforma. Separa o save de cada conta no mesmo aparelho.
        public string AccountId { get; }

        /// <summary>
        /// Lê da plataforma se a conquista está desbloqueada e o progresso dela. Retorna false se não for possível ler.
        /// </summary>
        public bool TryGetState(AchievementData achievement, out bool isUnlocked, out int progress);

        /// <summary>
        /// Desbloqueia a conquista na plataforma.
        /// </summary>
        public void Unlock(AchievementData achievement);

        /// <summary>
        /// Atualiza a barra de progresso da conquista na plataforma.
        /// </summary>
        public void SetProgress(AchievementData achievement, int value);

        /// <summary>
        /// Confirma na plataforma o que foi enviado. Separado porque algumas plataformas limitam a frequência dessa chamada.
        /// </summary>
        public void Store();
    }
}
