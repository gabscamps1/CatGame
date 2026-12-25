using CatGame.Core.Data;
using UnityEngine;

namespace CatGame.Core.Interfaces
{
    public interface IAudioService
    {
        /// <summary>
        /// Toca um efeito sonoro em 2D.
        /// </summary>
        public void PlaySFXClip(AudioData data, bool loop = false);

        /// <summary>
        /// Toca um efeito sonoro em 3D na posição informada, ou em 2D quando a posição é null.
        /// </summary>
        public void PlaySFXClip(AudioData data, Vector3? position, bool loop = false);

        /// <summary>
        /// Toca um efeito sonoro em 2D, multiplicando o volume e o pitch configurados nele.
        /// </summary>
        public void PlaySFXClip(AudioData data, float volumeScale, float pitchScale);

        /// <summary>
        /// Toca uma voz em 2D.
        /// </summary>
        public void PlayVoiceClip(AudioData data, bool loop = false);

        /// <summary>
        /// Toca uma voz em 3D na posição informada, ou em 2D quando a posição é null.
        /// </summary>
        public void PlayVoiceClip(AudioData data, Vector3? position, bool loop = false);

        /// <summary>
        /// Troca a música atual, esperando a anterior terminar o fade out.
        /// </summary>
        public void PlayMusic(AudioData data, bool loop);

        /// <summary>
        /// Para a música atual com fade out.
        /// </summary>
        public void StopMusic();

        /// <summary>
        /// Retorna se a música informada está tocando.
        /// </summary>
        public bool IsPlayingThisMusic(AudioData data);

        /// <summary>
        /// Define o volume geral, de 0 a 1.
        /// </summary>
        public void SetMasterVolume(float value);

        /// <summary>
        /// Define o volume das músicas, de 0 a 1.
        /// </summary>
        public void SetMusicVolume(float value);

        /// <summary>
        /// Define o volume dos efeitos sonoros, de 0 a 1.
        /// </summary>
        public void SetSFXVolume(float value);

        /// <summary>
        /// Define o volume das vozes, de 0 a 1.
        /// </summary>
        public void SetVoiceVolume(float value);

        /// <summary>
        /// Retorna o volume geral, de 0 a 1.
        /// </summary>
        public float GetMasterVolume();

        /// <summary>
        /// Retorna o volume das músicas, de 0 a 1.
        /// </summary>
        public float GetMusicVolume();

        /// <summary>
        /// Retorna o volume dos efeitos sonoros, de 0 a 1.
        /// </summary>
        public float GetSFXVolume();

        /// <summary>
        /// Retorna o volume das vozes, de 0 a 1.
        /// </summary>
        public float GetVoiceVolume();
    }
}
