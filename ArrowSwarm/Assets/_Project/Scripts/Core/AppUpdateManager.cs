namespace ArrowSwarm.Core
{
    using System;
    using System.Collections;
    using ArrowSwarm.Utils;
    using UnityEngine;

    /// <summary>
    /// Enforces mandatory Google Play In-App Updates (Immediate mode) on Android builds.
    /// Automatically checks on startup and on app resume so players must update when a newer
    /// version code is published to Google Play Console.
    /// </summary>
    public partial class AppUpdateManager : Singleton<AppUpdateManager>
    {
        private enum PendingCallbackType
        {
            None = 0,
            NoUpdateRequired = 1,
            UpdateFlowStarted = 2,
            UpdateCancelledOrFailed = 3
        }

        [SerializeField] private bool _enableInAppUpdates = true;
        [SerializeField] private float _retryDelaySeconds = 0.5f;

        /// <summary>
        /// Fired when an update check finishes and confirms no mandatory update is blocking the player.
        /// </summary>
        public static event Action OnUpdateCheckPassed;

        /// <summary>
        /// True while Google Play reports a mandatory update is available or actively in progress.
        /// </summary>
        public bool IsUpdateBlocking { get; private set; }

        /// <summary>
        /// True once the initial update check has returned a result (or was skipped outside Android).
        /// </summary>
        public bool HasCompletedInitialCheck { get; private set; }

        private readonly object _callbackLock = new object();
        private PendingCallbackType _pendingCallback = PendingCallbackType.None;
        private int _pendingResultCode;
        private string _pendingMessage;
        private WaitForSecondsRealtime _retryWait;
        private Coroutine _retryCoroutine;
        private bool _hasStarted;

        protected override void OnSingletonAwake()
        {
            _retryWait = new WaitForSecondsRealtime(Mathf.Max(0.2f, _retryDelaySeconds));
        }

        private IEnumerator Start()
        {
            _hasStarted = true;

            if (!_enableInAppUpdates)
            {
                MarkUpdateNotRequired("disabled_in_inspector");
                yield break;
            }

#if UNITY_ANDROID && !UNITY_EDITOR
            // Wait one frame so Unity 6 GameActivity is fully attached and focused.
            yield return null;
            CheckForImmediateUpdate();
#else
            MarkUpdateNotRequired("non_android_or_editor");
            yield break;
#endif
        }

        private void Update()
        {
            if (_pendingCallback == PendingCallbackType.None)
            {
                return;
            }

            PendingCallbackType callbackType;
            int resultCode;
            string message;

            lock (_callbackLock)
            {
                callbackType = _pendingCallback;
                resultCode = _pendingResultCode;
                message = _pendingMessage;
                _pendingCallback = PendingCallbackType.None;
                _pendingMessage = null;
            }

            HandleCallbackOnMainThread(callbackType, resultCode, message);
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus || !_hasStarted || !_enableInAppUpdates || _retryCoroutine != null)
            {
                return;
            }

#if UNITY_ANDROID && !UNITY_EDITOR
            CheckForImmediateUpdate();
#endif
        }

        protected override void OnDestroy()
        {
            DisposeAndroidBridge();
            base.OnDestroy();
        }

        /// <summary>
        /// Triggers a Google Play In-App Update check in Immediate (mandatory) mode.
        /// </summary>
        public void CheckForImmediateUpdate()
        {
            if (!_enableInAppUpdates)
            {
                MarkUpdateNotRequired("disabled");
                return;
            }

            InvokeAndroidImmediateUpdateCheck();
        }

        private void HandleCallbackOnMainThread(PendingCallbackType callbackType, int resultCode, string message)
        {
            switch (callbackType)
            {
                case PendingCallbackType.NoUpdateRequired:
                    MarkUpdateNotRequired(message);
                    break;

                case PendingCallbackType.UpdateFlowStarted:
                    IsUpdateBlocking = true;
                    HasCompletedInitialCheck = true;
                    Debug.Log("[ArrowSwarm] AppUpdateManager: Mandatory Play Store immediate update started.");
                    break;

                case PendingCallbackType.UpdateCancelledOrFailed:
                    IsUpdateBlocking = true;
                    HasCompletedInitialCheck = true;
                    Debug.LogWarning($"[ArrowSwarm] AppUpdateManager: Immediate update cancelled/failed (code={resultCode}, msg={message}). Re-prompting.");
                    ScheduleMandatoryRetry();
                    break;
            }
        }

        private void MarkUpdateNotRequired(string reason)
        {
            IsUpdateBlocking = false;
            HasCompletedInitialCheck = true;
            Debug.Log($"[ArrowSwarm] AppUpdateManager: No mandatory update required ({reason}).");
            OnUpdateCheckPassed?.Invoke();
        }

        private void ScheduleMandatoryRetry()
        {
            if (_retryCoroutine != null)
            {
                StopCoroutine(_retryCoroutine);
            }

            _retryCoroutine = StartCoroutine(RetryImmediateUpdateRoutine());
        }

        private IEnumerator RetryImmediateUpdateRoutine()
        {
            yield return _retryWait;
            _retryCoroutine = null;
            CheckForImmediateUpdate();
        }

        private void EnqueueCallback(PendingCallbackType callbackType, int resultCode, string message)
        {
            lock (_callbackLock)
            {
                _pendingCallback = callbackType;
                _pendingResultCode = resultCode;
                _pendingMessage = message;
            }
        }
    }
}
