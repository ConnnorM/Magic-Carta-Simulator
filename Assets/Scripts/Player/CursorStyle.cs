using System.Collections.Generic;
using UnityEngine;
using TMPro;

[CreateAssetMenu(menuName = "Magic Carta/Cursor Style")]
public class CursorStyle : ScriptableObject
{
    public Sprite handSprite;
    public Sprite hoverBorderSprite;
    public Vector2 pointerLoc = new Vector2(0.3f, 0.7f);
    public bool labelOnRight = true;
    // Coloring
    public Color labelColor = new Color32(255, 204, 177, 255);
    public Color badgeColor = Color.white;
    public Color gradientTop = new Color32(243, 113, 78, 255);
    public Color gradientBot = new Color32(226, 190, 133, 255);
    
    // Applies this style's label color + gradient to any TMP text (cursor label, win screen, etc.)
    public void ApplyLabelColors(TMP_Text text)
    {
        text.color = labelColor;
        text.enableVertexGradient = true;
        // VertexGradient takes (topLeft, topRight, bottomLeft, bottomRight); a vertical gradient repeats top and bottom
        text.colorGradient = new VertexGradient(gradientTop, gradientTop, gradientBot, gradientBot);
    }
}