using CatGame.Capabilities.UISystem;
using System;
using UnityEngine;

namespace CatGame.Features.Settings
{
    public class AudioSettingsView : MonoBehaviour
    {
        public float MasterVolumePercentage => masterVolumeSlider.Value / masterVolumeSlider.MaxValue;
        public float MusicVolumePercentage => musicVolumeSlider.Value / musicVolumeSlider.MaxValue;
        public float SFXVolumePercentage => sfxVolumeSlider.Value / sfxVolumeSlider.MaxValue;
        public float VoiceVolumePercentage => voiceVolumeSlider.Value / voiceVolumeSlider.MaxValue;

        [SerializeField] private SliderElement masterVolumeSlider;
        [SerializeField] private SliderElement musicVolumeSlider;
        [SerializeField] private SliderElement sfxVolumeSlider;
        [SerializeField] private SliderElement voiceVolumeSlider;

        public event Action OnMasterVolumeChanged;
        public event Action OnMusicVolumeChanged;
        public event Action OnSFXVolumeChanged;
        public event Action OnVoiceVolumeChanged;

        private void Start()
        {
            masterVolumeSlider.OnValueChanged += MasterVolumeSlider_OnValueChanged;
            musicVolumeSlider.OnValueChanged += MusicVolumeSlider_OnValueChanged;
            sfxVolumeSlider.OnValueChanged += SfxVolumeSlider_OnValueChanged;
            voiceVolumeSlider.OnValueChanged += VoiceVolumeSlider_OnValueChanged;
        }

        private void OnDestroy()
        {
            masterVolumeSlider.OnValueChanged -= MasterVolumeSlider_OnValueChanged;
            musicVolumeSlider.OnValueChanged -= MusicVolumeSlider_OnValueChanged;
            sfxVolumeSlider.OnValueChanged -= SfxVolumeSlider_OnValueChanged;
            voiceVolumeSlider.OnValueChanged -= VoiceVolumeSlider_OnValueChanged;
        }

        #region Events
      
        private void MasterVolumeSlider_OnValueChanged(object sender, SliderElement.ValueChangedEvent e)
        {
            OnMasterVolumeChanged?.Invoke();
        }

        private void MusicVolumeSlider_OnValueChanged(object sender, SliderElement.ValueChangedEvent e)
        {
            OnMusicVolumeChanged?.Invoke();
        }

        private void SfxVolumeSlider_OnValueChanged(object sender, SliderElement.ValueChangedEvent e)
        {
            OnSFXVolumeChanged?.Invoke();
        }

        private void VoiceVolumeSlider_OnValueChanged(object sender, SliderElement.ValueChangedEvent e)
        {
            OnVoiceVolumeChanged?.Invoke();
        }

        #endregion

        #region UpdateView

        /// <summary>
        /// Atualiza a view com o valor.
        /// </summary>
        public void SetMasterVolumeView(float percentage)
        {
            float value = percentage * masterVolumeSlider.MaxValue;
            masterVolumeSlider.SetValue(value);
        }

        /// <summary>
        /// Atualiza a view com o valor.
        /// </summary>
        public void SetMusicVolumeView(float percentage)
        {
            float value = percentage * musicVolumeSlider.MaxValue;
            musicVolumeSlider.SetValue(value);
        }

        /// <summary>
        /// Atualiza a view com o valor.
        /// </summary>
        public void SetSFXVolumeView(float percentage)
        {
            float value = percentage * sfxVolumeSlider.MaxValue;
            sfxVolumeSlider.SetValue(value);
        }

        /// <summary>
        /// Atualiza a view com o valor.
        /// </summary>
        public void SetVoiceVolumeView(float percentage)
        {
            float value = percentage * voiceVolumeSlider.MaxValue;
            voiceVolumeSlider.SetValue(value);
        }

        #endregion
    }
}
