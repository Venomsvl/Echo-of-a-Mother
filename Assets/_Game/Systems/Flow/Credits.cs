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

    // Fixed in code on purpose (a field would be overridden by whatever an older scene saved).
    const string Names = "Done by:\nLana and Siraj";

    public void Roll() => StartCoroutine(RollRoutine());

    // The screen slowly darkens, THE END appears, then "Done by:" and our names float up after it.
    IEnumerator RollRoutine()
    {
        var canvas = UIKit.Canvas(gameObject, 50);
        var bg = UIKit.Image(UIKit.Stretch("Bg", canvas.transform), new Color(0, 0, 0, 0));
        var endLabel = UIKit.Text(UIKit.Rect("TheEnd", canvas.transform, 0.5f, 0.5f, Vector2.zero, new Vector2(1400, 300)), "THE END", 110, TextAlignmentOptions.Center, new Color(1, 1, 1, 0), true);
        // The roll starts just below the bottom edge (canvas reference height is 1080).
        var rollRt = UIKit.Rect("Roll", canvas.transform, 0.5f, 0f, new Vector2(0, -20f), new Vector2(1400, 400), new Vector2(0.5f, 1f));
        UIKit.Text(rollRt, Names, 72, TextAlignmentOptions.Center, Color.white, true);
        IEnumerator Over(float seconds, System.Action<float> step) { for (float t = 0; t < seconds; t += Time.deltaTime) { step(t / seconds); yield return null; } step(1f); }

        yield return Over(5f, k => bg.color = new Color(0, 0, 0, Mathf.SmoothStep(0f, 1f, k)));   // slowly darkens to black
        yield return Over(2.5f, k => endLabel.color = new Color(1, 1, 1, k));
        yield return new WaitForSeconds(3.5f);
        yield return Over(2f, k => endLabel.color = new Color(1, 1, 1, 1 - k));
        // Float up from below the screen until it has left the top.
        while (rollRt.anchoredPosition.y < 1080f + 450f)
        {
            float boost = (GameInput.Jump != null && GameInput.Jump.IsPressed()) ? 4f : 1f;
            rollRt.anchoredPosition += Vector2.up * speed * boost * Time.deltaTime;
            yield return null;
        }
        yield return new WaitForSeconds(1.5f);
        Game.I.Load(0);
    }
}