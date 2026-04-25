using System.Collections.Generic;
using UnityEngine;

public class Pathfinding : MonoBehaviour
{
    static int connectionCounter = 1;
    public static Node globalStartNode;
    public static Node globalTargetNode;
    Vector2Int connectionStartPos;
    string connectionStartMap = "";
    Node selectedNode;
    public string nodeLabel = "";
    public GridManager gridManager;
    public Node startNode;
    public Node targetNode;
    int lockedConnectionID = -1;

    bool IsSameNode(Node a, Node b)
    {
        if (a == null || b == null)
            return false;

        return a.x == b.x &&
            a.y == b.y &&
            a.mapName == b.mapName;
    }

    string Normalize(string name)
    {
        return name.Trim().ToLower();
    }

    public List<Node> path = new List<Node>();

    void Update()
    {
        if (Input.GetMouseButtonDown(0))
        {
            SelectNode();

            if (Input.GetKey(KeyCode.S) && selectedNode != null)
            {
                selectedNode.mapName = MapManager.instance.currentMapName;

                globalStartNode = selectedNode;
                startNode = selectedNode;
                gridManager.startNode = startNode;
            }

            else if (Input.GetKey(KeyCode.T) && selectedNode != null)
            {
                selectedNode.mapName = MapManager.instance.currentMapName;

                globalTargetNode = selectedNode;
                targetNode = selectedNode;
                gridManager.targetNode = targetNode;

                if (startNode != null)
                {
                    HandlePathfinding();
                }
            }

            else if (Input.GetKey(KeyCode.L) && selectedNode != null)
            {
                selectedNode.nodeType = NodeType.LiftEntry;
                selectedNode.isWalkable = true;
            }

            else if (Input.GetKey(KeyCode.E) && selectedNode != null)
            {
                selectedNode.nodeType = NodeType.StairEntry;
                selectedNode.isWalkable = true;
            }

            else if (Input.GetKey(KeyCode.R) && selectedNode != null)
            {
                selectedNode.nodeType = NodeType.RoomDoor;
                selectedNode.isWalkable = true;
            }

            else if (Input.GetKey(KeyCode.C) && selectedNode != null)
            {
                ConnectNodePrompt();
            }

            else if (Input.GetKey(KeyCode.K) && selectedNode != null)
            {
                HandleConnectionNode();
            }

            else if (Input.GetKey(KeyCode.N) && selectedNode != null)
            {
                MapManager.instance.promptWindow.OpenNodeNamePrompt(selectedNode);
            }
        }

        if (Input.GetMouseButtonDown(1))
        {
            ToggleObstacle();
        }
    }

    void SelectNode()
    {
        if (gridManager == null || gridManager.grid == null) return;

        Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
        RaycastHit hit;

        if (Physics.Raycast(ray, out hit, 1000f))
        {
            Vector3 hitPoint = hit.point;

            int x = Mathf.FloorToInt(hitPoint.x);
            int y = Mathf.FloorToInt(hitPoint.z);

            if (x >= 0 && x < gridManager.width && y >= 0 && y < gridManager.height)
            {
                Node node = gridManager.grid[x, y];
                if (node != null)
                {
                    selectedNode = node;
                    gridManager.selectedNode = selectedNode;
                }
            }
        }
    }

    void ToggleObstacle()
    {
        if (gridManager == null || gridManager.grid == null) return;

        Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
        RaycastHit hit;

        if (Physics.Raycast(ray, out hit))
        {
            int x = Mathf.FloorToInt(hit.point.x);
            int y = Mathf.FloorToInt(hit.point.z);

            if (x >= 0 && x < gridManager.width && y >= 0 && y < gridManager.height)
            {
                Node node = gridManager.grid[x, y];
                if (node != null)
                {
                    node.isWalkable = !node.isWalkable;
                    node.nodeType = node.isWalkable ? NodeType.Normal : NodeType.Obstacle;
                    gridManager.UpdateWalls();
                    Debug.Log("Obstacle toggled at: " + x + "," + y);
                }
            }
        }
    }

    void SetNodeType(NodeType type)
    {
        if (selectedNode == null)
            return;

        selectedNode.nodeType = type;
        selectedNode.isWalkable = true;

        Debug.Log("Node set to: " + type);
    }

    void NameNode()
    {
        if (selectedNode == null)
            return;

        string label = "Node_" + selectedNode.x + "_" + selectedNode.y;

        selectedNode.connectedMap = label;

        Debug.Log("Node named: " + label);
    }

