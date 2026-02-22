using UnityEngine;
using UnityEngine.Tilemaps;
using System.Collections.Generic;
using PortalHexagon.Core;

namespace PortalHexagon.Managers
{
    public enum TileType
    {
        None,
        Map,    // Walkable, can stay
        Portal, // Jump point, cannot stay
        Stone,  // Obstacle, cannot enter
        Start,  // Player Spawn point, acts like Map
        Fuel,   // Fuel refill + Checkpoint, acts like Map
        Final   // Game End, acts like Map
    }

    public class LevelManager : MonoBehaviour
    {
        [Header("Tilemap Reference")]
        public Tilemap tilemap;
        
        [Header("Grid Settings")]
        public bool isFlatTopped = true; // Match Unity Grid Setting
        
        [Tooltip("Scale factor for sparse grids (e.g., if tiles are placed 7 units apart, set to 7)")]
        public int gridScale = 1;

        [Header("Tile Configuration")]
        // User drags Tile assets here to define types
        public List<TileBase> mapTiles;
        public List<TileBase> portalTiles;
        public List<TileBase> stoneTiles;
        public List<TileBase> startTiles;
        public List<TileBase> fuelTiles;
        public List<TileBase> finalTiles;

        // Cache for fast lookup
        private Dictionary<TileBase, TileType> tileTypeCache;

        private void Awake()
        {
            BuildTileCache();
            // Optional: Auto-detect scale? No, better manual.
        }

        private void BuildTileCache()
        {
            tileTypeCache = new Dictionary<TileBase, TileType>();

            foreach (var t in mapTiles) if (t != null) tileTypeCache[t] = TileType.Map;
            foreach (var t in portalTiles) if (t != null) tileTypeCache[t] = TileType.Portal;
            foreach (var t in stoneTiles) if (t != null) tileTypeCache[t] = TileType.Stone;
            foreach (var t in startTiles) if (t != null) tileTypeCache[t] = TileType.Start;
            foreach (var t in fuelTiles) if (t != null) tileTypeCache[t] = TileType.Fuel;
            foreach (var t in finalTiles) if (t != null) tileTypeCache[t] = TileType.Final;
        }

        public TileType GetTileType(Vector3Int cellPos)
        {
            if (tilemap == null) return TileType.None;

            TileBase tile = tilemap.GetTile(cellPos);
            if (tile == null)
            {
                Debug.Log($"GetTileType({cellPos}): Tile is null.");
                return TileType.None;
            }

            if (tileTypeCache.TryGetValue(tile, out TileType type))
            {
                Debug.Log($"GetTileType({cellPos}): Found in cache -> {type} (Tile: {tile.name})");
                return type;
            }
            
            // Fallback: Check name if not in list (optional, for convenience)
            string lowerName = tile.name.ToLower();
            Debug.Log($"GetTileType({cellPos}): Checking Name Fallback for '{tile.name}'");

            if (lowerName.Contains("start")) return TileType.Start;
            if (lowerName.Contains("fuel")) return TileType.Fuel;
            if (lowerName.Contains("final") || lowerName.Contains("end")) return TileType.Final;
            if (lowerName.Contains("map")) return TileType.Map;
            if (lowerName.Contains("portal")) return TileType.Portal;
            if (lowerName.Contains("stone") || lowerName.Contains("wall")) return TileType.Stone;

            Debug.Log($"GetTileType({cellPos}): Fallback failed for '{tile.name}' -> None");
            return TileType.None;
        }

        public Vector3 GetWorldPosition(Vector3Int cellPos)
        {
            if (tilemap == null) return Vector3.zero;
            return tilemap.GetCellCenterWorld(cellPos);
        }

        public Vector3Int WorldToCell(Vector3 worldPos)
        {
            if (tilemap == null) return Vector3Int.zero;
            return tilemap.WorldToCell(worldPos);
        }

        // Convert Unity Cell to Cube Coordinates
        public HexCoordinates GetHexCoordinates(Vector3Int cellPos)
        {
            if (gridScale > 1)
            {
                // Normalize sparse coordinates to compact logic coordinates
                return HexCoordinates.FromUnityCell(new Vector3Int(cellPos.x / gridScale, cellPos.y / gridScale, 0), isFlatTopped);
            }
            return HexCoordinates.FromUnityCell(cellPos, isFlatTopped);
        }

        // Convert Cube Coordinates to Unity Cell
        public Vector3Int GetUnityCell(HexCoordinates hex)
        {
            Vector3Int compact = hex.ToUnityCell(isFlatTopped);
            if (gridScale > 1)
            {
                // Expand logic coordinates back to sparse grid
                return compact * gridScale;
            }
            return compact;
        }

        public Vector3Int? GetStartTile()
        {
            if (tilemap == null) return null;

            BoundsInt bounds = tilemap.cellBounds;

            // Iterate to find the first tile of type Start
            foreach (var pos in bounds.allPositionsWithin)
            {
                if (GetTileType(pos) == TileType.Start)
                {
                    return pos;
                }
            }
            return null;
        }

        public Vector3Int? GetFinalTile()
        {
            if (tilemap == null) return null;

            BoundsInt bounds = tilemap.cellBounds;

            foreach (var pos in bounds.allPositionsWithin)
            {
                if (GetTileType(pos) == TileType.Final)
                {
                    return pos;
                }
            }
            return null;
        }
    }
}
