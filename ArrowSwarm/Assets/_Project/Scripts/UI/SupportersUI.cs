namespace ArrowSwarm.UI
{
    using System.Text;
    using ArrowSwarm.Audio;
    using TMPro;
    using UnityEngine;
    using UnityEngine.UI;

    /// <summary>
    /// Supporters / testers credits (opened from Settings). Names are authored in the Inspector and split across
    /// the column texts in order; back and close return to Settings.
    /// </summary>
    public class SupportersUI : MonoBehaviour, IAnimatedMenuPanel
    {
        [Header("Pop-in")]
        [SerializeField] private RectTransform _dialogBox;
        [SerializeField] private CanvasGroup _canvasGroup;
        private readonly MenuPanelTransition _transition = new MenuPanelTransition();

        [SerializeField] private string[] _names = new string[0];
        [SerializeField] private TextMeshProUGUI[] _columns = new TextMeshProUGUI[0];
        [SerializeField] private Button _backButton;
        [SerializeField] private Button _closeButton;
        [SerializeField] private GameObject _returnPanel;

        private void Awake()
        {
            if (_backButton != null) _backButton.onClick.AddListener(Return);
            if (_closeButton != null) _closeButton.onClick.AddListener(Return);
        }

        private void OnEnable() => Fill();

        private void OnDisable() => _transition.Reset(this);

        /// <summary>Activates the panel with the shared menu pop-in.</summary>
        public void Show()
        {
            gameObject.SetActive(true);
            _transition.Open(this, _dialogBox, _canvasGroup);
        }

        /// <summary>Plays the pop-out, then deactivates.</summary>
        public bool CloseAnimated(System.Action onClosed) => _transition.Close(this, _dialogBox, _canvasGroup, onClosed);

        /// <summary>Writes the names into the columns, top to bottom then left to right.</summary>
        public void Fill()
        {
            if (_columns == null || _columns.Length == 0 || _names == null) return;
            int perColumn = Mathf.CeilToInt(_names.Length / (float)_columns.Length);
            var builder = new StringBuilder();
            for (int c = 0; c < _columns.Length; c++)
            {
                if (_columns[c] == null) continue;
                builder.Length = 0;
                for (int i = c * perColumn; i < Mathf.Min(_names.Length, (c + 1) * perColumn); i++)
                {
                    if (builder.Length > 0) builder.Append('\n');
                    builder.Append(_names[i]);
                }
                _columns[c].text = builder.ToString();
            }
        }

        private void Return()
        {
            AudioManager.Instance?.PlayButtonClick();
            var menu = FindFirstObjectByType<MainMenuUI>();
            if (menu == null) { gameObject.SetActive(false); return; }
            if (_returnPanel != null) menu.OpenPanel(_returnPanel); else menu.BackToMain();
        }
    }
}