    public void ResetNodes(Node[,] grid)
    {
        for (int x = 0; x < grid.GetLength(0); x++)
        {
            for (int y = 0; y < grid.GetLength(1); y++)
            {
                Node node = grid[x, y];

                node.gCost = 0;
                node.hCost = 0;
                node.parent = null;
            }
        }
    }

    void FindPath(Node startNode, Node targetNode)
    {
        ResetNodes(gridManager.grid);
        
        List<Node> openSet = new List<Node>();
        HashSet<Node> closedSet = new HashSet<Node>();

        openSet.Add(startNode);
        startNode.gCost = 0;
        startNode.hCost = GetDistance(startNode, targetNode);

        while (openSet.Count > 0)
        {
            Node currentNode = openSet[0];

            for (int i = 1; i < openSet.Count; i++)
            {
                if (openSet[i].fCost < currentNode.fCost ||
                    openSet[i].fCost == currentNode.fCost && openSet[i].hCost < currentNode.hCost)
                {
                    currentNode = openSet[i];
                }
            }

            openSet.Remove(currentNode);
            closedSet.Add(currentNode);

            if (IsSameNode(currentNode, targetNode))
            {
                RetracePath(startNode, targetNode);
                gridManager.path = path;
                
                //store path for that map
                MapManager.instance.mapPaths[startNode.mapName] = new List<Node>(path);
                Debug.Log("PATH FOUND");
                return;
            }

            foreach (Node neighbour in GetNeighbours(currentNode))
            {
                if (!neighbour.isWalkable || closedSet.Contains(neighbour))
                    continue;

                int newCost = currentNode.gCost + GetDistance(currentNode, neighbour);

                if (newCost < neighbour.gCost || !openSet.Contains(neighbour))
                {
                    neighbour.gCost = newCost;
                    neighbour.hCost = GetDistance(neighbour, targetNode);
                    neighbour.parent = currentNode;

                    if (!openSet.Contains(neighbour))
                        openSet.Add(neighbour);
                }
            }
        }
        Debug.Log("NO PATH FOUND");
    }

    List<Node> GetNeighbours(Node node)
    {
        List<Node> neighbours = new List<Node>();

        int x = node.x;
        int y = node.y;

        if (x > 0)
            neighbours.Add(gridManager.grid[x - 1, y]);

        if (x < gridManager.width - 1)
            neighbours.Add(gridManager.grid[x + 1, y]);

        if (y > 0)
            neighbours.Add(gridManager.grid[x, y - 1]);

        if (y < gridManager.height - 1)
            neighbours.Add(gridManager.grid[x, y + 1]);

        return neighbours;
    }

    List<Node> FindPathExternal(Node startNode, Node targetNode)
    {
        List<Node> openSet = new List<Node>();
        HashSet<Node> closedSet = new HashSet<Node>();

        ResetNodes(gridManager.grid);

        startNode.gCost = 0;
        startNode.hCost = GetDistance(startNode, targetNode);
        openSet.Add(startNode);


        while (openSet.Count > 0)
        {
            Node currentNode = openSet[0];

            for (int i = 1; i < openSet.Count; i++)
            {
                if (openSet[i].fCost < currentNode.fCost ||
                    openSet[i].fCost == currentNode.fCost && openSet[i].hCost < currentNode.hCost)
                {
                    currentNode = openSet[i];
                }
            }

            openSet.Remove(currentNode);
            closedSet.Add(currentNode);

            if (IsSameNode(currentNode, targetNode))
            {
                List<Node> result = new List<Node>();
                Node temp = targetNode;

                while (temp != null)
                {
                    result.Add(temp);

                    if (IsSameNode(temp, startNode))
                        break;

                    temp = temp.parent;
                }

                result.Reverse();

                //Ensure path explicitly starts from connection node
                if (result.Count > 0 && result[0] != startNode)
                {
                    result.Insert(0, startNode);
                }

                return result;
            }

            foreach (Node neighbour in GetNeighbours(currentNode))
            {
                if (!neighbour.isWalkable || closedSet.Contains(neighbour))
                    continue;

                int newCost = currentNode.gCost + GetDistance(currentNode, neighbour);

                if (newCost < neighbour.gCost || !openSet.Contains(neighbour))
                {
                    neighbour.gCost = newCost;
                    neighbour.hCost = GetDistance(neighbour, targetNode);
                    neighbour.parent = currentNode;

                    if (!openSet.Contains(neighbour))
                        openSet.Add(neighbour);
                }
            }
        }

        Debug.Log("Second path not found");
        return null;
    }

