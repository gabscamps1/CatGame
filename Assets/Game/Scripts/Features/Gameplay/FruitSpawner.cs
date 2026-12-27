using CatGame.Core.Data;
using CatGame.Features.Gameplay;
using Unity.Netcode;
using UnityEngine;

public class FruitSpawner : MonoBehaviour
{
    public static FruitSpawner Instance { get; private set; }

    [SerializeField] private FruitWorld prefab;
    [SerializeField, Min(0)] private int initialPoolSize = 60; // Frutas criadas no carregamento da partida.

    private FruitPool pool;
    private NetworkManager networkManager;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else if (Instance != this)
        {
            Destroy(this);
            return;
        }

        CreatePool();
    }

    private void OnDestroy()
    {
        if (Instance == this) 
            Instance = null;

        RemovePool();
    }

    /// <summary>
    /// Coloca uma fruta na partida em todos os clients
    /// </summary>
    public FruitWorld ServerSpawn(byte tier, in Vector2 position, in Vector2 velocity, in PlayerId playerOwner, uint sourceDrop)
    {
        FruitWorld fruit = pool.Take(position, Quaternion.identity);
        fruit.ServerInit(tier, playerOwner, sourceDrop);   // ANTES do Spawn
        fruit.NetworkObject.Spawn();
        fruit.ServerSetVelocity(velocity);
        return fruit;
    }

    /// <summary>
    /// Raio em mundo de uma fruta de um tier.
    /// </summary>
    public float GetWorldRadius(byte tier)
    {
        return prefab.RadiusForTier(tier);
    }

    /// <summary>
    /// Cria a pool e avisa o Netcode para usá-la com o prefab da fruta.
    /// </summary>
    private void CreatePool()
    {
        networkManager = NetworkManager.Singleton;

        if (networkManager == null)
            return;

        pool = new FruitPool(prefab, initialPoolSize, gameObject);

        if (!networkManager.PrefabHandler.AddHandler(prefab.gameObject, pool))
            CatGame.Core.Logger.LogError("[FruitSpawner] O prefab da fruta já tem uma pool registrada.");
    }

    /// <summary>
    /// Remove o registro no Netcode e as frutas guardadas.
    /// </summary>
    private void RemovePool()
    {
        if (pool == null)
            return;

        if (networkManager != null)
            networkManager.PrefabHandler.RemoveHandler(prefab.gameObject);

        pool.Clear();
        pool = null;
    }
}
