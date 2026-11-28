namespace ArrowSwarm.Core
{
    using System;
    using UnityEngine;
#if UNITY_ANDROID && !UNITY_EDITOR
    using UnityEngine.Android;
#endif

    /// <summary>
    /// Android JNI bridge integration for <see cref="AppUpdateManager"/>.
    /// Connects to <c>PlayImmediateUpdateBridge</c> backed by Google Play In-App Updates 2.1.0.
    /// </summary>
    public partial class AppUpdateManager
    {
        private const string BridgeClassName = "com.farzetkigames.arrowswarm.update.PlayImmediateUpdateBridge";
        private const string CallbackInterfaceName = BridgeClassName + "$UpdateCallback";

#if UNITY_ANDROID && !UNITY_EDITOR
        private AndroidJavaClass _bridgeClass;
        private UpdateCallbackProxy _callbackProxy;
#endif

        private void InvokeAndroidImmediateUpdateCheck()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                AndroidJavaObject activity = GetCurrentAndroidActivity();
                if (activity == null)
                {
                    Debug.LogWarning("[ArrowSwarm] AppUpdateManager: Android activity is null; skipping update check.");
                    MarkUpdateNotRequired("null_activity");
                    return;
                }

                if (_bridgeClass == null)
                {
                    _bridgeClass = new AndroidJavaClass(BridgeClassName);
                }

                if (_callbackProxy == null)
                {
                    _callbackProxy = new UpdateCallbackProxy(this);
                }

                _bridgeClass.CallStatic("checkAndStartImmediateUpdate", activity, _callbackProxy);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[ArrowSwarm] AppUpdateManager: Failed to invoke Play In-App Update bridge: {ex.Message}");
                MarkUpdateNotRequired("bridge_exception");
            }
#else
            MarkUpdateNotRequired("non_android_or_editor");
#endif
        }

        private void DisposeAndroidBridge()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            _bridgeClass?.Dispose();
            _bridgeClass = null;
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        private static AndroidJavaObject GetCurrentAndroidActivity()
        {
            AndroidJavaObject activity = AndroidApplication.currentActivity;
            if (activity != null)
            {
                return activity;
            }

            using var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            return unityPlayer.GetStatic<AndroidJavaObject>("currentActivity");
        }

        private sealed class UpdateCallbackProxy : AndroidJavaProxy
        {
            private readonly AppUpdateManager _owner;

            public UpdateCallbackProxy(AppUpdateManager owner) : base(CallbackInterfaceName)
            {
                _owner = owner;
            }

            public void onNoUpdateRequired(string reason)
            {
                _owner.EnqueueCallback(PendingCallbackType.NoUpdateRequired, 0, reason);
            }

            public void onUpdateFlowStarted()
            {
                _owner.EnqueueCallback(PendingCallbackType.UpdateFlowStarted, 0, string.Empty);
            }

            public void onUpdateCancelledOrFailed(int resultCode, string message)
            {
                _owner.EnqueueCallback(PendingCallbackType.UpdateCancelledOrFailed, resultCode, message);
            }
        }
#endif
    }
}
