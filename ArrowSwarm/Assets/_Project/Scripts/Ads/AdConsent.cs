namespace ArrowSwarm.Ads
{
    using System;
    using GoogleMobileAds.Ump.Api;
    using UnityEngine;

    /// <summary>
    /// Google UMP consent (required by AdMob for EEA/UK/Switzerland): refreshes consent information on every launch,
    /// shows the consent form only where required, and lets ads start once requesting them is allowed. Consent
    /// from an earlier launch starts ads immediately, in parallel with the refresh. Skipped in the Editor.
    /// </summary>
    public static class AdConsent
    {
        private static bool _readyRaised;

        /// <summary>True when the player must be offered a way to change their choice (Settings shows a Privacy button).</summary>
        public static bool PrivacyOptionsRequired
        {
            get
            {
#if UNITY_EDITOR
                return false;
#else
                try { return ConsentInformation.PrivacyOptionsRequirementStatus == PrivacyOptionsRequirementStatus.Required; }
                catch (Exception) { return false; }
#endif
            }
        }

        /// <summary>Raised on the Unity thread when <see cref="PrivacyOptionsRequired"/> may have changed.</summary>
        public static event Action OnConsentUpdated;

        /// <summary>Gathers consent, then invokes <paramref name="onCanRequestAds"/> once on the Unity thread.</summary>
        public static void Gather(MonoBehaviour owner, Action onCanRequestAds)
        {
#if UNITY_EDITOR
            _readyRaised = false;
            Raise(onCanRequestAds);
#else
            _readyRaised = false;
            // A choice made in a previous session already allows requests; do not wait for the network.
            if (SafeCanRequestAds()) Raise(onCanRequestAds);
            var request = new ConsentRequestParameters { TagForUnderAgeOfConsent = false };
            ConsentInformation.Update(request, updateError => AdUnityThread.Run(owner, () =>
            {
                if (updateError != null)
                {
                    Debug.LogWarning("[ArrowSwarm] Consent update failed: " + updateError.Message);
                    if (SafeCanRequestAds()) Raise(onCanRequestAds);
                    return;
                }
                ConsentForm.LoadAndShowConsentFormIfRequired(formError => AdUnityThread.Run(owner, () =>
                {
                    if (formError != null) Debug.LogWarning("[ArrowSwarm] Consent form error: " + formError.Message);
                    OnConsentUpdated?.Invoke();
                    if (SafeCanRequestAds()) Raise(onCanRequestAds);
                }));
            }));
#endif
        }

        /// <summary>Opens Google's privacy options form so the player can change consent.</summary>
        public static void ShowPrivacyOptions(MonoBehaviour owner, Action onClosed = null)
        {
#if UNITY_EDITOR
            Debug.Log("[ArrowSwarm] Privacy options form (device only).");
            onClosed?.Invoke();
#else
            ConsentForm.ShowPrivacyOptionsForm(error => AdUnityThread.Run(owner, () =>
            {
                if (error != null) Debug.LogWarning("[ArrowSwarm] Privacy options error: " + error.Message);
                OnConsentUpdated?.Invoke();
                onClosed?.Invoke();
            }));
#endif
        }

        private static bool SafeCanRequestAds()
        {
            try { return ConsentInformation.CanRequestAds(); }
            catch (Exception) { return false; }
        }

        /// <summary>True once consent allows requests (or was not required) in this session.</summary>
        public static bool CanCollect { get; private set; }

        /// <summary>Raised once per session when <see cref="CanCollect"/> becomes true (analytics waits for it).</summary>
        public static event Action OnCanCollect;

        private static void Raise(Action callback)
        {
            if (_readyRaised) return;
            _readyRaised = true;
            callback?.Invoke();
            if (CanCollect) return;
            CanCollect = true;
            OnCanCollect?.Invoke();
        }
    }
}
