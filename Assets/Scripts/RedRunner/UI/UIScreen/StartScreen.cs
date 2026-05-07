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
            // Subscribe to sign-in event (may fire after screen is already visible)
            SubscribeToSignIn();
#endif
        }

#if MICROSOFT_GDK_SUPPORT
        private bool m_Subscribed;

        private void SubscribeToSignIn()
        {
            if (m_Subscribed) return;
            if (XboxManager.Instance != null)
            {
                XboxManager.Instance.UserSignedIn += UpdateGamertagDisplay;
                m_Subscribed = true;
                if (XboxManager.Instance.IsSignedIn)
                {
                    UpdateGamertagDisplay();
                }
            }
        }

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
            if (open)
            {
                // Retry subscription in case XboxManager wasn't ready during Start()
                SubscribeToSignIn();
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