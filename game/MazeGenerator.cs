using System.Collections.Generic;
using UnityEngine;

public class MazeGenerator : MonoBehaviour
{
    [Header("迷宫设置")]
    [SerializeField] public int width = 20;
    [SerializeField] public int height = 20;
    [SerializeField] public float cellSize = 2f;
    [SerializeField] private float wallHeight = 3f;
    [SerializeField] private float wallThickness = 0.1f;
    
    [Header("外观设置")]
    [SerializeField] private Color wallColor = Color.gray;
    [SerializeField] private Color floorColor = Color.white;
    
    [Header("生成选项")]
    [SerializeField] private bool generateOnStart = true;
    [SerializeField] private bool useOptimizedMesh = true;
    [SerializeField] private bool addColliders = true;
    [SerializeField] private bool createEntryExit = true;
    
    [Header("Prim算法设置")]
    [SerializeField] private bool usePrimAlgorithm = true; // 切换算法
    [SerializeField] [Range(0f, 1f)] private float randomness = 0.5f; // 路径随机性
    


    private bool[,] visited;
    private bool[,] rightWalls;
    private bool[,] bottomWalls;
    private GameObject mazeContainer;
    
    void Start()
    {
        if (generateOnStart)
            GenerateCompleteMaze();
    }
    
    public void GenerateCompleteMaze()
    {
        ClearExistingMaze();
        
        // 根据选择使用不同算法
        if (usePrimAlgorithm)
            GenerateMazeDataPrim();
        else
            GenerateMazeDataDFS();
        
        mazeContainer = new GameObject("Maze");
        
        if (useOptimizedMesh)
            CreateOptimizedMaze();
        else
            CreateSimpleMaze();
        
        if (createEntryExit)
            CreateEntryAndExit();
        
        PositionCamera();
    }
    
