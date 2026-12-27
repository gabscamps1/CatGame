using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace CatGame.Features.Gameplay
{
    /// <summary>
    /// Reaproveita as frutas da partida em cada máquina. O Netcode usa esta pool para criar as frutas nos clients e guardar as que saem da rede.
    /// </summary>
    public class FruitPool : INetworkPrefabInstanceHandler
    {
        private struct PooledFruit
        {
            public FruitWorld fruit;
            public float releaseTime;
            public int releaseFrame;
        }

        private readonly Queue<PooledFruit> available = new();
        private readonly FruitWorld prefab;
        private readonly InstantiateParameters instantiateParameters;

        /// <summary>
        /// Cria as frutas iniciais, desativadas, na mesma cena do <paramref name="sceneObject"/>.
        /// </summary>
        public FruitPool(FruitWorld prefab, int initialCount, GameObject sceneObject)
        {
            this.prefab = prefab;

            // Durante o carregamento, a cena ativa pode ser outra.
            instantiateParameters = new InstantiateParameters { scene = sceneObject.scene };

            for (int i = 0; i < initialCount; i++)
            {
                FruitWorld fruit = CreateFruit();
                fruit.gameObject.SetActive(false);
                available.Enqueue(new PooledFruit { fruit = fruit, releaseTime = float.MinValue, releaseFrame = -1 });
            }
        }

        #region Public Methods

        /// <summary>
        /// Entrega uma fruta ativa na posição informada.
        /// </summary>
        public FruitWorld Take(Vector3 position, Quaternion rotation)
        {
            FruitWorld fruit = CanReuseNext() ? available.Dequeue().fruit : CreateFruit();

            Transform fruitTransform = fruit.transform;
            fruitTransform.SetPositionAndRotation(position, rotation);
            fruitTransform.localScale = prefab.transform.localScale;
            fruit.gameObject.SetActive(true);

            return fruit;
        }

        /// <summary>
        /// Destrói as frutas guardadas.
        /// </summary>
        public void Clear()
        {
            foreach (PooledFruit pooledFruit in available)
            {
                if (pooledFruit.fruit != null)
                    Object.Destroy(pooledFruit.fruit.gameObject);
            }

            available.Clear();
        }

        #endregion

        #region INetworkPrefabInstanceHandler

        /// <inheritdoc/>
        public NetworkObject Instantiate(ulong ownerClientId, Vector3 position, Quaternion rotation)
        {
            return Take(position, rotation).NetworkObject;
        }

        /// <inheritdoc/>
        public void Destroy(NetworkObject networkObject)
        {
            // Uma fruta desativada já está guardada.
            if (!networkObject.gameObject.activeSelf || !networkObject.TryGetComponent(out FruitWorld fruit))
                return;

            fruit.gameObject.SetActive(false);
            available.Enqueue(new PooledFruit { fruit = fruit, releaseTime = Time.fixedTime, releaseFrame = Time.frameCount });
        }

        #endregion

        #region Private Methods

        /// <summary>
        /// Confere se a fruta guardada há mais tempo já pode voltar ao jogo.
        /// </summary>
        private bool CanReuseNext()
        {
            if (available.Count == 0)
                return false;

            PooledFruit next = available.Peek();

            // No mesmo passo da física ela ainda pode receber colisões antigas. O frame inteiro de espera deixa a zona de derrota descartá-la antes.
            return next.releaseTime < Time.fixedTime && Time.frameCount - next.releaseFrame > 1;
        }

        /// <summary>
        /// Cria uma fruta nova na cena da partida.
        /// </summary>
        private FruitWorld CreateFruit()
        {
            return Object.Instantiate(prefab, instantiateParameters);
        }

        #endregion
    }
}
