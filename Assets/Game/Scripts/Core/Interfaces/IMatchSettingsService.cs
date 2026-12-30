using System;

namespace CatGame.Core.Interfaces
{
    public interface IMatchSettingsService
    {
        /// <summary>
        /// Quando o número máximo de bots que pode ter na partida muda.
        /// </summary>
        public event Action<int> OnMaxNumberOfBotsChanged;

        public int MaxNumberOfBots { get; }

        public event Action<MatchSettingsData> OnSettingsChanged;
      
        public MatchSettingsData Current { get; }

        /// <summary>
        /// Troca as configurações da partida e avisa quem estiver ouvindo.
        /// </summary>
        public void Apply(MatchSettingsData settings);

        /// <summary>
        /// Volta para as configurações padrão.
        /// </summary>
        public void ResetToDefault();

        /// <summary>
        /// Seta o número máximo de bots que pode ter em uma partida.
        /// </summary>
        public void SetMaxNumberOfBots(int amount);
    }
}