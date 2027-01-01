using UnityEngine;

public class WarehouseBuilder : MonoBehaviour
{
    [Header("Configuration")]
    [SerializeField] private LayoutConfig config = new LayoutConfig();

    [Header("Optional Prefabs")]
    [SerializeField] private GameObject rackPrefab;

    [Header("Colors")]
    [SerializeField]
    private Color floorColor =
        new Color(0.65f, 0.68f, 0.72f);

    [SerializeField]
    private Color aisleColor =
        new Color(0.82f, 0.84f, 0.86f);

    [SerializeField]
    private Color rackColor =
        new Color(0.25f, 0.35f, 0.48f);

    [SerializeField]
    private Color intersectionColor =
        new Color(0.90f, 0.75f, 0.35f);

    [SerializeField]
    private Color dockColor =
        new Color(0.20f, 0.70f, 0.40f);

    [SerializeField]
    private Color receivingColor =
        new Color(0.20f, 0.50f, 0.90f);

    [SerializeField]
    private Color shippingColor =
        new Color(0.95f, 0.50f, 0.15f);

    public WarehouseMap Map { get; private set; }

    private Transform warehouseRoot;
    private Transform floorRoot;
    private Transform racksRoot;
    private Transform markersRoot;

    private void Awake()
    {
        BuildWarehouse();
    }

    public void BuildWarehouse()
    {
        if (config == null ||
            !config.Validate(out _))
        {
            Debug.LogError("Invalid warehouse configuration.");
            return;
        }

        Map = new WarehouseMap(config);

        ClearWarehouse();

        warehouseRoot = CreateContainer(
            "Generated Warehouse", transform);

        floorRoot = CreateContainer(
            "Floor", warehouseRoot);

        racksRoot = CreateContainer(
            "Racks", warehouseRoot);

        markersRoot = CreateContainer(
            "Markers", warehouseRoot);

        GenerateFloor();
        GenerateRacks();

        Debug.Log(
            $"Warehouse generated: " +
            $"{Map.Width} x {Map.Height}, " +
            $"{Map.RackCells.Count} racks."
        );
    }

    private void GenerateFloor()
    {
        for (int x = 0; x < Map.Width; x++)
        {
            for (int y = 0; y < Map.Height; y++)
            {
                Vector2Int cell = new Vector2Int(x, y);

                WarehouseCellType type =
                    Map.GetCellType(cell);

                Vector3 position =
                    Map.GetWorldPosition(cell);

                position.y = -0.05f;

                CreateCube(
                    $"Cell_{x}_{y}",
                    position,
                    new Vector3(0.98f, 0.10f, 0.98f),
                    GetCellColor(type),
                    floorRoot
                );

                if (type == WarehouseCellType.Dock)
                {
                    CreateDockMarker(cell);
                }
            }
        }
    }

    private Color GetCellColor(WarehouseCellType type)
    {
        switch (type)
        {
            case WarehouseCellType.Aisle:
                return aisleColor;

            case WarehouseCellType.Intersection:
                return intersectionColor;

            case WarehouseCellType.Dock:
                return dockColor;

            case WarehouseCellType.Receiving:
                return receivingColor;

            case WarehouseCellType.Shipping:
                return shippingColor;

            default:
                return floorColor;
        }
    }

    private void GenerateRacks()
    {
        int rackId = 1;

        foreach (Vector2Int cell in Map.RackCells)
        {
            Vector3 position = Map.GetWorldPosition(cell);

            if (rackPrefab != null)
            {
                GameObject rack = Instantiate(
                    rackPrefab,
                    position,
                    Quaternion.identity,
                    racksRoot
                );

                rack.name = $"Rack_{rackId}";
            }
            else
            {
                CreateDefaultRack(position, rackId);
            }

            rackId++;
        }
    }

    private void CreateDefaultRack(
        Vector3 position, int rackId)
    {
        Transform rack = CreateContainer(
            $"Rack_{rackId}", racksRoot);

        rack.position = position;

        // Four vertical supports
        float[] offsets = { -0.38f, 0.38f };

        foreach (float x in offsets)
        {
            foreach (float z in offsets)
            {
                CreateCube(
                    "Support",
                    position + new Vector3(x, 1.1f, z),
                    new Vector3(0.07f, 2.2f, 0.07f),
                    rackColor,
                    rack
                );
            }
        }

        // Four storage levels
        for (int level = 0;
             level < LayoutConfig.RackLevels;
             level++)
        {
            float height = 0.25f + level * 0.55f;

            CreateCube(
                $"Shelf_{level + 1}",
                position + new Vector3(0f, height, 0f),
                new Vector3(0.85f, 0.08f, 0.85f),
                rackColor,
                rack
            );
        }
    }

    private void CreateDockMarker(Vector2Int cell)
    {
        Vector3 position = Map.GetWorldPosition(cell);

        position.y = 0.005f;

        CreateCube(
            $"Dock_{cell.x}_{cell.y}",
            position,
            new Vector3(0.65f, 0.01f, 0.65f),
            Color.white,
            markersRoot
        );
    }

    private GameObject CreateCube(
        string objectName,
        Vector3 position,
        Vector3 scale,
        Color color,
        Transform parent)
    {
        GameObject cube =
            GameObject.CreatePrimitive(PrimitiveType.Cube);

        cube.name = objectName;

        cube.transform.SetParent(parent);
        cube.transform.position = position;
        cube.transform.localScale = scale;

        Renderer renderer = cube.GetComponent<Renderer>();

        MaterialPropertyBlock properties =
            new MaterialPropertyBlock();

        properties.SetColor("_BaseColor", color);
        properties.SetColor("_Color", color);

        renderer.SetPropertyBlock(properties);

        return cube;
    }

    private Transform CreateContainer(
        string objectName, Transform parent)
    {
        GameObject container = new GameObject(objectName);

        container.transform.SetParent(parent, false);

        return container.transform;
    }

    private void ClearWarehouse()
    {
        if (warehouseRoot != null)
        {
            warehouseRoot.gameObject.SetActive(false);
            Destroy(warehouseRoot.gameObject);
        }
    }
}

