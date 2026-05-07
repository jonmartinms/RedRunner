using System;
using UnityEngine;

#if MICROSOFT_GDK_SUPPORT
using Unity.XGamingRuntime;
#endif

namespace RedRunner
{
    /// <summary>
    /// Submits game events for stats tracking and queries leaderboards.
    /// Uses event-based stats — requires Partner Center configuration:
    ///   Event: "RunCompleted" with measurement "Distance" (float)
    ///   Stat: "BestDistance" with rule MAX(Distance) from RunCompleted events
    ///   Leaderboard: "BestDistance" backed by the BestDistance stat
    /// </summary>
    public sealed class XboxStatsManager : MonoBehaviour
    {
        private const string EVENT_RUN_COMPLETED = "RunCompleted";
        private const string LEADERBOARD_NAME = "TotalWins";
        private const string STAT_NAME = "BestDistance";
        private const int LEADERBOARD_PAGE_SIZE = 25;

        public static XboxStatsManager Instance { get; private set; }

        /// <summary>
        /// Fired when leaderboard data is retrieved. Contains the rows.
        /// </summary>
        public event Action<LeaderboardEntry[]> OnLeaderboardLoaded;

        private float m_CurrentRunMaxScore;
        private bool m_IsRunning;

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
            // A new run is starting — submit the previous run's score if we had one
            if (m_IsRunning && m_CurrentRunMaxScore > 0f)
            {
                SubmitRunScore(m_CurrentRunMaxScore);
            }
            m_CurrentRunMaxScore = 0f;
            m_IsRunning = true;
        }

        private void HandleScoreChanged(float newScore, float highScore, float lastScore)
        {
            // Activate tracking on first score increase (handles first run where
            // Reset() hasn't been called yet — StartScreen calls StartGame directly)
            if (!m_IsRunning && newScore > 0f && newScore > lastScore)
            {
                m_IsRunning = true;
                m_CurrentRunMaxScore = 0f;
            }

            if (!m_IsRunning) return;

            // Track the maximum score this run
            if (newScore > m_CurrentRunMaxScore)
            {
                m_CurrentRunMaxScore = newScore;
            }

            // Detect death: DeathCrt sets m_LastScore = m_Score then fires OnScoreChanged,
            // so newScore == lastScore on death (during gameplay newScore increases past lastScore)
            if (newScore == lastScore && newScore > 0f)
            {
                m_IsRunning = false;
                SubmitRunScore(m_CurrentRunMaxScore);
            }
        }

        private void SubmitRunScore(float distance)
        {
#if MICROSOFT_GDK_SUPPORT
            if (XboxManager.Instance == null || !XboxManager.Instance.IsSignedIn)
            {
                Debug.LogWarning("[XboxStats] Cannot submit score — user not signed in.");
                return;
            }

            int roundedDistance = Mathf.RoundToInt(distance);
            string measurementsJson = $"{{\"Distance\": {roundedDistance}}}";

            Debug.Log($"[XboxStats] Submitting event '{EVENT_RUN_COMPLETED}' with Distance={roundedDistance}");

            int hr = SDK.XBL.XblEventsWriteInGameEvent(
                XboxManager.Instance.ContextHandle,
                EVENT_RUN_COMPLETED,
                "{}",              // dimensionsJson (no string fields needed)
                measurementsJson);

            if (HR.FAILED(hr))
            {
                Debug.LogError($"[XboxStats] Event write failed: 0x{hr:X8} ({HR.NameOf(hr)})");
            }
#endif
        }

