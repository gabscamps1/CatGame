using System;
using System.Collections.Generic;
using UnityEngine;

namespace CatGame.Features.Gameplay
{
    /// <summary>
    /// Troca temporária dos tiers sorteados para a mão dos jogadores e da IA. Sem troca ativa, a mão usa o FruitCatalog.
    /// Cada dono tem no máximo uma troca, e a última troca ativa tem prioridade. Usado só no server.
    /// </summary>
    public class FruitTierPool : MonoBehaviour
    {
        private readonly struct TierOverride
        {
            public readonly object owner;
            public readonly byte[] tiers;

            public TierOverride(object owner, byte[] tiers)
            {
                this.owner = owner;
                this.tiers = tiers;
            }
        }

        private readonly List<TierOverride> overrides = new();

        public static FruitTierPool Instance { get; private set; }

        public bool HasOverride => overrides.Count > 0;

        /// <summary>
        /// Avisa as mãos para sortear de novo a próxima fruta.
        /// </summary>
        public event Action OnPoolChanged;

        #region Unity

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else if (Instance != this)
            {
                Core.Logger.LogWarning("[FruitTierPool] Objeto duplicado.");
                Destroy(this);
                return;
            }
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        #endregion

        #region Pool

        public void SetOverride(object owner, IReadOnlyList<byte> tiers)
        {
            if (owner == null)
                return;

            RemoveEntry(owner);

            if (tiers != null && tiers.Count > 0)
            {
                byte[] copy = new byte[tiers.Count];

                for (int i = 0; i < tiers.Count; i++)
                    copy[i] = tiers[i];

                overrides.Add(new TierOverride(owner, copy));
            }

            OnPoolChanged?.Invoke();
        }

        public void RemoveOverride(object owner)
        {
            if (RemoveEntry(owner))
                OnPoolChanged?.Invoke();
        }

        public bool TryGetRandomTier(out byte tier)
        {
            if (overrides.Count == 0)
            {
                tier = 0;
                return false;
            }

            byte[] tiers = overrides[overrides.Count - 1].tiers;
            tier = tiers[UnityEngine.Random.Range(0, tiers.Length)];
            return true;
        }

        private bool RemoveEntry(object owner)
        {
            for (int i = 0; i < overrides.Count; i++)
            {
                if (!ReferenceEquals(overrides[i].owner, owner))
                    continue;

                overrides.RemoveAt(i);
                return true;
            }

            return false;
        }

        #endregion
    }
}
