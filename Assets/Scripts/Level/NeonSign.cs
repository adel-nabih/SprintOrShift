using TMPro;
using UnityEngine;

/// <summary>
/// SPRINT OR SHIFT - a wall sign (the Sign prefab).
///
/// Every sign shares one prefab; each copy sets its own text, colour and style:
///   - Neon:    glowing frame and text (Neon Rain's alley).
///   - Paper:   a printed notice taped to the wall; dark ink, no glow (the office).
///   - Painted: letters painted straight onto the wall tiles, no board (the pool).
/// Colours are set per sign with MaterialPropertyBlocks, so all signs keep sharing
/// the same materials.
/// </summary>
[ExecuteAlways]
public class NeonSign : MonoBehaviour
{
    public string text = "DON'T STOP";
    [ColorUsage(false)] public Color color = new(1f, 0.85f, 0.15f);
    public LevelTheme.SignStyle style = LevelTheme.SignStyle.Neon;

    [Header("Parts")]
    public Renderer frame;
    public Renderer plate;
    public TMP_Text label;

    static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

    void OnEnable() => Apply();
    void OnValidate() => Apply();

    public void Apply()
    {
        bool board = style != LevelTheme.SignStyle.Painted;
        if (frame != null) frame.enabled = board;
        if (plate != null) plate.enabled = board;

        switch (style)
        {
            case LevelTheme.SignStyle.Neon:
                SetLabel(Color.Lerp(color, Color.white, 0.35f));
                Paint(frame, color * 0.5f, color * 3f);
                Paint(plate, new Color(0.01f, 0.01f, 0.02f), Color.black);
                break;

            case LevelTheme.SignStyle.Paper:
                // Printed ink: the sign colour, darkened so it reads on off-white paper.
                SetLabel(Color.Lerp(color, Color.black, 0.62f));
                Paint(frame, new Color(0.55f, 0.52f, 0.45f), Color.black);   // paper edge / shadow
                Paint(plate, new Color(0.93f, 0.9f, 0.8f), Color.black);     // the paper
                break;

            case LevelTheme.SignStyle.Painted:
                SetLabel(Color.Lerp(color, Color.black, 0.5f));
                break;

            case LevelTheme.SignStyle.Plaque:
                // Engraved brass letters on a dark wooden board (the hotel).
                SetLabel(new Color(0.85f, 0.66f, 0.3f));
                Paint(frame, new Color(0.55f, 0.4f, 0.14f), new Color(0.05f, 0.03f, 0f));
                Paint(plate, new Color(0.1f, 0.05f, 0.03f), Color.black);
                break;
        }
    }

    void SetLabel(Color c)
    {
        if (label == null) return;
        label.text = text;
        label.color = c;
    }

    static void Paint(Renderer r, Color baseColor, Color emission)
    {
        if (r == null) return;
        var block = new MaterialPropertyBlock();
        r.GetPropertyBlock(block);
        block.SetColor(BaseColorId, baseColor);
        block.SetColor(EmissionColorId, emission);
        r.SetPropertyBlock(block);
    }
}