        /// <summary>
        /// Queries the global leaderboard for top scores.
        /// Results are delivered via the OnLeaderboardLoaded event.
        /// </summary>
        public void QueryLeaderboard()
        {
#if MICROSOFT_GDK_SUPPORT
            if (XboxManager.Instance == null || !XboxManager.Instance.IsSignedIn)
            {
                Debug.LogWarning("[XboxStats] Cannot query leaderboard — user not signed in.");
                return;
            }

            Debug.Log($"[XboxStats] Querying leaderboard '{LEADERBOARD_NAME}'...");

            int createResult = XblLeaderboardQuery.Create(
                0,
                GDKGameRuntime.GameConfigScid,
                LEADERBOARD_NAME,
                STAT_NAME,
                XblSocialGroupType.None,
                null,
                XblLeaderboardSortOrder.Descending,
                LEADERBOARD_PAGE_SIZE,
                0, 0, null,
                XblLeaderboardQueryType.UserStatBacked,
                out XblLeaderboardQuery query);

            if (HR.FAILED(createResult))
            {
                Debug.LogError($"[XboxStats] Leaderboard query creation failed: 0x{createResult:X8}");
                return;
            }

            SDK.XBL.XblLeaderboardGetLeaderboardAsync(
                XboxManager.Instance.ContextHandle,
                query,
                (int hr, XblLeaderboardResult result) =>
                {
                    if (HR.FAILED(hr))
                    {
                        Debug.LogError($"[XboxStats] Leaderboard query failed: 0x{hr:X8} ({HR.NameOf(hr)})");
                        return;
                    }

                    var entries = new LeaderboardEntry[result.Rows.Length];
                    for (int i = 0; i < result.Rows.Length; i++)
                    {
                        var row = result.Rows[i];
                        entries[i] = new LeaderboardEntry
                        {
                            Rank = row.Rank,
                            Gamertag = row.Gamertag,
                            Score = row.ColumnValues.Length > 0 ? row.ColumnValues[0] : "0"
                        };
                    }

                    Debug.Log($"[XboxStats] Leaderboard loaded: {entries.Length} entries");
                    OnLeaderboardLoaded?.Invoke(entries);
                });
#endif
        }

        /// <summary>
        /// Queries the leaderboard centered around the current user's rank.
        /// </summary>
        public void QueryLeaderboardAroundPlayer()
        {
#if MICROSOFT_GDK_SUPPORT
            if (XboxManager.Instance == null || !XboxManager.Instance.IsSignedIn)
            {
                Debug.LogWarning("[XboxStats] Cannot query leaderboard — user not signed in.");
                return;
            }

            Debug.Log($"[XboxStats] Querying leaderboard around player...");

            int createResult = XblLeaderboardQuery.Create(
                XboxManager.Instance.UserId,
                GDKGameRuntime.GameConfigScid,
                LEADERBOARD_NAME,
                STAT_NAME,
                XblSocialGroupType.None,
                null,
                XblLeaderboardSortOrder.Descending,
                LEADERBOARD_PAGE_SIZE,
                0, 0, null,
                XblLeaderboardQueryType.UserStatBacked,
                out XblLeaderboardQuery query);

            if (HR.FAILED(createResult))
            {
                Debug.LogError($"[XboxStats] Leaderboard query creation failed: 0x{createResult:X8}");
                return;
            }

            SDK.XBL.XblLeaderboardGetLeaderboardAsync(
                XboxManager.Instance.ContextHandle,
                query,
                (int hr, XblLeaderboardResult result) =>
                {
                    if (HR.FAILED(hr))
                    {
                        Debug.LogError($"[XboxStats] Leaderboard query failed: 0x{hr:X8} ({HR.NameOf(hr)})");
                        return;
                    }

                    var entries = new LeaderboardEntry[result.Rows.Length];
                    for (int i = 0; i < result.Rows.Length; i++)
                    {
                        var row = result.Rows[i];
                        entries[i] = new LeaderboardEntry
                        {
                            Rank = row.Rank,
                            Gamertag = row.Gamertag,
                            Score = row.ColumnValues.Length > 0 ? row.ColumnValues[0] : "0"
                        };
                    }

                    Debug.Log($"[XboxStats] Leaderboard (around player) loaded: {entries.Length} entries");
                    OnLeaderboardLoaded?.Invoke(entries);
                });
#endif
        }
    }

    /// <summary>
    /// A single leaderboard entry for UI display.
    /// </summary>
    public struct LeaderboardEntry
    {
        public uint Rank;
        public string Gamertag;
        public string Score;
    }
}
