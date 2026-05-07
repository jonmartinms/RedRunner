using System;
using System.Threading;
using UnityEngine;

#if MICROSOFT_GDK_SUPPORT
using Unity.XGamingRuntime;
#endif

namespace RedRunner
{
    /// <summary>
    /// Initializes the GDK runtime, Xbox Live services, and manages the task queue dispatch loop.
    /// Must be created before any other Xbox-related managers.
    /// </summary>
    public sealed class GDKGameRuntime : MonoBehaviour
    {
        public static event Action GameRuntimeInitialized;
        public static string GameConfigSandbox { get; private set; } = "LYKHVW.0";
        public static string GameConfigScid { get; private set; } = "00000000-0000-0000-0000-00007d38e588";
        public static string GameConfigTitleId { get; private set; } = "7D38E588";
        public static bool Initialized { get; private set; }
        public static GDKGameRuntime Instance { get; private set; }

        private CancellationTokenSource m_CancellationTokenSource;

        public static bool TryInitialize()
        {
            if (Instance == null)
            {
                Debug.Log("GDK XGameRuntime Library not initialized.");
                new GameObject("GDKGamingRuntimeManager").AddComponent<GDKGameRuntime>();
                if (!Initialized)
                {
                    return false;
                }
            }

            Debug.Log($"GDK XGameRuntime Library initialized: {Initialized}");
            Debug.Log($"GDK Xbox Live API SCID: {GameConfigScid}");
            Debug.Log($"GDK TitleId: {GameConfigTitleId}");
            Debug.Log($"GDK Sandbox: {GameConfigSandbox}");

            return Initialized;
        }

        private void Awake()
        {
            InitializeOrDestroyInstance(this);
        }

        private async void Start()
        {
#if MICROSOFT_GDK_SUPPORT
            if (Initialized)
            {
                m_CancellationTokenSource = new CancellationTokenSource();
                await DispatchTaskQueue(m_CancellationTokenSource.Token);
            }
#endif
        }

        private void OnEnable()
        {
            Application.focusChanged += OnFocusChanged;
        }

        private void OnDisable()
        {
            Application.focusChanged -= OnFocusChanged;
        }

        private void OnFocusChanged(bool hasFocus)
        {
#if MICROSOFT_GDK_SUPPORT
            if (!hasFocus)
            {
                // App is being suspended or user switched away — flush saves
                Debug.Log("[GDK Lifecycle] App lost focus — syncing saves.");
                if (XboxCloudSaveManager.Instance != null && XboxCloudSaveManager.Instance.IsReady)
                {
                    XboxCloudSaveManager.Instance.SyncToCloud();
                }
            }
            else
            {
                Debug.Log("[GDK Lifecycle] App regained focus.");
            }
#endif
        }

        private void OnApplicationQuit()
        {
#if MICROSOFT_GDK_SUPPORT
            m_CancellationTokenSource?.Cancel();
            m_CancellationTokenSource?.Dispose();

#if !UNITY_EDITOR
            Debug.Log("Uninitializing Xbox Live API.");
            SDK.XBL.XblCleanup(null);
            SDK.CloseDefaultXTaskQueue();
            Debug.Log("Uninitializing XGame Runtime Library.");
            SDK.XGameRuntimeUninitialize();
#else
            Debug.Log("Editor Play Mode ended — skipping native GDK cleanup (DLL stays loaded).");
#endif
#endif

            Initialized = false;
            Instance = null;
        }

        private static bool InitializeOrDestroyInstance(GDKGameRuntime newInstance)
        {
            if (Instance != newInstance && Instance != null)
            {
                Debug.LogWarning($"An instance of {newInstance.GetType().Name} already exists. Destroying {newInstance}...");
                Destroy(newInstance.gameObject);
                return false;
            }

            Instance = newInstance;
            DontDestroyOnLoad(Instance.gameObject);

#if MICROSOFT_GDK_SUPPORT
            GameConfigTitleId = GdkPlatformSettings.gameConfigTitleId;
            GameConfigScid = GdkPlatformSettings.gameConfigScid;
#endif

            return InitializeRuntime();
        }

