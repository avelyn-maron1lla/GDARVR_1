using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The player's phone: a quest-giver who introduces the task, then texts the next step.
public class PhoneGuide : MonoBehaviour
{
    public string sender = "Boss";
    [TextArea] public string[] introMessages =
    {
        "Hey, thanks for coming in! Go experiment with everything on the desk. Just don't break anything, haha.",
        "Point at a part and pull the trigger to read about it, or poke it on the Inventory board.",
        "Grab a part, bring it to the glowing slot on the motherboard and let go when it turns green.",
    };
    public TMP_Text senderLabel;
    public TMP_Text message;
    public TMP_Text pageLabel;
    public Button nextButton;

    public bool IntroDone => page >= introMessages.Length;
    public event Action MessageChanged;

    private int page;
    private string objective = "";

    private void Awake()
    {
        if (nextButton != null) nextButton.onClick.AddListener(Next);
    }

    private void Start() => Render();

    public void Next()
    {
        if (IntroDone) return;
        page++;
        Render();
        MessageChanged?.Invoke();
    }

    // Starts the messages over: with the boss's intro (Story) or straight at the current goal.
    public void Restart(bool withIntro)
    {
        page = withIntro ? 0 : introMessages.Length;
        Render();
    }

    // The current goal; shown once the intro is done.
    public void SetObjective(string text)
    {
        if (text == objective) return;
        objective = text;
        if (!IntroDone) return;
        Render();
        MessageChanged?.Invoke();
    }

    private void Render()
    {
        if (senderLabel != null) senderLabel.text = sender;
        if (message != null) message.text = IntroDone ? objective : introMessages[page];
        if (pageLabel != null) pageLabel.text = IntroDone ? "" : $"{page + 1}/{introMessages.Length}";
        if (nextButton != null) nextButton.gameObject.SetActive(!IntroDone);
    }
}
