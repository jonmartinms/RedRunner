using UnityEngine;

namespace RedRunner
{
    /// <summary>
    /// Bootstraps the GDK runtime and Xbox sign-in on game start.
    /// Attach to a GameObject in the first scene.
    /// </summary>
    public sealed class XboxBootstrap : MonoBehaviour
    {
        private async void Start()
        {
#if MICROSOFT_GDK_SUPPORT
            if (XboxManager.Instance == null)
            {
                new GameObject("XboxManager").AddComponent<XboxManager>();
            }

            if (!GDKGameRuntime.Initialized)
            {
                GDKGameRuntime.TryInitialize();
            }

            // Wait one frame to ensure GDKGameRuntime.Start() has begun
            // the dispatch loop (Awaitables must be awaited to be driven).
            await Awaitable.NextFrameAsync();

            XboxManager.Instance.InitializeAndAddUser();

            if (XboxAchievementManager.Instance == null)
            {
                new GameObject("XboxAchievementManager").AddComponent<XboxAchievementManager>();
            }

            if (XboxStatsManager.Instance == null)
            {
                new GameObject("XboxStatsManager").AddComponent<XboxStatsManager>();
            }

            if (XboxCloudSaveManager.Instance == null)
            {
                new GameObject("XboxCloudSaveManager").AddComponent<XboxCloudSaveManager>();
            }

            // Initialize cloud saves after sign-in completes
            XboxManager.Instance.UserSignedIn += () =>
            {
                XboxCloudSaveManager.Instance.Initialize();
            };

            // If already signed in (e.g., silent sign-in completed), init now
            if (XboxManager.Instance.IsSignedIn)
            {
                XboxCloudSaveManager.Instance.Initialize();
            }
#endif
        }
    }
}
