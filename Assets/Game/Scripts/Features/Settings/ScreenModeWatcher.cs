using UnityEngine;

namespace CatGame.Features.Settings
{
    /// <summary>
    /// Confere a cada frame se o modo real da tela é diferente do modo do VideoSettingsModel.
    /// Reage as mudanças feitas fora do menu de opções, como o Alt+Enter e o fallback da Unity quando o Exclusive FullScreen falha.
    /// </summary>
    public class ScreenModeWatcher : MonoBehaviour
    {
        // Tempo que a diferença precisa durar antes de sincronizar. Evita sincronizar durante uma troca feita pelo menu, que leva alguns frames para ser aplicada.
        private const float SETTLE_TIME = 0.5f;

        private float mismatchTime;

        /// <summary>
        /// Sincroniza o model e salva quando o modo da tela fica diferente por mais tempo que o SETTLE_TIME.
        /// </summary>
        private void Update()
        {
            VideoSettingsModel videoModel = SettingsInitializer.VideoModel;

            if (videoModel == null)
                return;

            int screenModeIndex = videoModel.GetWindowModeIndex(Screen.fullScreenMode);

            if (screenModeIndex == videoModel.CurrentWindowModeIndex)
            {
                mismatchTime = 0;
                return;
            }

            mismatchTime += Time.unscaledDeltaTime;

            if (mismatchTime < SETTLE_TIME)
                return;

            mismatchTime = 0;
            videoModel.SyncWindowMode(Screen.fullScreenMode);
            SettingsInitializer.SaveSettings();
        }
    }
}
