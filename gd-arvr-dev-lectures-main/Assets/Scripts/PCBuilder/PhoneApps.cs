using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The phone's two screens, switched with the tabs at the bottom: the guide (next step) and the item
// catalogue (every part and tool, paged with back / forward, closed with X). The settings are on
// SettingsPanel.
public class PhoneApps : MonoBehaviour
{
    public GameObject messagesPage, cataloguePage;
    public Button messagesTab, catalogueTab;

    [Header("Catalogue")]
    public PCPart[] items;
    public TMP_Text itemTitle, itemBody, itemPage;
    public RawImage itemImage;
    public Button previousButton, nextButton, closeCatalogueButton;

    private int index;

    private void Awake()
    {
        messagesTab.onClick.AddListener(() => Open(messagesPage));
        catalogueTab.onClick.AddListener(() => Open(cataloguePage));
        previousButton.onClick.AddListener(() => Page(-1));
        nextButton.onClick.AddListener(() => Page(1));
        closeCatalogueButton.onClick.AddListener(() => Open(messagesPage));
        Open(messagesPage);
    }

    public void Open(GameObject page)
    {
        messagesPage.SetActive(page == messagesPage);
        cataloguePage.SetActive(page == cataloguePage);
        if (page == cataloguePage) ShowItem();
    }

    private void Page(int step)
    {
        if (items == null || items.Length == 0) return;
        index = (index + step + items.Length) % items.Length;
        ShowItem();
    }

    private void ShowItem()
    {
        if (items == null || items.Length == 0) return;
        var part = items[index];
        itemTitle.text = (part.isTool ? "Tool: " : "") + part.partName;
        string body = "";
        if (!string.IsNullOrEmpty(part.fullName)) body += $"<b>{part.fullName}</b>\n";
        if (!string.IsNullOrEmpty(part.company)) body += $"<size=85%>{part.company}</size>\n";
        body += $"\n{part.specs}\n\n<color=#9FE8E8>Uses</color>\n{part.functions}";
        itemBody.text = body;
        itemPage.text = $"{index + 1} / {items.Length}";
        itemImage.texture = part.preview;
        itemImage.enabled = part.preview != null;
    }
}
