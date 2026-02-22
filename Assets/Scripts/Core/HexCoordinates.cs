using UnityEngine;
using System;

namespace PortalHexagon.Core
{
    [System.Serializable]
    public struct HexCoordinates : IEquatable<HexCoordinates>
    {
        [SerializeField]
        private int q, r;

        // Q + R + S = 0
        public int Q => q;
        public int R => r;
        public int S => -q - r;

        public HexCoordinates(int q, int r)
        {
            this.q = q;
            this.r = r;
        }

        public HexCoordinates(int q, int r, int s)
        {
            this.q = q;
            this.r = r;
            if (q + r + s != 0)
            {
                Debug.LogError($"Invalid HexCoordinates: {q}, {r}, {s}. Sum must be 0.");
            }
        }

        // Unity's default hex grid is usually Pointy-Topped (Odd-R) or Flat-Topped (Odd-Q)
        // Let's implement both for flexibility.
        
        public static HexCoordinates FromUnityCell(Vector3Int cell, bool isFlatTopped = true)
        {
            int q, r;
            if (isFlatTopped) // Odd-Q
            {
                q = cell.x;
                r = cell.y - (cell.x - (cell.x & 1)) / 2;
            }
            else // Odd-R (Pointy Topped)
            {
                q = cell.x - (cell.y - (cell.y & 1)) / 2;
                r = cell.y;
            }
            return new HexCoordinates(q, r);
        }

        public Vector3Int ToUnityCell(bool isFlatTopped = true)
        {
            int col, row;
            if (isFlatTopped) // Odd-Q
            {
                col = q;
                row = r + (q - (q & 1)) / 2;
            }
            else // Odd-R
            {
                col = q + (r - (r & 1)) / 2;
                row = r;
            }
            return new Vector3Int(col, row, 0);
        }

        public static HexCoordinates FromOffsetCoordinates(int x, int y)
        {
            // Conversion from Offset (Odd-R or Even-R) to Axial
            // Assuming Pointy Topped, Odd-R (Unity default for 2D Hex Tilemaps usually)
            // But for custom logic, we stick to pure math.
            // Let's implement axial directly.
            return new HexCoordinates(x - (y - (y & 1)) / 2, y);
        }

        public static HexCoordinates FromPosition(Vector3 position)
        {
            float x = position.x;
            float y = position.y; // Assuming 2D plane (x,y)
            // Need grid size constants here usually, but let's keep it abstract.
            // Placeholder for now.
            return new HexCoordinates(0, 0); 
        }

        public int DistanceTo(HexCoordinates other)
        {
            return (Mathf.Abs(q - other.q) + Mathf.Abs(r - other.r) + Mathf.Abs(S - other.S)) / 2;
        }

        // Vector operations
        public static HexCoordinates operator +(HexCoordinates a, HexCoordinates b)
        {
            return new HexCoordinates(a.q + b.q, a.r + b.r);
        }

        public static HexCoordinates operator -(HexCoordinates a, HexCoordinates b)
        {
            return new HexCoordinates(a.q - b.q, a.r - b.r);
        }
        
        public static HexCoordinates operator *(HexCoordinates a, int scalar)
        {
            return new HexCoordinates(a.q * scalar, a.r * scalar);
        }

        public bool Equals(HexCoordinates other)
        {
            return q == other.q && r == other.r;
        }

        public override string ToString()
        {
            return $"({q}, {r}, {S})";
        }
    }
}
