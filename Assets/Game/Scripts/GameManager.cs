using CatGame.Core;
using CatGame.Core.Data;
using CatGame.Core.Interfaces;
using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class GameManager : NetworkBehaviour
{
    public static GameManager Instance { get; private set; }

    [SerializeField] private Image _gameOverPanel;
    [SerializeField] private float _fadeTime = 2f;

    public GameObject ScoreWhenCombined;

    public float TimeTillGameOver = 1.5f;

    // Player
    public List<PlayerId> PlayerLost { get; private set; } = new();
    public event Action<PlayerId> OnPlayerLost;
    private readonly NetworkList<PlayerId> playerLost = new();

    // Game State Settings
    public enum GameState : byte { NotInit, Playing, Ending, GameOver }
    private readonly NetworkVariable<GameState> serverGameState = new(GameState.NotInit);
    private GameState localGameState = GameState.NotInit;
    public event Action<GameState> OnGameStateChanged;

    [Header("Fim da partida")]
    [SerializeField, Min(0.1f)] private float settleTime = 0.5f; // Tempo que as frutas precisam ficar paradas.
    [SerializeField, Min(0.01f)] private float settleSpeed = 0.2f; // Abaixo dessa velocidade a fruta conta como parada.
    [SerializeField, Min(1f)] private float maxEndingTime = 5f; // Espera máxima antes do GameOver.


    private IPlayerRegistry playerRegistry;
    private IMatchSettingsService matchSettingsService;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else if (Instance != this)
        {
            CatGame.Core.Logger.LogWarning("[GameManager] Objeto duplicado.");
            Destroy(this);
            return;
        }
    }

    private void Start()
    {
        playerRegistry = ServiceLocator.Get<IPlayerRegistry>();
        matchSettingsService = ServiceLocator.Get<IMatchSettingsService>();
    }

    private void OnEnable()
    {
        //SceneManager.sceneLoaded += FadeGame;
    }

    private void OnDisable()
    {
        //SceneManager.sceneLoaded -= FadeGame;
    }

    public override void OnNetworkSpawn()
    {
        serverGameState.OnValueChanged += GameManager_OnGameStateChanged;
        playerLost.OnListChanged += PlayerLostList_OnListChanged;

        // Inicializa o estado local.
        GameManager_OnGameStateChanged(GameState.NotInit, serverGameState.Value);
    }

    public override void OnNetworkDespawn()
    {
        serverGameState.OnValueChanged -= GameManager_OnGameStateChanged;
        playerLost.OnListChanged -= PlayerLostList_OnListChanged;
    }

    #region Player

    private void PlayerLostList_OnListChanged(NetworkListEvent<PlayerId> changeEvent)
    {
        PlayerLost.Add(changeEvent.Value);           
        OnPlayerLost?.Invoke(changeEvent.Value);
    }

    public bool IsPlayerGameOver(PlayerId player)
    {
        return PlayerLost.Contains(player);
    }

    #endregion

    #region Game State

    private void GameManager_OnGameStateChanged(GameState previous, GameState current)
    {
        localGameState = current;
        OnGameStateChanged?.Invoke(current);
    }

    public void SetGameState(GameState gameState)
    {
        if (!IsSpawned || !NetworkManager.IsServer || serverGameState.Value == gameState) return;
        serverGameState.Value = gameState;
    }

    public GameState GetGameState()
    {
        return localGameState;
    }

    #endregion

    #region Game

    public void StartGame()
    {
        if (!IsSpawned || !NetworkManager.IsServer || serverGameState.Value == GameState.Playing) return;
        serverGameState.Value = GameState.Playing;
    }

    public void PlayerGameOver(PlayerId player)
    {
        if (!IsSpawned || !IsServer || playerLost.Contains(player) || player == PlayerId.None) return;

        // Com a partida encerrada ninguém perde mais, nem quem sair do jogo.
        if (serverGameState.Value == GameState.Ending || serverGameState.Value == GameState.GameOver)
            return;

        playerLost.Add(player);

        // Confere se o jogo acabou.
        int playerLostCount = 0;
        foreach (PlayerInfo playerInfo in playerRegistry.Players)
        {
            if (playerLost.Contains(playerInfo.PlayerId))
                playerLostCount++;
        }

        if (playerRegistry.Players.Count > 0 && playerLostCount >= playerRegistry.Players.Count - 1)    
            EndMatch();
        else if (matchSettingsService.Current.GameOverWithBots && !HasHumanPlaying())
            EndMatch();
    }

    /// <summary>
    /// Confere se algum jogador humano ainda não perdeu.
    /// </summary>
    private bool HasHumanPlaying()
    {
        foreach (PlayerInfo playerInfo in playerRegistry.Players)
        {
            if (!playerInfo.IsAI && !playerLost.Contains(playerInfo.PlayerId))
                return true;
        }

        return false;
    }

    /// <summary>
    /// Encerra a partida. Espera as últimas frutas pararem antes do GameOver.
    /// </summary>
    public void EndMatch()
    {
        if (!IsSpawned || !IsServer)
            return;

        // Antes de começar não há frutas para esperar.
        if (serverGameState.Value == GameState.NotInit)
        {
            GameOver();
            return;
        }

        if (serverGameState.Value != GameState.Playing)
            return;

        serverGameState.Value = GameState.Ending;
        StartCoroutine(WaitFruitsToSettle());
    }

    private IEnumerator WaitFruitsToSettle()
    {
        float elapsed = 0f;
        float settledElapsed = 0f;

        while (elapsed < maxEndingTime && settledElapsed < settleTime)
        {
            yield return null;

            elapsed += Time.deltaTime;
            settledElapsed = AreFruitsSettled() ? settledElapsed + Time.deltaTime : 0f;
        }

        GameOver();
    }

    private bool AreFruitsSettled()
    {
        float maxSpeed = settleSpeed * settleSpeed;

        foreach (FruitWorld fruit in FruitWorld.Active)
        {
            if (!fruit.IsSpawned)
                continue;

            if (fruit.IsFalling || fruit.IsMerging || fruit.Velocity.sqrMagnitude > maxSpeed)
                return false;
        }

        return true;
    }

    private void GameOver()
    {
        if (!IsSpawned || !NetworkManager.IsServer || serverGameState.Value == GameState.GameOver) return;        
        serverGameState.Value = GameState.GameOver;
    }

    #endregion


    public void ShowScore(Vector3 position, int score)
    {
        Debug.Log(position + " " + score);

        GameObject scoreText = Instantiate(
            ScoreWhenCombined,
            position,
            Quaternion.identity
        );

        TextMeshPro text = scoreText.GetComponent<TextMeshPro>();
        text.text = score.ToString();
    }

    private IEnumerator ResetGame()
    {
        if (_gameOverPanel)
            yield break;

        _gameOverPanel.gameObject.SetActive(true);

        Color startColor = _gameOverPanel.color;
        startColor.a = 0f;
        _gameOverPanel.color = startColor;

        float elapsedTime = 0f;
        while(elapsedTime < _fadeTime)
        {
            elapsedTime += Time.deltaTime;

            float newAlpha = Mathf.Lerp(0f, 1f, (elapsedTime / _fadeTime));
            startColor.a = newAlpha;
            _gameOverPanel.color = startColor;

            yield return null;
        }

        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    private void FadeGame(Scene scene, LoadSceneMode mode)
    {
        StartCoroutine(FadeGameIn());
    }

    private IEnumerator FadeGameIn()
    {
        _gameOverPanel.gameObject.SetActive(true);
        Color startColor = _gameOverPanel.color;
        startColor.a = 1f;
        _gameOverPanel.color = startColor;

        float elapsedTime = 0f;
        while(elapsedTime < _fadeTime)
        {
            elapsedTime += Time.deltaTime;

            float newAlpha = Mathf.Lerp(1f, 0f, (elapsedTime / _fadeTime));
            startColor.a = newAlpha;
            _gameOverPanel.color = startColor;

            yield return null;
        }

        _gameOverPanel.gameObject.SetActive(false);
    }


   
}
