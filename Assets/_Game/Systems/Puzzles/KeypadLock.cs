using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// The castle gate in the fort. Adam's TV across the room flashes the password one number at a time,
/// with decoys mixed in: only the BLUE numbers count. Clara walks to the keypad on the gate's wall,
/// presses Interact and types the code (number keys, or move + Jump/Interact on a gamepad / the mouse).
/// A wrong code buzzes, and the TV scrambles a new one.
/// </summary>
public class KeypadLock : Objective
{
    public Transform keypad;            // where Clara stands to use it
    public TextMeshPro tv;              // text on the TV screen
    public Transform door;              // slides down when the code is right
    public Vector3 doorOffset = new Vector3(0, -3f, 0);
    public int codeLength = 4, decoys = 3;
    public AudioClip beep, buzz, unlock;
    [Tooltip("The keypad is dead until Clara swipes Warden-7's keycard (from Room 1). Swiping also wakes Adam's TV.")]
    public bool needsCard = true;
    public Renderer cardLamp;
    bool powered;

    string code = "";
    readonly List<(char d, bool real)> sequence = new List<(char, bool)>();
    bool running, panelOpen;
    string entry = "";
    int sel;
    GameObject panel;
    TextMeshProUGUI display;
    readonly List<(RectTransform rt, Image img, string key)> keys = new List<(RectTransform, Image, string)>();
    float navCool;

    static readonly Color Blue = new Color(0.35f, 0.8f, 1f), Red = new Color(1f, 0.3f, 0.3f);

    public override Vector3 MarkerPosition => keypad ? keypad.position + Vector3.up * 0.4f : transform.position;

    void Start() { if (tv) tv.text = ""; }

    public override void BeginObjective()
    {
        base.BeginObjective();
        NewCode();
        if (!needsCard) PowerOn();
    }

    void NewCode()
    {
        code = "";
        for (int i = 0; i < codeLength; i++) code += (char)('0' + Random.Range(1, 10));
        // Interleave the real digits with decoys, never two decoys at the start.
        sequence.Clear();
        var reals = new List<(char, bool)>(); foreach (var c in code) reals.Add((c, true));
        int decoysLeft = decoys;
        for (int i = 0; i < reals.Count; i++)
        {
            if (i > 0 && decoysLeft > 0 && Random.value < 0.75f) { sequence.Add(((char)('0' + Random.Range(1, 10)), false)); decoysLeft--; }
            sequence.Add(reals[i]);
        }
        while (decoysLeft-- > 0) sequence.Insert(Random.Range(1, sequence.Count), ((char)('0' + Random.Range(1, 10)), false));
    }

    IEnumerator TvLoop()
    {
        running = true;
        while (!Done)
        {
            if (tv) { tv.color = Color.white; tv.fontSize = 9; tv.text = "ADAM'S CASTLE\n<size=60%>password:\nonly <color=#5BCBFF>BLUE</color> numbers!</size>"; }
            yield return new WaitForSeconds(2.6f);
            var shown = new List<(char, bool)>(sequence);
            foreach (var (d, real) in shown)
            {
                if (Done) break;
                if (tv) { tv.fontSize = 26; tv.color = real ? Blue : Red; tv.text = d.ToString(); }
                yield return new WaitForSeconds(0.9f);
                if (tv) tv.text = "";
                yield return new WaitForSeconds(0.35f);
            }
            yield return new WaitForSeconds(0.8f);
        }
        if (tv) { tv.fontSize = 12; tv.color = new Color(0.5f, 1f, 0.6f); tv.text = "OPEN!"; }
    }

    void Update()
    {
        if (Done || !Player) return;
        if (panelOpen) { PanelInput(); return; }
        bool near = keypad && Vector3.Distance(Player.transform.position, keypad.position) < 2.4f * Mathf.Max(1f, Player.transform.lossyScale.y);
        if (near && !Player.InputLocked)
        {
            if (!powered)
            {
                GameHUD.Hint(RoomDirector.Format("The keypad is dead. Press {Interact} to swipe Warden-7's keycard."), 0.2f);
                if (GameInput.Interact.WasPressedThisFrame()) Swipe();
                return;
            }
            GameHUD.Hint(RoomDirector.Format("Press {Interact} to use the keypad."), 0.2f);
            if (GameInput.Interact.WasPressedThisFrame()) OpenPanel();
        }
    }

    void Swipe()
    {
        if (unlock) AudioSource.PlayClipAtPoint(unlock, Player.transform.position, 0.7f);
        CameraShake.Add(0.15f);
        PowerOn();
        GameHUD.Hint("Beep! The keycard wakes the keypad... and across the fort, Adam's TV flickers on.", 5f);
    }

