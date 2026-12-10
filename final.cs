using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;

public interface IMazePathfinder
{
    string Name { get; }
    List<(int r, int c)>? FindPath(char[,] grid, int startR, int startC, int goalR, int goalC);
}

public class BfsPathfinder : IMazePathfinder
{
    public string Name => "BFS";

    public List<(int r, int c)>? FindPath(char[,] grid, int startR, int startC, int goalR, int goalC)
    {
        int rows = grid.GetLength(0);
        int cols = grid.GetLength(1);

        bool[,] visited = new bool[rows, cols];
        (int r, int c)[,] parent = new (int, int)[rows, cols];

        Queue<(int r, int c)> queue = new Queue<(int, int)>();
        queue.Enqueue((startR, startC));
        visited[startR, startC] = true;
        parent[startR, startC] = (-1, -1);

        int[] dr = { -1, 1, 0, 0 };
        int[] dc = { 0, 0, 1, -1 };

        while (queue.Count > 0)
        {
            var (r, c) = queue.Dequeue();

            if (r == goalR && c == goalC)
                return ReconstructPath(parent, goalR, goalC);

            for (int i = 0; i < 4; i++)
            {
                int nr = r + dr[i];
                int nc = c + dc[i];

                if (nr >= 0 && nr < rows && nc >= 0 && nc < cols &&
                    !visited[nr, nc] && grid[nr, nc] != '#')
                {
                    visited[nr, nc] = true;
                    parent[nr, nc] = (r, c);
                    queue.Enqueue((nr, nc));
                }
            }
        }

        return null;
    }

    private static List<(int r, int c)> ReconstructPath((int r, int c)[,] parent, int goalR, int goalC)
    {
        List<(int r, int c)> path = new List<(int r, int c)>();
        int cr = goalR, cc = goalC;

        while (cr != -1 && cc != -1)
        {
            path.Add((cr, cc));
            var p = parent[cr, cc];
            cr = p.r;
            cc = p.c;
        }

        path.Reverse();
        return path;
    }
}

internal sealed class IntMinHeap
{
    private readonly int[] _nodes;
    private readonly int[] _f;
    private readonly int[] _h;
    private readonly int[] _pos;
    private int _count;

    public IntMinHeap(int capacity)
    {
        _nodes = new int[capacity];
        _f = new int[capacity];
        _h = new int[capacity];
        _pos = new int[capacity];
        Array.Fill(_pos, -1);
    }

    public int Count => _count;

    public void EnqueueOrDecrease(int node, int f, int h)
    {
        int i = _pos[node];
        if (i >= 0)
        {
            if (f > _f[i] || (f == _f[i] && h >= _h[i]))
                return;

            _f[i] = f;
            _h[i] = h;
            SiftUp(i);
            return;
        }

        i = _count++;
        _nodes[i] = node;
        _f[i] = f;
        _h[i] = h;
        _pos[node] = i;
        SiftUp(i);
    }

    public int Dequeue()
    {
        int root = _nodes[0];
        _count--;

        int lastNode = _nodes[_count];
        int lastF = _f[_count];
        int lastH = _h[_count];
        _pos[root] = -1;

        if (_count > 0)
        {
            _nodes[0] = lastNode;
            _f[0] = lastF;
            _h[0] = lastH;
            _pos[lastNode] = 0;
            SiftDown(0);
        }

        return root;
    }

    private void SiftUp(int i)
    {
        int node = _nodes[i];
        int f = _f[i];
        int h = _h[i];

        while (i > 0)
        {
            int p = (i - 1) / 2;
            if (!Less(f, h, _f[p], _h[p]))
                break;

            _nodes[i] = _nodes[p];
            _f[i] = _f[p];
            _h[i] = _h[p];
            _pos[_nodes[i]] = i;
            i = p;
        }

        _nodes[i] = node;
        _f[i] = f;
        _h[i] = h;
        _pos[node] = i;
    }

    private void SiftDown(int i)
    {
        int node = _nodes[i];
        int f = _f[i];
        int h = _h[i];

        while (true)
        {
            int left = i * 2 + 1;
            if (left >= _count)
                break;

            int best = left;
            int right = left + 1;
            if (right < _count && Less(_f[right], _h[right], _f[left], _h[left]))
                best = right;

            if (!Less(_f[best], _h[best], f, h))
                break;

            _nodes[i] = _nodes[best];
            _f[i] = _f[best];
            _h[i] = _h[best];
            _pos[_nodes[i]] = i;
            i = best;
        }

        _nodes[i] = node;
        _f[i] = f;
        _h[i] = h;
        _pos[node] = i;
    }

    private static bool Less(int fA, int hA, int fB, int hB)
    {
        if (fA != fB)
            return fA < fB;
        return hA < hB;
    }
}

