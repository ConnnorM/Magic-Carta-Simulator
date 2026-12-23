using TMPro;
using UnityEngine;
using System.Collections;

public class PlayerBubble : MonoBehaviour
{
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private TMP_Text pointsText;
    [SerializeField] private TMP_Text streakText;
    private Player player;
    private int displayedPoints;        // number displayed on screen
    private Coroutine pointsRoutine;    //coroutine for animating points increase 

    // Match up a player to their bubble
    public void Bind(Player player)
    {
        this.player = player;
        Refresh();
        SnapPoints();
    }

    // Refreshes just the streak and the player names. Points are handled in snap points
    public void Refresh()
    {
        if (player == null) return;
        nameText.text = player.name;
        if (player.streak >= 2)
        {
            streakText.text = player.streak + "-card combo!";
        }
        else
        {
            streakText.text = "";
        }
    }
    
    // immediately updates points displayed in the bubble without an animation
    public void SnapPoints()
    {
        // Interrupt the coroutine
        if (pointsRoutine != null) StopCoroutine(pointsRoutine);
        pointsRoutine = null;
        // set points immediately
        displayedPoints = player.points;
        pointsText.text = displayedPoints + " pts";
    }
    
    // count up from displayedPoints to player's total points. Runs the coroutine
    public void AnimatePoints(float duration = 1.4f)
    {
        if (pointsRoutine != null) StopCoroutine(pointsRoutine);   // a new round's animation replaces any unfinished one
        pointsRoutine = StartCoroutine(PointsRoutine(duration));
    }
    
    // The actual animation coroutine for updating points
    private IEnumerator PointsRoutine(float duration)
    {
        int from = displayedPoints;
        int to = player.points;           // already updated by AddPoints before this is called
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);                         // 0 -> 1 over the duration
            displayedPoints = Mathf.RoundToInt(Mathf.Lerp(from, to, t));         // blend between old and new score
            pointsText.text = displayedPoints + " pts";
            yield return null;                                                   // wait one frame
        }

        displayedPoints = to;                                                    // make sure it ends exactly on the final value
        pointsText.text = displayedPoints + " pts";
        pointsRoutine = null;
    }
}
