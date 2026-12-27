using CatGame.Core.Events;
using System.Collections;
using TMPro;
using UnityEngine;

[DefaultExecutionOrder(10)] // O texto precisa ser traduzido antes de ser preparado.
public class DefeatStripesController : MonoBehaviour
{
    [Header("Settings")]
    [SerializeField] private int playerId;
    [SerializeField] private FadeInLoseTape[] stripes;
    [SerializeField] private GameObject defeatTextObject;
    [SerializeField] private float timePulseDefeatText;

    private void Awake()
    {
        EventBus.Subscribe<PlayerDefeatedEvent>(OnPlayerDefeated);
    }

    /// <summary>
    /// Monta o texto de derrota durante o carregamento da cena para não travar na primeira derrota.
    /// </summary>
    private void Start()
    {
        if (defeatTextObject.TryGetComponent(out TMP_Text defeatText))
            defeatText.ForceMeshUpdate();

        defeatTextObject.SetActive(false);
    }

    private void OnDestroy()
    {
        EventBus.Unsubscribe<PlayerDefeatedEvent>(OnPlayerDefeated);
    }

    private void OnPlayerDefeated(PlayerDefeatedEvent e)
    {
        if (playerId != e.PlayerId.Id)
            return;

        ExecuteDefeatAnimation();
    }

    private void ExecuteDefeatAnimation()
    {
        StartCoroutine(DefeatAnimation());
    }

    private IEnumerator DefeatAnimation()
    {
        for (int i = 0; i < stripes.Length; i++)
        {
            stripes[i].PlayEffect();
            yield return new WaitUntil(() => stripes[i].IsFinished);
        }

        defeatTextObject.SetActive(true);

        Vector3 initial = defeatTextObject.transform.localScale;
        Vector3 to = defeatTextObject.transform.localScale * 1.3f;

        // Efeito de pulso.
        LeanTween.scale(defeatTextObject, to, timePulseDefeatText).setOnComplete(
            () =>
            {
                LeanTween.scale(defeatTextObject, initial, timePulseDefeatText);
            });
    }
}
