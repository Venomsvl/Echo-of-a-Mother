using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Rolls the end credits, then returns to the title screen.</summary>
public class Credits : MonoBehaviour
{
    // Fixed in code on purpose (a field would be overridden by whatever an older scene saved).
    const float RollSpeed = 110f;
    const string Names =
        "<size=80>Done by:\nLana and Siraj</size>\n\n\n\n" +
        "<size=60><b>External assets</b></size>\n\n" +
        "<b>Characters</b>\n" +
        "Clara: \"Ch22\" character, Mixamo (Adobe)\n" +
        "Adam: \"Little Boy\", RigModels.com (free for student use)\n" +
        "Animations: Mixamo, Unity Starter Assets: Third Person\n" +
        "The Tinies: Battle Royale Duo PolyArt (Unity Asset Store)\n" +
        "Dinosaurs: PBR Animated Dinosaurs, Ferocious Industries\n\n" +
        "<b>Environments</b>\n" +
        "Sci-Fi Styled Modular Pack (Unity Asset Store)\n" +
        "Apartment Kit, Brick Project Studio\n" +
        "Stylized Nature Kit Lite, Proxy Games\n" +
        "The Courtyard, Unity Technologies\n\n" +
        "<b>Effects</b>\n" +
        "Magic Effects Free, Hovl Studio\n" +
        "Ghost Effect Shader (Unity Asset Store)\n\n" +
        "<b>Sound</b>\n" +
        "Sound effects: Kenney (kenney.nl, CC0)\n" +
        "Ambience and footsteps: The Courtyard, Unity Technologies\n" +
        "Music tracks provided by the team\n\n" +
        "<b>Font</b>\nLiberation Sans (TextMesh Pro)\n\n" +
        "Made in Unity 6 (URP)\n\n\n\n" +
        "<size=60><b>How AI was used</b></size>\n\n" +
        "We used Claude (Anthropic), an AI coding assistant,\n" +
        "to write the game's code, build and light the scenes from the assets above,\n" +
        "help draft the dialogue, and generate a few simple sound effects\n" +
        "(the shrink, grow, pickup and portal sounds).\n" +
        "The idea, story, design decisions, music choices\n" +
        "and all playtesting were ours.\n\n\n\n" +
        "<size=70>Thank you for playing.</size>";
    public void Roll() => StartCoroutine(RollRoutine());

    // The screen slowly darkens, THE END appears, then "Done by:", the asset credits and the AI note float up after it.
    IEnumerator RollRoutine()
    {
        var canvas = UIKit.Canvas(gameObject, 50);
        var bg = UIKit.Image(UIKit.Stretch("Bg", canvas.transform), new Color(0, 0, 0, 0));
        var endLabel = UIKit.Text(UIKit.Rect("TheEnd", canvas.transform, 0.5f, 0.5f, Vector2.zero, new Vector2(1400, 300)), "THE END", 110, TextAlignmentOptions.Center, new Color(1, 1, 1, 0), true);
        // The roll starts just below the bottom edge (canvas reference height is 1080).
        var rollRt = UIKit.Rect("Roll", canvas.transform, 0.5f, 0f, new Vector2(0, -20f), new Vector2(1600, 400), new Vector2(0.5f, 1f));
        var roll = UIKit.Text(rollRt, Names, 40, TextAlignmentOptions.Top, Color.white, false);
        roll.textWrappingMode = TextWrappingModes.NoWrap;
        float rollHeight = roll.GetPreferredValues(Names, 1600f, 0f).y + 40f;
        rollRt.sizeDelta = new Vector2(1600f, rollHeight);
        IEnumerator Over(float seconds, System.Action<float> step) { for (float t = 0; t < seconds; t += Time.deltaTime) { step(t / seconds); yield return null; } step(1f); }

        yield return Over(5f, k => bg.color = new Color(0, 0, 0, Mathf.SmoothStep(0f, 1f, k)));   // slowly darkens to black
        yield return Over(2.5f, k => endLabel.color = new Color(1, 1, 1, k));
        yield return new WaitForSeconds(3.5f);
        yield return Over(2f, k => endLabel.color = new Color(1, 1, 1, 1 - k));
        // Float up from below the screen until it has left the top.
        while (rollRt.anchoredPosition.y < 1080f + rollHeight + 40f)
        {
            float boost = (GameInput.Jump != null && GameInput.Jump.IsPressed()) ? 4f : 1f;
            rollRt.anchoredPosition += Vector2.up * RollSpeed * boost * Time.deltaTime;
            yield return null;
        }
        yield return new WaitForSeconds(1.5f);
        Game.I.Load(0);
    }
}