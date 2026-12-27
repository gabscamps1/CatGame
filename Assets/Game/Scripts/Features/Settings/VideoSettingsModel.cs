using CatGame.Core.Data;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CatGame.Features.Settings
{
    public class VideoSettingsModel
    {
        // Resolution.
        public Resolution[] Resolutions { get; private set; }
        public int NativeResolutionIndex { get; private set; } // Index do array que representa a resolução nativa do monitor.
        public int SelectedResolutionIndex { get; private set; } // Index do array que representa a resolução selecionada.
        public Resolution SelectedResolution => Resolutions[SelectedResolutionIndex];

        // WindowMode.
        public FullScreenMode[] WindowModes => windowModes;
        public FullScreenMode CurrentWindowMode { get; private set; }
        public int CurrentWindowModeIndex { get; private set; }

        public event Action OnWindowModeSynced;

        // VSync.
        private const int maxFrameRateWithoutVSync = 240;
        public bool IsVSyncOn { get; private set; }
        public int VSyncValue { get; private set; }

        // Mesma ordem das opções do dropdown de modo de janela. O Exclusive FullScreen só existe no Windows.
        private static readonly FullScreenMode[] windowModes =
        {
#if UNITY_STANDALONE_WIN // Linux e Mac não tem suporte a ExclusiveFullScreen.
            FullScreenMode.ExclusiveFullScreen,
#endif
            FullScreenMode.FullScreenWindow,
            FullScreenMode.Windowed
        };

        public VideoSettingsModel()
        {
            GetResolutions();
            UpdateNativeResolutionIndex();
            SelectedResolutionIndex = NativeResolutionIndex;
        }

        public void LoadSettings(SettingsData settingsData)
        {
            // Quando não há save, a resolução começa na nativa, porque o ResolutionWidth e o ResolutionHeight não existem inicialmente no save.
            int savedResolutionIndex = GetResolutionIndex(settingsData.ResolutionWidth, settingsData.ResolutionHeight);
            SelectedResolutionIndex = savedResolutionIndex >= 0 ? savedResolutionIndex : NativeResolutionIndex; 

            int savedWindowModeIndex = Array.IndexOf(windowModes, (FullScreenMode)settingsData.WindowMode);

            // Aplica as configs. SetWindowMode já aplica a resolução quando o modo permite.
            SetWindowMode(Mathf.Max(0, savedWindowModeIndex));
            SetVSync(settingsData.Vsync == 1);
        }

        #region Resolution

        private void GetResolutions()
        {
            // Pega todas as resoluções suportadas.
            Resolution[] allResolutions = Screen.resolutions;

            // Salva cada resolução com a maior taxa de atualização suportada.
            Dictionary<string, Resolution> bestResolutions = new();
            foreach (var resolution in allResolutions)
            {
                string key = resolution.width + "x" + resolution.height;

                if (!bestResolutions.ContainsKey(key) || bestResolutions[key].refreshRateRatio.value < resolution.refreshRateRatio.value)
                {
                    bestResolutions[key] = resolution; // Atualiza para a resolução com maior taxa de atualização.
                }
            }

            // Posiciona as resoluções da menor para a maior.
            Resolutions = bestResolutions.Values
                .OrderBy(x => x.width)
                .ThenBy(x => x.height)
                .ToArray();

            if (Resolutions.Length == 0)
                Resolutions = new[] { Screen.currentResolution };
        }

        private int GetResolutionIndex(int width, int height)
        {
            return Array.FindIndex(Resolutions, r => r.width == width && r.height == height);
        }

        private void UpdateNativeResolutionIndex()
        {
            int nativeIndex = GetResolutionIndex(Screen.mainWindowDisplayInfo.width, Screen.mainWindowDisplayInfo.height);
            NativeResolutionIndex = nativeIndex >= 0 ? nativeIndex : Resolutions.Length - 1;
        }

        public void SetResolution(int index)
        {
            // Em Fullscreen Window a resolução é sempre a nativa do monitor.
            if (CurrentWindowMode == FullScreenMode.FullScreenWindow)
                return;

            if (index < 0 || index >= Resolutions.Length)
                return;

            Resolution resolution = Resolutions[index];

            Screen.SetResolution(resolution.width, resolution.height, CurrentWindowMode, resolution.refreshRateRatio);
            SelectedResolutionIndex = index;
        }

        #endregion

        #region WindowMode

        public void SetWindowMode(int index)
        {
            if (index < 0 || index >= windowModes.Length)
                return;

            CurrentWindowMode = windowModes[index];
            CurrentWindowModeIndex = index;

            if (CurrentWindowMode == FullScreenMode.FullScreenWindow)
            {
                // Usa a resolução nativa do monitor.
                Screen.SetResolution(Screen.mainWindowDisplayInfo.width, Screen.mainWindowDisplayInfo.height, CurrentWindowMode, Screen.currentResolution.refreshRateRatio);

                UpdateNativeResolutionIndex();
            }
            else
            {
                SetResolution(SelectedResolutionIndex);
            }
        }

        /// <summary>
        /// Atualiza o modo de janela do model para o modo real da tela, sem aplicar na tela.
        /// Dispara o evento de OnWindowModeSynced.
        /// </summary>
        public void SyncWindowMode(FullScreenMode windowMode)
        {
            int index = GetWindowModeIndex(windowMode);

            if (index == CurrentWindowModeIndex)
                return;

            CurrentWindowMode = windowModes[index];
            CurrentWindowModeIndex = index;

            if (CurrentWindowMode == FullScreenMode.FullScreenWindow)
                UpdateNativeResolutionIndex();

            OnWindowModeSynced?.Invoke();
        }

        /// <summary>
        /// Retorna o index do modo na lista. Modos que não estão na lista (como o MaximizedWindow do Mac) são tratados como Windowed.
        /// </summary>
        public int GetWindowModeIndex(FullScreenMode windowMode)
        {
            int index = Array.IndexOf(windowModes, windowMode);
            return index >= 0 ? index : Array.IndexOf(windowModes, FullScreenMode.Windowed);
        }

        #endregion

        #region VSync

        /// <summary>
        /// Liga ou desliga o VSync. Sem ele, o FPS fica limitado para não forçar o computador à toa.
        /// </summary>
        public void SetVSync(bool enabled)
        {
            int vsyncValue = enabled ? 1 : 0;
            IsVSyncOn = enabled;
            VSyncValue = vsyncValue;
            QualitySettings.vSyncCount = vsyncValue;
            Application.targetFrameRate = enabled ? -1 : maxFrameRateWithoutVSync;
        }

        #endregion
    }
}