    int GetDistance(Node a, Node b)
    {
        int dstX = Mathf.Abs(a.x - b.x);
        int dstY = Mathf.Abs(a.y - b.y);

        return dstX + dstY;
    }

    void RetracePath(Node startNode, Node endNode)
    {
        path = new List<Node>();
        Node currentNode = endNode;

        while (!IsSameNode(currentNode, startNode))
        {
            path.Add(currentNode);
            if (currentNode.parent == null)
            {
                Debug.LogError("RetracePath: broken parent chain, path incomplete.");
                path.Clear();
                return;
            }
            currentNode = currentNode.parent;
        }

        path.Reverse();
    }

    void OnDrawGizmos()
    {
        if (MapManager.instance == null)
            return;

        if (startNode != null && startNode.mapName == MapManager.instance.currentMapName)
        {
            Gizmos.color = Color.blue;
            Gizmos.DrawCube(new Vector3(startNode.x + 0.5f, 0.5f, startNode.y + 0.5f), Vector3.one * 0.6f);
        }

        if (targetNode != null && targetNode.mapName == MapManager.instance.currentMapName)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawCube(new Vector3(targetNode.x + 0.5f, 0.5f, targetNode.y + 0.5f), Vector3.one * 0.6f);
        }

        if (path != null)
        {
            Gizmos.color = Color.green;

            foreach (Node node in path)
            {
                Gizmos.DrawCube(new Vector3(node.x + 0.5f, 0.5f, node.y + 0.5f), Vector3.one * 0.5f);
            }
        }

