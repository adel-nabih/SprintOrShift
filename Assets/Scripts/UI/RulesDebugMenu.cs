using System.Reflection;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// SPRINT OR SHIFT - playtesting tool. Press Tab in any level to switch rules on/off.
///
/// Lists every field of GameRules automatically (toggles for bools, sliders for
/// numbers), so a newly added rule shows up here with no extra work.
/// Below them, "This level" cycles the level's own overrides (FollowRules / ForceOff / ForceOn).
/// Changes apply to GameRules.Active only, never to the asset on disk.
/// It creates itself when the game starts, so no scene needs one placed in it.
/// </summary>
public class RulesDebugMenu : MonoBehaviour
{
    bool open;
    Vector2 scroll;
    Rect window = new(20f, 20f, 380f, 620f);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Create()
    {
        var go = new GameObject("RulesDebugMenu");
        go.AddComponent<RulesDebugMenu>();
        DontDestroyOnLoad(go);
    }

    void Update()
    {
        if (Keyboard.current == null || !Keyboard.current.tabKey.wasPressedThisFrame) return;

        var gm = GameManager.Instance;
        if (gm == null) return; // only inside levels

        // Opening the menu pauses the game so the mouse is free to click.
        if (!open && gm.State == GameState.Playing) { open = true; gm.Pause(); }
        else if (open) { open = false; gm.Resume(); }
    }

    void OnGUI()
    {
        if (!open) return;
        window = GUI.Window(0, window, DrawWindow, "Rules (Tab to close)");
    }

    void DrawWindow(int id)
    {
        GameRules rules = GameRules.Active;
        scroll = GUILayout.BeginScrollView(scroll);

        foreach (FieldInfo field in typeof(GameRules).GetFields(BindingFlags.Public | BindingFlags.Instance))
        {
            var header = field.GetCustomAttribute<HeaderAttribute>();
            if (header != null) { GUILayout.Space(6f); GUILayout.Label($"<b>{header.header}</b>"); }

            string label = Nicify(field.Name);
            object value = field.GetValue(rules);

            if (value is bool b)
            {
                field.SetValue(rules, GUILayout.Toggle(b, " " + label));
            }
            else if (value is float f)
            {
                var range = field.GetCustomAttribute<RangeAttribute>();
                GUILayout.Label($"{label}: {f:0.00}");
                field.SetValue(rules, GUILayout.HorizontalSlider(f, range?.min ?? 0f, range?.max ?? 10f));
            }
            else if (value is int i)
            {
                var range = field.GetCustomAttribute<RangeAttribute>();
                GUILayout.Label($"{label}: {i}");
                field.SetValue(rules, Mathf.RoundToInt(GUILayout.HorizontalSlider(i, range?.min ?? 0f, range?.max ?? 10f)));
            }
        }

        // The level's own overrides, e.g. "Watcher: ForceOff" for a tutorial level.
        var gm = GameManager.Instance;
        GUILayout.Space(6f);
        GUILayout.Label("<b>This level</b>");
        foreach (FieldInfo field in typeof(GameManager).GetFields(BindingFlags.Public | BindingFlags.Instance))
        {
            if (field.FieldType != typeof(RuleSwitch)) continue;
            var value = (RuleSwitch)field.GetValue(gm);
            if (GUILayout.Button($"{Nicify(field.Name)}: {value}"))
                field.SetValue(gm, (RuleSwitch)(((int)value + 1) % 3));
        }

        GUILayout.EndScrollView();
        GUILayout.Label("Some changes (like lives) apply when the level restarts.");

        GUILayout.BeginHorizontal();
        if (GUILayout.Button("Restart level")) { open = false; GameManager.Instance.RestartLevel(); }
        if (GUILayout.Button("Reset to defaults")) GameRules.ResetToAsset();
        GUILayout.EndHorizontal();

        GUI.DragWindow();
    }

    static string Nicify(string name)
    {
        var sb = new System.Text.StringBuilder();
        foreach (char c in name)
        {
            if (char.IsUpper(c) && sb.Length > 0) sb.Append(' ');
            sb.Append(sb.Length == 0 ? char.ToUpper(c) : char.ToLower(c));
        }
        return sb.ToString();
    }
}
