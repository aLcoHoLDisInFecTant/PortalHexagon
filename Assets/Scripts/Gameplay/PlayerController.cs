using UnityEngine;
using PortalHexagon.Core;
using PortalHexagon.Managers; // Added namespace for LevelManager
using System.Collections.Generic;
using UnityEngine.InputSystem;

namespace PortalHexagon.Gameplay
{
    public class PlayerController : MonoBehaviour
    {
        // Replaced HexGrid with LevelManager
        public LevelManager levelManager;
        public GameManager gameManager;
        
        private Vector3Int currentCellPos;
        private bool isMoving = false;

        // Visual
        public float moveSpeed = 5f;

        private Vector3Int lastCheckpointPos;
        private int fuelAtCheckpoint;

        void Start()
        {
            gameManager = GameManager.Instance;
            levelManager = FindObjectOfType<LevelManager>();

            if (levelManager != null)
            {
                // Find spawn point: Start Tile
                Vector3Int? spawnPos = levelManager.GetStartTile();
                if (spawnPos.HasValue)
                {
                    currentCellPos = spawnPos.Value;
                }
                else
                {
                    // Fallback to current position
                    currentCellPos = levelManager.WorldToCell(transform.position);
                }
                lastCheckpointPos = currentCellPos; // Initialize checkpoint
                
                // Initialize fuel at start
                if (gameManager != null)
                {
                    fuelAtCheckpoint = gameManager.Fuel;
                }
                
                SnapToGrid();
            }
        }

        void SnapToGrid()
        {
            if (levelManager != null)
            {
                transform.position = levelManager.GetWorldPosition(currentCellPos);
            }
        }

        void Update()
        {
            if (isMoving) return;
            
            // Check for Restart (R) if Game Over
            if (gameManager != null && gameManager.IsGameOver)
            {
                if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
                {
                    RestartGame();
                }
                return;
            }

            // Normal Respawn (R) during gameplay
            if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
            {
                Respawn();
                return;
            }

            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            {
                HandleInput();
            }
        }

        void RestartGame()
        {
             Debug.Log("Restarting from PlayerController...");
             
             // Reset Game State FIRST to ensure fuel is maxed out
             if (gameManager != null)
             {
                 gameManager.RestartGame();
             }

             // Reset Player Position to Start
             if (levelManager != null)
             {
                 Vector3Int? spawnPos = levelManager.GetStartTile();
                 if (spawnPos.HasValue)
                 {
                     currentCellPos = spawnPos.Value;
                 }
                 else
                 {
                     currentCellPos = levelManager.WorldToCell(transform.position);
                 }
                 
                 lastCheckpointPos = currentCellPos;
                 
                 // IMPORTANT: Capture the RESET fuel value (maxFuel) as the new checkpoint fuel
                 if (gameManager != null) 
                 {
                     fuelAtCheckpoint = gameManager.Fuel;
                 }
                 
                 SnapToGrid();
             }
        }

        void Respawn()
        {
            if (gameManager == null) return;
            
            // Revert position
            currentCellPos = lastCheckpointPos;
            SnapToGrid();
            
            // Revert fuel
            gameManager.SetFuel(fuelAtCheckpoint);
            
            Debug.Log($"Respawned at {lastCheckpointPos}, Fuel reverted to {fuelAtCheckpoint}");
        }

        void HandleInput()
        {
            if (levelManager == null || Mouse.current == null) return;

            Vector2 mousePos = Mouse.current.position.ReadValue();
            Vector3 worldPoint = Camera.main.ScreenToWorldPoint(mousePos);
            // Ensure Z matches the grid's Z (usually 0) for WorldToCell to work correctly with 2D Tilemaps
            worldPoint.z = 0;
            
            Vector3Int targetCellPos = levelManager.WorldToCell(worldPoint);
            
            // Fix: Tilemaps might have Z position not at 0, but WorldToCell usually handles (x,y)
            // However, GetTileType might rely on Z being 0 if the Tilemap is on Z=0.
            // Let's force Z to 0 for the cell position just in case the conversion gave a weird Z
            targetCellPos.z = 0; 
            
            // Check if clicked cell is valid
            TileType type = levelManager.GetTileType(targetCellPos);
            
            Debug.Log($"Clicked: {worldPoint} -> Cell: {targetCellPos} -> Type: {type}");

            // Allow move to Map, Start, Fuel, Final
            if (type == TileType.Map || type == TileType.Start || type == TileType.Fuel || type == TileType.Final)
            {
                TryMove(targetCellPos);
            }
        }

        void OnMoveComplete(Vector3Int newPos)
        {
            // Check Tile Type events
            TileType type = levelManager.GetTileType(newPos);
            
            if (type == TileType.Fuel)
            {
                // Refill Fuel +3
                if (gameManager != null)
                {
                    gameManager.AddFuel(3);
                    // Update Checkpoint AFTER adding fuel
                    lastCheckpointPos = newPos;
                    fuelAtCheckpoint = gameManager.Fuel;
                }
                Debug.Log($"Checkpoint Reached! Fuel +3. Saved Fuel: {fuelAtCheckpoint}");
            }
            else if (type == TileType.Start)
            {
                 // Also treat Start as a checkpoint if revisited?
                 // Usually Start is just initial spawn.
            }
            else if (type == TileType.Final)
            {
                // Game Over / Win
                if (gameManager != null)
                {
                    gameManager.GameOver(true); // Assuming true means Win
                }
                Debug.Log("Level Complete!");
            }
        }

