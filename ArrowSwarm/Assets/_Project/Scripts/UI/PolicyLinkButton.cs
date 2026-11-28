namespace ArrowSwarm.UI
{
    using ArrowSwarm.Audio;
    using ArrowSwarm.Core;
    using UnityEngine;
    using UnityEngine.UI;

    /// <summary>Opens the privacy policy page (GameConfig &gt; Links) in the device browser.</summary>
    [RequireComponent(typeof(Button))]
    public class PolicyLinkButton : MonoBehaviour
    {
        private void Awake() => GetComponent<Button>().onClick.AddListener(Open);

        private void Open()
        {
            AudioManager.Instance?.PlayButtonClick();
            var config = GameManager.HasInstance ? GameManager.Instance.Config : null;
            if (config != null && !string.IsNullOrEmpty(config.PrivacyPolicyUrl)) Application.OpenURL(config.PrivacyPolicyUrl);
        }
    }
}
