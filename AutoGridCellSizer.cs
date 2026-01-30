using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;

[ExecuteAlways]
[RequireComponent(typeof(GridLayoutGroup), typeof(RectTransform))]
public class AutoGridCellSizer : MonoBehaviour
{
    [SerializeField] private int columns = 2;
    [SerializeField] private int rows = 2;

    private GridLayoutGroup grid;
    private RectTransform rt;

    private void Awake()
    {
        grid = GetComponent<GridLayoutGroup>();
        rt = GetComponent<RectTransform>();
    }

    private void OnRectTransformDimensionsChange()
    {
        UpdateGrid();
    }

    private void OnValidate()
    {
        if (grid == null) grid = GetComponent<GridLayoutGroup>();
        if (rt == null) rt = GetComponent<RectTransform>();

        UpdateGrid();
    }

    private void UpdateGrid()
    {
        if (grid == null || rt == null) return;

        float w = rt.rect.width - grid.padding.left - grid.padding.right - grid.spacing.x * (columns - 1);
        float h = rt.rect.height - grid.padding.top - grid.padding.bottom - grid.spacing.y * (rows - 1);

        if (w <= 0 || h <= 0) return;

        grid.cellSize = new Vector2(w / columns, h / rows);
    }

    private void OnEnable()
    {
        grid = GetComponent<GridLayoutGroup>();
        rt = GetComponent<RectTransform>();
        UpdateGrid();
    }

}
