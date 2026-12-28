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

        // Fruta que já saiu da rede, mas ainda está terminando o caminho na tela do client.
        private struct LeavingFruit
        {
            public FruitWorld fruit;
            public Vector3 startPosition;
            public Vector3 mergePosition;
            public float startTime;
            public bool hasMerge;
        }

        // Fruta de merge escondida até as duas que a formaram se encostarem na tela.
        private struct HiddenFruit
        {
            public FruitWorld fruit;
            public float showTime;
        }

        private readonly Queue<PooledFruit> available = new();
        private readonly List<LeavingFruit> leaving = new();
        private readonly List<HiddenFruit> hidden = new();
        private readonly NetworkManager networkManager;
        private readonly float clientMergeDelay;
        private readonly FruitWorld prefab;
        private readonly InstantiateParameters instantiateParameters;

        /// <summary>
        /// Cria as frutas iniciais, desativadas, na mesma cena do <paramref name="sceneObject"/>.
        /// </summary>
        public FruitPool(FruitWorld prefab, int initialCount, GameObject sceneObject, NetworkManager networkManager, float clientMergeDelay)
        {
            this.prefab = prefab;
            this.networkManager = networkManager;
            this.clientMergeDelay = clientMergeDelay;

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
        /// Esconde a fruta do merge e leva as duas que a formaram até ela. Retorna false se elas não estiverem mais na tela.
        /// </summary>
        public bool DelayMerge(FruitWorld merged)
        {
            Vector3 mergePosition = merged.transform.position;
            bool foundFirst = TrySetMerge(merged, mergePosition);
            bool foundSecond = TrySetMerge(merged, mergePosition);

            if (!foundFirst && !foundSecond)
                return false;

            merged.Hide();
            hidden.Add(new HiddenFruit { fruit = merged, showTime = Time.unscaledTime + clientMergeDelay });
            return true;
        }

        /// <summary>
        /// Move as frutas que estão saindo e mostra as novas no momento certo.
        /// </summary>
        public void UpdateMerges()
        {
            float now = Time.unscaledTime;

            // As novas aparecem antes, porque uma delas pode já estar saindo em outro merge.
            for (int i = hidden.Count - 1; i >= 0; i--)
            {
                if (now < hidden[i].showTime)
                    continue;

                if (hidden[i].fruit != null)
                    hidden[i].fruit.ShowMerged();

                hidden.RemoveAt(i);
            }

            for (int i = leaving.Count - 1; i >= 0; i--)
            {
                LeavingFruit item = leaving[i];
                float progress = (now - item.startTime) / clientMergeDelay;

                if (item.fruit == null)
                {
                    leaving.RemoveAt(i);
                }
                else if (progress >= 1f)
                {
                    leaving.RemoveAt(i);
                    Store(item.fruit);
                }
                else if (item.hasMerge)
                {
                    item.fruit.transform.position = Vector3.Lerp(item.startPosition, item.mergePosition, progress);
                }
            }
        }

        /// <summary>
        /// Destrói as frutas guardadas.
        /// </summary>
        public void Clear()
        {
            foreach (LeavingFruit item in leaving)
            {
                if (item.fruit != null)
                    Object.Destroy(item.fruit.gameObject);
            }

            leaving.Clear();
            hidden.Clear();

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

            // No client, a posição aparece atrasada. A fruta só some depois de terminar o caminho.
            if (clientMergeDelay > 0f && !networkManager.IsServer)
            {
                if (!IsLeaving(fruit))
                    leaving.Add(new LeavingFruit { fruit = fruit, startPosition = fruit.transform.position, startTime = Time.unscaledTime });

                return;
            }

            Store(fruit);
        }

        #endregion

        #region Private Methods

        /// <summary>
        /// Desativa a fruta e a guarda para ser reaproveitada.
        /// </summary>
        private void Store(FruitWorld fruit)
        {
            fruit.gameObject.SetActive(false);
            available.Enqueue(new PooledFruit { fruit = fruit, releaseTime = Time.fixedTime, releaseFrame = Time.frameCount });
        }

        /// <summary>
        /// Confere se a fruta já está terminando o caminho na tela.
        /// </summary>
        private bool IsLeaving(FruitWorld fruit)
        {
            for (int i = 0; i < leaving.Count; i++)
            {
                if (leaving[i].fruit == fruit)
                    return true;
            }

            return false;
        }

        /// <summary>
        /// Define o destino da fruta mais próxima que pode ter originado o merge.
        /// </summary>
        private bool TrySetMerge(FruitWorld merged, Vector3 mergePosition)
        {
            int closestIndex = -1;
            float closestDistance = float.MaxValue;

            for (int i = 0; i < leaving.Count; i++)
            {
                if (leaving[i].hasMerge || !leaving[i].fruit.CanBeSourceOf(merged))
                    continue;

                float distance = (leaving[i].startPosition - mergePosition).sqrMagnitude;

                if (distance >= closestDistance)
                    continue;

                closestIndex = i;
                closestDistance = distance;
            }

            if (closestIndex < 0)
                return false;

            LeavingFruit closest = leaving[closestIndex];
            closest.mergePosition = mergePosition;
            closest.hasMerge = true;
            leaving[closestIndex] = closest;
            return true;
        }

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
