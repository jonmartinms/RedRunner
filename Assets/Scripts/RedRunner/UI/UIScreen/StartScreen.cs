using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace RedRunner.UI
{
    public class StartScreen : UIScreen
    {
        [SerializeField]
        protected Button PlayButton = null;
        [SerializeField]
        protected Button HelpButton = null;
        [SerializeField]
        protected Button InfoButton = null;
        [SerializeField]
        protected Button ExitButton = null;

        [Header("Xbox")]
        [SerializeField]
        private Text m_GamertagText = null;

        private void Start()
        {
            PlayButton.SetButtonAction(() =>
            {
                var uiManager = UIManager.Singleton;
                var InGameScreen = uiManager.UISCREENS.Find(el => el.ScreenInfo == UIScreenInfo.IN_GAME_SCREEN);
                if (InGameScreen != null)
                {
                    uiManager.OpenScreen(InGameScreen);
                    GameManager.Singleton.StartGame();
                }
            });

            ExitButton.SetButtonAction(() =>
            {
                GameManager.Singleton.ExitGame();
            });

#if MICROSOFT_GDK_SUPPORT
            if (XboxManager.Instance != null)
            {
                XboxManager.Instance.UserSignedIn += UpdateGamertagDisplay;
                if (XboxManager.Instance.IsSignedIn)
                {
                    UpdateGamertagDisplay();
                }
            }
#endif
        }

#if MICROSOFT_GDK_SUPPORT
        private void UpdateGamertagDisplay()
        {
            if (m_GamertagText != null && XboxManager.Instance != null)
            {
                m_GamertagText.text = XboxManager.Instance.GamerTag;
            }
        }

        private void OnDestroy()
        {
            if (XboxManager.Instance != null)
            {
                XboxManager.Instance.UserSignedIn -= UpdateGamertagDisplay;
            }
        }
#endif

        public override void UpdateScreenStatus(bool open)
        {
            base.UpdateScreenStatus(open);

#if MICROSOFT_GDK_SUPPORT
            // Refresh gamertag when screen opens (in case sign-in completed while on another screen)
            if (open)
            {
                UpdateGamertagDisplay();
            }
            else if (m_GamertagText != null)
            {
                m_GamertagText.text = "";
            }
#endif
        }
    }
}