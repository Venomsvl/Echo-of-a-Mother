using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Rolls the end credits, then returns to the title screen.</summary>
public class Credits : MonoBehaviour
{
    [TextArea(10, 40)]
    public string text =
        "<size=90><b>Echo of a Mother</b></size>\n<i>Shrink. Grow. Remember.</i>\n\n\n" +
        "<b>Story, design & direction</b>\nLana and Siraj\n\n" +
        "<b>Built with</b>\nUnity 6 (URP) and an AI collaborator\n\n" +
        "<b>Environments</b>\nSci-Fi Styled Modular Pack, Modular SciFi Pack, Free Sci-Fi Office Pack,\nStylized Nature Kit Lite, Stylize Modular House, Apartment Kit, The Courtyard\n\n" +
        "<b>Characters & animation</b>\nBattle Royale Duo Polyart, Unity Starter Assets, PBR Animated Dinosaurs\n\n" +
        "<b>Effects</b>\nHovl Studio Magic Effects, Free Fire VFX, Ghost Effect Shader\n\n" +
        "<b>Props</b>\nSimple Gems & Items, Keypad, CRT Monitor, Phone, Keyboard, Easy Door System\n\n" +
        "<b>Music & sound</b>\nOriginal procedural score, Essential UI SFX, Free Music Sampler,\nCinematic Music Sampler, Cyberpunk Synthwave, Kenney audio\n\n\n" +
        "<i>For every parent who forgot to watch the robot walk.\nAnd sat down the next time.</i>\n\n\n\n<size=70>Thank you for playing.</size>";
    public float speed = 70f;

    public void Roll() => StartCoroutine(RollRoutine());

    IEnumerator RollRoutine()
    {
        var canvas = UIKit.Canvas(gameObject, 50);
        var bg = UIKit.Image(UIKit.Stretch("Bg", canvas.transform), new Color(0, 0, 0, 0));
        var rt = UIKit.Rect("Credits", canvas.transform, 0.5f, 0f, Vector2.zero, new Vector2(1500, 2600), new Vector2(0.5f, 1f));
        var label = UIKit.Text(rt, text.Replace("The Workshop team", "Lana and Siraj"), 40, TextAlignmentOptions.Top); // older scenes saved the old line
        for (float t = 0; t < 1.5f; t += Time.deltaTime) { bg.color = new Color(0, 0, 0, t / 1.5f * 0.85f); yield return null; }
        label.ForceMeshUpdate();
        float end = label.preferredHeight + 1200f;
        while (rt.anchoredPosition.y < end)
        {
            float boost = (GameInput.Jump != null && GameInput.Jump.IsPressed()) ? 4f : 1f;
            rt.anchoredPosition += Vector2.up * speed * boost * Time.deltaTime;
            yield return null;
        }
        yield return new WaitForSeconds(1f);
        Game.I.Load(0);
    }
}
