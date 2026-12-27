using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ClaimBadge : MonoBehaviour
{
    [SerializeField] private Image circle;
    [SerializeField] private TMP_Text numberText;
    [SerializeField] private Color unclaimedColor = new Color32(150, 150, 150, 255);  // Grey circle

    public void ShowUnclaimed()
    {
        circle.color = unclaimedColor;
        numberText.text = "";
    }

    public void ShowClaimed(CursorStyle style, int playerID)
    {
        circle.color = style.badgeColor;
        numberText.text = playerID.ToString();
    }
}