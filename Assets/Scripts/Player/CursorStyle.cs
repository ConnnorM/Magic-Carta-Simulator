using UnityEngine;

[CreateAssetMenu(menuName = "Magic Carta/Cursor Style")]
public class CursorStyle : ScriptableObject
{
    public Sprite handSprite;
    public Vector2 pointerLoc = new Vector2(0.3f, 0.7f);
    public bool labelOnRight = true;
    // Coloring
    public Color labelColor = new Color(255, 204, 177);
    public Color gradientTop = new Color(243, 113, 78);
    public Color gradientBot = new Color(226, 190, 133);
}