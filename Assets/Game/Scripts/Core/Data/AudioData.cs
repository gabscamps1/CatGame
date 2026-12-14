using UnityEngine;

namespace CatGame.Core.Data
{
    /// <summary>
    /// Clipe de áudio com as configurações usadas ao tocar ele.
    /// </summary>
    [CreateAssetMenu(menuName = "Sound/Audio Asset", fileName = "New Audio Asset")]
    public class AudioData : ScriptableObject
    {
        [Header("Clip")]
        [SerializeField] private AudioClip clip;
        [SerializeField, Range(0, 1)] private float volume = 1f;
        [SerializeField, Min(0)] private float pitchMin = 1f;
        [SerializeField, Min(0)] private float pitchMax = 1f;

        [Header("3D Settings")]
        [Tooltip("Distância até onde o som toca com volume cheio. Usado só quando o som toca com posição.")]
        [SerializeField, Min(0)] private float minDistance = 1f;

        [Tooltip("Distância em que o som para de diminuir. Usado só quando o som toca com posição.")]
        [SerializeField, Min(0)] private float maxDistance = 20f;

        [Tooltip("Curva de queda do volume entre a distância mínima e a máxima. Usado só quando o som toca com posição.")]
        [SerializeField] private AudioRolloffMode rolloffMode = AudioRolloffMode.Linear;

        public AudioClip Clip => clip;
        public float Volume => volume;
        public float PitchMin => pitchMin;
        public float PitchMax => pitchMax;
        public float MinDistance => minDistance;
        public float MaxDistance => maxDistance;
        public AudioRolloffMode RolloffMode => rolloffMode;
    }
}
