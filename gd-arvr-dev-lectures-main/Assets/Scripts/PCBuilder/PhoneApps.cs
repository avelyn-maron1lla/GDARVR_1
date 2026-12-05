using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The phone's three screens, switched with the tabs at the bottom: the guide (next step), the item
// catalogue (every part and tool, paged with back / forward, closed with X) and the settings
// (volume sliders and the hints switch, shared by both phones, and a button back to the start menu).
public class PhoneApps : MonoBehaviour
{
    public GameObject messagesPage, cataloguePage, settingsPage;
    public Button messagesTab, catalogueTab, settingsTab;

    [Header("Catalogue")]
    public PCPart[] items;
    public TMP_Text itemTitle, itemBody, itemPage;
    public RawImage itemImage;
    public Button previousButton, nextButton, closeCatalogueButton;

    [Header("Settings")]
    public Slider masterSlider, effectsSlider;
    public Button hintsButton, menuButton, closeSettingsButton;
    public TMP_Text hintsLabel;

    private int index;

    private void Awake()
    {
        messagesTab.onClick.AddListener(() => Open(messagesPage));
        catalogueTab.onClick.AddListener(() => Open(cataloguePage));
        settingsTab.onClick.AddListener(() => Open(settingsPage));
        previousButton.onClick.AddListener(() => Page(-1));
        nextButton.onClick.AddListener(() => Page(1));
        closeCatalogueButton.onClick.AddListener(() => Open(messagesPage));
        closeSettingsButton.onClick.AddListener(() => Open(messagesPage));
        masterSlider.onValueChanged.AddListener(GameSession.SetMasterVolume);
        effectsSlider.onValueChanged.AddListener(GameSession.SetEffectsVolume);
        hintsButton.onClick.AddListener(() => GameSession.SetHints(!GameSession.HintsSetting));
        menuButton.onClick.AddListener(() =>
        {
            if (GameSession.Current != null) GameSession.Current.OpenMenu();
            Open(messagesPage);
        });
        Open(messagesPage);
    }

    private void OnEnable() => GameSession.Changed += SyncSettings;
    private void OnDisable() => GameSession.Changed -= SyncSettings;

    public void Open(GameObject page)
    {
        messagesPage.SetActive(page == messagesPage);
        cataloguePage.SetActive(page == cataloguePage);
        settingsPage.SetActive(page == settingsPage);
        if (page == cataloguePage) ShowItem();
        if (page == settingsPage) SyncSettings();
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

    private void SyncSettings()
    {
        masterSlider.SetValueWithoutNotify(GameSession.MasterVolume);
        effectsSlider.SetValueWithoutNotify(GameSession.EffectsVolume);
        hintsLabel.text = $"Hints: {(GameSession.HintsSetting ? "On" : "Off")}";
    }
}
