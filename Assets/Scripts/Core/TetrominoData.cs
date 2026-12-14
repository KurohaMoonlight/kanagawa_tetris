using System;
using UnityEngine;

namespace KanagawaTetris.Core
{
    public enum TetrominoType
    {
        I,
        O,
        T,
        S,
        Z,
        J,
        L
    }

    [Serializable]
    public struct TetrominoSpriteEntry
    {
        public TetrominoType type;
        public Sprite sprite;
    }

    /// <summary>
    /// Standard Super Rotation System (SRS) cell layouts and wall-kick tables
    /// in Unity 2D coordinates (+X right, +Y up).
    /// </summary>
    public static class TetrominoData
    {
        public static readonly TetrominoType[] AllTypes =
        {
            TetrominoType.I,
            TetrominoType.O,
            TetrominoType.T,
            TetrominoType.S,
            TetrominoType.Z,
            TetrominoType.J,
            TetrominoType.L
        };

        private static readonly Vector2Int[][] ICells =
        {
            new[] { new Vector2Int(-1, 0), new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(2, 0) },
            new[] { new Vector2Int(1, 1), new Vector2Int(1, 0), new Vector2Int(1, -1), new Vector2Int(1, -2) },
            new[] { new Vector2Int(-1, -1), new Vector2Int(0, -1), new Vector2Int(1, -1), new Vector2Int(2, -1) },
            new[] { new Vector2Int(0, 1), new Vector2Int(0, 0), new Vector2Int(0, -1), new Vector2Int(0, -2) }
        };

        private static readonly Vector2Int[] OCells =
        {
            new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(0, 1), new Vector2Int(1, 1)
        };

        private static readonly Vector2Int[] TSpawn = { new Vector2Int(-1, 0), new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(0, 1) };
        private static readonly Vector2Int[] SSpawn = { new Vector2Int(-1, 0), new Vector2Int(0, 0), new Vector2Int(0, 1), new Vector2Int(1, 1) };
        private static readonly Vector2Int[] ZSpawn = { new Vector2Int(-1, 1), new Vector2Int(0, 1), new Vector2Int(0, 0), new Vector2Int(1, 0) };
        private static readonly Vector2Int[] JSpawn = { new Vector2Int(-1, 1), new Vector2Int(-1, 0), new Vector2Int(0, 0), new Vector2Int(1, 0) };
        private static readonly Vector2Int[] LSpawn = { new Vector2Int(-1, 0), new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(1, 1) };

        // Wall kick order per transition: (fromRotation * 4 + toRotation)
        // Only +/- 1 transitions are used in standard SRS.
        private static readonly Vector2Int[][] StandardKicks =
        {
            new[] { new Vector2Int(0, 0), new Vector2Int(-1, 0), new Vector2Int(-1, 1), new Vector2Int(0, -2), new Vector2Int(-1, -2) }, // 0 -> 1
            new[] { new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(1, -1), new Vector2Int(0, 2), new Vector2Int(1, 2) },     // 1 -> 0
            new[] { new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(1, -1), new Vector2Int(0, 2), new Vector2Int(1, 2) },     // 1 -> 2
            new[] { new Vector2Int(0, 0), new Vector2Int(-1, 0), new Vector2Int(-1, 1), new Vector2Int(0, -2), new Vector2Int(-1, -2) }, // 2 -> 1
            new[] { new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(1, 1), new Vector2Int(0, -2), new Vector2Int(1, -2) },   // 2 -> 3
            new[] { new Vector2Int(0, 0), new Vector2Int(-1, 0), new Vector2Int(-1, -1), new Vector2Int(0, 2), new Vector2Int(-1, 2) },  // 3 -> 2
            new[] { new Vector2Int(0, 0), new Vector2Int(-1, 0), new Vector2Int(-1, -1), new Vector2Int(0, 2), new Vector2Int(-1, 2) },  // 3 -> 0
            new[] { new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(1, 1), new Vector2Int(0, -2), new Vector2Int(1, -2) }     // 0 -> 3
        };