        if (selectedNode != null)
        {
            Gizmos.color = Color.yellow;

            Gizmos.DrawCube(
                new Vector3(selectedNode.x + 0.5f, 0.5f, selectedNode.y + 0.5f),
                new Vector3(1f, 0.2f, 1f)
            );
        }
    }

    void ConnectNodePrompt()
    {
        if (selectedNode == null)
            return;

        Debug.Log("Connecting node: " + selectedNode.x + "," + selectedNode.y);

        string map = MapManager.instance.currentMapName;

        selectedNode.connectedMap = map;

        selectedNode.connectedNode = new Vector2Int(selectedNode.x, selectedNode.y);

        Debug.Log("Temporary connection set to same position on map: " + map);
    }

    void HandleConnectionNode()
    {
        if (selectedNode == null)
            return;

        string currentMap = MapManager.instance.currentMapName;

        string mapAName = connectionStartMap;
        string mapBName = currentMap;

        int floorA = MapManager.instance.mapToFloor.ContainsKey(mapAName) ? MapManager.instance.mapToFloor[mapAName] : -1;
        int floorB = MapManager.instance.mapToFloor.ContainsKey(mapBName) ? MapManager.instance.mapToFloor[mapBName] : -1;

        string buildingA = MapManager.instance.mapToBuilding.ContainsKey(mapAName)
            ? MapManager.instance.mapToBuilding[mapAName]
            : "";

        string buildingB = MapManager.instance.mapToBuilding.ContainsKey(mapBName)
            ? MapManager.instance.mapToBuilding[mapBName]
            : "";

        // 🔹 LIFT LOGIC (independent group)
        if (selectedNode.nodeType == NodeType.LiftEntry)
        {
            if (buildingA != "" && buildingA != buildingB)
            {
                Debug.LogError("Lift can only connect within same building!");
                connectionStartMap = "";
                return;
            }

            int id;

            if (string.IsNullOrEmpty(connectionStartMap))
            {
                id = connectionCounter++;
                selectedNode.connectionID = id;

                connectionStartMap = currentMap;
                connectionStartPos = new Vector2Int(selectedNode.x, selectedNode.y);

                Debug.Log("Lift start created with ID: " + id);
                return;
            }

            Node[,] mapA = MapManager.instance.GetMap(connectionStartMap);
            if (mapA == null) return;

            Node nodeA = mapA[connectionStartPos.x, connectionStartPos.y];
            id = nodeA.connectionID;

            selectedNode.connectionID = id;

            Debug.Log("Lift node added to group ID: " + id);
            return;
        }

        // 🔹 SAME FLOOR RULE (for normal connections)
        if (!string.IsNullOrEmpty(connectionStartMap) && floorA != floorB)
        {
            Debug.LogError("Connection allowed only between same floor levels!");
            connectionStartMap = "";
            return;
        }

        // 🔹 STAIR RULE
        if (selectedNode.nodeType == NodeType.StairEntry && buildingA != buildingB)
        {
            Debug.LogError("Stairs can only connect floors within same building!");
            connectionStartMap = "";
            return;
        }

        // 🔹 FIRST CLICK
        if (string.IsNullOrEmpty(connectionStartMap))
        {
            connectionStartPos = new Vector2Int(selectedNode.x, selectedNode.y);
            connectionStartMap = currentMap;

            Debug.Log("Connection start selected: " + connectionStartMap +
                    " (" + selectedNode.x + "," + selectedNode.y + ")");
        }
        // 🔹 SECOND CLICK (normal + stairs)
        else
        {
            Node[,] mapA = MapManager.instance.GetMap(connectionStartMap);
            Node[,] mapB = MapManager.instance.GetMap(currentMap);

            if (mapA == null || mapB == null)
            {
                Debug.LogError("Map reference is null. Connection failed.");
                return;
            }

            Node nodeA = mapA[connectionStartPos.x, connectionStartPos.y];
            Node nodeB = mapB[selectedNode.x, selectedNode.y];

            int id = connectionCounter++;

            nodeA.connectedMap = currentMap;
            nodeA.connectedNode = new Vector2Int(nodeB.x, nodeB.y);
            nodeA.connectionID = id;

            nodeB.connectedMap = connectionStartMap;
            nodeB.connectedNode = new Vector2Int(nodeA.x, nodeA.y);
            nodeB.connectionID = id;

            Debug.Log("Connection created between maps");

            connectionStartPos = new Vector2Int(-1, -1);
            connectionStartMap = "";
        }
    }

    Node FindNearestConnection(Node start)
    {
        Node nearest = null;
        int shortest = int.MaxValue;

        Node[,] map = MapManager.instance.GetMap(start.mapName);

        if (map == null) return null;

        for (int x = 0; x < map.GetLength(0); x++)
        {
            for (int y = 0; y < map.GetLength(1); y++)
            {
                Node node = map[x, y];

                if (lockedConnectionID > 0)
                {
                    if (node.connectionID != lockedConnectionID)
                        continue;
                }
                else
                {
                    if (string.IsNullOrEmpty(node.connectedMap) && node.connectionID <= 0)
                        continue;
                }

                int dist = GetDistance(start, node);

                if (dist < shortest)
                {
                    shortest = dist;
                    nearest = node;
                }
            }
        }

        return nearest;
    }

    void HandlePathfinding()
    {
        if (globalStartNode == null || globalTargetNode == null)
            return;

        lockedConnectionID = -1;

        // SAME MAP
        if (globalStartNode.mapName == globalTargetNode.mapName)
        {
            FindPath(globalStartNode, globalTargetNode);
            return;
        }

        Node currentStart = globalStartNode;
        HashSet<string> visitedMaps = new HashSet<string>();

        // 🔁 MULTI-HOP LOOP
        while (currentStart.mapName != globalTargetNode.mapName)
        {
            if (visitedMaps.Contains(currentStart.mapName))
            {
                Debug.LogError("HandlePathfinding: circular map connection detected, aborting.");
                return;
            }
            visitedMaps.Add(currentStart.mapName);
            Node connection = FindNearestConnection(currentStart);

            if (connection == null)
            {
                Debug.Log("No connection node found");
                return;
            }

            // Step 1: path to connection
            FindPath(currentStart, connection);

            // Step 2: lock connection ID (for lift consistency)
            if (connection.connectionID > 0 && lockedConnectionID == -1)
                lockedConnectionID = connection.connectionID;

            // Step 3: move to next map
            if (string.IsNullOrEmpty(connection.connectedMap))
            {
                Debug.Log("Connection has no target map");
                return;
            }

            Node[,] nextMap = MapManager.instance.GetMap(connection.connectedMap);

            if (nextMap == null)
            {
                Debug.Log("Next map not found");
                return;
            }

            Vector2Int pos = connection.connectedNode;

            if (pos.x < 0 || pos.y < 0 ||
                pos.x >= nextMap.GetLength(0) ||
                pos.y >= nextMap.GetLength(1))
            {
                Debug.Log("Invalid connection position");
                return;
            }

            currentStart = nextMap[pos.x, pos.y];
        }

        // 🔹 Final path on target map
        List<Node> finalPath = FindPathExternal(currentStart, globalTargetNode);

        if (finalPath == null || finalPath.Count == 0)
        {
            Debug.Log("Final path failed");
            return;
        }

        MapManager.instance.mapPaths[globalTargetNode.mapName] = finalPath;
    }
}