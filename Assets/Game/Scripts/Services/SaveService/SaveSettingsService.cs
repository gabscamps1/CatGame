using System.IO;
using UnityEngine;
using CatGame.Core.Interfaces;
using CatGame.Core.Data;

namespace CatGame.Services.Settings
{
    public class SaveSettingsService : ISaveSettingsService
    {
        private const string SAVE_FILE = "/configs_state.json";
        private readonly string savePath;

        private SettingsData SettingsDataPattern => new()
        {
            // Video.
            WindowMode = (int)FullScreenMode.ExclusiveFullScreen,
            Vsync = 0,

            // Geral.
            Language = Application.systemLanguage.ToString(),

            // Audio.
            MasterVolume = 0.8f,
            MusicVolume = 0.7f,
            SFXVolume = 1,
            VoiceVolume = 1,
        };

        public SaveSettingsService()
        {
            savePath = Application.persistentDataPath;
        }

        /// <summary>
        /// Salva as configurações.
        /// </summary>
        public void Save(SettingsData data)
        {
            string savePath = this.savePath;

            try
            {
                // Se não houver um diretório para o save, cria um.
                if (!Directory.Exists(savePath))
                {
                    Directory.CreateDirectory(savePath);
                }

                string jsonConfigsData = JsonUtility.ToJson(data);
                File.WriteAllText(savePath + SAVE_FILE, jsonConfigsData);
            }
            catch (System.Exception e)
            {
                Core.Logger.LogError($"[{nameof(SaveSettingsService)}] Não foi possível salvar as configurações. {e.Message}");
            }
        }

        /// <summary>
        /// Carrega o save das configurações do jogo.
        /// </summary>
        public SettingsData Load()
        {
            if (File.Exists(savePath + SAVE_FILE))
            {
                try
                {
                    string configsData = File.ReadAllText(savePath + SAVE_FILE);
                    SettingsData saveConfigsInfos = JsonUtility.FromJson<SettingsData>(configsData);

                    return saveConfigsInfos ?? SettingsDataPattern;
                }
                catch
                {
                    return SettingsDataPattern;
                }        
            }
            else
            {
                return SettingsDataPattern;
            }
        }

        public bool HasSave()
        {
            return Directory.Exists(savePath) && File.Exists(savePath + SAVE_FILE);
        }
    }
}
