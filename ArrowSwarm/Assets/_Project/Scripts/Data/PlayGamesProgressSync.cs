namespace ArrowSwarm.Data
{
    using System;
    using System.Collections;
    using ArrowSwarm.Utils;
    using UnityEngine;

    /// <summary>Synchronizes local campaign progress with the verified Play Games profile on Android.</summary>
    public sealed class PlayGamesProgressSync : Singleton<PlayGamesProgressSync>
    {
        /// <summary>True after the first restore attempt returns or is unavailable.</summary>
        public bool InitialAttemptComplete { get; private set; }

#if UNITY_ANDROID && !UNITY_EDITOR
        private const string Bridge = "com.farzetkigames.arrowswarm.progress.PlayGamesProgressBridge";
        private const float RequestTimeout = 20f;
        private const float RetryDelay = 30f;
        private readonly WaitForSecondsRealtime _tick = new WaitForSecondsRealtime(1f);
        private bool _restore = true, _dirty, _applying, _disabled;
        private float _retryAfter;
        private string _lastSnapshot;
        private AndroidJavaObject _operation;

        private enum Status { Pending, Ready, Conflict, Done, Failed, Disabled, AnotherProfile }

        private IEnumerator Start()
        {
            yield return null;
            DataManager.OnPlayerDataChanged += OnPlayerDataChanged;
            while (!_disabled)
            {
                if ((_restore || _dirty) && Time.realtimeSinceStartup >= _retryAfter && DataManager.HasInstance)
                {
                    var data = DataManager.Instance;
                    if (data.CanSyncPlayGamesProgress)
                    {
                        bool restore = _restore;
                        _restore = _dirty = false;
                        string current = JsonUtility.ToJson(PlayGamesProgress.Capture(data.PlayerData));
                        if (restore || current != _lastSnapshot)
                        {
                            yield return Synchronize(data);
                            InitialAttemptComplete = true;
                        }
                    }
                    else InitialAttemptComplete = true;
                }
                yield return _tick;
            }
        }

        private void OnApplicationFocus(bool active)
        {
            if (active) QueueRestore();
        }

        private void OnApplicationPause(bool paused)
        {
            if (!paused) QueueRestore();
        }

        private void QueueRestore()
        {
            _retryAfter = 0;
            _restore = true;
        }

        private void OnPlayerDataChanged(PlayerData _)
        {
            if (!_applying) _dirty = true;
        }

        private IEnumerator Synchronize(DataManager data)
        {
            Status status = Invoke(() =>
            {
                using (var bridge = new AndroidJavaClass(Bridge))
                    _operation = bridge.CallStatic<AndroidJavaObject>("open",
                        UnityEngine.Android.AndroidApplication.currentActivity, data.PlayerData.playGamesProgressOwner ?? "");
                return Status.Pending;
            });

            float deadline = Time.realtimeSinceStartup + RequestTimeout;
            try
            {
                while (status == Status.Pending || status == Status.Ready || status == Status.Conflict)
                {
                    if (Time.realtimeSinceStartup >= deadline)
                    {
                        status = Status.Failed;
                        break;
                    }
                    if (status == Status.Ready || status == Status.Conflict)
                    {
                        bool resolveConflict = status == Status.Conflict;
                        status = Invoke(() => Reconcile(data, resolveConflict));
                    }
                    if (status != Status.Pending) continue;
                    yield return null;
                    status = Invoke(() => (Status)_operation.Call<int>("getStatus"));
                }
            }
            finally { CloseOperation(); }

            _disabled = status == Status.Disabled;
            if (status == Status.Failed)
            {
                _restore = true;
                _retryAfter = Time.realtimeSinceStartup + RetryDelay;
            }
            else if (status == Status.AnotherProfile)
                _retryAfter = Time.realtimeSinceStartup + RetryDelay;
        }

        private Status Reconcile(DataManager data, bool conflict)
        {
            if (!data.CanSyncPlayGamesProgress) return Status.Done;
            string owner = _operation.Call<string>("getOwner");
            string boundOwner = data.PlayerData.playGamesProgressOwner;
            if (string.IsNullOrEmpty(owner) || (!string.IsNullOrEmpty(boundOwner) && owner != boundOwner))
                return Status.AnotherProfile;

            string primary = _operation.Call<string>("getData");
            var remote = PlayGamesProgress.Parse(primary);
            var alternate = conflict ? PlayGamesProgress.Parse(_operation.Call<string>("getOtherData")) : null;
            var local = PlayGamesProgress.Capture(data.PlayerData);
            var merged = PlayGamesProgress.Merge(PlayGamesProgress.Merge(local, remote), alternate);
            string payload = JsonUtility.ToJson(merged);
            if (!conflict && remote == null && !merged.HasProgress)
            {
                _lastSnapshot = payload;
                return Status.Done;
            }

            _applying = true;
            try
            {
                if (!data.AcceptPlayGamesProgress(owner, merged)) return Status.Done;
            }
            finally { _applying = false; }
            _lastSnapshot = payload;

            if (!conflict && primary == payload)
                return Status.Done;

            _operation.Call("write", payload);
            return Status.Pending;
        }

        private static Status Invoke(Func<Status> operation)
        {
            try { return operation(); }
            catch (Exception error)
            {
                Debug.LogWarning("[ArrowSwarm] Play Games campaign sync unavailable: " + error.GetType().Name);
                return Status.Failed;
            }
        }

        private void CloseOperation()
        {
            var operation = _operation;
            if (operation == null) return;
            _operation = null;
            using (operation) Invoke(() => { operation.Call("close"); return Status.Done; });
        }

        protected override void OnDestroy()
        {
            DataManager.OnPlayerDataChanged -= OnPlayerDataChanged;
            CloseOperation();
            base.OnDestroy();
        }
#else
        protected override void OnSingletonAwake() => InitialAttemptComplete = true;
#endif
    }
}
