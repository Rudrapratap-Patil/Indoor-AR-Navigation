using UnityEngine;
using System.Collections.Generic;

public class MapLoadMenu : MonoBehaviour
{
    public MapManager mapManager;
    bool showMenu = false;
    bool showDeleteConfirm = false;
    string mapToDelete = "";
    bool showMoveMenu = false;
    string mapToMove = "";
    Vector2 scrollPos;
    Dictionary<string, bool> buildingFoldouts = new Dictionary<string, bool>();
    string searchQuery = "";
    Rect windowRect = new Rect(20, 20, 420, 400);

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.F6))
        {
            showMenu = !showMenu;
        }
    }

    void OnGUI()
    {
        if (showMenu)
        {
            windowRect = GUI.Window(0, windowRect, DrawWindow, "Load Map");
        }

        if (showMoveMenu)
        {
            Rect moveRect = new Rect(Screen.width / 2 - 120, Screen.height / 2 - 80, 240, 200);
            GUI.Window(100, moveRect, DrawMoveWindow, "Move Map");
        }

        if (showDeleteConfirm)
        {
            Rect confirmRect = new Rect(Screen.width / 2 - 100, Screen.height / 2 - 50, 200, 120);
            GUI.Window(99, confirmRect, DrawDeleteConfirm, "Confirm Delete");
        }
    }

    void DrawWindow(int id)
    {
        GUILayout.Label("Select Map");

        // 🔹 Search bar
        GUILayout.BeginHorizontal();
        GUILayout.Label("Search:", GUILayout.Width(50));
        searchQuery = GUILayout.TextField(searchQuery);
        GUILayout.EndHorizontal();

        var buildings = mapManager.buildings;
        if (buildings == null) return;

        scrollPos = GUILayout.BeginScrollView(scrollPos, GUILayout.Height(320));

        // 🔹 Sort buildings
        var sortedBuildings = new List<string>(buildings.Keys);
        sortedBuildings.Sort();

        foreach (var building in sortedBuildings)
        {
            if (string.IsNullOrEmpty(building))
                continue;

            if (!buildingFoldouts.ContainsKey(building))
                buildingFoldouts[building] = true;

            // 🔹 Foldout
            if (GUILayout.Button((buildingFoldouts[building] ? "▼ " : "▶ ") + building))
            {
                buildingFoldouts[building] = !buildingFoldouts[building];
            }

            if (!buildingFoldouts[building])
                continue;

            // 🔹 Sort maps by floor
            var maps = buildings[building];
            maps.Sort((a, b) =>
            {
                int floorA = mapManager.mapToFloor.ContainsKey(a) ? mapManager.mapToFloor[a] : 0;
                int floorB = mapManager.mapToFloor.ContainsKey(b) ? mapManager.mapToFloor[b] : 0;
                return floorA.CompareTo(floorB);
            });

            foreach (var map in maps)
            {
                if (string.IsNullOrEmpty(map))
                    continue;

                // 🔹 Search filter
                if (!string.IsNullOrEmpty(searchQuery) &&
                    !map.ToLower().Contains(searchQuery.ToLower()))
                    continue;

                int floor = mapManager.mapToFloor.ContainsKey(map)
                    ? mapManager.mapToFloor[map]
                    : 0;

                GUILayout.BeginHorizontal();

                GUILayout.Space(20);

                // 🔹 Show floor number
                if (GUILayout.Button($"Floor {floor} - {map}", GUILayout.ExpandWidth(true)))
                {
                    mapManager.LoadMap(map);
                    showMenu = false;
                }

                // Move
                if (GUILayout.Button("M", GUILayout.Width(30)))
                {
                    mapToMove = map;
                    showMoveMenu = true;
                }

                // Delete
                if (GUILayout.Button("X", GUILayout.Width(30)))
                {
                    mapToDelete = map;
                    showDeleteConfirm = true;
                }

                GUILayout.EndHorizontal();
            }
        }

        GUILayout.EndScrollView();

        if (GUILayout.Button("Close"))
            showMenu = false;

        GUI.DragWindow();
    }

    void DrawMoveWindow(int id)
    {
        GUILayout.Label("Move: " + mapToMove);

        foreach (var building in mapManager.buildings.Keys)
        {
            if (GUILayout.Button(building))
            {
                mapManager.MoveMapToBuilding(mapToMove, building);
                showMoveMenu = false;
            }
        }

        if (GUILayout.Button("Cancel"))
            showMoveMenu = false;

        GUI.DragWindow();
    }

    void DrawDeleteConfirm(int id)
    {
        GUILayout.Label("Delete map?");
        GUILayout.Label(mapToDelete);

        GUILayout.Space(10);

        GUILayout.BeginHorizontal();

        if (GUILayout.Button("Yes"))
        {
            mapManager.DeleteMap(mapToDelete);
            showDeleteConfirm = false;
            mapToDelete = "";
        }

        if (GUILayout.Button("No"))
        {
            showDeleteConfirm = false;
            mapToDelete = "";
        }

        GUILayout.EndHorizontal();

        GUI.DragWindow();
    }
}