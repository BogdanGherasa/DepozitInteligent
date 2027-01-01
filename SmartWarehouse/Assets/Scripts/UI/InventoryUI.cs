
using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class InventoryUI : MonoBehaviour
{
    [Header("Warehouse")]
    [SerializeField] private WarehouseBuilder warehouseBuilder;

    [Header("Table")]
    [SerializeField] private Transform rowsContainer;
    [SerializeField] private InventoryRowUI rowPrefab;
    [SerializeField] private TMP_InputField searchInput;
    [SerializeField] private TMP_Text summaryText;

    [Header("Pagination")]
    [SerializeField] private Button previousButton;
    [SerializeField] private Button nextButton;
    [SerializeField] private TMP_Text pageText;

    [Header("Add Product")]
    [SerializeField] private TMP_InputField nameInput;
    [SerializeField] private TMP_InputField quantityInput;
    [SerializeField] private Button addButton;

    [Header("Selection")]
    [SerializeField] private TMP_Text selectedText;
    [SerializeField] private Button deleteButton;
    [SerializeField] private TMP_Text messageText;

    private const int PageSize = 10;

    private Inventory inventory;

    private readonly List<InventoryRowUI> rows = new();

    private int currentPage = 0;
    private int totalPages = 1;

    private string selectedProductId;

    private bool needsRefresh = true;

    private void Awake()
    {
        CreateRows();
    }

    private void OnEnable()
    {
        searchInput.onValueChanged.AddListener(OnSearch);

        previousButton.onClick.AddListener(PreviousPage);
        nextButton.onClick.AddListener(NextPage);

        addButton.onClick.AddListener(AddProduct);
        deleteButton.onClick.AddListener(DeleteProduct);

        needsRefresh = true;
    }

    private void OnDisable()
    {
        searchInput.onValueChanged.RemoveListener(OnSearch);

        previousButton.onClick.RemoveListener(PreviousPage);
        nextButton.onClick.RemoveListener(NextPage);

        addButton.onClick.RemoveListener(AddProduct);
        deleteButton.onClick.RemoveListener(DeleteProduct);

        BindInventory(null);
    }

    private void LateUpdate()
    {
        if (warehouseBuilder == null)
            return;

        if (inventory != warehouseBuilder.Inventory)
        {
            BindInventory(warehouseBuilder.Inventory);
        }

        if (needsRefresh)
        {
            RefreshUI();
            needsRefresh = false;
        }
    }

    // Create reusable table rows
    private void CreateRows()
    {
        for (int i = 0; i < PageSize; i++)
        {
            InventoryRowUI row = Instantiate(
                rowPrefab,
                rowsContainer
            );

            row.gameObject.SetActive(false);

            rows.Add(row);
        }
    }

    // Connect to the current inventory
    private void BindInventory(Inventory newInventory)
    {
        if (inventory != null)
        {
            inventory.Changed -= OnInventoryChanged;
        }

        inventory = newInventory;

        if (inventory != null)
        {
            inventory.Changed += OnInventoryChanged;
        }

        currentPage = 0;
        selectedProductId = null;

        needsRefresh = true;
    }

    private void OnInventoryChanged()
    {
        needsRefresh = true;
    }

    // Search products by ID or name
    private List<Product> GetFilteredProducts()
    {
        string query = searchInput.text.Trim();

        return inventory.Products
            .Where(product =>
                product.Id.IndexOf(
                    query,
                    StringComparison.OrdinalIgnoreCase) >= 0
                ||
                product.Name.IndexOf(
                    query,
                    StringComparison.OrdinalIgnoreCase) >= 0
            )
            .OrderBy(product => product.RackId)
            .ThenBy(product => product.Level)
            .ToList();
    }

    // Update the table and statistics
    private void RefreshUI()
    {
        if (inventory == null)
        {
            foreach (InventoryRowUI row in rows)
                row.gameObject.SetActive(false);

            summaryText.text = "Inventory unavailable";

            addButton.interactable = false;
            deleteButton.interactable = false;
            previousButton.interactable = false;
            nextButton.interactable = false;

            return;
        }

        List<Product> filtered = GetFilteredProducts();

        totalPages = Mathf.Max(
            1,
            Mathf.CeilToInt(
                filtered.Count / (float)PageSize)
        );

        currentPage = Mathf.Clamp(
            currentPage, 0, totalPages - 1);

        List<Product> pageProducts = filtered
            .Skip(currentPage * PageSize)
            .Take(PageSize)
            .ToList();

        if (!pageProducts.Any(
            p => p.Id == selectedProductId))
        {
            selectedProductId = null;
        }

        for (int i = 0; i < rows.Count; i++)
        {
            if (i < pageProducts.Count)
            {
                Product product = pageProducts[i];

                rows[i].gameObject.SetActive(true);

                rows[i].Bind(
                    product,
                    product.Id == selectedProductId,
                    SelectProduct
                );
            }
            else
            {
                rows[i].gameObject.SetActive(false);
            }
        }

        summaryText.text =
            $"Products: {inventory.ProductCount} | " +
            $"Capacity: {inventory.TotalStorageSlots} | " +
            $"Free: {inventory.FreeStorageSlots}";

        pageText.text =
            $"Page {currentPage + 1} / {totalPages}";

        previousButton.interactable =
            currentPage > 0;

        nextButton.interactable =
            currentPage < totalPages - 1;

        addButton.interactable =
            inventory.FreeStorageSlots > 0;

        UpdateSelection();
    }

    // Search
    private void OnSearch(string value)
    {
        currentPage = 0;
        selectedProductId = null;

        needsRefresh = true;
    }

    // Pagination
    private void PreviousPage()
    {
        if (currentPage > 0)
        {
            currentPage--;
            selectedProductId = null;
            needsRefresh = true;
        }
    }

    private void NextPage()
    {
        if (currentPage < totalPages - 1)
        {
            currentPage++;
            selectedProductId = null;
            needsRefresh = true;
        }
    }

    // Product selection
    private void SelectProduct(string productId)
    {
        selectedProductId = productId;

        needsRefresh = true;
    }

    private void UpdateSelection()
    {
        if (selectedProductId != null &&
            inventory.TryGetProduct(
                selectedProductId, out Product product))
        {
            selectedText.richText = false;

            selectedText.text =
                $"Selected: {product.Id} - {product.Name}";

            deleteButton.interactable =
                !product.HasPendingWork;
        }
        else
        {
            selectedText.text = "No product selected";

            deleteButton.interactable = false;
        }
    }

    // Add a new product
    private void AddProduct()
    {
        if (inventory == null)
            return;

        string productName = nameInput.text.Trim();

        if (string.IsNullOrWhiteSpace(productName))
        {
            ShowMessage("Enter a product name.", false);
            return;
        }

        if (!int.TryParse(
                quantityInput.text, out int quantity)
            || quantity < 0
            || quantity > LayoutConfig.MaxQuantityPerProduct)
        {
            ShowMessage(
                "Quantity must be between 0 and 100.",
                false
            );

            return;
        }

        if (!inventory.TryAddProduct(
                productName, quantity, out Product product))
        {
            ShowMessage("Cannot add product.", false);
            return;
        }

        nameInput.text = "";
        quantityInput.text = "";

        searchInput.SetTextWithoutNotify("");

        List<Product> filtered = GetFilteredProducts();

        int index = filtered.FindIndex(
            p => p.Id == product.Id);

        currentPage = Mathf.Max(0, index) / PageSize;

        selectedProductId = product.Id;

        ShowMessage(
            $"{product.Id} added at {product.Location}.",
            true
        );

        needsRefresh = true;
    }

    // Delete the selected product
    private void DeleteProduct()
    {
        if (inventory == null ||
            selectedProductId == null)
        {
            return;
        }

        if (!inventory.TryDeleteProduct(selectedProductId))
        {
            ShowMessage(
                "Product cannot be deleted. Check active tasks.",
                false
            );

            return;
        }

        ShowMessage(
            $"{selectedProductId} deleted.",
            true
        );

        selectedProductId = null;

        needsRefresh = true;
    }

    // Display success or error messages
    private void ShowMessage(string message, bool success)
    {
        messageText.text = message;

        messageText.color = success
            ? new Color(0.40f, 0.85f, 0.60f)
            : new Color(1f, 0.40f, 0.40f);
    }
}
