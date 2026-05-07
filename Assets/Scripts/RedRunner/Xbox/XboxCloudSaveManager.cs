using System.IO;
using UnityEngine;

#if MICROSOFT_GDK_SUPPORT
using Unity.XGamingRuntime;
#endif

namespace RedRunner
{
    /// <summary>
    /// Manages cloud save synchronization via XGameSaveFiles.
    /// Copies save files between Application.persistentDataPath (local)
    /// and the GDK cloud-synced folder. Cloud sync is automatic once
    /// files are written to the XGameSaveFiles folder.
    /// </summary>
    public sealed class XboxCloudSaveManager : MonoBehaviour
    {
        private static readonly string[] SAVE_FILES = { "coin", "lastScore", "highScore", "audioEnabled" };

        public static XboxCloudSaveManager Instance { get; private set; }

        /// <summary>
        /// The cloud-synced folder path obtained from XGameSaveFiles.
        /// Null until initialization completes.
        /// </summary>
        public string CloudSavePath { get; private set; }

        /// <summary>
        /// Whether the cloud save folder has been obtained and is ready.
        /// </summary>
        public bool IsReady => !string.IsNullOrEmpty(CloudSavePath);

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

        /// <summary>
        /// Initializes the cloud save folder. Call after user sign-in.
        /// On success, automatically syncs cloud saves to local storage.
        /// </summary>
        public void Initialize()
        {
#if MICROSOFT_GDK_SUPPORT
            if (XboxManager.Instance == null || !XboxManager.Instance.IsSignedIn)
            {
                Debug.LogWarning("[CloudSave] Cannot initialize — user not signed in.");
                return;
            }

            if (IsReady)
            {
                Debug.Log("[CloudSave] Already initialized.");
                return;
            }

            Debug.Log("[CloudSave] Requesting cloud save folder...");

            SDK.XGameSaveFilesGetFolderWithUiAsync(
                XboxManager.Instance.UserHandle,
                GDKGameRuntime.GameConfigScid,
                (int hr, string folderPath) =>
                {
                    if (HR.FAILED(hr))
                    {
                        Debug.LogError($"[CloudSave] XGameSaveFilesGetFolderWithUiAsync failed: 0x{hr:X8} ({HR.NameOf(hr)})");
                        return;
                    }

                    CloudSavePath = folderPath;
                    Debug.Log($"[CloudSave] Cloud save folder: {CloudSavePath}");

                    // Sync cloud → local so GameManager picks up cloud data
                    SyncFromCloud();
                });
#endif
        }

        /// <summary>
        /// Copies save files from the cloud folder to local persistentDataPath.
        /// Call before GameManager loads saves (e.g., on startup after sign-in).
        /// </summary>
        public void SyncFromCloud()
        {
            if (!IsReady)
            {
                Debug.LogWarning("[CloudSave] Not ready — cloud folder not obtained yet.");
                return;
            }

            string localPath = Application.persistentDataPath;
            int synced = 0;

            foreach (string file in SAVE_FILES)
            {
                string cloudFile = Path.Combine(CloudSavePath, file);
                string localFile = Path.Combine(localPath, file);

                if (File.Exists(cloudFile))
                {
                    try
                    {
                        File.Copy(cloudFile, localFile, overwrite: true);
                        synced++;
                    }
                    catch (IOException e)
                    {
                        Debug.LogError($"[CloudSave] Failed to copy '{file}' from cloud: {e.Message}");
                    }
                }
            }

            Debug.Log($"[CloudSave] Synced {synced} file(s) from cloud → local.");
        }

        /// <summary>
        /// Copies save files from local persistentDataPath to the cloud folder.
        /// Call after GameManager saves (e.g., on quit or checkpoint).
        /// Files written to the cloud folder are automatically synced by XGameSaveFiles.
        /// </summary>
        public void SyncToCloud()
        {
            if (!IsReady)
            {
                Debug.LogWarning("[CloudSave] Not ready — cloud folder not obtained yet.");
                return;
            }

            string localPath = Application.persistentDataPath;
            int synced = 0;

            foreach (string file in SAVE_FILES)
            {
                string localFile = Path.Combine(localPath, file);
                string cloudFile = Path.Combine(CloudSavePath, file);

                if (File.Exists(localFile))
                {
                    try
                    {
                        File.Copy(localFile, cloudFile, overwrite: true);
                        synced++;
                    }
                    catch (IOException e)
                    {
                        Debug.LogError($"[CloudSave] Failed to copy '{file}' to cloud: {e.Message}");
                    }
                }
            }

            Debug.Log($"[CloudSave] Synced {synced} file(s) from local → cloud.");
        }
    }
}
