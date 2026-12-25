using CatGame.Core.Data;
using CatGame.Core.Interfaces;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;
using Logger = CatGame.Core.Logger;

namespace CatGame.Services.AudioManagement
{
    /// <summary>
    /// Toca músicas, efeitos sonoros e vozes, e controla os volumes pelo AudioMixer.
    /// Os efeitos sonoros e as vozes usam uma pool de AudioSources criados pelo próprio serviço.
    /// </summary>
    public class AudioService : MonoBehaviour, IAudioService
    {
        [Header("Mixer")]
        [SerializeField] private AudioMixer audioMixer;
        [SerializeField] private AudioMixerGroup musicMixerGroup;
        [SerializeField] private AudioMixerGroup sfxMixerGroup;
        [SerializeField] private AudioMixerGroup voiceMixerGroup;

        [Header("Pool")]
        [Tooltip("AudioSources criados ao iniciar para evitar criação durante o jogo.")]
        [SerializeField, Min(0)] private int initialAudioSources = 10;

        [Header("Music Settings")]
        [SerializeField, Min(0)] private float musicFadeOutDuration = 1f;

        private const string MASTER_VOLUME_PARAMETER = "MasterVol";
        private const string MUSIC_VOLUME_PARAMETER = "MusicVol";
        private const string SFX_VOLUME_PARAMETER = "SFXVol";
        private const string VOICE_VOLUME_PARAMETER = "VoiceVol";
        private const float MIN_LINEAR_VOLUME = 0.0001f;

        private readonly Queue<AudioSource> audioSourcePool = new();

        private AudioSource musicSource;
        private Coroutine startMusicCoroutine;
        private AudioData pendingMusic;
        private Coroutine fadeOutCoroutine;

        #region Unity

        private void Awake()
        {
            musicSource = CreateAudioSource("MusicSource");
            musicSource.outputAudioMixerGroup = musicMixerGroup;
            musicSource.spatialBlend = 0f;

            for (int i = 0; i < initialAudioSources; i++)
                ReturnToPool(CreateAudioSource("PooledAudioSource"));
        }

        #endregion

        #region Music

        /// <inheritdoc/>
        public void PlayMusic(AudioData data, bool loop)
        {
            if (!IsValid(data))
                return;

            if (startMusicCoroutine != null)
            {
                if (pendingMusic == data)
                    return;

                StopCoroutine(startMusicCoroutine);
            }

            pendingMusic = data;
            startMusicCoroutine = StartCoroutine(StartMusic(data, loop));
        }

        /// <inheritdoc/>
        public void StopMusic()
        {
            if (startMusicCoroutine != null)
            {
                StopCoroutine(startMusicCoroutine);
                startMusicCoroutine = null;
                pendingMusic = null;
            }

            if (fadeOutCoroutine != null)
                return;

            fadeOutCoroutine = StartCoroutine(StopMusicWithFade());
        }

        /// <inheritdoc/>
        public bool IsPlayingThisMusic(AudioData data)
        {
            return data != null && musicSource.isPlaying && musicSource.clip == data.Clip;
        }

        /// <summary>
        /// Espera o StopMusic em andamento, faz o fade out da música atual e toca a nova.
        /// </summary>
        private IEnumerator StartMusic(AudioData data, bool loop)
        {
            while (fadeOutCoroutine != null)
                yield return null;

            yield return FadeOutMusic();

            musicSource.clip = data.Clip;
            musicSource.volume = data.Volume;
            musicSource.loop = loop;
            musicSource.Play();

            startMusicCoroutine = null;
            pendingMusic = null;
        }

        /// <summary>
        /// Faz o fade out da música atual e libera o próximo PlayMusic.
        /// </summary>
        private IEnumerator StopMusicWithFade()
        {
            yield return FadeOutMusic();
            fadeOutCoroutine = null;
        }

        /// <summary>
        /// Abaixa o volume da música até zero e para ela. Não faz nada se nenhuma música estiver tocando.
        /// </summary>
        private IEnumerator FadeOutMusic()
        {
            if (!musicSource.isPlaying)
                yield break;

            float startVolume = musicSource.volume;
            float elapsed = 0f;

            while (elapsed < musicFadeOutDuration)
            {
                // Usa o tempo sem escala para funcionar com o jogo pausado.
                elapsed += Time.unscaledDeltaTime;
                musicSource.volume = Mathf.Lerp(startVolume, 0f, elapsed / musicFadeOutDuration);
                yield return null;
            }

            musicSource.Stop();
            musicSource.clip = null;
            musicSource.loop = false;
        }

        #endregion

        #region SFX and Voice

        /// <inheritdoc/>
        public void PlaySFXClip(AudioData data, bool loop = false)
        {
            PlaySFXClip(data, null, loop);
        }

        /// <inheritdoc/>
        public void PlaySFXClip(AudioData data, Vector3? position, bool loop = false)
        {
            PlayClip(data, position, loop, sfxMixerGroup);
        }

        /// <inheritdoc/>
        public void PlaySFXClip(AudioData data, float volumeScale, float pitchScale)
        {
            PlayClip(data, null, false, sfxMixerGroup, volumeScale, pitchScale);
        }

        /// <inheritdoc/>
        public void PlayVoiceClip(AudioData data, bool loop = false)
        {
            PlayVoiceClip(data, null, loop);
        }

