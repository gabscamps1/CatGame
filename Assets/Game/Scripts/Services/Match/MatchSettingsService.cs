using CatGame.Core.Interfaces;
using System;

namespace CatGame.Services.Match
{
    public class MatchSettingsService : IMatchSettingsService
    {
        public MatchSettingsData Current { get; private set; }
        public int MaxNumberOfBots { get; private set; }

        public event Action<MatchSettingsData> OnSettingsChanged;
        public event Action<int> OnMaxNumberOfBotsChanged;

        public MatchSettingsService()
        {
            ResetToDefault();
        }

        /// <inheritdoc/>
        public void Apply(MatchSettingsData settings)
        {
            // Garante que o número de bots nunca seja maior que o limite.
            if (settings.NumberOfBots > MaxNumberOfBots)
            {
                settings.NumberOfBots = MaxNumberOfBots;
            }

            Current = settings;
            OnSettingsChanged?.Invoke(settings);
        }

        /// <inheritdoc/>
        public void ResetToDefault()
        {
            MatchSettingsData settings = new()
            { 
                BotDifficulty = AIDIfficulty.VeryHard,
                NumberOfBots = 1,
                GameOverWithBots = false, // A partida acaba se sobrar somente bots.
                HasEvents = true,
                HasItens = true
            };

            Apply(settings);
        }

        public void SetMaxNumberOfBots(int amount)
        {
            if (MaxNumberOfBots == amount)
                return;

            MaxNumberOfBots = amount;
            OnMaxNumberOfBotsChanged?.Invoke(amount);
            
            if (Current.NumberOfBots > amount)
            {
                Apply(Current);
            }
        }
    }
}