        private static bool InitializeRuntime()
        {
#if MICROSOFT_GDK_SUPPORT
            if (HR.FAILED(InitializeGamingRuntime()) ||
                !InitializeXboxLive(GameConfigScid))
            {
                Initialized = false;
                return false;
            }

            int hResult = SDK.XGameGetXboxTitleId(out var titleId);
            if (HR.FAILED(hResult))
            {
                Debug.Log($"FAILED: Could not get TitleID! hResult: 0x{hResult:x} ({HR.NameOf(hResult)})");
            }

            if (!titleId.ToString("X").Equals(GameConfigTitleId, StringComparison.OrdinalIgnoreCase))
            {
                Debug.LogWarning($"WARNING! Expected Title Id: {GameConfigTitleId} got: {titleId:X}");
            }

            GameConfigTitleId = titleId.ToString("X");

            hResult = SDK.XSystemGetXboxLiveSandboxId(out var sandboxId);
            if (HR.FAILED(hResult))
            {
                Debug.Log($"FAILED: Could not get SandboxID! HResult: 0x{hResult:x} ({HR.NameOf(hResult)})");
            }

            if (!sandboxId.Equals(GameConfigSandbox))
            {
                Debug.LogWarning($"WARNING! Expected sandbox Id: {GameConfigSandbox} got: {sandboxId}");
            }

            GameConfigSandbox = sandboxId;

            Debug.Log($"GDK Initialized, titleId: {GameConfigTitleId}, sandboxId: {GameConfigSandbox}");
#endif

            Initialized = true;
            GameRuntimeInitialized?.Invoke();
            return true;
        }

#if MICROSOFT_GDK_SUPPORT
        private const int E_GAMERUNTIME_ALREADY_INITIALIZED = unchecked((int)0x89240101);

        private static int InitializeGamingRuntime()
        {
            Debug.Log("Initializing XGame Runtime Library.");

            if (Initialized)
            {
                Debug.Log("Gaming Runtime already initialized.");
                return 0;
            }

            int hResult = SDK.XGameRuntimeInitialize();
            if (HR.FAILED(hResult))
            {
                if (hResult == E_GAMERUNTIME_ALREADY_INITIALIZED)
                {
                    Debug.Log("XGameRuntime already initialized (editor re-entry). Continuing.");
                }
                else
                {
                    Debug.Log($"FAILED: Initialize XGameRuntime, HResult: 0x{hResult:X} ({HR.NameOf(hResult)})");
                    return hResult;
                }
            }

            hResult = SDK.CreateDefaultTaskQueue();
            if (HR.FAILED(hResult))
            {
                Debug.LogError($"FAILED: XTaskQueueCreate, HResult: 0x{hResult:X}");
                return hResult;
            }

            return 0;
        }

        private static bool InitializeXboxLive(string scid)
        {
            Debug.Log($"Initializing Xbox Live API (SCID: {scid}).");

            int hResult = SDK.XBL.XblInitialize(scid);
            if (HR.FAILED(hResult) && hResult != HR.E_XBL_ALREADY_INITIALIZED)
            {
                Debug.Log($"FAILED: Initialize Xbox Live, HResult: 0x{hResult:X}, {HR.NameOf(hResult)}");
                return false;
            }

            return true;
        }

        private static async Awaitable DispatchTaskQueue(CancellationToken cancellationToken)
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                SDK.XTaskQueueDispatch(0);

                try
                {
                    // NextFrameAsync resumes every frame regardless of Time.timeScale.
                    // WaitForSecondsAsync uses scaled time and would hang if timeScale == 0.
                    await Awaitable.NextFrameAsync(cancellationToken);
                }
                catch (OperationCanceledException)
                {
                    Debug.Log("Closing default XTaskQueue.");
                    break;
                }
            }
        }
#endif
    }
}
