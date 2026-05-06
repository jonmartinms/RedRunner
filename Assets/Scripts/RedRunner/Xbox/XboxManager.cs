using System;
using UnityEngine;

#if MICROSOFT_GDK_SUPPORT
using Unity.XGamingRuntime;
#endif

namespace RedRunner
{
    /// <summary>
    /// Manages Xbox user sign-in, Xbox Live context, and user change events.
    /// Depends on GDKGameRuntime being initialized first (use in Start(), not Awake()).
    /// </summary>
    public sealed class XboxManager : MonoBehaviour
    {
        public static XboxManager Instance { get; private set; }

        public event Action UserSignedIn;
        public event Action UserSignedOut;

        public string GamerTag { get; private set; } = "";
        public ulong UserId { get; private set; }
        public bool IsSignedIn { get; private set; }

#if MICROSOFT_GDK_SUPPORT
        public XblContextHandle ContextHandle { get; private set; }
        public XUserHandle UserHandle { get; private set; }

        private XUserChangeRegistrationToken m_RegistrationToken;
#endif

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
        /// Call from Start() or later — never from Awake() (GDKGameRuntime may not be ready).
        /// </summary>
        public void InitializeAndAddUser()
        {
            if (!GDKGameRuntime.Initialized)
            {
                GDKGameRuntime.TryInitialize();
            }
            SignIn(showUI: false);
        }

        public void SignIn(bool showUI = true)
        {
#if MICROSOFT_GDK_SUPPORT
            var options = showUI ? XUserAddOptions.None : XUserAddOptions.AddDefaultUserAllowingUI;
            SDK.XUserAddAsync(options, AddUserComplete);
#else
            Debug.Log("XboxManager.SignIn called but MICROSOFT_GDK_SUPPORT is not defined.");
#endif
        }

#if MICROSOFT_GDK_SUPPORT
        private void AddUserComplete(int hResult, XUserHandle userHandle)
        {
            if (HR.FAILED(hResult))
            {
                Debug.LogWarning($"XUserAddAsync failed: 0x{hResult:X8} ({HR.NameOf(hResult)})");
                return;
            }

            ClearUser();
            UserHandle = userHandle;

            SDK.XBL.XblContextCreateHandle(UserHandle, out XblContextHandle ctx);
            ContextHandle = ctx;

            SDK.XUserGetId(UserHandle, out ulong xuid);
            UserId = xuid;

            SDK.XUserGetGamertag(UserHandle, XUserGamertagComponent.Classic, out string tag);
            GamerTag = tag;
            IsSignedIn = true;

            SDK.XUserRegisterForChangeEvent(UserChangeCallback, out m_RegistrationToken);

            Debug.Log($"Xbox user signed in: {GamerTag} (XUID: {UserId})");
            UserSignedIn?.Invoke();
        }

        private void UserChangeCallback(IntPtr context, XUserLocalId localId, XUserChangeEvent eventType)
        {
            if (eventType == XUserChangeEvent.SignedOut)
            {
                Debug.Log("Xbox user signed out.");
                IsSignedIn = false;
                UserSignedOut?.Invoke();
                SignIn(showUI: true);
            }
        }

        private void ClearUser()
        {
            if (m_RegistrationToken != null)
            {
                SDK.XUserUnregisterForChangeEvent(m_RegistrationToken);
                m_RegistrationToken = null;
            }
            if (ContextHandle != null)
            {
                SDK.XBL.XblContextCloseHandle(ContextHandle);
                ContextHandle = null;
            }
            if (UserHandle != null)
            {
                SDK.XUserCloseHandle(UserHandle);
                UserHandle = null;
            }
            GamerTag = "";
            UserId = 0;
            IsSignedIn = false;
        }

        private void OnDestroy()
        {
            ClearUser();
        }
#endif
    }
}
