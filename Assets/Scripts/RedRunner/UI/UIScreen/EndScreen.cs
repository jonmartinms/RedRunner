using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace RedRunner.UI
{
    public class EndScreen : UIScreen
    {
        [SerializeField]
        protected Button ResetButton = null;
        [SerializeField]
        protected Button HomeButton = null;
        [SerializeField]
        protected Button ExitButton = null;

        [Header("Leaderboard")]
        [SerializeField]
        private Text m_LeaderboardTitle = null;
        [SerializeField]
        private Text m_LeaderboardEntry1 = null;
        [SerializeField]
        private Text m_LeaderboardEntry2 = null;
        [SerializeField]
        private Text m_LeaderboardEntry3 = null;

        private void Start()
        {
            ResetButton.SetButtonAction(() =>
            {
                GameManager.Singleton.Reset();
                var ingameScreen = UIManager.Singleton.GetUIScreen(UIScreenInfo.IN_GAME_SCREEN);
                UIManager.Singleton.OpenScreen(ingameScreen);
                GameManager.Singleton.StartGame();
            });
        }

        public override void UpdateScreenStatus(bool open)
        {
            base.UpdateScreenStatus(open);

            if (open)
            {
                RequestLeaderboard();
            }
            else
            {
                // Hide leaderboard text when screen closes
                if (m_LeaderboardTitle != null) m_LeaderboardTitle.text = "";
                SetEntryText(m_LeaderboardEntry1, "");
                SetEntryText(m_LeaderboardEntry2, "");
                SetEntryText(m_LeaderboardEntry3, "");
            }
        }

        private void RequestLeaderboard()
        {
#if MICROSOFT_GDK_SUPPORT
            if (XboxStatsManager.Instance == null) return;

            // Set loading state
            if (m_LeaderboardTitle != null)
                m_LeaderboardTitle.text = "Top Runners";
            SetEntryText(m_LeaderboardEntry1, "Loading...");
            SetEntryText(m_LeaderboardEntry2, "");
            SetEntryText(m_LeaderboardEntry3, "");

            XboxStatsManager.Instance.OnLeaderboardLoaded -= OnLeaderboardLoaded;
            XboxStatsManager.Instance.OnLeaderboardLoaded += OnLeaderboardLoaded;
            XboxStatsManager.Instance.QueryLeaderboard();
#else
            // Hide leaderboard UI when GDK is not active
            if (m_LeaderboardTitle != null) m_LeaderboardTitle.text = "";
            SetEntryText(m_LeaderboardEntry1, "");
            SetEntryText(m_LeaderboardEntry2, "");
            SetEntryText(m_LeaderboardEntry3, "");
#endif
        }

#if MICROSOFT_GDK_SUPPORT
        private void OnLeaderboardLoaded(LeaderboardEntry[] entries)
        {
            XboxStatsManager.Instance.OnLeaderboardLoaded -= OnLeaderboardLoaded;

            if (entries == null || entries.Length == 0)
            {
                SetEntryText(m_LeaderboardEntry1, "No scores yet");
                SetEntryText(m_LeaderboardEntry2, "");
                SetEntryText(m_LeaderboardEntry3, "");
                return;
            }

            SetEntryText(m_LeaderboardEntry1, entries.Length > 0 ? FormatEntry(entries[0]) : "");
            SetEntryText(m_LeaderboardEntry2, entries.Length > 1 ? FormatEntry(entries[1]) : "");
            SetEntryText(m_LeaderboardEntry3, entries.Length > 2 ? FormatEntry(entries[2]) : "");
        }

        private string FormatEntry(LeaderboardEntry entry)
        {
            return $"#{entry.Rank} {entry.Gamertag} — {entry.Score}m";
        }
#endif

        private void SetEntryText(Text textComponent, string value)
        {
            if (textComponent != null)
                textComponent.text = value;
        }
    }

}