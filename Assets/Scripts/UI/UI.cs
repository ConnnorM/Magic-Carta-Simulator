using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class UI : MonoBehaviour
{
    // CG -> CanvasGroup
    public CanvasGroup TitleScreenCG;
    public CanvasGroup SettingsCG;
    public CanvasGroup GameplayCG;
    public CanvasGroup ReadyGoCG;
    [SerializeField] private TMP_Text QuoteText;
    [SerializeField] private Image readyImage;
    [SerializeField] private Image goImage;
    public CanvasGroup ResultCG;
    [SerializeField] private TMP_Text targetNameText;
    [SerializeField] private TMP_Text targetQuote1Text;
    [SerializeField] private TMP_Text targetQuote2Text;
    [SerializeField] private Image targetImage;
    [SerializeField] private TMP_Text basePointsText;
    [SerializeField] private TMP_Text streakPointsText;
    [SerializeField] private TMP_Text nextPointsText;
    public CanvasGroup GameOverCG;
    [SerializeField] private TMP_Text winnerText;
    public CanvasGroup NextPointsCG;
    public CanvasGroup EndMenuCG;
    public CanvasGroup BlackoutCG;

    public void ShowTitleScreenCG()
    {
        CanvasGroupDisplayer.Show(TitleScreenCG);
    }
    
    public void HideTitleScreenCG()
    {
        CanvasGroupDisplayer.Hide(TitleScreenCG);
    }
    
    public void ShowSettingsCG()
    {
        CanvasGroupDisplayer.Show(SettingsCG);
    }
    
    public void HideSettingsCG()
    {
        CanvasGroupDisplayer.Hide(SettingsCG);
    }
    
    public void ShowGameplayCG()
    {
        CanvasGroupDisplayer.Show(GameplayCG);
    }
    
    public void HideGameplayCG()
    {
        CanvasGroupDisplayer.Hide(GameplayCG);
    }
    
    public void ShowBlackoutCG()
    {
        CanvasGroupDisplayer.Show(BlackoutCG);
    }
    
    public void HideBlackoutCG()
    {
        CanvasGroupDisplayer.Hide(BlackoutCG);
    }

    public void ShowQuote(string text)
    {
        QuoteText.text = text;
    }

    // Enable/disable the ready/go images
    public void ShowReady()
    {
        goImage.gameObject.SetActive(false);
        readyImage.gameObject.SetActive(true);
        
    }
    public void ShowGo()
    {
        readyImage.gameObject.SetActive(false);
        goImage.gameObject.SetActive(true);
    }
    
    public void HideReadyGo()
    {
        readyImage.gameObject.SetActive(false);
        goImage.gameObject.SetActive(false);
    }

    public void ShowResultCG(Card targetCard, int basePoints, int bonusPoints)
    {
        targetNameText.text = targetCard.cardName;
        targetQuote1Text.text = targetCard.text1;
        targetQuote2Text.text = targetCard.text2;
        targetImage.sprite = targetCard.art;
        basePointsText.text = basePoints + " pts";
        if (bonusPoints > 0)
        {
            streakPointsText.text = "+" + bonusPoints + " pts";
        }
        else
        {
            streakPointsText.text = "";
        }
        ResultCG.gameObject.SetActive(true);
        CanvasGroupDisplayer.Show(ResultCG);
    }

    public void HideResultCG()
    {
        targetNameText.text = "";
        targetQuote1Text.text = "";
        targetQuote2Text.text = "";
        CanvasGroupDisplayer.Hide(ResultCG);
        ResultCG.gameObject.SetActive(false);
    }

    public void ShowNextPointsCG(int round)
    {
        nextPointsText.text = "Next: +" + ScoreManager.GetBasePoints(round);
        NextPointsCG.gameObject.SetActive(true);
        CanvasGroupDisplayer.Show(NextPointsCG);
    }

    public void HideNextPointsCG()
    {
        CanvasGroupDisplayer.Hide(NextPointsCG);
        NextPointsCG.gameObject.SetActive(false);
    }

    // Changes alpha evenly over the course of duration to fade in a Canvas Group
    public IEnumerator FadeCG(float duration, CanvasGroup cg, float from, float to)
    {
        // Create a timer from 0 to duration
        float curTime = 0f;
        while (curTime < duration)
        {
            curTime += Time.deltaTime;
            cg.alpha = Mathf.Lerp(from, to, curTime / duration);
            yield return null;
        }

        cg.alpha = to;
    }

    public void ShowGameOverCG(string winnerName, CursorStyle winnerStyle)
    {
        winnerText.text = winnerName + "\nWins!";
        winnerStyle.ApplyLabelColors(winnerText);
        GameOverCG.gameObject.SetActive(true);
        CanvasGroupDisplayer.Show(GameOverCG);
    }

    public void HideGameOverCG()
    {
        CanvasGroupDisplayer.Hide(GameOverCG);
        GameOverCG.gameObject.SetActive(false);
        winnerText.text = "";
    }

    public void ShowEndMenuCG()
    {
        EndMenuCG.gameObject.SetActive(true);
        CanvasGroupDisplayer.Show(EndMenuCG); 
    }

    public void HideEndMenuCG()
    {
        EndMenuCG.gameObject.SetActive(false);
        CanvasGroupDisplayer.Hide(EndMenuCG); 
    }
    
    public IEnumerator FadeInFromBlack(float duration)
    {
        yield return new WaitForSecondsRealtime(0.4f);
        yield return StartCoroutine(FadeCG(duration, BlackoutCG, 1, 0));
    }
    
    public IEnumerator FadeToBlack(float duration)
    {
        yield return new WaitForSecondsRealtime(0.4f);
        yield return StartCoroutine(FadeCG(duration, BlackoutCG, 0, 1));
    }
    // Update is called once per frame
    void Update()
    {
     
    }
    
}
