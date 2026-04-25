using UnityEngine;

[System.Serializable]
public class FloorMap
{
    public int floorNumber;
    public int width;
    public int height;

    public bool[,] walkableGrid;

    public FloorMap(int width, int height, int floor)
    {
        this.width = width;
        this.height = height;
        this.floorNumber = floor;

        walkableGrid = new bool[width, height];
    }
}