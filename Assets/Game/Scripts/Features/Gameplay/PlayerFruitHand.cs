using CatGame.Core.Data;
using CatGame.Core.Events;
using CatGame.Core.Interfaces;
using CatGame.Features.Gameplay;
using System;
using Unity.Netcode;
using UnityEngine;

public struct HandState : INetworkSerializable, IEquatable<HandState>
{
    public byte tier; // Tier da fruta atual que está na mão do jogador. 0 = mão vazia
    public byte nextFruitTier; // Tier da próxima fruta que vai para a mão do jogador. 0 = mão vazia
    public uint dropCount; // Quantas frutas já saíram desta mão.

    public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
    {
        serializer.SerializeValue(ref tier);
        serializer.SerializeValue(ref nextFruitTier);
        serializer.SerializeValue(ref dropCount);
    }

    public bool Equals(HandState other) => tier == other.tier && nextFruitTier == other.nextFruitTier &&  dropCount == other.dropCount;
}

public class PlayerFruitHand : NetworkBehaviour, IPlayerIdConfig
{
    [SerializeField] private FruitCatalog catalog;
    [SerializeField] private SpriteRenderer heldRenderer; // Visual da fruta. 
    [SerializeField] private Transform dropPoint;
    [SerializeField] private float arenaMinX = -4f;
    [SerializeField] private float arenaMaxX = 4f;
    
    [SerializeField] private float maxDriftX = 1.5f; // Tolerância entre a posição X do dono e o do server.
    [SerializeField] private float dropCooldown = 0.15f; // Cooldown minimo para o dropCount.

    private readonly NetworkVariable<HandState> state = new();

    private uint spawnedDropCount;
    private byte lastShownTier;
    private float lastDropTime;

    private PlayerId playerId = PlayerId.None;
    private FruitTierPool tierPool; // Troca temporária de tiers, usada pelos eventos. Só no server.

    // Informações sobre o estado da mão.
    public byte CurrentTier => state.Value.tier; // 0 = mão vazia
    public byte NextTier => state.Value.nextFruitTier;
    public bool CanDrop => IsSpawned && playerId.IsValid && state.Value.tier != 0 && Time.time - lastDropTime >= dropCooldown;
    public Vector2 DropPoint => dropPoint.position;

    public override void OnNetworkSpawn()
    {
        state.OnValueChanged += OnStateChanged;

        if (IsServer)
        {
            tierPool = FruitTierPool.Instance;

            if (tierPool != null)
                tierPool.OnPoolChanged += FruitTierPool_OnPoolChanged;

            state.Value = new HandState
            {
                tier = RandomTier(),
                nextFruitTier = RandomTier(),
                dropCount = 0
            };            
        }          

        Refresh();
    }

    public override void OnNetworkDespawn()
    {
        state.OnValueChanged -= OnStateChanged;

        if (tierPool != null)
        {
            tierPool.OnPoolChanged -= FruitTierPool_OnPoolChanged;
            tierPool = null;
        }
    }

    private void OnStateChanged(HandState previous, HandState current)
    {
        Refresh();
    }

    /// <summary>
    /// Avisa para o player quando uma fruta é criada localmente.
    /// </summary>
    public void NotifyWorldFruitSpawned(uint sourceDrop)
    {
        if (sourceDrop > spawnedDropCount) spawnedDropCount = sourceDrop;
        Refresh();
    }

