using System.Collections.Generic;
using UnityEngine;

public class Crates : GameBase
{
    private readonly string[][] maps = {
        new [] {"#######","#     #","# @$. #","#     #","#######"},
        new [] {"########","#      #","# .  . #","# $$   #","# @    #","########"},
        new [] {"#########","#   #   #","# $ .   #","#   #   #","# @ $ . #","#       #","#########"}
    };
    private readonly Dictionary<Vector2Int, GameObject> boxes = new Dictionary<Vector2Int, GameObject>();
    private readonly HashSet<Vector2Int> walls = new HashSet<Vector2Int>();
    private readonly HashSet<Vector2Int> targets = new HashSet<Vector2Int>();
    private readonly Stack<State> history = new Stack<State>();
    private class State
    {
        public Vector2Int Player;
        public Vector2Int[] Boxes;
        public int Moves;
    }
    private GameObject player, board;
    private Vector2Int location;
    private int level, moves, width, height;
    private bool solved, allDone;
    private int BestMoves => PlayerPrefs.GetInt($"CircuitCrates.Level{level}.Best", 0);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot() => new GameObject("Circuit Crates").AddComponent<Crates>();

    private void Start()
    {
        SetupCamera(new Vector3(0, 12, 0), new Vector3(90, 0, 0), 5.3f);
        LoadLevel();
    }

    private Vector3 Position(Vector2Int cell, float elevation = 0.35f)
        => new Vector3(cell.x - (width - 1) / 2f, elevation, (height - 1) / 2f - cell.y);

    private void LoadLevel()
    {
        if (board != null) Destroy(board);
        board = new GameObject("Puzzle Board");
        board.transform.SetParent(transform);
        walls.Clear(); targets.Clear(); boxes.Clear(); history.Clear(); moves = 0; solved = false;
        string[] map = maps[level];
        width = map[0].Length; height = map.Length;
        View.orthographicSize = Mathf.Max(height / 2f + 1.4f, width / (2f * View.aspect) + 1.2f);
        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
        {
            Vector2Int cell = new Vector2Int(x, y);
            char symbol = map[y][x];
            GameObject tile = Shape(PrimitiveType.Cube, "Tile", Position(cell, -0.1f), new Vector3(0.96f, 0.15f, 0.96f), Ink * 2.5f);
            tile.transform.SetParent(board.transform);
            if (symbol == '#')
            {
                walls.Add(cell);
                Shape(PrimitiveType.Cube, "Wall", Position(cell, 0.3f), new Vector3(0.96f, 0.8f, 0.96f), new Color(.24f,.36f,.5f)).transform.SetParent(board.transform);
            }
            if (symbol == '.')
            {
                targets.Add(cell);
                Shape(PrimitiveType.Cylinder, "Goal", Position(cell, 0.02f), new Vector3(.72f,.06f,.72f), Cyan).transform.SetParent(board.transform);
            }
            if (symbol == '$') boxes[cell] = NewCrate(cell);
            if (symbol == '@')
            {
                location = cell;
                player = Shape(PrimitiveType.Sphere, "Technician", Position(cell), Vector3.one * .68f, Cyan);
                player.transform.SetParent(board.transform);
            }
        }
    }

    private GameObject NewCrate(Vector2Int cell)
    {
        GameObject box = Shape(PrimitiveType.Cube, "Crate", Position(cell), Vector3.one * .76f, Gold);
        box.transform.SetParent(board.transform);
        return box;
    }

    private bool Blocked(Vector2Int cell)
        => cell.x < 0 || cell.x >= width || cell.y < 0 || cell.y >= height || walls.Contains(cell);

    private void Move(Vector2Int direction)
    {
        Vector2Int next = location + direction;
        if (Blocked(next)) return;
        bool pushing = boxes.TryGetValue(next, out GameObject box);
        Vector2Int beyond = next + direction;
        if (pushing && (Blocked(beyond) || boxes.ContainsKey(beyond))) return;
        var snapshot = new Vector2Int[boxes.Count];
        boxes.Keys.CopyTo(snapshot, 0);
        history.Push(new State { Player = location, Boxes = snapshot, Moves = moves });
        if (pushing)
        {
            boxes.Remove(next); boxes[beyond] = box;
            box.transform.position = Position(beyond);
            box.GetComponent<Renderer>().material.color = targets.Contains(beyond) ? Cyan : Gold;
        }
        location = next; player.transform.position = Position(location); moves++;
        solved = targets.SetEquals(boxes.Keys);
        allDone = solved && level == maps.Length - 1;
        if (solved && (BestMoves == 0 || moves < BestMoves))
        {
            PlayerPrefs.SetInt($"CircuitCrates.Level{level}.Best", moves);
            PlayerPrefs.Save();
        }
    }

    private void Undo()
    {
        if (history.Count == 0) return;
        State state = history.Pop();
        foreach (GameObject crate in boxes.Values) Destroy(crate);
        boxes.Clear();
        foreach (Vector2Int cell in state.Boxes)
        {
            boxes[cell] = NewCrate(cell);
            boxes[cell].GetComponent<Renderer>().material.color = targets.Contains(cell) ? Cyan : Gold;
        }
        location = state.Player; moves = state.Moves;
        player.transform.position = Position(location);
        solved = allDone = false;
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.R)) { if (allDone) Restart(); else LoadLevel(); return; }
        if (Input.GetKeyDown(KeyCode.Z)) { Undo(); return; }
        if (solved && !allDone && Input.GetKeyDown(KeyCode.Return)) { level++; LoadLevel(); return; }
        if (solved) return;
        if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W)) Move(Vector2Int.down);
        else if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S)) Move(Vector2Int.up);
        else if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A)) Move(Vector2Int.left);
        else if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D)) Move(Vector2Int.right);
    }

    private void OnGUI()
    {
        BeginHUD("CIRCUIT CRATES", $"Level  {level + 1}/{maps.Length}    Moves  {moves}");
        GUI.Label(new Rect(30, 132, 430, 28), "WASD / arrows • Z undo • R reset • Enter next", Small);
        GUI.Label(new Rect(30, 160, 430, 28), BestMoves > 0 ? $"Best: {BestMoves} moves" : "Best: —", Small);
        if (allDone) EndScreen("Circuit complete", "All three puzzles solved.");
        else if (solved)
        {
            GUI.Box(new Rect(470, 16, 260, 90), "Grid restored!");
            if (GUI.Button(new Rect(490, 52, 220, 38), "Next level  [Enter]")) { level++; LoadLevel(); }
        }
    }
}
