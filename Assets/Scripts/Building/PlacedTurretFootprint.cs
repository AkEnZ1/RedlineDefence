
using UnityEngine;

public sealed class PlacedTurretFootprint : MonoBehaviour
{
    private BuildingManager owner;
    private BuildPlatform platform;
    private Vector2Int[] occupiedCells;

    private bool initialized;
    private bool cellsOccupied;

    public void Initialize(
        BuildingManager buildingManager,
        BuildPlatform buildPlatform,
        Vector2Int[] cells)
    {
        owner = buildingManager;
        platform = buildPlatform;
        occupiedCells = cells;

        initialized = true;
        cellsOccupied = true;
    }

    /// <summary>
    /// ќсвобождает клетки, зан€тые турелью.
    /// ѕовторный вызов безопасен.
    /// </summary>
    public void ReleaseOccupiedCells()
    {
        if (!initialized || !cellsOccupied)
            return;

        if (owner != null)
            owner.ReleaseCells(platform, occupiedCells);

        cellsOccupied = false;
    }

    /// <summary>
    /// ѕровер€ет, можно ли снова зан€ть клетки турели.
    /// </summary>
    public bool CanReclaimCells()
    {
        if (!initialized || owner == null || platform == null)
            return false;

        if (cellsOccupied)
            return true;

        return owner.CanOccupyCells(platform, occupiedCells);
    }

    /// <summary>
    /// ѕовторно занимает клетки после уничтожени€ турели.
    /// </summary>
    public bool TryReclaimCells()
    {
        if (!initialized || owner == null || platform == null)
            return false;

        if (cellsOccupied)
            return true;

        if (!owner.TryOccupyCells(platform, occupiedCells))
            return false;

        cellsOccupied = true;
        return true;
    }

    private void OnDestroy()
    {
        // ≈сли клетки уже освобождены при уничтожении турели,
        // повторно освобождать их не нужно.
        ReleaseOccupiedCells();
    }
}
