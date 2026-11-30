using CatGame.Features.Gameplay;
using UnityEngine;

namespace CatGame.Features.Events
{
    /// <summary>
    /// Durante o evento, a mão dos jogadores e da IA recebe só os tiers escolhidos no Inspector. Roda só no server.
    /// </summary>
    public class FruitSwapEffect : GameEventEffect
    {
        [Header("Fruit Swap")]
        [Tooltip("Tiers sorteados durante o evento. O tier 1 é a primeira fruta do FruitCatalog.")]
        [SerializeField, Min(1)] private int[] eventTiers = { 5, 6 };

        protected override bool IsServerOnly => true;

        #region Event

        protected override void OnEventStarted(MatchEventState state)
        {
            FruitTierPool tierPool = FruitTierPool.Instance;

            if (tierPool == null)
            {
                Core.Logger.LogWarning("[FruitSwapEffect] FruitTierPool não encontrado na cena.");
                return;
            }

            if (eventTiers == null || eventTiers.Length == 0)
            {
                Core.Logger.LogWarning("[FruitSwapEffect] Nenhum tier configurado no Inspector.");
                return;
            }

            byte[] tiers = new byte[eventTiers.Length];

            for (int i = 0; i < eventTiers.Length; i++)
                tiers[i] = (byte)Mathf.Clamp(eventTiers[i], 1, byte.MaxValue);

            tierPool.SetOverride(this, tiers);
        }

        protected override void OnEventEnded()
        {
            FruitTierPool tierPool = FruitTierPool.Instance;

            if (tierPool != null)
                tierPool.RemoveOverride(this);
        }

        #endregion
    }
}