        // Modified MoveTo to call OnMoveComplete
        void MoveTo(Vector3Int targetPos)
        {
            if (gameManager != null)
            {
                if (!gameManager.ConsumeFuel(1)) return; // Check fuel before moving
            }

            // Simple teleport for now, or tween
            currentCellPos = targetPos;
            SnapToGrid();
            
            OnMoveComplete(targetPos);

            if (gameManager != null)
            {
                Debug.Log($"Player moved to {targetPos}. Remaining Fuel: {gameManager.Fuel}");
            }
        }

        public void SetStartPosition(Vector3Int cellPos)
        {
            currentCellPos = cellPos;
            SnapToGrid();
        }

        void TryMove(Vector3Int targetCellPos)
        {
            if (targetCellPos == currentCellPos) return;

            // Get World Positions
            Vector3 startWorld = levelManager.GetWorldPosition(currentCellPos);
            Vector3 targetWorld = levelManager.GetWorldPosition(targetCellPos);

            // Draw debug line
            Debug.DrawLine(startWorld, targetWorld, Color.red, 2.0f);

            // Calculate Distance
            float dist = Vector3.Distance(startWorld, targetWorld);
            
            // For Unity's Flat Top Hex Grid:
            // If Tile Size (X, Y) is (1, 1), the distance between vertical neighbors is 1.
            // But distance between diagonal neighbors is sqrt(3)/2 * Y + X/2... wait.
            // Actually, in a standard packed hex grid:
            // Distance is usually 1 (if "Radius" is 1) or sqrt(3) (if "Height" is 2).
            
            // Based on user log: Dist=0.8660132 which is exactly sqrt(3)/2.
            // This means the grid is likely using a standard Hex Layout where height or width is 1.
            
            // Let's make the tolerance much more flexible to catch 0.866 ~ 1.0 range
            // We can check if distance is within a "Neighbor Range"
            
            float baseScale = levelManager.gridScale; // 1
            float distRatio = dist / baseScale;
            
            Debug.Log($"TryMove World: Start={startWorld}, Target={targetWorld}, Dist={dist}, Ratio={distRatio}");

            // 1. Neighbor Move
            // Accept roughly 0.85 to 1.15 times the scale
            if (distRatio >= 0.85f && distRatio <= 1.15f)
            {
                Debug.Log("Valid Move: Neighbor (World Dist)");
                MoveTo(targetCellPos);
                return;
            }

            // 2. Portal Jump
            // Jump distance should be roughly double the neighbor distance
            // So Ratio should be around 1.7 ~ 2.3
            
            // Midpoint in world space
            Vector3 midPoint = (startWorld + targetWorld) / 2f;
            
            // Check what tile is at midpoint
            Vector3Int midCell = levelManager.WorldToCell(midPoint);
            // Force Z=0 for safety
            midCell.z = 0; 
            
            TileType midType = levelManager.GetTileType(midCell);
            Debug.Log($"Check Jump World: MidPoint={midPoint}, MidCell={midCell}, MidType={midType}");

            if (midType == TileType.Portal)
            {
                // Verify Midpoint Centering (Symmetry Check)
                // The geometric midpoint of Start and Target must align with the Portal Tile's center.
                // This implicitly forbids "odd" jumps (like 1->4) where midpoint is on an edge.
                Vector3 midTileCenter = levelManager.GetWorldPosition(midCell);
                // Use the same tolerance as neighbor check (10% of scale)
                float neighborDist = levelManager.gridScale;
                float tolerance = neighborDist * 0.1f;
                
                float midOffset = Vector3.Distance(midPoint, midTileCenter);
                
                Debug.Log($"Jump Check: MidPoint={midPoint}, TileCenter={midTileCenter}, Offset={midOffset}, Tolerance={tolerance}");

                if (midOffset <= tolerance)
                {
                    // Verify Jump Distance (must be at least jumping OVER the portal, so distRatio >= 1.5)
                    // We removed the upper limit to allow long distance symmetric jumps.
                    if (distRatio >= 1.5f)
                    {
                        Debug.Log($"Valid Move: Portal Jump (World Dist, Ratio={distRatio})");
                        MoveTo(targetCellPos);
                    }
                    else
                    {
                        Debug.Log($"Invalid Jump: Distance Ratio {distRatio} too short (Must be >= 1.5).");
                    }
                }
                else
                {
                     Debug.Log($"Invalid Jump: Midpoint off-center by {midOffset} (Tolerance: {tolerance}). Not a symmetric jump.");
                }
            }
            else
            {
                Debug.Log("Invalid Move: Not neighbor and midpoint is not Portal.");
            }
        }
    }
}
