namespace ArrowSwarm.UI
{
    using ArrowSwarm.Audio;
    using UnityEngine;
    using UnityEngine.UI;

    /// <summary>Opens another main-menu panel (e.g. Shop or Supporters from Settings) through MainMenuUI.</summary>
    [RequireComponent(typeof(Button))]
    public class PanelLinkButton : MonoBehaviour
    {
        [SerializeField] private GameObject _targetPanel;

        private void Awake() => GetComponent<Button>().onClick.AddListener(Open);

        private void Open()
        {
            AudioManager.Instance?.PlayButtonClick();
            var menu = FindFirstObjectByType<MainMenuUI>();
            if (menu != null && _targetPanel != null) menu.OpenPanel(_targetPanel);
        }
    }
}
