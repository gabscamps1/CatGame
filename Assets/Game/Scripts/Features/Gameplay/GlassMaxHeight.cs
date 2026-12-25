using System.Collections.Generic;
using CatGame.Core;
using CatGame.Core.Data;
using CatGame.Core.Interfaces;
using Unity.Netcode;
using UnityEngine;

namespace CatGame.Features.Gameplay
{
    /// <summary>
    /// Zona de derrota do pote. Enquanto houver ao menos uma fruta parada nela, um único timer do pote avança.
    /// </summary>
    public class GlassMaxHeight : MonoBehaviour
    {
        // Folga para o merge não zerar o timer. Não alterar.
        private const float emptyGraceTime = 0.25f;

        [Header("Settings")]
        [SerializeField, Min(1)] private float timeToLose;
        [SerializeField] private int damage = 1;

        private readonly HashSet<FruitWorld> fruitsInZone = new();
        private readonly List<FruitWorld> invalidFruits = new();

        private Collider2D zoneCollider;
        private GlassArea glassArea;
        private float dangerTimer;
        private float emptyTimer;
        private bool isCounting;

        public float TimeToLose => timeToLose;

        /// <summary>
        /// Fração do tempo para perder já passada (0 a 1).
        /// </summary>
        public float DangerProgress => Mathf.Clamp01(dangerTimer / timeToLose);

        /// <summary>
        /// Base da zona de derrota. Uma fruta cuja borda de cima passa daqui está na zona.
        /// </summary>
        public float DangerLineY => ZoneCollider.bounds.min.y;

        private Collider2D ZoneCollider
        {
            get
            {
                // Checagem explícita, porque o ??= ignora a checagem de objeto destruído da Unity.
                if (zoneCollider == null)
                    zoneCollider = GetComponent<Collider2D>();

                return zoneCollider;
            }
        }

        #region Unity

        private void Awake()
        {
            glassArea = GetComponentInParent<GlassArea>();

            if (glassArea == null)
                CatGame.Core.Logger.LogError($"[GlassMaxHeight] {name} não está dentro de um GlassArea.");
        }

        private void OnEnable()
        {
            // Somente o server precisa conferir.
            if (!NetworkManager.Singleton.IsServer)
                enabled = false;
        }

        private void Update()
        {
            // Ignora se não estiver na partida.
            if (GameManager.Instance.GetGameState() != GameManager.GameState.Playing)
            {
                ResetDanger();
                return;
            }

            RemoveInvalidFruits();

            if (TryGetCountingFruit(out FruitWorld countingFruit))
            {
                if (!isCounting)
                    StartCounting(countingFruit);

                emptyTimer = 0f;
                dangerTimer += Time.deltaTime;
            }
            else
            {
                if (isCounting)
                    PauseCounting();

                emptyTimer += Time.deltaTime;

                if (emptyTimer >= emptyGraceTime)
                    ResetDanger();
            }

            if (dangerTimer >= timeToLose)
                ApplyDamage();
        }

        private void OnTriggerEnter2D(Collider2D collision)
        {
            if (collision.TryGetComponent(out FruitWorld fruitWorld))
                fruitsInZone.Add(fruitWorld);
        }

        private void OnTriggerExit2D(Collider2D collision)
        {
            if (collision.TryGetComponent(out FruitWorld fruitWorld))
                fruitsInZone.Remove(fruitWorld);
        }

        #endregion

        #region Public Methods

        /// <summary>
        /// A fruta está na zona e conta para o timer.
        /// </summary>
        public bool IsCounting(FruitWorld fruitWorld)
        {
            return fruitsInZone.Contains(fruitWorld) && CanCount(fruitWorld);
        }

        #endregion

        #region Private Methods

        private static bool CanCount(FruitWorld fruitWorld)
        {
            // A fruta que ainda está caindo só conta depois de pousar.
            return !fruitWorld.IsMerging && !fruitWorld.IsFalling;
        }

        /// <summary>
        /// Encontra uma fruta que faz o timer avançar.
        /// </summary>
        private bool TryGetCountingFruit(out FruitWorld countingFruit)
        {
            foreach (FruitWorld fruitWorld in fruitsInZone)
            {
                if (!CanCount(fruitWorld))
                    continue;

                countingFruit = fruitWorld;
                return true;
            }

            countingFruit = null;
            return false;
        }

        /// <summary>
        /// Avisa que o timer começou ou voltou a avançar por causa da fruta informada.
        /// </summary>
        private void StartCounting(FruitWorld fruitWorld)
        {
            isCounting = true;

            if (TryGetOwner(out IPlayerActor actor) && actor.Danger != null)
                actor.Danger.ServerCount(dangerTimer, fruitWorld.Position.x >= ZoneCollider.bounds.center.x);
        }

        /// <summary>
        /// Avisa que o timer parou, mas ainda pode continuar de onde estava.
        /// </summary>
        private void PauseCounting()
        {
            isCounting = false;

            if (TryGetOwner(out IPlayerActor actor) && actor.Danger != null)
                actor.Danger.ServerPause(dangerTimer);
        }

        /// <summary>
        /// Zera o timer e avisa que o dono do pote está seguro.
        /// </summary>
        private void ResetDanger()
        {
            // Evita avisar a cada frame com o pote já seguro.
            if (!isCounting && dangerTimer <= 0f)
                return;

            isCounting = false;
            dangerTimer = 0f;

            if (TryGetOwner(out IPlayerActor actor) && actor.Danger != null)
                actor.Danger.ServerClear();
        }

        /// <summary>
        /// Encontra o dono do pote.
        /// </summary>
        private bool TryGetOwner(out IPlayerActor actor)
        {
            actor = null;

            return glassArea != null
                && ServiceLocator.Get<IPlayerRegistry>().TryGetActor(new PlayerId(glassArea.PlayerIndex), out actor);
        }

        private void RemoveInvalidFruits()
        {
            // Fruta despawnada nem sempre dispara o OnTriggerExit2D.
            foreach (FruitWorld fruitWorld in fruitsInZone)
            {
                if (fruitWorld == null || !fruitWorld.IsSpawned)
                    invalidFruits.Add(fruitWorld);
            }

            foreach (FruitWorld fruitWorld in invalidFruits)
                fruitsInZone.Remove(fruitWorld);

            invalidFruits.Clear();
        }

        /// <summary>
        /// Encerra a volta do timer e tira vida do dono do pote.
        /// </summary>
        private void ApplyDamage()
        {
            dangerTimer = 0f;
            isCounting = false;

            if (glassArea == null)
                return;

            // Pega o dono do pote.
            if (!TryGetOwner(out IPlayerActor actor))
            {
                CatGame.Core.Logger.LogError("IPlayerActor não foi encontrado");
                return;
            }

            if (actor.Danger != null)
                actor.Danger.ServerCompleteLap();

            if (actor.Damageable == null)
                return;

            // Causa dano no jogador quando enche o pote.
            actor.Damageable.TakeDamage(damage);
        }

        #endregion
    }

}