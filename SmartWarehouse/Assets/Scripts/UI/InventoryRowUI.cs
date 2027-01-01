
using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class InventoryRowUI : MonoBehaviour
{
    [Header("Texts")]
    [SerializeField] private TMP_Text idText;
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private TMP_Text stockText;
    [SerializeField] private TMP_Text reservedText;
    [SerializeField] private TMP_Text availableText;
    [SerializeField] private TMP_Text locationText;

    [Header("Selection")]
    [SerializeField] private Button rowButton;

    [SerializeField]
    private Color normalColor =
        new Color(0.13f, 0.18f, 0.24f);

    [SerializeField]
    private Color selectedColor =
        new Color(0.24f, 0.36f, 0.47f);

    private string productId;
    private Action<string> onSelected;

    private void Awake()
    {
        rowButton.onClick.AddListener(SelectRow);

        rowButton.transition =
            Selectable.Transition.None;
    }

    public void Bind(
        Product product,
        bool selected,
        Action<string> callback)
    {
        productId = product.Id;
        onSelected = callback;

        idText.text = product.Id;

        nameText.richText = false;
        nameText.text = product.Name;

        stockText.text = product.Quantity.ToString();

        reservedText.text =
            product.ReservedStock.ToString();

        availableText.text =
            product.AvailableStock.ToString();

        locationText.text = product.Location;

        rowButton.image.color =
            selected ? selectedColor : normalColor;
    }

    private void SelectRow()
    {
        onSelected?.Invoke(productId);
    }
}
