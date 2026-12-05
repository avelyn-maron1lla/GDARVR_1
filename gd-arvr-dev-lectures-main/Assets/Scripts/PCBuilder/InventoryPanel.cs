using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Inventory checklist. One row per part, ticked off when the part is installed (and screwed down,
// if it has screws). Tools get a row without a box. Poking or pointing at a row shows that part's
// information and highlights it on the bench.
public class InventoryPanel : MonoBehaviour
{
    public PCBuildController controller;
    public PCPart[] parts;
    public Button[] rows;
    public TMP_Text[] rowLabels;
    public TMP_Text footer;
    [Tooltip("The challenge clock, set by GameSession.")]
    public TMP_Text timer;
    public Button resetButton;

    private string[] shown;

    private void Awake()
    {
        shown = new string[rowLabels.Length];
        for (int i = 0; i < rows.Length && i < parts.Length; i++)
        {
            int index = i;
            rows[i].onClick.AddListener(() => controller.ShowPart(parts[index], true));
        }
        if (resetButton != null) resetButton.onClick.AddListener(() => controller.ResetBuild());
    }

    public void Refresh()
    {
        int done = 0, total = 0;
        for (int i = 0; i < parts.Length && i < rowLabels.Length; i++)
        {
            var part = parts[i];
            string text;
            if (part.isTool) text = $"<color=#9FE8E8>Tool:</color>  {part.partName}";
            else
            {
                total++;
                bool finished = PCBuildController.IsDone(part);
                if (finished) done++;
                text = finished ? $"<color=#4CFF73>[x]</color>  {part.partName}"
                    : part.IsInstalled ? $"[~]  {part.partName}  <size=80%>screws {part.DrivenScrews}/{part.screws.Length}</size>"
                    : $"[  ]  {part.partName}";
            }
            if (text == shown[i]) continue;
            shown[i] = text;
            rowLabels[i].text = text;
        }
        if (footer != null)
            footer.text = done == total ? "<color=#4CFF73>All parts installed!</color>" : $"{done} / {total} installed";
    }
}
