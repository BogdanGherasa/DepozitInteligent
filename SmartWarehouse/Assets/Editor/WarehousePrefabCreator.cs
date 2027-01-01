
using UnityEngine;
using UnityEditor;

public static class WarehousePrefabCreator
{
    private const string PrefabPath =
        "Assets/Prefabs/Warehouse/";

    private const string MaterialPath =
        "Assets/Materials/";

    [MenuItem("Tools/Warehouse/Generate Prefabs")]
    public static void GeneratePrefabs()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogWarning("Stop Play Mode first.");
            return;
        }

        EnsureFolder("Assets", "Prefabs");
        EnsureFolder("Assets/Prefabs", "Warehouse");
        EnsureFolder("Assets", "Materials");

        Material metal = CreateMaterial(
            "Warehouse_Metal",
            new Color(0.18f, 0.26f, 0.38f),
            0.55f
        );

        Material beam = CreateMaterial(
            "Warehouse_Beam",
            new Color(0.95f, 0.48f, 0.10f),
            0.3f
        );

        Material shelf = CreateMaterial(
            "Warehouse_Shelf",
            new Color(0.60f, 0.64f, 0.69f),
            0.25f
        );

        Material floor = CreateMaterial(
            "Warehouse_Floor",
            Color.white,
            0.1f
        );

        Material marking = CreateMaterial(
            "Warehouse_Marking",
            Color.white,
            0f
        );

        CreateRackPrefab(metal, beam, shelf);
        CreateFloorPrefab(floor);
        CreateStationPrefab(marking);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("Warehouse prefabs generated successfully.");
    }

    private static void CreateRackPrefab(
        Material metal,
        Material beam,
        Material shelf)
    {
        GameObject root = new GameObject("Rack");

        float[] offsets = { -0.38f, 0.38f };

        // Vertical metal supports
        foreach (float x in offsets)
        {
            foreach (float z in offsets)
            {
                CreatePart(
                    "Support",
                    root.transform,
                    new Vector3(x, 1.1f, z),
                    new Vector3(0.06f, 2.2f, 0.06f),
                    metal
                );
            }
        }

        // Four storage levels
        for (int level = 0; level < 4; level++)
        {
            float height = 0.25f + level * 0.55f;

            CreatePart(
                $"Shelf_{level + 1}",
                root.transform,
                new Vector3(0f, height, 0f),
                new Vector3(0.82f, 0.05f, 0.82f),
                shelf
            );

            foreach (float z in offsets)
            {
                CreatePart(
                    $"Beam_{level + 1}",
                    root.transform,
                    new Vector3(0f, height, z),
                    new Vector3(0.86f, 0.09f, 0.06f),
                    beam
                );
            }
        }

        SavePrefab(root, "Rack");
    }

    private static void CreateFloorPrefab(Material material)
    {
        GameObject floor =
            GameObject.CreatePrimitive(PrimitiveType.Cube);

        floor.name = "Floor";

        floor.transform.localScale =
            new Vector3(0.98f, 0.1f, 0.98f);

        floor.GetComponent<Renderer>().sharedMaterial =
            material;

        SavePrefab(floor, "Floor");
    }

    private static void CreateStationPrefab(Material material)
    {
        GameObject root = new GameObject("Station");

        float[] offsets = { -0.4f, 0.4f };

        foreach (float offset in offsets)
        {
            CreatePart(
                "Horizontal Marking",
                root.transform,
                new Vector3(0f, 0.01f, offset),
                new Vector3(0.85f, 0.01f, 0.04f),
                material
            );

            CreatePart(
                "Vertical Marking",
                root.transform,
                new Vector3(offset, 0.01f, 0f),
                new Vector3(0.04f, 0.01f, 0.85f),
                material
            );
        }

        SavePrefab(root, "Station");
    }

    private static GameObject CreatePart(
        string partName,
        Transform parent,
        Vector3 position,
        Vector3 scale,
        Material material)
    {
        GameObject part =
            GameObject.CreatePrimitive(PrimitiveType.Cube);

        part.name = partName;
        part.transform.SetParent(parent, false);
        part.transform.localPosition = position;
        part.transform.localScale = scale;

        part.GetComponent<Renderer>().sharedMaterial =
            material;

        Collider collider = part.GetComponent<Collider>();

        if (collider != null)
            Object.DestroyImmediate(collider);

        return part;
    }

    private static Material CreateMaterial(
        string materialName,
        Color color,
        float metallic)
    {
        string path =
            MaterialPath + materialName + ".mat";

        Material existing =
            AssetDatabase.LoadAssetAtPath<Material>(path);

        if (existing != null)
            return existing;

        Shader shader = Shader.Find(
            "Universal Render Pipeline/Lit"
        );

        if (shader == null)
            throw new System.InvalidOperationException(
                "URP Lit shader not found."
            );

        Material material = new Material(shader);

        material.SetColor("_BaseColor", color);
        material.SetFloat("_Metallic", metallic);
        material.SetFloat("_Smoothness", 0.35f);

        AssetDatabase.CreateAsset(material, path);

        return material;
    }

    private static void SavePrefab(
        GameObject root, string prefabName)
    {
        string path =
            PrefabPath + prefabName + ".prefab";

        if (AssetDatabase.LoadAssetAtPath<GameObject>(path)
            == null)
        {
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }

        Object.DestroyImmediate(root);
    }

    private static void EnsureFolder(
        string parent, string folderName)
    {
        if (!AssetDatabase.IsValidFolder(
            parent + "/" + folderName))
        {
            AssetDatabase.CreateFolder(parent, folderName);
        }
    }
}
