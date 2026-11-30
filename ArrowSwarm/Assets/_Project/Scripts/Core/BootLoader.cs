namespace ArrowSwarm.Core
{
    using System.Collections;
    using ArrowSwarm.UI;
    using UnityEngine;
    using UnityEngine.SceneManagement;

    /// <summary>
    /// Boot scene loader. Initializes core systems, coordinates the animated
    /// BootLoadingUI progress, and seamlessly transitions into MainMenuScene or GameScene.
    /// </summary>
    public class BootLoader : MonoBehaviour
    {
        [SerializeField] private GameObject _coreManagersPrefab;
        [SerializeField] private BootLoadingUI _loadingUI;
        [SerializeField] private BootSplashOverlay _splashOverlay;

        private void Awake()
        {
            // Eagerly resolve localization so saved language is active before UI displays
            var loc = ArrowSwarm.Localization.LocalizationManager.Instance;
        }

        private void Start()
        {
            // Ensure CoreManagers are instantiated
            if (_coreManagersPrefab != null && Object.FindFirstObjectByType<GameManager>() == null)
            {
                var go = Instantiate(_coreManagersPrefab);
                DontDestroyOnLoad(go);
            }

            if (_loadingUI == null)
            {
                _loadingUI = Object.FindFirstObjectByType<BootLoadingUI>();
            }

#if UNITY_ANDROID && !UNITY_EDITOR
            _ = Data.PlayGamesProgressSync.Instance;
#endif

            if (_splashOverlay != null && _splashOverlay.isActiveAndEnabled)
            {
                _splashOverlay.Play(BeginLoading);
            }
            else
            {
                BeginLoading();
            }
        }

        private void BeginLoading()
        {
            if (_loadingUI != null)
            {
                _loadingUI.StartLoading(OnLoadingCompleted);
            }
            else
            {
                StartCoroutine(FallbackLoadRoutine());
            }
        }

        private const float MaxInitialUpdateWaitSeconds = 2.5f;
        private const float MaxInitialRestoreWaitSeconds = 3f;

        private void OnLoadingCompleted()
        {
            StartCoroutine(ProceedAfterUpdateGateRoutine());
        }

        private IEnumerator ProceedAfterUpdateGateRoutine()
        {
            if (AppUpdateManager.HasInstance)
            {
                float waited = 0f;
                while (!AppUpdateManager.Instance.HasCompletedInitialCheck && waited < MaxInitialUpdateWaitSeconds)
                {
                    waited += Time.unscaledDeltaTime;
                    yield return null;
                }

                // Never transition into gameplay/menu while a mandatory Google Play update is blocking.
                while (AppUpdateManager.HasInstance && AppUpdateManager.Instance.IsUpdateBlocking)
                {
                    yield return null;
                }
            }

            float restoreWait = 0f;
            while (Data.PlayGamesProgressSync.HasInstance &&
                   !Data.PlayGamesProgressSync.Instance.InitialAttemptComplete &&
                   restoreWait < MaxInitialRestoreWaitSeconds)
            {
                restoreWait += Time.unscaledDeltaTime;
                yield return null;
            }

            TransitionToNextScene();
        }

        private void TransitionToNextScene()
        {
            string targetScene = "MainMenuScene";
            if (Data.DataManager.Instance != null && !Data.DataManager.Instance.IsTutorialCompleted)
            {
                Data.DataManager.Instance.SetCurrentLevel(1);
                targetScene = "GameScene";
            }
            else
            {
                GameManager.Instance?.SetState(GameState.Menu);
            }

            if (SceneTransitionManager.Instance != null)
            {
                SceneTransitionManager.Instance.LoadScene(targetScene);
            }
            else
            {
                SceneManager.LoadScene(targetScene);
            }
        }

        private IEnumerator FallbackLoadRoutine()
        {
            yield return new WaitForSeconds(1.0f);
            OnLoadingCompleted();
        }
    }
}
