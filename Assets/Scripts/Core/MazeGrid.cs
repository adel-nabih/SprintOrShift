using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// SPRINT OR SHIFT - the maze as a grid, for anything that has to find its way
/// around it (the Watcher).
///
/// The level builder copies the text layout in here, so this always matches the
/// walls that were placed. Row 0 is the north (far) end; one cell = cellSize metres.
/// Only permanent walls ('#' and sign walls) block the way. Purple shifting walls
/// do NOT: the Watcher is a nightmare, and it walks through them.
/// </summary>
public class MazeGrid : MonoBehaviour
{
    [Tooltip("Copied from the level layout by the builder. '#' and digits are walls.")]
    public string[] layout;
    public float cellSize = 4f;

    public int Rows => layout.Length;
    public int Cols => layout[0].Length;

    static readonly Vector2Int[] Steps = { Vector2Int.up, Vector2Int.right, Vector2Int.down, Vector2Int.left };

    /// <summary>Flooded cell ('w'): walkable, but slow.</summary>
    public bool IsWater(Vector2Int cell) =>
        cell.x >= 0 && cell.y >= 0 && cell.x < Rows && cell.y < Cols && layout[cell.x][cell.y] == 'w';

    public bool IsWalkable(Vector2Int cell)
    {
        if (cell.x < 0 || cell.y < 0 || cell.x >= Rows || cell.y >= Cols) return false;
        char ch = layout[cell.x][cell.y];
        return ch != '#' && ch != 'l' && !char.IsDigit(ch); // 'l' = lava (Hell): see across, can't cross
    }

    /// <summary>World position (floor height) of a cell's centre. x = row, y = column.</summary>
    public Vector3 CellToWorld(Vector2Int cell) =>
        transform.position + new Vector3(cell.y * cellSize, 0f, (Rows - 1 - cell.x) * cellSize);

    public Vector2Int WorldToCell(Vector3 world)
    {
        Vector3 local = world - transform.position;
        int col = Mathf.RoundToInt(local.x / cellSize);
        int row = Rows - 1 - Mathf.RoundToInt(local.z / cellSize);
        return new Vector2Int(row, col);
    }

    /// <summary>
    /// Shortest walk from one cell to another (breadth-first search over the grid).
    /// Fills 'path' with the cells to visit after 'from', ending at 'to'. False if unreachable.
    /// </summary>
    public bool FindPath(Vector2Int from, Vector2Int to, List<Vector2Int> path)
    {
        path.Clear();
        if (!IsWalkable(from) || !IsWalkable(to)) return false;
        if (from == to) return true;

        var cameFrom = new Dictionary<Vector2Int, Vector2Int> { [from] = from };
        var queue = new Queue<Vector2Int>();
        queue.Enqueue(from);

        while (queue.Count > 0)
        {
            Vector2Int current = queue.Dequeue();
            if (current == to) break;
            foreach (Vector2Int step in Steps)
            {
                Vector2Int next = current + step;
                if (!IsWalkable(next) || cameFrom.ContainsKey(next)) continue;
                cameFrom[next] = current;
                queue.Enqueue(next);
            }
        }

        if (!cameFrom.ContainsKey(to)) return false;
        for (Vector2Int c = to; c != from; c = cameFrom[c]) path.Add(c);
        path.Reverse();
        return true;
    }
}
