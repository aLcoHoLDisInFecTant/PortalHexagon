using UnityEngine;
using UnityEngine.UI;
using TMPro;
using PortalHexagon.Gameplay;

namespace PortalHexagon.UI
{
    public class UIManager : MonoBehaviour
    {
        [Header("UI References")]
        public TextMeshProUGUI fuelText;
        public GameObject gameOverPanel;
        public TextMeshProUGUI gameOverText;

        void Start()
        {
            if (GameManager.Instance != null)
            {
                // Subscribe to events
                GameManager.Instance.OnFuelChanged += UpdateFuelUI;
                
                // Initialize UI
                UpdateFuelUI(GameManager.Instance.Fuel);
            }
            
            if (gameOverPanel != null) gameOverPanel.SetActive(false);
        }

        void OnDestroy()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnFuelChanged -= UpdateFuelUI;
            }
        }

        void UpdateFuelUI(int currentFuel)
        {
            if (GameManager.Instance != null && GameManager.Instance.IsGameOver) return;
            
            if (fuelText != null)
            {
                fuelText.text = $"Fuel: {currentFuel}";
            }
        }

        // Can be called by GameManager or observed event
        public void ShowGameOver(bool win)
        {
            if (win && fuelText != null)
            {
                fuelText.text = "COMPLETE";
            }

            if (gameOverPanel != null)
            {
                gameOverPanel.SetActive(true);
                if (gameOverText != null)
                {
                    gameOverText.text = win ? "VICTORY!" : "GAME OVER";
                }
            }
        }
    }
}
