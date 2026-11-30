using CatGame.Core;
using CatGame.Core.Events;
using CatGame.Core.Interfaces;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using CatGame.Core.Data;
using System;

public class VictoryUI : MonoBehaviour
{
    [Serializable]
    public class PlayerUI
    {
        public GameObject root;
        public Image playerImage;
        public TextMeshProUGUI playerText;
    }

    [SerializeField] private GameObject victoryRoot;
    [SerializeField] private RawImage stripesImage;

    [Header("Players Settings")]
    [SerializeField] private PlayerUI[] playerUI;
    [SerializeField] private TextMeshProUGUI playerScoreTMP;

    [Header("Localization")]
    [SerializeField] private string victoryID;
    [SerializeField] private string scoreID;

    [Header("Colors")]
    [SerializeField] private Color colorP1 = new Color(255f, 0f, 0f);
    [SerializeField] private Color colorP2 = new Color(255f, 0f, 0f);
    [SerializeField] private Color colorP3 = new Color(255f, 0f, 0f);
    [SerializeField] private Color colorP4 = new Color(255f, 0f, 0f);

    [Header("Sounds")]
    [SerializeField] private AudioData victoryMusic;

    private IAudioService audioService;

    private void Awake()
    {
        EventBus.Subscribe<PlayerWonEvent>(UpdateUI); 
    }

    
    private void Start()
    {
        audioService = ServiceLocator.Get<IAudioService>();
    }

    private void OnDestroy()
    {
        EventBus.Unsubscribe<PlayerWonEvent>(UpdateUI); 
    }

    private void UpdateUI(PlayerWonEvent e)
    {
        // Sem jogadores não há vencedor para mostrar.
        if (e.Players == null || e.Players.Length == 0)
            return;

        for (int i = 0; i < playerUI.Length; i++)
        {
            // Esconde os espaços que sobram quando há menos jogadores que espaços na UI.
            bool hasPlayer = i < e.Players.Length;

            if (i != 0)
                playerUI[i].root.SetActive(hasPlayer);

            if (!hasPlayer)
                continue;

            playerUI[i].playerImage.sprite = e.Players[i].PlayerSprite;

            // O texto do player vencedor é alterado depois.
            if (i != 0)
                playerUI[i].playerText.text = $"P{e.Players[i].PlayerId.Id + 1}";
        }

        PlayerWonEvent.PlayerEntry mvp = e.Players[0];
        int mvpId = mvp.PlayerId.Id;

        // Obtém a cor correspondente ao ID do jogador
        Color playerColor = mvpId switch
        {
            0 => colorP1,
            1 => colorP2,
            2 => colorP3,
            3 => colorP4,
            _ => Color.white
        };

        ILocalizationService localizationService = ServiceLocator.Get<ILocalizationService>();
        string victoryText = localizationService.GetTextByID(victoryID);
        string scoreText = localizationService.GetTextByID(scoreID);

        // Atualiza os elementos da interface
        TextMeshProUGUI mvpText = playerUI[0].playerText;
        mvpText.text = $"P{mvp.PlayerId.Id + 1} {victoryText}";
        mvpText.color = playerColor;

        playerScoreTMP.text = $"{mvp.PlayerScore} {scoreText}";

        stripesImage.color = playerColor;

        audioService.PlayMusic(victoryMusic, false);
        victoryRoot.SetActive(true);
    }
}