using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// A vertical, keyboard/gamepad/mouse-navigable menu built in code. Items can be buttons or
/// left/right option pickers. Used by the title screen, the character creator and the pause menu.
/// </summary>
public class MenuList : MonoBehaviour
{
    public class Item
    {
        public string label;
        public Action onSubmit;
        public Func<string> value;      // option items show "< value >"
        public Action<int> onChange;    // -1 / +1
        public TextMeshProUGUI text;
        public RectTransform rect;
    }

    public readonly List<Item> items = new List<Item>();
    public int index;
    public float fontSize = 46;
    public float spacing = 72;
    public AudioClip moveSound, submitSound;
    public bool unscaledTime = true;
    public Action onCancel;

    AudioSource audioSource;
    float repeat;
    Vector2 lastNav;

    public Item Add(string label, Action submit) { var i = new Item { label = label, onSubmit = submit }; items.Add(i); return i; }
    public Item AddOption(string label, Func<string> value, Action<int> change) { var i = new Item { label = label, value = value, onChange = change }; items.Add(i); return i; }

    public void Build()
    {
        audioSource = gameObject.GetComponent<AudioSource>(); if (!audioSource) audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.ignoreListenerPause = true;
        for (int i = 0; i < items.Count; i++)
        {
            var rt = UIKit.Rect("Item" + i, transform, 0.5f, 1f, new Vector2(0, -i * spacing), new Vector2(900, spacing), new Vector2(0.5f, 1f));
            items[i].rect = rt;
            items[i].text = UIKit.Text(rt, items[i].label, fontSize, TextAlignmentOptions.Center);
        }
        Refresh();
    }

    void OnEnable() { GameInput.UseMenus(true); }
    void OnDisable() { GameInput.UseMenus(false); }

    void Update()
    {
        var ui = GameInput.UI;
        Vector2 nav = ui["Navigate"].ReadValue<Vector2>();
        float dt = unscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
        repeat -= dt;
        bool fresh = (nav.sqrMagnitude > 0.25f) && (lastNav.sqrMagnitude <= 0.25f || repeat <= 0f);
        if (fresh)
        {
            repeat = lastNav.sqrMagnitude <= 0.25f ? 0.4f : 0.12f;
            if (Mathf.Abs(nav.y) > Mathf.Abs(nav.x)) Move(nav.y > 0 ? -1 : 1);
            else if (items.Count > 0 && items[index].onChange != null) { items[index].onChange(nav.x > 0 ? 1 : -1); Play(moveSound); }
        }
        lastNav = nav;

        // Mouse hover selects.
        var mouse = Mouse.current;
        if (mouse != null && mouse.delta.ReadValue().sqrMagnitude > 0.5f)
        {
            Vector2 mp = mouse.position.ReadValue();
            for (int i = 0; i < items.Count; i++)
                if (RectTransformUtility.RectangleContainsScreenPoint(items[i].rect, mp, null) && i != index) { index = i; Play(moveSound); }
        }

        if (ui["Submit"].WasPressedThisFrame() || (mouse != null && mouse.leftButton.wasPressedThisFrame && OverCurrent(mouse)))
        {
            var it = items[index];
            if (it.onSubmit != null) { Play(submitSound); it.onSubmit(); }
            else if (it.onChange != null) { it.onChange(1); Play(moveSound); }
        }
        if (ui["Cancel"].WasPressedThisFrame()) onCancel?.Invoke();
        Refresh();
    }

    bool OverCurrent(Mouse m) => items.Count > 0 && RectTransformUtility.RectangleContainsScreenPoint(items[index].rect, m.position.ReadValue(), null);

    void Move(int d)
    {
        if (items.Count == 0) return;
        index = (index + d + items.Count) % items.Count;
        Play(moveSound);
    }

    void Play(AudioClip c) { if (c && audioSource) audioSource.PlayOneShot(c, 0.6f); }

    void Refresh()
    {
        float t = unscaledTime ? Time.unscaledTime : Time.time;
        for (int i = 0; i < items.Count; i++)
        {
            var it = items[i];
            bool sel = i == index;
            string body = it.value != null ? $"{it.label}   <color=#FFC870>{(sel ? "‹  " : "")}{it.value()}{(sel ? "  ›" : "")}</color>" : it.label;
            it.text.text = body;
            it.text.color = sel ? new Color(1f, 0.92f, 0.75f) : new Color(1f, 1f, 1f, 0.55f);
            float s = sel ? 1.08f + Mathf.Sin(t * 4f) * 0.015f : 1f;
            it.rect.localScale = Vector3.one * s;
        }
    }
}