        /// <inheritdoc/>
        public void PlayVoiceClip(AudioData data, Vector3? position, bool loop = false)
        {
            PlayClip(data, position, loop, voiceMixerGroup);
        }

        /// <summary>
        /// Toca o áudio em um AudioSource da pool e devolve ele quando o clipe termina.
        /// </summary>
        private void PlayClip(AudioData data, Vector3? position, bool loop, AudioMixerGroup mixerGroup, float volumeScale = 1f, float pitchScale = 1f)
        {
            if (!IsValid(data))
                return;

            AudioSource audioSource = GetFromPool();

            audioSource.outputAudioMixerGroup = mixerGroup;
            audioSource.clip = data.Clip;
            audioSource.volume = data.Volume * volumeScale;
            audioSource.pitch = Random.Range(data.PitchMin, data.PitchMax) * pitchScale;
            audioSource.spatialBlend = position.HasValue ? 1f : 0f;
            audioSource.minDistance = data.MinDistance;
            audioSource.maxDistance = data.MaxDistance;
            audioSource.rolloffMode = data.RolloffMode;
            audioSource.transform.position = position ?? transform.position;
            audioSource.loop = loop;
            audioSource.Play();

            // O pitch muda a duração real do clipe.
            float duration = data.Clip.length / Mathf.Max(Mathf.Abs(audioSource.pitch), 0.01f);
            StartCoroutine(ReturnToPoolAfter(audioSource, duration));
        }

        #endregion

        #region Pool

        /// <summary>
        /// Retira um AudioSource da pool, ou cria um novo se estiver vazia.
        /// </summary>
        private AudioSource GetFromPool()
        {
            AudioSource audioSource = audioSourcePool.Count > 0 ? audioSourcePool.Dequeue() : CreateAudioSource("PooledAudioSource");
            audioSource.gameObject.SetActive(true);
            return audioSource;
        }

        /// <summary>
        /// Desativa o AudioSource e guarda na pool para ser reutilizado.
        /// </summary>
        private void ReturnToPool(AudioSource audioSource)
        {
            audioSource.Stop();
            audioSource.clip = null;
            audioSource.gameObject.SetActive(false);
            audioSourcePool.Enqueue(audioSource);
        }

        /// <summary>
        /// Devolve o AudioSource para a pool depois do tempo informado.
        /// </summary>
        private IEnumerator ReturnToPoolAfter(AudioSource audioSource, float delay)
        {
            yield return new WaitForSecondsRealtime(delay);
            ReturnToPool(audioSource);
        }

        /// <summary>
        /// Cria um AudioSource filho do serviço.
        /// </summary>
        private AudioSource CreateAudioSource(string objectName)
        {
            GameObject audioObject = new(objectName);
            audioObject.transform.SetParent(transform, false);

            AudioSource audioSource = audioObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            return audioSource;
        }

        #endregion

        #region Volume

        /// <inheritdoc/>
        public void SetMasterVolume(float value) => SetVolume(MASTER_VOLUME_PARAMETER, value);

        /// <inheritdoc/>
        public void SetMusicVolume(float value) => SetVolume(MUSIC_VOLUME_PARAMETER, value);

        /// <inheritdoc/>
        public void SetSFXVolume(float value) => SetVolume(SFX_VOLUME_PARAMETER, value);

        /// <inheritdoc/>
        public void SetVoiceVolume(float value) => SetVolume(VOICE_VOLUME_PARAMETER, value);

        /// <inheritdoc/>
        public float GetMasterVolume() => GetVolume(MASTER_VOLUME_PARAMETER);

        /// <inheritdoc/>
        public float GetMusicVolume() => GetVolume(MUSIC_VOLUME_PARAMETER);

        /// <inheritdoc/>
        public float GetSFXVolume() => GetVolume(SFX_VOLUME_PARAMETER);

        /// <inheritdoc/>
        public float GetVoiceVolume() => GetVolume(VOICE_VOLUME_PARAMETER);

        /// <summary>
        /// Converte o volume de 0 a 1 para decibéis e aplica no parâmetro exposto do AudioMixer.
        /// </summary>
        private void SetVolume(string parameter, float value)
        {
            float linear = Mathf.Clamp(value, MIN_LINEAR_VOLUME, 1f);
            audioMixer.SetFloat(parameter, Mathf.Log10(linear) * 20f);
        }

        /// <summary>
        /// Lê o parâmetro exposto do AudioMixer em decibéis e converte para 0 a 1.
        /// </summary>
        private float GetVolume(string parameter)
        {
            if (!audioMixer.GetFloat(parameter, out float decibels))
                return 1f;

            return Mathf.Clamp01(Mathf.Pow(10f, decibels / 20f));
        }

        #endregion

        #region Validation

        /// <summary>
        /// Retorna se o AudioData tem um clipe para tocar, avisando quando não tem.
        /// </summary>
        private bool IsValid(AudioData data)
        {
            if (data == null)
            {
                Logger.LogWarning($"[{nameof(AudioService)}] AudioData não configurado");
                return false;
            }

            if (data.Clip == null)
            {
                Logger.LogWarning($"[{nameof(AudioService)}] O AudioData {data.name} não tem AudioClip");
                return false;
            }

            return true;
        }

        #endregion
    }
}
