using System;

namespace CatGame.Features.Settings
{
    public class AudioSettingsPresenter : IDisposable
    {
        private readonly AudioSettingsModel model;
        private readonly AudioSettingsView view;

        public AudioSettingsPresenter(AudioSettingsModel model, AudioSettingsView view)
        {
            this.model = model;
            this.view = view;

            if (view)
            {
                view.SetMasterVolumeView(model.MasterVolumePercentage);
                view.SetMusicVolumeView(model.MusicVolumePercentage);
                view.SetSFXVolumeView(model.SFXVolumePercentage);
                view.SetVoiceVolumeView(model.VoiceVolumePercentage);

                view.OnMasterVolumeChanged += MasterVolumeSlider_OnValueChanged;
                view.OnMusicVolumeChanged += MusicVolumeSlider_OnValueChanged;
                view.OnSFXVolumeChanged += SfxVolumeSlider_OnValueChanged;
                view.OnVoiceVolumeChanged += VoiceVolumeSlider_OnValueChanged;
            }     
        }

        public void Dispose()
        {
            if (view)
            {
                view.OnMasterVolumeChanged -= MasterVolumeSlider_OnValueChanged;
                view.OnMusicVolumeChanged -= MusicVolumeSlider_OnValueChanged;
                view.OnSFXVolumeChanged -= SfxVolumeSlider_OnValueChanged;
                view.OnVoiceVolumeChanged -= VoiceVolumeSlider_OnValueChanged;
            }        
        }

        private void MasterVolumeSlider_OnValueChanged()
        {
            model.SetMasterVolume(view.MasterVolumePercentage);
        }

        private void MusicVolumeSlider_OnValueChanged()
        {
            model.SetMusicVolume(view.MusicVolumePercentage);
        }

        private void SfxVolumeSlider_OnValueChanged()
        {
            model.SetSFXVolume(view.SFXVolumePercentage);
        }

        private void VoiceVolumeSlider_OnValueChanged()
        {
            model.SetVoiceVolume(view.VoiceVolumePercentage);
        }
    }
}