        private static readonly Vector2Int[][] IKicks =
        {
            new[] { new Vector2Int(0, 0), new Vector2Int(-2, 0), new Vector2Int(1, 0), new Vector2Int(-2, -1), new Vector2Int(1, 2) },  // 0 -> 1
            new[] { new Vector2Int(0, 0), new Vector2Int(2, 0), new Vector2Int(-1, 0), new Vector2Int(2, 1), new Vector2Int(-1, -2) },  // 1 -> 0
            new[] { new Vector2Int(0, 0), new Vector2Int(-1, 0), new Vector2Int(2, 0), new Vector2Int(-1, 2), new Vector2Int(2, -1) },  // 1 -> 2
            new[] { new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(-2, 0), new Vector2Int(1, -2), new Vector2Int(-2, 1) },  // 2 -> 1
            new[] { new Vector2Int(0, 0), new Vector2Int(2, 0), new Vector2Int(-1, 0), new Vector2Int(2, 1), new Vector2Int(-1, -2) },  // 2 -> 3
            new[] { new Vector2Int(0, 0), new Vector2Int(-2, 0), new Vector2Int(1, 0), new Vector2Int(-2, -1), new Vector2Int(1, 2) },  // 3 -> 2
            new[] { new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(-2, 0), new Vector2Int(1, -2), new Vector2Int(-2, 1) },  // 3 -> 0
            new[] { new Vector2Int(0, 0), new Vector2Int(-1, 0), new Vector2Int(2, 0), new Vector2Int(-1, 2), new Vector2Int(2, -1) }   // 0 -> 3
        };

        private static readonly Vector2Int[] OKicks = { Vector2Int.zero };

        public static int NormalizeRotation(int rotationIndex)
        {
            int r = rotationIndex % 4;
            return r < 0 ? r + 4 : r;
        }

        public static void GetCells(TetrominoType type, int rotationIndex, Vector2Int[] buffer)
        {
            int rot = NormalizeRotation(rotationIndex);
            if (type == TetrominoType.I)
            {
                Array.Copy(ICells[rot], buffer, 4);
                return;
            }
            if (type == TetrominoType.O)
            {
                Array.Copy(OCells, buffer, 4);
                return;
            }

            Vector2Int[] spawn = type switch
            {
                TetrominoType.T => TSpawn,
                TetrominoType.S => SSpawn,
                TetrominoType.Z => ZSpawn,
                TetrominoType.J => JSpawn,
                TetrominoType.L => LSpawn,
                _ => TSpawn
            };

            for (int i = 0; i < 4; i++)
            {
                Vector2Int c = spawn[i];
                buffer[i] = rot switch
                {
                    0 => c,
                    1 => new Vector2Int(c.y, -c.x),
                    2 => new Vector2Int(-c.x, -c.y),
                    3 => new Vector2Int(-c.y, c.x),
                    _ => c
                };
            }
        }

        public static Vector2Int[] GetWallKicks(TetrominoType type, int fromRotation, int toRotation)
        {
            if (type == TetrominoType.O)
                return OKicks;

            int from = NormalizeRotation(fromRotation);
            int to = NormalizeRotation(toRotation);
            int index = GetTransitionIndex(from, to);
            if (index < 0)
                return OKicks;

            return type == TetrominoType.I ? IKicks[index] : StandardKicks[index];
        }

        private static int GetTransitionIndex(int from, int to)
        {
            if (from == 0 && to == 1) return 0;
            if (from == 1 && to == 0) return 1;
            if (from == 1 && to == 2) return 2;
            if (from == 2 && to == 1) return 3;
            if (from == 2 && to == 3) return 4;
            if (from == 3 && to == 2) return 5;
            if (from == 3 && to == 0) return 6;
            if (from == 0 && to == 3) return 7;
            return -1;
        }
    }
}
