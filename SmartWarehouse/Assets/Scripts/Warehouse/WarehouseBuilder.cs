using System.Collections.Generic;
using UnityEngine;

public class WarehouseBuilder : MonoBehaviour
{
    [Header("Configuration")]
    [SerializeField] private LayoutConfig config = new LayoutConfig();

    [Header("Warehouse Prefabs")]
    [SerializeField] private GameObject rackPrefab;
    [SerializeField] private GameObject floorPrefab;
    [SerializeField] private GameObject stationPrefab;
    [SerializeField] private GameObject palletPrefab;

    [Header("Traffic Markings")]
    [SerializeField] private bool showTrafficArrows = true;

    [SerializeField] private Material trafficArrowMaterial;

    [SerializeField]
    private Color trafficArrowColor =
        new Color(0.15f, 0.20f, 0.27f);

    private Mesh trafficArrowMesh;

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
    public Inventory Inventory { get; private set; }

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
        Inventory = new Inventory(Map, config);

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

        if (showTrafficArrows)
        {
            GenerateTrafficArrows();
        }

        Debug.Log(
            $"Warehouse generated: " +
            $"{Map.Width} x {Map.Height}, " +
            $"{Map.RackCells.Count} racks."
        );

        Debug.Log(
            $"Inventory initialized: " +
            $"{Inventory.ProductCount} products, " +
            $"{Inventory.FreeStorageSlots} free slots."
        );
    }


    private void GenerateTrafficArrows()
    {
        if (trafficArrowMaterial == null)
        {
            Debug.LogWarning("Traffic arrow material is missing.");
            return;
        }

        List<Vector3> vertices = new();
        List<int> triangles = new();

        for (int x = 0; x < Map.Width; x++)
        {
            for (int y = 0; y < Map.Height; y++)
            {
                Vector2Int cell = new Vector2Int(x, y);

                if (!Map.IsWalkable(cell))
                    continue;

                foreach (Vector2Int exit in Map.GetExits(cell))
                {
                    Vector2Int direction = exit - cell;

                    Vector3 forward = new Vector3(
                        direction.x,
                        0f,
                        direction.y
                    ).normalized;

                    Vector3 position =
                        Map.GetWorldPosition(cell);

                    position.y = 0.025f;
                    position += forward * 0.22f;

                    AddArrowGeometry(
                        position,
                        forward,
                        vertices,
                        triangles
                    );
                }
            }
        }

        trafficArrowMesh = new Mesh();
        trafficArrowMesh.name = "Traffic Arrow Mesh";

        if (vertices.Count > 65535)
        {
            trafficArrowMesh.indexFormat =
                UnityEngine.Rendering.IndexFormat.UInt32;
        }

        trafficArrowMesh.SetVertices(vertices);
        trafficArrowMesh.SetTriangles(triangles, 0);
        trafficArrowMesh.RecalculateNormals();
        trafficArrowMesh.RecalculateBounds();

        GameObject arrows = new GameObject("Traffic Arrows");

        arrows.transform.SetParent(markersRoot);
        arrows.transform.position = Vector3.zero;
        arrows.transform.rotation = Quaternion.identity;

        MeshFilter meshFilter =
            arrows.AddComponent<MeshFilter>();

        meshFilter.sharedMesh = trafficArrowMesh;

        MeshRenderer meshRenderer =
            arrows.AddComponent<MeshRenderer>();

        meshRenderer.sharedMaterial = trafficArrowMaterial;

        meshRenderer.shadowCastingMode =
            UnityEngine.Rendering.ShadowCastingMode.Off;

        meshRenderer.receiveShadows = false;

        MaterialPropertyBlock properties =
            new MaterialPropertyBlock();

        properties.SetColor("_BaseColor", trafficArrowColor);

        meshRenderer.SetPropertyBlock(properties);

        Debug.Log($"Generated {vertices.Count / 7} traffic arrows.");
    }



    private void AddArrowGeometry(
        Vector3 position,
        Vector3 forward,
        List<Vector3> vertices,
        List<int> triangles)
    {
        Vector3 right =
            Vector3.Cross(Vector3.up, forward).normalized;

        int start = vertices.Count;

        // Arrow shaft
        vertices.Add(position - right * 0.035f - forward * 0.15f);
        vertices.Add(position - right * 0.035f + forward * 0.035f);
        vertices.Add(position + right * 0.035f + forward * 0.035f);
        vertices.Add(position + right * 0.035f - forward * 0.15f);

        triangles.Add(start);
        triangles.Add(start + 1);
        triangles.Add(start + 2);

        triangles.Add(start);
        triangles.Add(start + 2);
        triangles.Add(start + 3);

        // Arrow head
        vertices.Add(position - right * 0.105f + forward * 0.035f);
        vertices.Add(position + forward * 0.16f);
        vertices.Add(position + right * 0.105f + forward * 0.035f);

        triangles.Add(start + 4);
        triangles.Add(start + 5);
        triangles.Add(start + 6);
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

                if (floorPrefab != null)
                {
                    GameObject tile = Instantiate(
                        floorPrefab,
                        position,
                        Quaternion.identity,
                        floorRoot
                    );

                    tile.name = $"Cell_{x}_{y}";

                    Renderer renderer =
                        tile.GetComponent<Renderer>();

                    MaterialPropertyBlock properties =
                        new MaterialPropertyBlock();

                    properties.SetColor(
                        "_BaseColor",
                        GetCellColor(type)
                    );

                    renderer.SetPropertyBlock(properties);
                }
                else
                {
                    CreateCube(
                        $"Cell_{x}_{y}",
                        position,
                        new Vector3(0.98f, 0.1f, 0.98f),
                        GetCellColor(type),
                        floorRoot
                    );
                }

                if (type == WarehouseCellType.Dock)
                {
                    CreateDockMarker(cell);
                }

                if (type == WarehouseCellType.Receiving ||
                    type == WarehouseCellType.Shipping)
                {
                    CreateStationMarker(cell);
                }
            }
        }
    }

    private void CreateStationMarker(Vector2Int cell)
    {
        Vector3 position = Map.GetWorldPosition(cell);

        WarehouseCellType type = Map.GetCellType(cell);

        // Station floor markings
        if (stationPrefab != null)
        {
            GameObject station = Instantiate(
                stationPrefab,
                position,
                Quaternion.identity,
                markersRoot
            );

            station.name = $"Station_{cell.x}_{cell.y}";
        }

        // Pallet outside the traffic grid
        if (palletPrefab != null)
        {
            Vector3 palletPosition = position;

            if (type == WarehouseCellType.Receiving)
            {
                palletPosition.z += LayoutConfig.CellSize;
            }
            else
            {
                palletPosition.z -= LayoutConfig.CellSize;
            }

            GameObject pallet = Instantiate(
                palletPrefab,
                palletPosition,
                Quaternion.identity,
                markersRoot
            );

            string stationType =
                type == WarehouseCellType.Receiving
                ? "Receiving"
                : "Shipping";

            pallet.name =
                $"{stationType}_Pallet_{cell.x}_{cell.y}";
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

    public Transform GetRackTransform(int rackId)
    {
        if (racksRoot == null)
            return null;

        int index = rackId - 1;

        if (index < 0 || index >= racksRoot.childCount)
            return null;

        return racksRoot.GetChild(index);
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

        if (trafficArrowMesh != null)
        {
            Destroy(trafficArrowMesh);
            trafficArrowMesh = null;
        }
    }

    private void OnDestroy()
    {
        if (trafficArrowMesh != null)
        {
            Destroy(trafficArrowMesh);
        }
    }
}

