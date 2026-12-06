using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace DroneCombat
{
    /// <summary>
    /// Tracks mission objectives (enemies and targets), drone health HUD, and win/loss/restart state.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("UI References")]
        [SerializeField] private Text enemiesText;
        [SerializeField] private Text targetsText;
        [SerializeField] private Text statusText;
        [SerializeField] private Slider healthSlider;
        [SerializeField] private Text healthValueText;

        private int remainingEnemies;
        private int remainingTargets;
        private bool gameEnded;
        private Health playerHealth;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void Start()
        {
            RefreshCountsFromScene();

            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
            {
                playerHealth = player.GetComponent<Health>();
                if (playerHealth != null)
                {
                    playerHealth.OnHealthChanged += HandlePlayerHealthChanged;
                    playerHealth.OnDied += HandlePlayerDied;
                    HandlePlayerHealthChanged(playerHealth.CurrentHealth, playerHealth.MaxHealth);
                }
            }

            if (statusText != null)
            {
                statusText.gameObject.SetActive(false);
            }

            UpdateObjectiveUI();
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.R))
            {
                RestartScene();
            }
        }

        private void OnDestroy()
        {
            if (playerHealth != null)
            {
                playerHealth.OnHealthChanged -= HandlePlayerHealthChanged;
                playerHealth.OnDied -= HandlePlayerDied;
            }
        }

        public void RefreshCountsFromScene()
        {
            remainingEnemies = FindObjectsByType<EnemyAI>(FindObjectsSortMode.None).Length;
            GameObject[] targetObjects = GameObject.FindGameObjectsWithTag("Target");
            remainingTargets = targetObjects.Length;
            UpdateObjectiveUI();
        }

        public void NotifyEnemyDestroyed()
        {
            remainingEnemies = Mathf.Max(0, remainingEnemies - 1);
            UpdateObjectiveUI();
            CheckVictory();
        }

        public void NotifyTargetDestroyed()
        {
            remainingTargets = Mathf.Max(0, remainingTargets - 1);
            UpdateObjectiveUI();
            CheckVictory();
        }

        private void HandlePlayerHealthChanged(float current, float max)
        {
            if (healthSlider != null)
            {
                healthSlider.maxValue = max;
                healthSlider.value = current;
            }

            if (healthValueText != null)
            {
                healthValueText.text = $"DRONE HP: {Mathf.CeilToInt(current)} / {Mathf.CeilToInt(max)}";
            }
        }

        private void HandlePlayerDied(Health _)
        {
            if (gameEnded)
                return;

            gameEnded = true;
            ShowStatus("DRONE DESTROYED\nPress [R] to Restart", new Color(1f, 0.3f, 0.3f));
        }

        private void CheckVictory()
        {
            if (gameEnded)
                return;

            if (remainingEnemies <= 0 && remainingTargets <= 0)
            {
                gameEnded = true;
                ShowStatus("MISSION COMPLETE!\nAll Enemies & Targets Destroyed\nPress [R] to Restart", new Color(0.3f, 1f, 0.45f));
            }
        }

        private void ShowStatus(string message, Color color)
        {
            if (statusText == null)
                return;

            statusText.text = message;
            statusText.color = color;
            statusText.gameObject.SetActive(true);
        }

        private void UpdateObjectiveUI()
        {
            if (enemiesText != null)
            {
                enemiesText.text = $"Enemies Remaining: {remainingEnemies}";
            }

            if (targetsText != null)
            {
                targetsText.text = $"Targets Remaining: {remainingTargets}";
            }
        }

        public void RestartScene()
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }
}

