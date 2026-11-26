namespace ArrowSwarm.UI
{
    using System.Collections;
    using ArrowSwarm.Audio;
    using ArrowSwarm.Core;
    using ArrowSwarm.Data;
    using TMPro;
    using UnityEngine;
    using UnityEngine.UI;

    /// <summary>
    /// Game Over screen overlay displayed when the player loses all lives or fails a level.
    /// Features empty star indicators, Retry, and Main Menu navigation buttons.
    /// </summary>
    public class GameOverUI : MonoBehaviour
    {
        [Header("Containers & Animation")]
        [SerializeField] private CanvasGroup _canvasGroup;
        [SerializeField] private RectTransform _dialogBox;
        [SerializeField] private float _fadeSpeed = 4f;

        [Header("Header & Title")]
        [SerializeField] private TextMeshProUGUI _titleText;
        [SerializeField] private TextMeshProUGUI _levelText;

        [Header("Stars")]
        [SerializeField] private GameObject[] _stars = new GameObject[3];

        [Header("Action Buttons")]
        [SerializeField] private Button _retryButton;
        [SerializeField] private Button _mainMenuButton;
        [Tooltip("Watch a rewarded ad to continue the attempt with mobs cleared and full lives. Hidden once no continue is left.")]
        [SerializeField] private Button _reviveButton;

        [Header("Visual Placeholders")]
        [SerializeField] private Image _boardFrameImage;
        [SerializeField] private Image _bottomBadgeImage;

        private Coroutine _fadeCoroutine;
        private bool _isShowing;
        private bool _awaitingAd;

        private void Awake()
        {
            AutoWire();
        }

        private void OnEnable()
        {
            GameManager.OnLevelLost += Show;
            SubscribeButtons();
        }

        private void OnDisable()
        {
            GameManager.OnLevelLost -= Show;
            UnsubscribeButtons();
        }

        private void Start()
        {
            if (!_isShowing)
            {
                Hide(instant: true);
            }
        }

        /// <summary>
        /// Automatically discovers and assigns missing UI references from the child hierarchy.
        /// </summary>
        public void AutoWire()
        {
            if (_canvasGroup == null)
            {
                _canvasGroup = GetComponent<CanvasGroup>() ?? gameObject.AddComponent<CanvasGroup>();
            }

            if (_dialogBox == null)
            {
                var box = transform.Find("DialogBox") ?? transform.Find("BoardFrame");
                if (box != null) _dialogBox = box.GetComponent<RectTransform>();
            }

            if (_boardFrameImage == null && _dialogBox != null)
            {
                _boardFrameImage = _dialogBox.GetComponent<Image>();
            }

            if (_titleText == null)
            {
                var title = transform.Find("DialogBox/HeaderTitle/TitleText")
                         ?? transform.Find("DialogBox/Title")
                         ?? transform.Find("Title");
                if (title != null) _titleText = title.GetComponent<TextMeshProUGUI>();
            }

            if (_levelText == null)
            {
                var lvl = transform.Find("DialogBox/HeaderTitle/LevelText")
                       ?? transform.Find("LevelFailedText");
                if (lvl != null) _levelText = lvl.GetComponent<TextMeshProUGUI>();
            }

            if (_stars == null || _stars.Length < 3 || _stars[0] == null)
            {
                _stars = new GameObject[3];
                var starsContainer = transform.Find("DialogBox/StarsContainer") ?? transform.Find("StarsContainer");
                if (starsContainer != null)
                {
                    for (int i = 0; i < 3; i++)
                    {
                        var star = starsContainer.Find($"Star_{i}");
                        if (star != null) _stars[i] = star.gameObject;
                    }
                }
            }

            if (_retryButton == null)
            {
                var btn = transform.Find("DialogBox/ButtonsContainer/RetryBtn")
                       ?? transform.Find("DialogBox/RestartBtn")
                       ?? transform.Find("RestartBtn");
                if (btn != null) _retryButton = btn.GetComponent<Button>();
            }

            if (_mainMenuButton == null)
            {
                var btn = transform.Find("DialogBox/ButtonsContainer/MainMenuBtn")
                       ?? transform.Find("DialogBox/MenuBtn")
                       ?? transform.Find("MenuBtn");
                if (btn != null) _mainMenuButton = btn.GetComponent<Button>();
            }

            if (_reviveButton == null)
            {
                var btn = transform.Find("DialogBox/ButtonsContainer/ReviveBtn");
                if (btn != null) _reviveButton = btn.GetComponent<Button>();
            }

            if (_bottomBadgeImage == null)
            {
                var badge = transform.Find("DialogBox/BottomBadge");
                if (badge != null) _bottomBadgeImage = badge.GetComponent<Image>();
            }
        }

        private void SubscribeButtons()
        {
            if (_retryButton != null) _retryButton.onClick.AddListener(OnRetry);
            if (_mainMenuButton != null) _mainMenuButton.onClick.AddListener(OnMainMenu);
            if (_reviveButton != null) _reviveButton.onClick.AddListener(OnRevive);
        }

        private void UnsubscribeButtons()
        {
            if (_retryButton != null) _retryButton.onClick.RemoveListener(OnRetry);
            if (_mainMenuButton != null) _mainMenuButton.onClick.RemoveListener(OnMainMenu);
            if (_reviveButton != null) _reviveButton.onClick.RemoveListener(OnRevive);
        }

        /// <summary>
        /// Displays the game over screen.
        /// </summary>
        public void Show()
        {
            if (_isShowing) return;
            _isShowing = true;
            AudioManager.Instance?.PlayPopupOpen();

            if (!gameObject.activeSelf)
            {
                gameObject.SetActive(true);
            }

            if (_canvasGroup == null)
            {
                AutoWire();
            }

            int level = MapSceneController.ActiveTest != null && LevelManager.HasInstance
                ? LevelManager.Instance.CurrentParams.Level
                : (DataManager.Instance?.PlayerData?.currentLevel ?? 1);

            if (_titleText != null && string.IsNullOrEmpty(_titleText.text))
            {
                _titleText.text = "GAME\nOVER";
            }

            if (_levelText != null)
            {
                _levelText.text = $"Level {level} Failed";
            }

            _awaitingAd = false;
            if (_reviveButton != null)
            {
                _reviveButton.gameObject.SetActive(GameManager.Instance != null && GameManager.Instance.CanRevive);
            }

            if (_canvasGroup != null)
            {
                _canvasGroup.interactable = true;
                _canvasGroup.blocksRaycasts = true;
                if (_fadeCoroutine != null) StopCoroutine(_fadeCoroutine);
                _fadeCoroutine = StartCoroutine(UIPopupAnimator.AnimateOpen(_dialogBox, _canvasGroup));
            }
        }

        /// <summary>
        /// Hides the game over overlay with elastic pop-out.
        /// </summary>
        /// <param name="instant">If true, snaps alpha immediately to 0.</param>
        public void Hide(bool instant = false)
        {
            bool closing = _isShowing && gameObject.activeInHierarchy;
            _isShowing = false;
            if (closing) AudioManager.Instance?.PlayPopupClose();
            if (_canvasGroup != null)
            {
                _canvasGroup.interactable = false;
            }

            if (_fadeCoroutine != null) StopCoroutine(_fadeCoroutine);

            if (instant)
            {
                if (_canvasGroup != null)
                {
                    _canvasGroup.alpha = 0f;
                    _canvasGroup.blocksRaycasts = false;
                }
                if (_dialogBox != null) _dialogBox.localScale = Vector3.one;
                gameObject.SetActive(false);
            }
            else
            {
                _fadeCoroutine = StartCoroutine(UIPopupAnimator.AnimateClose(_dialogBox, _canvasGroup, onComplete: () => gameObject.SetActive(false)));
            }
        }

        private void OnRetry()
        {
            AudioManager.Instance?.PlayButtonClick();
            InputManager.Instance?.BlockInput(0.35f);
            Hide(instant: true);
            LevelManager.Instance?.RetryLevel();
        }

        private void OnRevive()
        {
            if (_awaitingAd || !_isShowing || GameManager.Instance == null || !GameManager.Instance.CanRevive) return;
            AudioManager.Instance?.PlayButtonClick();
            var ads = ArrowSwarm.Ads.AdManager.Instance;
            if (ads == null) return;

            // Lock the panel while the ad is up so Retry/Main Menu cannot race the reward.
            _awaitingAd = true;
            if (_canvasGroup != null) _canvasGroup.interactable = false;
            ads.ShowRewardedAd(success =>
            {
                if (this == null) return;
                _awaitingAd = false;
                bool stillLost = _isShowing && GameManager.Instance != null && GameManager.Instance.CanRevive;
                if (!success || !stillLost)
                {
                    if (_isShowing && _canvasGroup != null) _canvasGroup.interactable = true;
                    return;
                }

                Hide();
                GameManager.Instance.TryRevive();
            });
        }

        private void OnMainMenu()
        {
            AudioManager.Instance?.PlayButtonClick();
            InputManager.Instance?.BlockInput(0.35f);
            Hide(instant: true);
            GameManager.Instance?.GoToMainMenu();
        }

        private IEnumerator FadeTo(float target)
        {
            while (_canvasGroup != null && Mathf.Abs(_canvasGroup.alpha - target) > 0.01f)
            {
                _canvasGroup.alpha = Mathf.MoveTowards(_canvasGroup.alpha, target, Time.unscaledDeltaTime * _fadeSpeed);
                yield return null;
            }
            if (_canvasGroup != null) _canvasGroup.alpha = target;
            _fadeCoroutine = null;

            if (target <= 0.01f)
            {
                if (_canvasGroup != null) _canvasGroup.blocksRaycasts = false;
                gameObject.SetActive(false);
            }
        }
    }
}
