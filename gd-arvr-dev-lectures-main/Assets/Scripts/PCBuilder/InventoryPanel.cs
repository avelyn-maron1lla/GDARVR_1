using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Inventory checklist. One row per part, ticked off when the part is installed. Poking or
// pointing at a row shows that part's information and highlights it on the bench.
public class InventoryPanel : MonoBehaviour
{
    public PCBuildController controller;
    public PCPart[] parts;
    public Button[] rows;
    public TMP_Text[] rowLabels;
    public TMP_Text footer;
    public Button resetButton;

    private string[] shown;

    private void Awake()
    {
        shown = new string[rowLabels.Length];
        for (int i = 0; i < rows.Length && i < parts.Length; i++)
        {
            var part = parts[i];
            rows[i].onClick.AddListener(() => controller.ShowPart(part, true));
        }
        if (resetButton != null) resetButton.onClick.AddListener(() => controller.ResetBuild());
    }

    public void Refresh()
    {
        int installed = 0;
        for (int i = 0; i < parts.Length && i < rowLabels.Length; i++)
        {
            var part = parts[i];
            if (part.IsInstalled) installed++;
            string text = part.IsInstalled
                ? $"<color=#4CFF73>[x]</color>  {part.partName}"
                : $"[  ]  {part.partName}";
            if (text == shown[i]) continue;
            shown[i] = text;
            rowLabels[i].text = text;
        }
        if (footer != null)
            footer.text = installed == parts.Length ? "<color=#4CFF73>All parts installed!</color>" : $"{installed} / {parts.Length} installed";
    }
}