public class AStarPathfinder : IMazePathfinder
{
    public string Name => "A*";

    public List<(int r, int c)>? FindPath(char[,] grid, int startR, int startC, int goalR, int goalC)
    {
        int rows = grid.GetLength(0);
        int cols = grid.GetLength(1);
        int size = rows * cols;

        int[] gScore = new int[size];
        int[] parent = new int[size];
        bool[] closed = new bool[size];
        Array.Fill(gScore, int.MaxValue);
        Array.Fill(parent, -1);

        IntMinHeap openSet = new IntMinHeap(size);

        int start = startR * cols + startC;
        int goal = goalR * cols + goalC;

        gScore[start] = 0;
        openSet.EnqueueOrDecrease(start, Manhattan(startR, startC, goalR, goalC), Manhattan(startR, startC, goalR, goalC));

        int[] dr = { -1, 1, 0, 0 };
        int[] dc = { 0, 0, 1, -1 };

        while (openSet.Count > 0)
        {
            int current = openSet.Dequeue();
            if (closed[current])
                continue;

            if (current == goal)
                return ReconstructPath(parent, cols, goal);

            closed[current] = true;

            int r = current / cols;
            int c = current % cols;
            int nextG = gScore[current] + 1;

            for (int i = 0; i < 4; i++)
            {
                int nr = r + dr[i];
                int nc = c + dc[i];

                if ((uint)nr >= (uint)rows || (uint)nc >= (uint)cols)
                    continue;

                int next = nr * cols + nc;
                if (closed[next] || grid[nr, nc] == '#')
                    continue;

                if (nextG < gScore[next])
                {
                    gScore[next] = nextG;
                    parent[next] = current;
                    int h = Manhattan(nr, nc, goalR, goalC);
                    openSet.EnqueueOrDecrease(next, nextG + h, h);
                }
            }
        }

        return null;
    }

    private static int Manhattan(int r1, int c1, int r2, int c2) =>
        Math.Abs(r1 - r2) + Math.Abs(c1 - c2);

    private static List<(int r, int c)> ReconstructPath(int[] parent, int cols, int goal)
    {
        List<(int r, int c)> path = new List<(int r, int c)>();
        int cur = goal;

        while (cur != -1)
        {
            path.Add((cur / cols, cur % cols));
            cur = parent[cur];
        }

        path.Reverse();
        return path;
    }
}

class Program
{
    static char[,] LoadMaze(string path, out int startR, out int startC, out int goalR, out int goalC)
    {
        string[] lines = File.ReadAllLines(path);
        int rows = lines.Length;
        int cols = lines[0].Length;
        char[,] grid = new char[rows, cols];

        startR = startC = goalR = goalC = 0;

        for (int r = 0; r < rows; r++)
        {
            for (int c = 0; c < cols; c++)
            {
                char ch = lines[r][c];
                grid[r, c] = ch;
                if (ch == 'S') { startR = r; startC = c; }
                if (ch == 'G') { goalR = r; goalC = c; }
            }
        }

        return grid;
    }

    static void BenchmarkFolder(IMazePathfinder[] algorithms)
    {
        string[] files = Directory.GetFiles("mazes", "*.txt");
        Array.Sort(files);

        var mazes = new List<(string Name, char[,] Grid, int SR, int SC, int GR, int GC)>();
        foreach (string file in files)
        {
            char[,] grid = LoadMaze(file, out int sr, out int sc, out int gr, out int gc);
            mazes.Add((Path.GetFileName(file), grid, sr, sc, gr, gc));
        }

        Console.WriteLine($"Loaded mazes\n");

        foreach (var algo in algorithms)
        {
            Stopwatch sw = new Stopwatch();
            long totalSteps = 0;
            int solvedCount = 0;

            foreach (var m in mazes)
            {
                sw.Start();
                var path = algo.FindPath(m.Grid, m.SR, m.SC, m.GR, m.GC);
                sw.Stop();

                if (path != null && path.Count > 0)
                {
                    solvedCount++;
                    totalSteps += path.Count - 1;
                }
            }

            double totalMs = sw.Elapsed.TotalMilliseconds;
            double avgMs = totalMs / mazes.Count;
            double avgSteps = solvedCount > 0 ? (double)totalSteps / solvedCount : 0.0;

            Console.WriteLine($"{algo.Name,-4} | Solved: {solvedCount}/{mazes.Count} | Total: {totalMs,8:F3} ms | Avg: {avgMs,7:F4} ms | Avg Steps: {avgSteps,6:F1}");
        }
    }

    static void Main()
    {
        IMazePathfinder[] algorithms =
        {
            new BfsPathfinder(),
            new AStarPathfinder()
        };

        BenchmarkFolder(algorithms);
    }
}
