using UnityEngine;
using RedRunner.Characters;

#if MICROSOFT_GDK_SUPPORT
using Unity.XGamingRuntime;
#endif

namespace RedRunner
{
    /// <summary>
    /// Tracks game milestones and unlocks Xbox achievements when reached.
    /// Uses character death events and tracks only current-session progress
    /// to avoid false triggers from loaded save data.
    /// </summary>
    public sealed class XboxAchievementManager : MonoBehaviour
    {
        // Achievement IDs from Partner Center (numeric strings)
        private const string ACHIEVEMENT_FIRST_RUN = "1";
        private const string ACHIEVEMENT_COLLECT_10_COINS = "2";
        private const string ACHIEVEMENT_REACH_100M = "3";

        // Distance threshold in world units (position.x)
        private const float DISTANCE_THRESHOLD = 100f;
        private const int COIN_THRESHOLD = 10;

        private bool m_FirstRunUnlocked;
        private bool m_Coins10Unlocked;
        private bool m_Distance100Unlocked;

        // Track the score at start of each run to measure THIS run's distance
        private float m_RunStartScore;
        private float m_CurrentRunMaxScore;
        private bool m_IsRunning;

        public static XboxAchievementManager Instance { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void OnEnable()
        {
            GameManager.OnScoreChanged += HandleScoreChanged;
            GameManager.OnReset += HandleReset;
        }

        private void OnDisable()
        {
            GameManager.OnScoreChanged -= HandleScoreChanged;
            GameManager.OnReset -= HandleReset;
        }

        private void HandleReset()
        {
            // A new run is starting — track the starting position
            m_RunStartScore = 0f;
            m_CurrentRunMaxScore = 0f;
            m_IsRunning = true;
        }

        private void HandleScoreChanged(float newScore, float highScore, float lastScore)
        {
#if MICROSOFT_GDK_SUPPORT
            if (!XboxManager.Instance.IsSignedIn)
                return;

            if (!m_IsRunning)
                return;

            m_CurrentRunMaxScore = Mathf.Max(m_CurrentRunMaxScore, newScore);

            // Detect game over: on death, GameManager sets lastScore = current score
            // then fires OnScoreChanged(score, highScore, lastScore).
            // During active gameplay, newScore increases each frame while lastScore
            // stays at the previous run's score. At death: newScore == lastScore.
            // Guard against initial state (both 0) by requiring newScore > 5.
            bool isGameOver = (newScore > 5f) && (newScore == lastScore);

            if (isGameOver)
            {
                m_IsRunning = false;
                float runDistance = m_CurrentRunMaxScore - m_RunStartScore;

                // First run completed — player finished a real run (ran > 5 units)
                if (!m_FirstRunUnlocked && runDistance > 5f)
                {
                    UnlockAchievement(ACHIEVEMENT_FIRST_RUN);
                    m_FirstRunUnlocked = true;
                }

                // Reach distance threshold in a single run
                if (!m_Distance100Unlocked && runDistance >= DISTANCE_THRESHOLD)
                {
                    UnlockAchievement(ACHIEVEMENT_REACH_100M);
                    m_Distance100Unlocked = true;
                }
            }

            // Collect coins — check total coins (cumulative, not per-run)
            if (!m_Coins10Unlocked && GameManager.Singleton != null &&
                GameManager.Singleton.m_Coin.Value >= COIN_THRESHOLD)
            {
                UnlockAchievement(ACHIEVEMENT_COLLECT_10_COINS);
                m_Coins10Unlocked = true;
            }
#endif
        }

#if MICROSOFT_GDK_SUPPORT
        /// <summary>
        /// Unlocks an achievement by setting progress to 100%.
        /// Safe to call multiple times — Xbox Live ignores duplicate unlocks.
        /// </summary>
        public void UnlockAchievement(string achievementId)
        {
            if (!XboxManager.Instance.IsSignedIn)
            {
                Debug.LogWarning($"Cannot unlock achievement {achievementId}: user not signed in.");
                return;
            }

            Debug.Log($"Unlocking achievement '{achievementId}'...");
            SDK.XBL.XblAchievementsUpdateAchievementAsync(
                XboxManager.Instance.ContextHandle,
                XboxManager.Instance.UserId,
                achievementId,
                100, // 100% = unlocked
                (int hr) =>
                {
                    // HTTP_E_STATUS_NOT_MODIFIED means the achievement was already unlocked
                    const int HTTP_E_STATUS_NOT_MODIFIED = unchecked((int)0x80190130);

                    if (HR.FAILED(hr) && hr != HTTP_E_STATUS_NOT_MODIFIED)
                    {
                        Debug.LogError($"Achievement '{achievementId}' unlock failed: 0x{hr:X8} ({HR.NameOf(hr)})");
                    }
                    else
                    {
                        Debug.Log($"Achievement '{achievementId}' unlocked successfully!");
                    }
                });
        }
#endif
    }
}
