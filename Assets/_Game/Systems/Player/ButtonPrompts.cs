/// <summary>
/// Text for on-screen button prompts, matching the device the player used last.
/// Example: ButtonPrompts.For(GameAction.Grow) gives "E", "RB" or "R1".
/// </summary>
public enum GameAction { Move, Look, Jump, Sprint, Shrink, Grow, UseTool, SwitchTool, Interact, Pause, Submit, Cancel, Crawl }

public static class ButtonPrompts
{
    public static string For(GameAction a) => For(a, InputDeviceTracker.Current);

    public static string For(GameAction a, InputFamily f)
    {
        switch (f)
        {
            case InputFamily.Xbox:
                switch (a)
                {
                    case GameAction.Move: return "L Stick";
                    case GameAction.Look: return "R Stick";
                    case GameAction.Jump: case GameAction.Submit: return "A";
                    case GameAction.Cancel: return "B";
                    case GameAction.Sprint: return "L3";
                    case GameAction.Shrink: return "LB";
                    case GameAction.Grow: return "RB";
                    case GameAction.UseTool: return "RT";
                    case GameAction.SwitchTool: return "Y";
                    case GameAction.Interact: return "X";
                    case GameAction.Crawl: return "B";
                    case GameAction.Pause: return "Menu";
                }
                break;
            case InputFamily.PlayStation:
                switch (a)
                {
                    case GameAction.Move: return "L Stick";
                    case GameAction.Look: return "R Stick";
                    case GameAction.Jump: case GameAction.Submit: return "✕"; // cross
                    case GameAction.Cancel: return "○";                         // circle
                    case GameAction.Sprint: return "L3";
                    case GameAction.Shrink: return "L1";
                    case GameAction.Grow: return "R1";
                    case GameAction.UseTool: return "R2";
                    case GameAction.SwitchTool: return "△";                     // triangle
                    case GameAction.Interact: return "□";                       // square
                    case GameAction.Crawl: return "○";
                    case GameAction.Pause: return "Options";
                }
                break;
            default:
                switch (a)
                {
                    case GameAction.Move: return "WASD";
                    case GameAction.Look: return "Mouse";
                    case GameAction.Jump: return "Space";
                    case GameAction.Submit: return "Enter";
                    case GameAction.Cancel: return "Esc";
                    case GameAction.Sprint: return "Shift";
                    case GameAction.Shrink: return "Q";
                    case GameAction.Grow: return "E";
                    case GameAction.UseTool: return "Left Click";
                    case GameAction.SwitchTool: return "Wheel";
                    case GameAction.Interact: return "F";
                    case GameAction.Crawl: return "C";
                    case GameAction.Pause: return "Esc";
                }
                break;
        }
        return "?";
    }
}