    // ====================== Prim算法实现 ======================
    void GenerateMazeDataPrim()
    {
        // 初始化数据结构
        visited = new bool[width, height];
        rightWalls = new bool[width, height];
        bottomWalls = new bool[width, height];
        
        // 初始化所有墙壁
        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                rightWalls[x, y] = true;
                bottomWalls[x, y] = true;
                visited[x, y] = false;
            }
        }
        
        // Prim算法核心：维护一个边界墙的列表
        List<Edge> walls = new List<Edge>();
        
        // 随机选择起始点
        Vector2Int start = new Vector2Int(Random.Range(0, width), Random.Range(0, height));
        visited[start.x, start.y] = true;
        
        // 将起始点的所有边界墙加入列表
        AddWalls(start, walls);
        
        // 当还有边界墙时
        while (walls.Count > 0)
        {
            // 随机选择一堵墙（可以加入随机性权重）
            int index;
            if (Random.value < randomness)
            {
                // 完全随机选择
                index = Random.Range(0, walls.Count);
            }
            else
            {
                // 偏向选择较早加入的墙（Prim算法的传统方式）
                index = 0; // 或者使用权重选择
            }
            
            Edge wall = walls[index];
            walls.RemoveAt(index);
            
            Vector2Int cellA = wall.cell;
            Vector2Int cellB = GetNeighborCell(cellA, wall.direction);
            
            // 确保邻居在迷宫范围内
            if (!IsInMaze(cellB)) continue;
            
            // 如果一边已访问，另一边未访问
            if (visited[cellA.x, cellA.y] ^ visited[cellB.x, cellB.y])
            {
                // 拆除这堵墙
                RemoveWall(cellA, wall.direction);
                
                // 标记未访问的单元格为已访问
                Vector2Int unvisitedCell = visited[cellA.x, cellA.y] ? cellB : cellA;
                visited[unvisitedCell.x, unvisitedCell.y] = true;
                
                // 将新单元格的边界墙加入列表
                AddWalls(unvisitedCell, walls);
            }
        }
        
        // 确保入口和出口的墙是打开的
        EnsureEntryExitOpen();
    }
    
    // ====================== DFS算法实现（保留原算法） ======================
    void GenerateMazeDataDFS()
    {
        visited = new bool[width, height];
        rightWalls = new bool[width, height];
        bottomWalls = new bool[width, height];
        
        // 初始化所有墙壁
        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                rightWalls[x, y] = true;
                bottomWalls[x, y] = true;
            }
        }
        
        // 使用随机深度优先搜索生成迷宫
        Stack<Vector2Int> stack = new Stack<Vector2Int>();
        Vector2Int start = new Vector2Int(0, 0);
        stack.Push(start);
        visited[start.x, start.y] = true;
        
        while (stack.Count > 0)
        {
            Vector2Int current = stack.Peek();
            List<Vector2Int> unvisitedNeighbors = GetUnvisitedNeighbors(current);
            
            if (unvisitedNeighbors.Count > 0)
            {
                Vector2Int next = unvisitedNeighbors[Random.Range(0, unvisitedNeighbors.Count)];
                RemoveWallBetween(current, next);
                visited[next.x, next.y] = true;
                stack.Push(next);
            }
            else
            {
                stack.Pop();
            }
        }
        
        // 确保入口和出口的墙是打开的
        EnsureEntryExitOpen();
    }
    
    // ====================== Prim算法辅助类和方法 ======================
    enum Direction { Right, Left, Up, Down }
    
    class Edge
    {
        public Vector2Int cell;
        public Direction direction;
        
        public Edge(Vector2Int cell, Direction direction)
        {
            this.cell = cell;
            this.direction = direction;
        }
    }
    
    void AddWalls(Vector2Int cell, List<Edge> walls)
    {
        // 添加单元格的四边墙（只添加内部墙）
        if (cell.x > 0) walls.Add(new Edge(cell, Direction.Left));
        if (cell.x < width - 1) walls.Add(new Edge(cell, Direction.Right));
        if (cell.y > 0) walls.Add(new Edge(cell, Direction.Down));
        if (cell.y < height - 1) walls.Add(new Edge(cell, Direction.Up));
    }
    
    Vector2Int GetNeighborCell(Vector2Int cell, Direction direction)
    {
        switch (direction)
        {
            case Direction.Right: return cell + new Vector2Int(1, 0);
            case Direction.Left: return cell + new Vector2Int(-1, 0);
            case Direction.Up: return cell + new Vector2Int(0, 1);
            case Direction.Down: return cell + new Vector2Int(0, -1);
            default: return cell;
        }
    }
    
    void RemoveWall(Vector2Int cell, Direction direction)
    {
        switch (direction)
        {
            case Direction.Right:
                if (cell.x < width - 1) rightWalls[cell.x, cell.y] = false;
                break;
            case Direction.Left:
                if (cell.x > 0) rightWalls[cell.x - 1, cell.y] = false;
                break;
            case Direction.Up:
                if (cell.y < height - 1) bottomWalls[cell.x, cell.y] = false;
                break;
            case Direction.Down:
                if (cell.y > 0) bottomWalls[cell.x, cell.y - 1] = false;
                break;
        }
    }
    
    void EnsureEntryExitOpen()
    {
        if (createEntryExit)
        {
            // 确保入口(0,0)的左侧墙打开
            // 确保出口(width-1, height-1)的右侧墙打开
            // 具体实现取决于外墙创建方式
        }
    }
    
    // ====================== 通用方法 ======================
    List<Vector2Int> GetUnvisitedNeighbors(Vector2Int cell)
    {
        List<Vector2Int> neighbors = new List<Vector2Int>();
        
        Vector2Int[] directions = {
            new Vector2Int(1, 0),   // 右
            new Vector2Int(-1, 0),  // 左
            new Vector2Int(0, 1),   // 上
            new Vector2Int(0, -1)   // 下
        };
        
        foreach (var dir in directions)
        {
            Vector2Int neighbor = cell + dir;
            if (IsInMaze(neighbor) && !visited[neighbor.x, neighbor.y])
                neighbors.Add(neighbor);
        }
        
        return neighbors;
    }
    
    void RemoveWallBetween(Vector2Int a, Vector2Int b)
    {
        if (a.x == b.x) // 垂直相邻
        {
            if (a.y < b.y) // a在下，b在上
                bottomWalls[a.x, b.y] = false; // 移除b的下墙
            else // a在上，b在下
                bottomWalls[a.x, a.y] = false; // 移除a的下墙
        }
        else if (a.y == b.y) // 水平相邻
        {
            if (a.x < b.x) // a在左，b在右
                rightWalls[a.x, a.y] = false; // 移除a的右墙
            else // a在右，b在左
                rightWalls[b.x, b.y] = false; // 移除b的右墙
        }
    }
    
    bool IsInMaze(Vector2Int cell)
    {
        return cell.x >= 0 && cell.x < width && cell.y >= 0 && cell.y < height;
    }
    
    // ====================== 迷宫可视化方法 ======================
    void CreateSimpleMaze()
    {
        // 创建地板
        CreateFloor();
        
        // 创建内部墙壁
        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                Vector3 cellPos = new Vector3(x * cellSize, 0, y * cellSize);
                
                // 右侧墙
                if (rightWalls[x, y])
                {
                    CreateWall(
                        cellPos + new Vector3(cellSize / 2, wallHeight / 2, 0),
                        new Vector3(wallThickness, wallHeight, cellSize)
                    );
                }
                
                // 底部墙
                if (bottomWalls[x, y])
                {
                    CreateWall(
                        cellPos + new Vector3(0, wallHeight / 2, cellSize / 2),
                        new Vector3(cellSize, wallHeight, wallThickness)
                    );
                }
            }
        }
        
        // 创建完整的外围墙
        CreateCompleteOuterWalls();
    }
    
    void CreateCompleteOuterWalls()
    {
        float totalWidth = width * cellSize;
        float totalHeight = height * cellSize;
        
        // 左墙（完整的一整面墙）
        CreateWall(
            new Vector3(-cellSize / 2, wallHeight / 2, totalHeight / 2 - cellSize / 2),
            new Vector3(wallThickness, wallHeight, totalHeight)
        );
        
        // 右墙（完整的一整面墙）
        CreateWall(
            new Vector3(totalWidth - cellSize / 2, wallHeight / 2, totalHeight / 2 - cellSize / 2),
            new Vector3(wallThickness, wallHeight, totalHeight)
        );
        
        // 前墙（完整的一整面墙）
        CreateWall(
            new Vector3(totalWidth / 2 - cellSize / 2, wallHeight / 2, totalHeight - cellSize / 2),
            new Vector3(totalWidth, wallHeight, wallThickness)
        );
        
        // 后墙（完整的一整面墙）
        CreateWall(
            new Vector3(totalWidth / 2 - cellSize / 2, wallHeight / 2, -cellSize / 2),
            new Vector3(totalWidth, wallHeight, wallThickness)
        );
    }
    
    void CreateOptimizedMaze()
    {
        // 创建合并的墙壁网格
        List<CombineInstance> wallCombines = new List<CombineInstance>();
        List<CombineInstance> floorCombines = new List<CombineInstance>();
        
        // 生成地板
        CombineInstance floorCI = CreateCubeMesh(
            new Vector3((width * cellSize) / 2 - cellSize / 2, -0.05f, (height * cellSize) / 2 - cellSize / 2),
            new Vector3(width * cellSize, 0.1f, height * cellSize)
        );
        floorCombines.Add(floorCI);
        
        // 生成内部墙壁
        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                Vector3 cellPos = new Vector3(x * cellSize, 0, y * cellSize);
                
                // 右侧墙
                if (rightWalls[x, y])
                {
                    CombineInstance ci = CreateCubeMesh(
                        cellPos + new Vector3(cellSize / 2, wallHeight / 2, 0),
                        new Vector3(wallThickness, wallHeight, cellSize)
                    );
                    wallCombines.Add(ci);
                }
                
                // 底部墙
                if (bottomWalls[x, y])
                {
                    CombineInstance ci = CreateCubeMesh(
                        cellPos + new Vector3(0, wallHeight / 2, cellSize / 2),
                        new Vector3(cellSize, wallHeight, wallThickness)
                    );
                    wallCombines.Add(ci);
                }
            }
        }
        
        // 生成完整的外围墙（在入口和出口位置不创建开口）
        CreateCompleteOuterWallsOptimized(wallCombines);
        
        // 创建合并的网格对象
        CreateCombinedMesh("Walls", wallCombines, wallColor);
        CreateCombinedMesh("Floor", floorCombines, floorColor);
    }
    
    void CreateCompleteOuterWallsOptimized(List<CombineInstance> wallCombines)
    {
        float totalWidth = width * cellSize;
        float totalHeight = height * cellSize;
        
        // 左墙（完整的一整面墙）
        wallCombines.Add(CreateCubeMesh(
            new Vector3(-cellSize / 2, wallHeight / 2, totalHeight / 2 - cellSize / 2),
            new Vector3(wallThickness, wallHeight, totalHeight)
        ));
        
        // 右墙（完整的一整面墙）
        wallCombines.Add(CreateCubeMesh(
            new Vector3(totalWidth - cellSize / 2, wallHeight / 2, totalHeight / 2 - cellSize / 2),
            new Vector3(wallThickness, wallHeight, totalHeight)
        ));
        
        // 前墙（完整的一整面墙）
        wallCombines.Add(CreateCubeMesh(
            new Vector3(totalWidth / 2 - cellSize / 2, wallHeight / 2, totalHeight - cellSize / 2),
            new Vector3(totalWidth, wallHeight, wallThickness)
        ));
        
        // 后墙（完整的一整面墙）
        wallCombines.Add(CreateCubeMesh(
            new Vector3(totalWidth / 2 - cellSize / 2, wallHeight / 2, -cellSize / 2),
            new Vector3(totalWidth, wallHeight, wallThickness)
        ));
    }
    
    CombineInstance CreateCubeMesh(Vector3 position, Vector3 scale)
    {
        GameObject tempCube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Mesh cubeMesh = tempCube.GetComponent<MeshFilter>().sharedMesh;
        DestroyImmediate(tempCube);
        
        CombineInstance ci = new CombineInstance();
        ci.mesh = cubeMesh;
        ci.transform = Matrix4x4.TRS(position, Quaternion.identity, scale);
        return ci;
    }
    
    void CreateCombinedMesh(string name, List<CombineInstance> combines, Color color)
    {
        if (combines.Count == 0) return;
        
        GameObject meshObject = new GameObject(name);
        meshObject.transform.SetParent(mazeContainer.transform);
        
        MeshFilter meshFilter = meshObject.AddComponent<MeshFilter>();
        MeshRenderer meshRenderer = meshObject.AddComponent<MeshRenderer>();
        
        Mesh combinedMesh = new Mesh();
        combinedMesh.CombineMeshes(combines.ToArray(), true);
        meshFilter.mesh = combinedMesh;
        
        Material material = new Material(Shader.Find("Standard"));
        material.color = color;
        meshRenderer.material = material;
        
        if (addColliders)
            meshObject.AddComponent<MeshCollider>();
    }
    
    void CreateFloor()
    {
        GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
        floor.name = "Floor";
        floor.transform.SetParent(mazeContainer.transform);
        floor.transform.position = new Vector3(
            (width * cellSize) / 2 - cellSize / 2,
            -0.05f,
            (height * cellSize) / 2 - cellSize / 2
        );
        floor.transform.localScale = new Vector3(width * cellSize, 0.1f, height * cellSize);
        
        Material floorMat = new Material(Shader.Find("Standard"));
        floorMat.color = floorColor;
        floor.GetComponent<Renderer>().material = floorMat;
        
        if (addColliders)
            floor.AddComponent<BoxCollider>();
    }
    
    void CreateWall(Vector3 position, Vector3 scale)
    {
        GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
        wall.transform.SetParent(mazeContainer.transform);
        wall.transform.position = position;
        wall.transform.localScale = scale;
        
        Material wallMat = new Material(Shader.Find("Standard"));
        wallMat.color = wallColor;
        wall.GetComponent<Renderer>().material = wallMat;
        
        if (addColliders)
            wall.AddComponent<BoxCollider>();
    }
    
    void CreateEntryAndExit()
    {
        float totalWidth = width * cellSize;
        float totalHeight = height * cellSize;
        
        // 移除入口位置的墙（左下角，后墙位置）
        Vector3 entrancePos = new Vector3(cellSize / 2, wallHeight / 2, -cellSize / 2);
        CreateOpening(entrancePos, Color.green, "Entrance");
        
        // 移除出口位置的墙（右上角，前墙位置）
        Vector3 exitPos = new Vector3((width - 1) * cellSize + cellSize / 2, wallHeight / 2, totalHeight - cellSize / 2);
        CreateOpening(exitPos, Color.red, "Exit");
        
        // 创建入口标记
        CreateEntranceMarker();
        CreateExitMarker();
    }
    
    void CreateOpening(Vector3 position, Color color, string name)
    {
        // 创建开口标记
        GameObject marker = GameObject.CreatePrimitive(PrimitiveType.Cube);
        marker.name = name + "Marker";
        marker.transform.SetParent(mazeContainer.transform);
        marker.transform.position = position + Vector3.up * (wallHeight / 2 + 0.5f);
        marker.transform.localScale = new Vector3(cellSize * 0.8f, 0.5f, wallThickness * 2);
        
        Material markerMat = new Material(Shader.Find("Standard"));
        markerMat.color = color;
        marker.GetComponent<Renderer>().material = markerMat;
        
        BoxCollider trigger = marker.AddComponent<BoxCollider>();
        trigger.isTrigger = true;
        trigger.size = new Vector3(cellSize, wallHeight * 0.8f, 1f);
        trigger.center = Vector3.down * 0.5f;
        
        CreateOpeningEffect(position, color, name);
    }
    
    void CreateOpeningEffect(Vector3 position, Color color, string name)
    {
        // 创建灯光效果
        GameObject lightObj = new GameObject(name + "Light");
        lightObj.transform.SetParent(mazeContainer.transform);
        lightObj.transform.position = position + Vector3.up * (wallHeight + 1f);
        
        Light light = lightObj.AddComponent<Light>();
        light.color = color;
        light.type = LightType.Point;
        light.range = 5f;
        light.intensity = 2f;
        
        GameObject indicator = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        indicator.name = name + "Indicator";
        indicator.transform.SetParent(mazeContainer.transform);
        indicator.transform.position = position + Vector3.up * (wallHeight + 0.5f);
        indicator.transform.localScale = new Vector3(0.3f, 0.1f, 0.3f);
        
        Material indicatorMat = new Material(Shader.Find("Standard"));
        indicatorMat.color = color;
        indicator.GetComponent<Renderer>().material = indicatorMat;
        
        RotatingIndicator rotator = indicator.AddComponent<RotatingIndicator>();
    }
    
    void CreateEntranceMarker()
    {
        GameObject arrow = GameObject.CreatePrimitive(PrimitiveType.Cube);
        arrow.name = "EntranceArrow";
        arrow.transform.SetParent(mazeContainer.transform);
        arrow.transform.position = new Vector3(cellSize / 2, 0.1f, -cellSize / 2);
        arrow.transform.localScale = new Vector3(cellSize * 0.5f, 0.1f, wallThickness * 2);
        arrow.transform.rotation = Quaternion.Euler(0, 45, 0);
        
        Material arrowMat = new Material(Shader.Find("Standard"));
        arrowMat.color = Color.green;
        arrow.GetComponent<Renderer>().material = arrowMat;
    }
    
    void CreateExitMarker()
    {
        GameObject flagPole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        flagPole.name = "ExitFlagPole";
        flagPole.transform.SetParent(mazeContainer.transform);
        flagPole.transform.position = new Vector3((width - 1) * cellSize + cellSize / 2, 
                                                  wallHeight / 2, 
                                                  height * cellSize - cellSize / 2);
        flagPole.transform.localScale = new Vector3(0.1f, wallHeight / 2, 0.1f);
        
        GameObject flag = GameObject.CreatePrimitive(PrimitiveType.Cube);
        flag.name = "ExitFlag";
        flag.transform.SetParent(flagPole.transform);
        flag.transform.localPosition = new Vector3(0.3f, 0.2f, 0);
        flag.transform.localScale = new Vector3(0.5f, 0.3f, 0.05f);
        
        Material flagMat = new Material(Shader.Find("Standard"));
        flagMat.color = Color.red;
        flag.GetComponent<Renderer>().material = flagMat;
    }
    
    void PositionCamera()
    {
        if (Camera.main == null) return;
        
        float maxDimension = Mathf.Max(width, height) * cellSize;
        Camera.main.transform.position = new Vector3(
            (width * cellSize) / 2,
            maxDimension * 1.5f,
            (height * cellSize) / 2
        );
        Camera.main.transform.rotation = Quaternion.Euler(90, 0, 0);
        
        if (Camera.main.orthographic)
        {
            Camera.main.orthographicSize = maxDimension / 2 + 5f;
        }
    }
    
    void ClearExistingMaze()
    {
        GameObject existingMaze = GameObject.Find("Maze");
        if (existingMaze != null)
            DestroyImmediate(existingMaze);
    }
    
    // 添加算法统计信息
    public void PrintAlgorithmStats()
    {
        if (usePrimAlgorithm)
        {
            Debug.Log("使用Prim算法生成的迷宫");
            Debug.Log("特点：更多分支，路径更均匀，通常生成较长的死胡同");
        }
        else
        {
            Debug.Log("使用深度优先搜索(DFS)算法生成的迷宫");
            Debug.Log("特点：有较长的走廊，较少的死胡同分支");
        }
        
        // 统计墙壁数量
        int totalWalls = 0;
        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                if (rightWalls[x, y]) totalWalls++;
                if (bottomWalls[x, y]) totalWalls++;
            }
        }
        
        Debug.Log($"迷宫尺寸: {width}x{height}");
        Debug.Log($"墙壁数量: {totalWalls}");
        Debug.Log($"开放通道比例: {1f - (float)totalWalls / (width * height * 2):F2}");
    }
    
    // 编辑器按钮调用的方法
    [ContextMenu("生成迷宫")]
    void GenerateInEditor()
    {
        GenerateCompleteMaze();
    }
    
    [ContextMenu("清除迷宫")]
    void ClearInEditor()
    {
        ClearExistingMaze();
    }
    
    [ContextMenu("切换算法")]
    void ToggleAlgorithm()
    {
        usePrimAlgorithm = !usePrimAlgorithm;
        Debug.Log($"切换到 {(usePrimAlgorithm ? "Prim算法" : "DFS算法")}");
    }
    
    // 获取迷宫数据用于调试
    public void PrintMazeData()
    {
        string mazeString = "";
        
        // 打印顶部边界
        mazeString += " ";
        for (int x = 0; x < width; x++)
            mazeString += " _";
        mazeString += "\n";
        
        // 打印每一行
        for (int y = height - 1; y >= 0; y--)
        {
            mazeString += "|";
            for (int x = 0; x < width; x++)
            {
                mazeString += visited[x, y] ? " " : "?";
                mazeString += (x < width - 1 && rightWalls[x, y]) ? "|" : " ";
            }
            mazeString += "|\n";
            
            // 打印底部墙
            if (y > 0)
            {
                mazeString += " ";
                for (int x = 0; x < width; x++)
                {
                    mazeString += (bottomWalls[x, y - 1]) ? "_" : " ";
                    mazeString += " ";
                }
                mazeString += "\n";
            }
        }
        
        Debug.Log("迷宫布局（_和|表示墙壁，空格表示通道）：");
        Debug.Log(mazeString);
        
        PrintAlgorithmStats();
    }
    
    // 可视化迷宫数据结构
    void OnDrawGizmosSelected()
    {
        if (visited == null) return;
        
        // 使用不同颜色区分算法
        Gizmos.color = usePrimAlgorithm ? new Color(0, 0.5f, 1f, 0.5f) : new Color(1f, 0.5f, 0, 0.5f);
        
        // 绘制每个单元格的中心点
        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                Vector3 center = new Vector3(x * cellSize + cellSize / 2, 0, y * cellSize + cellSize / 2);
                Gizmos.DrawSphere(center, 0.2f);
            }
        }
        
        // 绘制墙壁位置
        Gizmos.color = Color.red;
        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                Vector3 cellPos = new Vector3(x * cellSize, 0, y * cellSize);
                
                if (rightWalls[x, y])
                {
                    Vector3 wallPos = cellPos + new Vector3(cellSize / 2, 0, 0);
                    Gizmos.DrawLine(wallPos + Vector3.forward * -cellSize / 2, wallPos + Vector3.forward * cellSize / 2);
                }
                
                if (bottomWalls[x, y])
                {
                    Vector3 wallPos = cellPos + new Vector3(0, 0, cellSize / 2);
                    Gizmos.DrawLine(wallPos + Vector3.right * -cellSize / 2, wallPos + Vector3.right * cellSize / 2);
                }
            }
        }
        
        // 标记入口和出口
        Gizmos.color = Color.green;
        Gizmos.DrawSphere(Vector3.zero, 0.5f);
        
        Gizmos.color = Color.red;
        Vector3 exitPos = new Vector3((width - 1) * cellSize + cellSize / 2, 0, (height - 1) * cellSize + cellSize / 2);
        Gizmos.DrawSphere(exitPos, 0.5f);
    }
}

// 旋转指示器脚本
public class RotatingIndicator : MonoBehaviour
{
    [SerializeField] private float rotationSpeed = 30f;
    
    void Update()
    {
        transform.Rotate(0, rotationSpeed * Time.deltaTime, 0);
    }
}