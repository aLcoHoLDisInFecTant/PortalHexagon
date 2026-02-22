using UnityEngine;
using PortalHexagon.Core;
using PortalHexagon.Managers;
using UnityEngine.UI;

namespace PortalHexagon.Gameplay
{
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance;

        public int maxFuel = 10;
        public int currentFuel;
        private int startFuel;

        public int Fuel => currentFuel;

        public event System.Action<int> OnFuelChanged;

        public bool IsGameOver { get; private set; }

        // public HexGrid grid; // Removed
        public LevelManager levelManager; // Added
        public PlayerController player;

        // UI references (placeholder)
        // public Text fuelText; 

        void Awake()
        {
            if (Instance == null) 
            {
                Instance = this;
                // Capture initial fuel from Inspector setting
                startFuel = currentFuel;
            }
            else Destroy(gameObject);
        }

        void Start()
        {
            // StartGame(); // Call manually or by UI
        }

        public void StartGame()
        {
            // Use the initial fuel setting instead of maxFuel
            currentFuel = startFuel;
            IsGameOver = false;
            
            // Notify UI
            OnFuelChanged?.Invoke(currentFuel);
            
            // Setup Map
            // With Tilemap, we assume map is pre-built in editor.
            // We just need to find player start?
            // Player is already in scene, Start() in PlayerController snaps it.
        }

        public void RestartGame()
        {
            Debug.Log("Restarting Game...");
            StartGame();
            
            // Find UI Manager to reset UI if needed (hide game over panel)
            // Or better, trigger an event OnGameRestart
            PortalHexagon.UI.UIManager ui = FindObjectOfType<PortalHexagon.UI.UIManager>();
            if (ui != null)
            {
                if (ui.gameOverPanel != null)
                {
                    ui.gameOverPanel.SetActive(false);
                }
                // Force UI update to show fuel instead of "COMPLETE"
                ui.fuelText.text = $"Fuel: {currentFuel}";
            }
        }

        public void AddFuel(int amount)
        {
            currentFuel += amount;
            // Optional: Clamp to maxFuel if desired
            // currentFuel = Mathf.Min(currentFuel, maxFuel);
            Debug.Log($"Fuel Refilled: {currentFuel}");
            OnFuelChanged?.Invoke(currentFuel);
        }

        public bool ConsumeFuel(int amount)
        {
            if (currentFuel < amount)
            {
                Debug.Log("Not enough fuel!");
                return false;
            }

            currentFuel -= amount;
            Debug.Log($"Fuel Consumed: {currentFuel}");
            OnFuelChanged?.Invoke(currentFuel);
            
            // Check for Game Over logic if needed here, or let caller handle
            if (currentFuel <= 0)
            {
                // GameOver(false); // Optional: Trigger game over on 0 fuel?
                // Usually 0 fuel means you can't move anymore, effectively game over.
            }
            return true;
        }

        public void SetFuel(int amount)
        {
            currentFuel = amount;
            Debug.Log($"Fuel Reset to: {currentFuel}");
            OnFuelChanged?.Invoke(currentFuel);
        }

        public void GameOver(bool win)
        {
            IsGameOver = true;
            if (win)
            {
                Debug.Log("Victory!");
            }
            else
            {
                Debug.Log("Game Over!");
            }
        }
    }
}