    void PowerOn()
    {
        powered = true;
        if (cardLamp) { var m = cardLamp.material; m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", new Color(0.3f, 1f, 0.5f) * 2f); m.SetColor("_BaseColor", new Color(0.3f, 1f, 0.5f)); }
        if (!running) StartCoroutine(TvLoop());
    }

    void OpenPanel()
    {
        panelOpen = true; entry = ""; sel = 0;
        Player.InputLocked = true;
        if (!panel) BuildPanel();
        panel.SetActive(true);
        Refresh();
    }

    void ClosePanel()
    {
        panelOpen = false;
        if (panel) panel.SetActive(false);
        if (Player) Player.InputLocked = false;
    }

    void BuildPanel()
    {
        panel = new GameObject("KeypadPanel");
        var canvas = UIKit.Canvas(panel, 40);
        var box = UIKit.Rect("Box", canvas.transform, 0.5f, 0.5f, Vector2.zero, new Vector2(420, 560));
        UIKit.Image(box, new Color(0.08f, 0.07f, 0.1f, 0.92f));
        var dispRt = UIKit.Rect("Display", box, 0.5f, 1f, new Vector2(0, -24), new Vector2(360, 80), new Vector2(0.5f, 1f));
        UIKit.Image(dispRt, new Color(0.02f, 0.05f, 0.04f));
        display = UIKit.Text(UIKit.Stretch("Text", dispRt), "", 52, TextAlignmentOptions.Center, new Color(0.5f, 1f, 0.6f), true);
        string[] labels = { "1", "2", "3", "4", "5", "6", "7", "8", "9", "<", "0", "X" };
        for (int i = 0; i < labels.Length; i++)
        {
            int row = i / 3, col = i % 3;
            var rt = UIKit.Rect("Key" + labels[i], box, 0.5f, 1f, new Vector2((col - 1) * 112, -130 - row * 100), new Vector2(96, 86), new Vector2(0.5f, 1f));
            var img = UIKit.Image(rt, new Color(0.25f, 0.24f, 0.3f));
            UIKit.Text(UIKit.Stretch("Label", rt), labels[i] == "<" ? "DEL" : labels[i] == "X" ? "EXIT" : labels[i], labels[i].Length == 1 && char.IsDigit(labels[i][0]) ? 44 : 26, TextAlignmentOptions.Center, Color.white, true);
            keys.Add((rt, img, labels[i]));
        }
        var help = UIKit.Rect("Help", box, 0.5f, 0f, new Vector2(0, 8), new Vector2(400, 40), new Vector2(0.5f, 0f));
        UIKit.Text(help, "Type numbers, or move and press " + ButtonPrompts.For(GameAction.Jump), 20, TextAlignmentOptions.Center, new Color(1, 1, 1, 0.7f));
    }

    void PanelInput()
    {
        var kb = Keyboard.current;
        if (kb != null)
        {
            for (int d = 0; d <= 9; d++)
                if (kb[(Key)((int)Key.Digit1 + (d == 0 ? 9 : d - 1))].wasPressedThisFrame || kb[(Key)((int)Key.Numpad0 + d)].wasPressedThisFrame) Press(d.ToString());
            if (kb.backspaceKey.wasPressedThisFrame) Press("<");
            if (kb.escapeKey.wasPressedThisFrame) { Press("X"); return; }
        }
        // Gamepad / arrows: move the highlight, Jump or Interact presses it.
        navCool -= Time.unscaledDeltaTime;
        var mv = GameInput.Move.ReadValue<Vector2>();
        if (navCool <= 0 && mv.magnitude > 0.5f)
        {
            int row = sel / 3, col = sel % 3;
            if (Mathf.Abs(mv.x) > Mathf.Abs(mv.y)) col = (col + (mv.x > 0 ? 1 : 2)) % 3; else row = (row + (mv.y < 0 ? 1 : 3)) % 4;
            sel = row * 3 + col; navCool = 0.18f; Refresh();
        }
        if (GameInput.Jump.WasPressedThisFrame() || GameInput.Interact.WasPressedThisFrame()) Press(keys[sel].key);
        var mouse = Mouse.current;
        if (mouse != null && mouse.leftButton.wasPressedThisFrame)
            for (int i = 0; i < keys.Count; i++)
                if (RectTransformUtility.RectangleContainsScreenPoint(keys[i].rt, mouse.position.ReadValue(), null)) { sel = i; Press(keys[i].key); break; }
    }

    void Press(string k)
    {
        if (!panelOpen) return;
        if (k == "X") { ClosePanel(); return; }
        if (beep) AudioSource.PlayClipAtPoint(beep, Player.transform.position, 0.5f);
        if (k == "<") { if (entry.Length > 0) entry = entry.Substring(0, entry.Length - 1); }
        else if (entry.Length < codeLength) entry += k;
        Refresh();
        if (entry.Length == codeLength) StartCoroutine(Check());
    }

    IEnumerator Check()
    {
        panelOpen = false; // ignore input while it checks
        yield return new WaitForSeconds(0.35f);
        if (entry == code)
        {
            display.color = new Color(0.4f, 1f, 0.5f); display.text = "OPEN";
            if (unlock) AudioSource.PlayClipAtPoint(unlock, Player.transform.position, 0.9f);
            yield return new WaitForSeconds(0.6f);
            ClosePanel();
            Complete();
            if (door) StartCoroutine(SlideDoor());
        }
        else
        {
            display.color = Red; display.text = "WRONG";
            if (buzz) AudioSource.PlayClipAtPoint(buzz, Player.transform.position, 0.9f);
            CameraShake.Add(0.25f);
            yield return new WaitForSeconds(0.8f);
            NewCode(); // the TV scrambles a fresh password
            GameHUD.Hint("Wrong! The TV is showing a new password. Only the BLUE numbers count.", 4f);
            display.color = new Color(0.5f, 1f, 0.6f);
            entry = ""; panelOpen = true; Refresh();
        }
    }

    IEnumerator SlideDoor()
    {
        Vector3 a = door.position, b = a + doorOffset;
        for (float t = 0; t < 1.4f; t += Time.deltaTime) { door.position = Vector3.Lerp(a, b, Mathf.SmoothStep(0, 1, t / 1.4f)); yield return null; }
        door.position = b;
    }

    void Refresh()
    {
        if (!display) return;
        var s = "";
        for (int i = 0; i < codeLength; i++) s += (i < entry.Length ? entry[i].ToString() : "_") + (i < codeLength - 1 ? " " : "");
        display.text = s;
        for (int i = 0; i < keys.Count; i++) keys[i].img.color = i == sel ? new Color(0.35f, 0.75f, 1f) : new Color(0.25f, 0.24f, 0.3f);
    }

    void OnDisable() { if (panelOpen && Player) Player.InputLocked = false; }
}
