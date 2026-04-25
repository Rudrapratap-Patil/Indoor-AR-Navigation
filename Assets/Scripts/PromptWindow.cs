using UnityEngine;
using System.Collections.Generic;

public class PromptWindow : MonoBehaviour
{
    public MapManager mapManager;
    bool showSaveMenu = false;
    bool showNewPrompt = false;
    string mapNameInput = "";
    bool showNodeNamePrompt = false;
    string nodeNameInput = "";
    Node currentNodeToName;
    bool showBuildingPrompt = false;
    string buildingNameInput = "";
    string selectedBuilding = "Default";

    Rect windowRect = new Rect(300, 200, 260, 300);

    public void OpenSavePrompt()
    {
        showSaveMenu = true;
    }

    public void OpenNewPrompt()
    {
        mapNameInput = "";
        showNewPrompt = true;
    }

    public void OpenNodeNamePrompt(Node node)
    {
        currentNodeToName = node;
        nodeNameInput = node.nodeName;
        showNodeNamePrompt = true;
    }

    void OnGUI()
    {
        if (showSaveMenu)
            windowRect = GUI.Window(1, windowRect, SaveMenu, "Save Map");

        if (showNewPrompt)
            windowRect = GUI.Window(2, windowRect, NewMapWindow, "New Map");

        if (showNodeNamePrompt)
        windowRect = GUI.Window(3, windowRect, NodeNameWindow, "Name Node");

        if (showBuildingPrompt)
        windowRect = GUI.Window(4, windowRect, BuildingWindow, "New Building");
    }

    void SaveMenu(int id)
    {
        GUILayout.Label("Overwrite Existing:");

        List<string> maps = mapManager.GetAllMaps();

        foreach (string map in maps)
        {
            if (GUILayout.Button(map))
            {
                mapManager.currentMapName = map;
                mapManager.SaveCurrentMap();
                showSaveMenu = false;
            }
        }

        GUILayout.Space(10);
        GUILayout.Label("Create New:");

        if (GUILayout.Button("New Map"))
        {
            showSaveMenu = false;
            OpenNewPrompt();
        }

        if (GUILayout.Button("Cancel"))
        {
            showSaveMenu = false;
        }

        GUI.DragWindow();
    }

    void NewMapWindow(int id)
    {
        GUILayout.Label("Enter Map Name:");
        mapNameInput = GUILayout.TextField(mapNameInput);

        GUILayout.Space(10);
        GUILayout.Label("Select Building:");

        foreach (var building in mapManager.buildings.Keys)
        {
            if (GUILayout.Button(building))
            {
                selectedBuilding = building;
            }
        }

        GUILayout.Label("Selected: " + selectedBuilding);

        if (GUILayout.Button("Save"))
        {
            if (string.IsNullOrEmpty(mapNameInput))
                return;

            // Save current grid under the new name (do NOT reset)
            mapManager.currentMapName = mapNameInput;
            mapManager.mapToFloor[mapNameInput] = 0;
            mapManager.RegisterMapToBuilding(mapNameInput, selectedBuilding);
            mapManager.SaveCurrentMap();
            mapManager.SaveBuildingsToFile();

            showNewPrompt = false;
        }

        if (GUILayout.Button("Cancel"))
            showNewPrompt = false;

        GUI.DragWindow();
    }

    public void OpenBuildingPrompt()
    {
        buildingNameInput = "";
        showBuildingPrompt = true;
    }

    void BuildingWindow(int id)
    {
        GUILayout.Label("Enter Building Name:");

        buildingNameInput = GUILayout.TextField(buildingNameInput);

        if (GUILayout.Button("Create"))
        {
            if (!mapManager.buildings.ContainsKey(buildingNameInput))
            {
                mapManager.buildings[buildingNameInput] = new List<string>();
                mapManager.SaveBuildingsToFile();
                Debug.Log("Building created: " + buildingNameInput);
            }

            showBuildingPrompt = false;
        }

        if (GUILayout.Button("Cancel"))
            showBuildingPrompt = false;

        GUI.DragWindow();
    }

    void NodeNameWindow(int id)
    {
        GUILayout.Label("Enter Node Name:");

        nodeNameInput = GUILayout.TextField(nodeNameInput);

        if (GUILayout.Button("Save"))
        {
            if (currentNodeToName != null)
                currentNodeToName.nodeName = nodeNameInput;

            showNodeNamePrompt = false;
        }

        if (GUILayout.Button("Cancel"))
            showNodeNamePrompt = false;

        GUI.DragWindow();
    }
}