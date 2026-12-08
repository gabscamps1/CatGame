using CatGame.Core;
using CatGame.Core.Data;
using CatGame.Core.Interfaces;

namespace CatGame.Features.Settings
{
    public class AudioSettingsModel
    {
        public float MasterVolumePercentage { get; private set; }
        public float MusicVolumePercentage  { get; private set; }
        public float SFXVolumePercentage  { get; private set; }
        public float VoiceVolumePercentage { get; private set; }

        private readonly IAudioService audioService;

        public AudioSettingsModel()
        {
            audioService = ServiceLocator.Get<IAudioService>();
        }

        public void LoadSettings(SettingsData settingsData)
        {
            float masterValue = settingsData.MasterVolume;
            float musicValue = settingsData.MusicVolume;
            float sfxValue = settingsData.SFXVolume;
            float voiceValue = settingsData.VoiceVolume;

            // Aplica as configs.
            SetMasterVolume(masterValue);
            SetMusicVolume(musicValue);
            SetSFXVolume(sfxValue);
            SetVoiceVolume(voiceValue);
        }

        public void SetMasterVolume(float percentage)
        {
            audioService.SetMasterVolume(percentage);
            MasterVolumePercentage = percentage;
        }

        public void SetMusicVolume(float percentage)
        {
            audioService.SetMusicVolume(percentage);
            MusicVolumePercentage = percentage;
        }

        public void SetSFXVolume(float percentage)
        {
            audioService.SetSFXVolume(percentage);
            SFXVolumePercentage = percentage;
        }

        public void SetVoiceVolume(float percentage)
        {
            audioService.SetVoiceVolume(percentage);
            VoiceVolumePercentage = percentage;
        }
    }
}