    private void Refresh()
    {
        HandState currentHandState = state.Value;
        bool show;
        byte tierToShow = 0;

        if (playerId.IsValid)
        {
            EventBus.Publish(new NextFruitChangedEvent()
            {
                PlayerIndex = playerId.Id,
                Sprite = catalog.Get(currentHandState.nextFruitTier).sprite,
            });
        }     

        if (spawnedDropCount > currentHandState.dropCount)
        {
            show = false; // O spawn chegou antes da variável
        }
        else if (currentHandState.tier != 0)
        {
            show = true; // Estado normal: fruta na mão
            tierToShow = currentHandState.tier;
        }
        else if (spawnedDropCount < currentHandState.dropCount)
        {
            show = lastShownTier != 0; // Variável chegou antes do spawn: segura
            tierToShow = lastShownTier;
        }
        else // Quando a mão está vazia e a fruta do mundo já foi dropada
        {
            show = false; 
        }

        heldRenderer.enabled = show;
        if (!show) return;

        lastShownTier = tierToShow;
        heldRenderer.sprite = catalog.Get(tierToShow).sprite;
    }

    /// <summary>
    /// Requisição para o client dropar a fruta.
    /// </summary>
    public void RequestDrop()
    {
        if (!IsOwner || !IsSpawned || !playerId.IsValid) return;
        DropRpc(dropPoint.position.x);
    }

    /// <summary>
    /// Valida e decide se vai dropar a fruta.
    /// </summary>
    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
    private void DropRpc(float requestedX)
    {
        HandState handState = state.Value;

        if (GameManager.Instance.GetGameState() != GameManager.GameState.Playing) return;
        if (!playerId.IsValid) return;
        if (GameManager.Instance.IsPlayerGameOver(playerId)) return;
        if (handState.tier == 0) return; // Mão vazia
        if (Time.time - lastDropTime < dropCooldown) return; // Não terminou o delay para dropar novamente.
        if (!float.IsFinite(requestedX)) return;

        lastDropTime = Time.time;

        // A posição X que o dono do player está é considerada para o drop, somado à tolerância em torno da posição X que esse player está no server.
        // Quando o lag está alto, o erro máximo da posição de spawn da fruta é o maxDriftX.
        float serverX = dropPoint.position.x;
        float x = Mathf.Clamp(requestedX, serverX - maxDriftX, serverX + maxDriftX);
        x = Mathf.Clamp(x, arenaMinX, arenaMaxX);

        uint dropCount = handState.dropCount + 1;
        FruitSpawner.Instance.ServerSpawn(handState.tier, new Vector2(x, dropPoint.position.y), Vector2.zero, playerId, dropCount);

        state.Value = new HandState 
        { 
            tier = 0, 
            nextFruitTier = state.Value.nextFruitTier, 
            dropCount = dropCount 
        };
    }

    /// <summary>
    /// Reabastece o jogador com a próxima fruta.
    /// </summary>
    public void ServerRefill(uint sourceDrop)
    {
        if (!IsServer) return;

        HandState current = state.Value;
        if (current.tier != 0 || current.dropCount != sourceDrop) return;   // refil duplicado ou atrasado

        state.Value = new HandState 
        { 
            tier = state.Value.nextFruitTier,
            nextFruitTier = RandomTier(),
            dropCount = sourceDrop 
        };
    }

    /// <summary>
    /// Sorteia o tier da próxima fruta. Durante uma troca de tiers (evento), usa os tiers da troca.
    /// </summary>
    private byte RandomTier()
    {
        if (tierPool != null && tierPool.TryGetRandomTier(out byte tier))
        {
            if (tier >= 1 && tier <= catalog.MaxTier)
                return tier;

            CatGame.Core.Logger.LogWarning($"[PlayerFruitHand] Tier {tier} não existe no FruitCatalog. Usando o sorteio normal.");
        }

        return catalog.RandomStartTier();
    }

    /// <summary>
    /// A troca de tiers começou ou terminou. Sorteia a próxima fruta de novo, mantendo a fruta que está na mão.
    /// </summary>
    private void FruitTierPool_OnPoolChanged()
    {
        if (!IsServer || !IsSpawned)
            return;

        HandState current = state.Value;

        state.Value = new HandState
        {
            tier = current.tier,
            nextFruitTier = RandomTier(),
            dropCount = current.dropCount
        };
    }

    public void SetPlayerId(PlayerId playerId)
    {
        this.playerId = playerId;
    }
}
