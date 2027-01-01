
using System.Collections.Generic;
using UnityEngine;

public class InventoryVisualizer : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private WarehouseBuilder warehouseBuilder;
    [SerializeField] private GameObject boxPrefab;

    private Inventory currentInventory;
    private Transform boxesRoot;

    private bool needsRefresh = true;

    private readonly Dictionary<int, GameObject> boxes = new();
    private readonly HashSet<int> activeSlots = new();

    public int VisibleBoxCount => activeSlots.Count;

    private void LateUpdate()
    {
        if (warehouseBuilder == null)
            return;

        if (currentInventory != warehouseBuilder.Inventory)
        {
            BindInventory(warehouseBuilder.Inventory);
        }

        if (currentInventory == null ||
            boxPrefab == null ||
            !needsRefresh)
        {
            return;
        }

        RefreshBoxes();

        needsRefresh = false;
    }

    private void BindInventory(Inventory inventory)
    {
        if (currentInventory != null)
        {
            currentInventory.Changed -= OnInventoryChanged;
        }

        ClearBoxes();

        currentInventory = inventory;

        if (currentInventory != null)
        {
            currentInventory.Changed += OnInventoryChanged;
        }

        needsRefresh = true;
    }

    private void OnInventoryChanged()
    {
        needsRefresh = true;
    }

    private void RefreshBoxes()
    {
        EnsureBoxesRoot();

        activeSlots.Clear();

        foreach (Product product in currentInventory.Products)
        {
            if (product.Quantity <= 0)
                continue;

            int slot =
                (product.RackId - 1) * LayoutConfig.RackLevels
                + product.Level - 1;

            if (!boxes.TryGetValue(slot, out GameObject box))
            {
                Transform anchor = GetStorageAnchor(product);

                if (anchor == null)
                {
                    Debug.LogWarning(
                        $"Missing storage slot: {product.Location}");

                    continue;
                }

                box = Instantiate(
                    boxPrefab,
                    anchor.position,
                    anchor.rotation,
                    boxesRoot
                );

                AlignBoxToShelf(box, anchor);

                boxes.Add(slot, box);
            }

            box.name =
                $"Box_{product.Id}_{product.Location}";

            activeSlots.Add(slot);

            if (!box.activeSelf)
            {
                box.SetActive(true);
            }
        }

        // Hide empty or deleted products
        foreach (var entry in boxes)
        {
            if (!activeSlots.Contains(entry.Key))
            {
                entry.Value.SetActive(false);
            }
        }
    }

    private Transform GetStorageAnchor(Product product)
    {
        Transform rack =
            warehouseBuilder.GetRackTransform(product.RackId);

        if (rack == null)
            return null;

        return rack.Find(
            $"StorageSlots/Level_{product.Level}");
    }

    private void AlignBoxToShelf(
        GameObject box, Transform anchor)
    {
        Renderer[] renderers =
            box.GetComponentsInChildren<Renderer>(true);

        if (renderers.Length == 0)
            return;

        Bounds bounds = renderers[0].bounds;

        foreach (Renderer renderer in renderers)
        {
            bounds.Encapsulate(renderer.bounds);
        }

        Vector3 boxBottom = new Vector3(
            bounds.center.x,
            bounds.min.y,
            bounds.center.z
        );

        Vector3 offset = anchor.position - boxBottom;

        // Small gap to prevent clipping
        offset.y += 0.003f;

        box.transform.position += offset;
    }

    private void EnsureBoxesRoot()
    {
        if (boxesRoot != null)
            return;

        GameObject root =
            new GameObject("Inventory Boxes");

        root.transform.SetParent(transform, false);

        boxesRoot = root.transform;
    }

    private void ClearBoxes()
    {
        if (boxesRoot != null)
        {
            boxesRoot.gameObject.SetActive(false);

            Destroy(boxesRoot.gameObject);

            boxesRoot = null;
        }

        boxes.Clear();
        activeSlots.Clear();
    }

    private void OnDisable()
    {
        BindInventory(null);
    }
}
