using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Random = UnityEngine.Random;
using System.Linq;
using TMPro;

public class Game : MonoBehaviour
{
    public UI UI;
    [SerializeField] private CardView cardPrefab;
    // Card parent is the Game Board, or the GameObject where card prefabs live
    [SerializeField] private Transform cardParent;
    [SerializeField] private DeckDefinition[] deckDefinitions;
    [SerializeField, Range (0.5f, 5.0f)] private float c2cSpacingScalar = 2.0f;
    [SerializeField, Range(0.5f, 1.0f)] private float xBoundScalar = 0.7f;
    [SerializeField, Range(0.5f, 1.0f)] private float yBoundScalar = 0.65f;
    
    // Audio Stuff
    [SerializeField] private AudioManager audioManager;
    [SerializeField] private AudioClip[] gameMusicList;
    
    private List<Vector2> cardPositions;
    private static int cardsOnBoard = 25;
    private int totalCardsInRound = cardsOnBoard;
    private int round = 0;
    private Card targetCard = null;
    private Deck deck;
    private List<Card> board;
    private List<int> targetIndices = new List<int>();

    private CardView targetView = null;

    private List<CardView> currentViews = new List<CardView>();
    // Keeps track of when players can start clicking and when targetCard has been found
    private bool roundInProgress = false;
    
    // Create containers for the X mark to appear if a wrong answer is made
    // Need container to determine draw order, use coordinate space easily, and all X's can be removed at once
    [SerializeField] private RectTransform xMarkParent;
    // Prefabs are templates. We could in theory have multiple X's on screen at once, so we can't just
    // make one object like we can with other things
    [SerializeField] private RectTransform xMarkPrefab;
    
    // Hover stuff
    [SerializeField] private HoverOverlay hoverOverlayPrefab;
    [SerializeField] private RectTransform hoverOverlayParent;
    private List<HoverOverlay> playerOverlays = new List<HoverOverlay>();
    private bool hoverEnabled = false;
    private List<int> hoverStamps = new List<int>(); // tracks when each player started hovering
    private int hoverCounter;
    // For 1-4 players on one card, tracks who owns each slice going clockwise from top (0 is first to hover)
    // Hover1 gets left and upper, Hover2 gets right and upper, Hover3/4 get bottom and left/right respectively
    private static readonly int[][] clockwiseRanks =
    {
        null,
        new[] { 0 },
        new[] { 1, 0 },
        new[] { 1, 2, 0 },
        new[] { 1, 3, 2, 0 },
    };
    
    // Cursor Stuff
    [SerializeField] private PlayerCursor cursorPrefab;
    [SerializeField] private RectTransform cursorParent;
    private List<Player> players = new List<Player>();
    private List<PlayerCursor> cursors = new List<PlayerCursor>();
    private List<CardView> hoveredViews = new List<CardView>();
    [SerializeField] private float penaltySeconds = 3f;
    [SerializeField] private BubbleSlot[] bubbleSlots;
    private List<PlayerBubble> playerBubbles = new List<PlayerBubble>();
    
    // Lobby Stuff
    private List<PlayerSlot> playerSlots = new List<PlayerSlot>();
    [SerializeField] private Lobby lobby;

    [SerializeField] private Vector2[] cursorStartPositions =
    {
        new Vector2(150f, 150f),
        new Vector2(-150f, -150f),
        new Vector2(150f, -150f),
        new Vector2(-150f, 150f),

    };
    
    // Camera stuff
    private Camera uiCamera;
    
    // Points/winning stuff
    [SerializeField] private GameModes gameMode = GameModes.FirstToPoints;
    private DeckTypes deckType = DeckTypes.Standard;
    private int pointsToWin = 300;
    private Player roundWinner = null;
    private int gameWinnerIndex = -1;
    
    // Quit menu stuff
    [SerializeField] private MenuOption yesOption;
    [SerializeField] private MenuOption noOption;
    private bool menuOpen = false;
    private bool isRestarting = false;
    
    // Slide animation stuff
    [Header("Correct Card Animation")]
    [SerializeField] private float slideDistance = 60f;      // canvas units
    [SerializeField] private float turnDegrees = 30f;
    [SerializeField] private float slideDuration = 1f;
    [SerializeField] private float stationaryThreshold = 5f; // moved less than this in 0.15 s counts as not moving
    
    // Testing Stuff
    [SerializeField] private int testingTargetId = 91;
    
    
    // Start is called before the first frame update
    IEnumerator Start()
    {
        // Subscribe to quit menu and lobby events
        yesOption.Chosen += OnEndYes;
        noOption.Chosen += OnEndNo;
        lobby.Finished += OnLobbyFinished;
        
        // Begin black, fade into whatever is next
        UI.ShowBlackoutCG();
        UI.BlackoutCG.alpha = 1f;
        // OpenTitleScreen();
        audioManager.PlayRandomMusic(lobby.LobbyMusicList);
        yield return new WaitForSeconds(1.5f); // Hold for music!
        // Lobby/settings lead into gameplay
        lobby.Open();
        OpenSettings();
        
        StartCoroutine(UI.FadeInFromBlack(1f)); 
        
    }

    void Awake()
    {
        // trying to fix fullscreen not being fullscreen
        Screen.SetResolution(Screen.currentResolution.width, Screen.currentResolution.height, FullScreenMode.FullScreenWindow);
        // Trying to fix some lag and crashing
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = 60;
    }

    // Update is called once per frame
    void Update()
    {
        // REMOVED: NO MORE MOUSE GAMEPLAY
        // If a cursor exists and we have a mouse, AND the mouse moved in the last frame, move the cursor
        // if (cursors.Count > 0 && Mouse.current != null && Mouse.current.delta.ReadValue().sqrMagnitude > 0f)
        // {
        //     cursors[0].MoveToScreenPoint(Mouse.current.position.ReadValue());
        // }

        // If the menu is open, don't look at cards. Just handle the menu
        if (menuOpen)
        {
            UpdateMenu();
            return;
        }
        
        for (int i = 0; i < cursors.Count; i++)
        {
            // Do not update the hoveredView if the cursor is currently penalized
            if (cursors[i].IsPenalized) continue;
            
            players[i].DataCollector.ObservePosition(cursors[i].AnchoredPosition);
            CardView under = UIHitTester.GetAt<CardView>(cursors[i].ScreenPosition);
            if (under != hoveredViews[i]) SetHover(i, under);
            if (cursors[i].SelectPressedThisFrame && under != null)
                HandleCardSelected(players[i], under, cursors[i].ScreenPosition);
        }
        
        // TESTING MULTIPLE PLAYERS: move everyone to same cards w/ y
        // if (Keyboard.current != null && Keyboard.current.yKey.isPressed && currentViews.Count > 1)
        //     for (int i = 0; i < players.Count; i++)
        //         SetHover(i, currentViews[i < 3 ? 0 : 1]);
    }

    public void OpenTitleScreen()
    {
        Cursor.visible = true;
        UI.ShowTitleScreenCG();
        UI.HideSettingsCG();
        UI.HideGameplayCG();
        UI.HideResultCG();
        UI.HideGameOverCG();
    }
    
    public void OpenSettings()
    {
        Cursor.visible = true;
        UI.HideTitleScreenCG();
        UI.ShowSettingsCG();
        UI.SettingsCG.alpha = 1f;
        UI.HideGameplayCG();
        UI.HideResultCG();
        UI.HideGameOverCG();
        UI.HideEndMenuCG();
    }
    
    public void OpenGameplay()
    {
        // Hide the operating system's mouse icon so only the hand represents the cursor
        Cursor.visible = false;
        UI.HideTitleScreenCG();
        UI.HideSettingsCG();
        UI.ShowGameplayCG();
        UI.HideResultCG();
        UI.HideGameOverCG();
        menuOpen = false;
        UI.HideEndMenuCG();

        // Set up the round
        roundInProgress = false;
        hoverEnabled = false;
        foreach (HoverOverlay playerOverlay in playerOverlays) playerOverlay.Hide();
        
        // Set up players
        if (players.Count == 0)
        {
            // Hard code one slot until the lobby exists
            if (playerSlots.Count == 0)
            {
                playerSlots.Add(new PlayerSlot(1, "Keyboard", CursorInputFactory.Create(Keyboard.current)));
                Debug.LogError("OpenGameplay called with no player slots. The lobby didn't hand any over.");
            }
            foreach (PlayerSlot playerSlot in playerSlots)
            {
                AddPlayer(playerSlot);
            }
        }
        
        // Reset all the cursors to starting position
        for (int i = 0; i < cursors.Count; i++)
        {
            // Make the cursors invisible, they fade in when GO! Fades out
            cursors[i].CG.alpha = 0f;
            cursors[i].GoToStartPosition(GetStartPosition(i));
        }
        // Don't allow cursors to move until they've appeared
        SetFrozenCursors(true);
        
        // Before beginning the game, start the new Session for data collection
        DataLogger.StartNewSession();
        
        // Create a deck
        if (deckType == DeckTypes.Bonus)
        {
            // LoadDeck needs no changes, it just gets called once per deck
            List<Card> pool = DeckLoader.LoadDeck(deckDefinitions[0]);
            pool.AddRange(DeckLoader.LoadDeck(deckDefinitions[1]));
            deck = new Deck(pool);
        }
        else
        {
            deck = new Deck(DeckLoader.LoadDeck(deckDefinitions[0]));
        }
        
        // Shuffle the deck
        deck.Shuffle();
        
        // TESTING: manually put a given card as the first card. See below for extra line to comment/uncomment
        // 91 = Lailah
        // If we're in testing mode (not -1), then do the swap
        if (testingTargetId != -1)
        {
            int forcedTargetIndex = deck.CardsList.FindIndex(c => c.id == testingTargetId);
            if (forcedTargetIndex > 0)   // -1 means not found, 0 means she's already first
            {
                // Tuple swap
                (deck.CardsList[0], deck.CardsList[forcedTargetIndex]) = (deck.CardsList[forcedTargetIndex], deck.CardsList[0]);
            }
        }
        else
        {
            // Not testing, so shuffle the indices of the target cards
            targetIndices = Deck.ShuffleIndices(targetIndices);
        }
        
        // Get the 25 cards for the board from the shuffled deck
        board = deck.SelectBoard(cardsOnBoard);
        // Select the order of target cards from that subsection
        targetIndices.Clear();
        for (int i = 0; i < board.Count; i++) targetIndices.Add(i);
        
        // Generate card positions and spawn cards
        ShowBoard();
        
        // Create the canvas and set up the camera
        Canvas canvas = xMarkParent.GetComponentInParent<Canvas>().rootCanvas;
        uiCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        
        // Pick a card, show text1 and play voice1, wait for correct choice, show line 2 and play voice2
        StartCoroutine(StartGame());
    }

    private IEnumerator StartGame()
    {
        // Load and start background music
        if (!audioManager.IsMusicPlaying) audioManager.PlayRandomMusic(gameMusicList);
        // On the first round, do the Ready Go countdown
        yield return StartCoroutine(ShowReadyGo());
        
        // MAIN GAMEPLAY LOOP CONTROL: play rounds until condition is met
        while (!IsGameOver())
        {
            targetCard = board[targetIndices[round]];
            // Waits until a round has finished
            yield return StartCoroutine(PlayRound());
            round++;
        }
        // Full game is over! Determine the winner
        gameWinnerIndex = DetermineGameWinner();
        
        UI.GameOverCG.alpha = 0f;
        UI.ShowGameOverCG(players[gameWinnerIndex].name, cursors[gameWinnerIndex].Style);
        yield return StartCoroutine(UI.FadeCG(0.2f, UI.GameOverCG, 0, 1));
        audioManager.PlaySoundEffect(Sfx.YouWin);
        yield return new WaitWhile(() => audioManager.IsSfxPlaying);
        yield return new WaitForSeconds(1.0f);
        yield return StartCoroutine(UI.FadeCG(0.2f, UI.GameOverCG, 1, 0));
        UI.HideGameOverCG();
        
        // Show the quit menu
        UI.EndMenuCG.alpha = 0f;
        UI.ShowEndMenuCG();
        yield return StartCoroutine(UI.FadeCG(0.2f, UI.EndMenuCG, 0, 1));
        yield return new WaitForSeconds(0.5f);
        menuOpen = true;
        hoverEnabled = false;


    }

    private IEnumerator PlayRound()
    {
        // Show the points for this round
        UI.ShowNextPointsCG(round + 1);
        // Set the target view and calculate its current visibility
        targetView = currentViews.Find(view => view.Card == targetCard);
        float targetVisibility = CalculateVisibility(targetView);
        // Show the first quote as text on screen
        UI.ShowQuote(targetCard.text1);
        // Load the first quote and play it
        audioManager.PlayVoice(targetCard.voice1);
        // Officially start the round
        roundInProgress = true;
        hoverEnabled = true;
        
        // Reset all the playerOverlays and start data collection
        RefreshHoverOverlays();
        for (int i = 0; i < players.Count; i++)
        {
            players[i].DataCollector.RoundStart(cursors[i].AnchoredPosition, round + 1, targetCard, cursors[i].InputType, targetVisibility);
        }

        // Don't progress the round until the round has finished (targetCard was selected)
        yield return new WaitUntil(() => !roundInProgress);
        
        // Wait till the Correct card sound effect has stopped
        yield return null;
        yield return new WaitWhile(() => audioManager.IsSfxPlaying);
        // Wait until Voice1 has stopped in case someone got it instantly
        yield return new WaitWhile(() => audioManager.IsVoicePlaying);
        
        // Remove current target from the screen
        yield return new WaitForSeconds(0.5f);
        currentViews.Remove(targetView);
        Destroy(targetView.gameObject);
        for (int i = 0; i < hoveredViews.Count; i++)
        {
            hoveredViews[i] = null;
        }
        // Remove any X markers left on the screen immediately
        foreach (Transform xMarker in xMarkParent) Destroy(xMarker.gameObject);
        
        // Freeze cursors
        SetFrozenCursors(true);
        
        // Fade in the full result: card image, text1 + text2, play voice2 and don't move on till voice2 finishes
        UI.ResultCG.alpha = 0f;
        UI.ShowResultCG(targetCard, ScoreManager.GetBasePoints(round + 1), ScoreManager.GetStreakPoints(round + 1, roundWinner.streak));
        // Start the cursor fade-out first
        StartCoroutine(FadeCursors(1, 0, 0.2f));
        yield return StartCoroutine(UI.FadeCG(0.2f, UI.ResultCG, 0, 1));
        
        // Play correct jingle if it's a bonus card
        if (targetCard.deckTag == "Bonus")
        {
            audioManager.PlaySoundEffect(Sfx.ResultJingle);
            yield return new WaitForSeconds(0.5f);
        }
        // Play voice2
        audioManager.PlayVoice(targetCard.voice2);
        
        // Update points!
        // Add 1 here since round starts at 0. Everything in ScoreManager assumes correct round number
        int points = ScoreManager.GetTotalPoints(round + 1, roundWinner.streak);
        // Update streak(s) right away
        RefreshPlayerBubbles(); 
        // Animate points counting up
        roundWinner.AddPoints(points);
        playerBubbles[players.IndexOf(roundWinner)].AnimatePoints(1.4f);              // displayed score counts up over X seconds
        
        // Wait one frame to give time for everything to load
        yield return null;
        yield return new WaitWhile(() => audioManager.IsVoicePlaying);
        
        // Wait for a bit after voice2 ends before removing everything off the screen
        // In the meantime, write the data to our CSV
        foreach (Player p in players)
        {
            // p.DataCollector.WriteRow();
        }
        yield return new WaitForSeconds(2.5f);
        
        // Remove quote1
        UI.ShowQuote("");
        // Fade the result CG back out
        Coroutine resultFade = StartCoroutine(UI.FadeCG(0.2f, UI.ResultCG, 1, 0));
        // Fade cursors back in and reenable them
        Coroutine cursorFade = StartCoroutine(FadeCursors(0, 1, 0.2f));
        StartCoroutine(UI.FadeCG(0.2f, UI.NextPointsCG, 1, 0));
        // Wait until the resultFade is over to hide the result CG
        yield return resultFade;
        UI.HideResultCG();
        // If cursorFade isn't done, wait for that to be done too
        yield return cursorFade;
        SetFrozenCursors(false);
        yield return new WaitForSeconds(1.2f);
    }

    private IEnumerator ShowReadyGo()
    {
        //Wait a bit
        yield return new WaitForSeconds(1.0f);
        
        // Ready fades in
        UI.ReadyGoCG.alpha = 0f;
        UI.ShowReady();
        yield return StartCoroutine(UI.FadeCG(0.3f, UI.ReadyGoCG, 0, 1));
        
        // Wait a bit
        yield return new WaitForSeconds(2.0f);
        // Go!
        UI.ShowGo();
        // Wait a bit
        yield return new WaitForSeconds(0.75f);
        // Fade out text and fade in cursors
        Coroutine fadeGO = StartCoroutine(UI.FadeCG(0.3f, UI.ReadyGoCG, 1, 0));
        Coroutine fadeCurorsIn = StartCoroutine(FadeCursors(0, 1, 0.3f));
        yield return fadeGO;
        UI.HideReadyGo();
        yield return fadeCurorsIn;
        SetFrozenCursors(false);
    }

    private void ShowBoard()
    {
        // Clear the list of views
        currentViews.Clear();
        // Generate all the positions for cards to be placed
        cardPositions = GenerateAllCardPositions();
        // Generate rows for data collection
        var rows = new List<string[]>();
        RectTransform boardRect = (RectTransform)cardParent;
        
        // For each Card on the board, Instantiate, place, and initialize it
        for (int i = 0; i < board.Count; i++)
        {
            CardView view = Instantiate(cardPrefab, cardParent);
            currentViews.Add(view);
            // Register Game's OnCardClicked method as a subscriber to CardView view's OnCardClicked event, Clicked
            // REMOVED: NO MORE MOUSE
            // view.Clicked += HandleCardClicked;
            float angle = Random.Range(0, 360);
            view.Place(cardPositions[i], angle);
            // Call init to set the cards's values and spawn it
            view.Init(board[i]);
            
            int targetIndex = targetIndices.IndexOf(i);
            
            rows.Add(new[]
            {
                DataLogger.SessionId,
                board[i].id.ToString(),
                board[i].cardName,
                DataLogger.Num(cardPositions[i].x),
                DataLogger.Num(cardPositions[i].y),
                DataLogger.Num(angle),
                i.ToString(),                                       // stack_order: 0 = bottom, higher = drawn on top
                targetIndex >= 0 && targetIndex < totalCardsInRound ? (targetIndex + 1).ToString() : "",    // target_order: 1 = first target, blank if never a target
                DataLogger.Num(boardRect.rect.width),
                DataLogger.Num(boardRect.rect.height)
            });
        }
        // DataLogger.AppendRows(DataLogger.BoardFileName, DataLogger.BoardHeader, rows);
    }

    // OnCardClicked, but for all input devices
    private void HandleCardSelected(Player player, CardView view, Vector2 screenPoint)
    {
        // A round is not in progress, so ignore card clicks
        if (!roundInProgress)
        {
            return;
        }
        // Pointer selected the correct card
        if (view.Card == targetCard)
        {
            SaveManager.Instance.RegisterEncounter();
            audioManager.PlaySoundEffect(Sfx.SelectCorrectCard);
            foreach (HoverOverlay playerOverlay in playerOverlays) playerOverlay.Hide();
            roundInProgress = false;
            hoverEnabled = false;
            // Set the round winner and handle data collection + scoring
            roundWinner = player;
            // roundWinner.DataCollector.OnFoundTarget(cursors[players.IndexOf(roundWinner)].AnchoredPosition);
            // Play slide animation
            Vector2 move = cursors[players.IndexOf(player)].GetRecentMovement(0.15f);
            if (move.magnitude >= stationaryThreshold)               // stationary cursor: no animation at all
                view.PlayCorrectAnimation(move.normalized * slideDistance, turnDegrees, slideDuration);
            // reset other's streaks
            roundWinner.IncreaseStreak();
            foreach (Player p in players)
            {
                if (p != player)
                {
                    p.ResetStreak();
                }
            }
        }
        // Pointer selected the incorrect card
        else
        {
            // Incorrect sound effect
            audioManager.PlaySoundEffect(Sfx.SelectIncorrectCard);
            
            // Place the X marker now
            // Convert the pointer location to Canvas units (what the X marker uses)
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(xMarkParent, screenPoint,
                    uiCamera, out Vector2 localPoint))
            {
                // Instantiate the X Marker prefab
                RectTransform xMark = Instantiate(xMarkPrefab, xMarkParent);
                // Local point is what the conversion above returns
                xMark.anchoredPosition = localPoint;
                
                // Remove the X Mark after 3 seconds if it's not already gone
                Destroy(xMark.gameObject, penaltySeconds);
            }
            // Record the incorrect guess
            // player.DataCollector.RecordWrongGuess(view.Card, cursors[players.IndexOf(player)].AnchoredPosition);
            // Freeze the cursor for some time and animate the jiggle
            cursors[players.IndexOf(player)].StartPenalty(penaltySeconds);
        }
    }
    
    // HandleCardSelected but for mouse clicks
    // private void HandleCardClicked(CardView clickedView, PointerEventData eventData)
    // {
    //     HandleCardSelected(players[0], clickedView, eventData.position);
    // }

    private List<Vector2> GenerateAllCardPositions()
    {
        // Define list of Vector2s to return
        List<Vector2> positionsList = new List<Vector2>();
        
        // Get the bounds of the Game board
        RectTransform gameBoardArea = (RectTransform)cardParent;
        // (0,0) is the center of our canvas, so the board stretches in each direction by width/2
        float boardHalfWidth = gameBoardArea.rect.width / 2;
        float boardHalfHeight = gameBoardArea.rect.height / 2;
        
        // Get the size of the cards
        RectTransform cardArea = (RectTransform)cardPrefab.transform;
        float cardHalfWidth = cardArea.rect.width / 2;
        // float cardHalfHeight = cardArea.rect.height / 2;
        
        // Define the X and Y boundaries for spawn locations
        // This way just keeps all the cards inside the screen
        // float xBound = boardHalfWidth - (Mathf.Sqrt((cardHalfWidth * cardHalfWidth) + (cardHalfHeight * cardHalfHeight)));
        // float yBound = boardHalfHeight - (Mathf.Sqrt((cardHalfWidth * cardHalfWidth) + (cardHalfHeight * cardHalfHeight)));
        // This way centers them more. Looks better when using the correct aspect ratio
        float xBound = boardHalfWidth * xBoundScalar;
        float yBound = boardHalfHeight * yBoundScalar;
        
        // Generate a random position for each card
        for (int i = 0; i < cardsOnBoard; i++)
        {
            // Keep track of how many attempts we've made so we can move on if we can't find a solution easily
            int attempts = 1;
            // Create X and Y positions
            float xPos = Random.Range(-xBound, xBound);
            float yPos = Random.Range(-yBound, yBound);
            
            // Keep generating random positions until we have a valid one
            while (CheckCardPosition(xPos, yPos, c2cSpacingScalar * cardHalfWidth, positionsList) == false)
            {
                xPos = Random.Range(-xBound, xBound);
                yPos = Random.Range(-yBound, yBound);
                attempts += 1;
                if (attempts > 200)
                {
                    Debug.LogWarning($"Exceeded 200 attempts on card {i}: {deck.CardsList[i].cardName}");
                    break;
                }
            }
            
            // Add the valid position to the list
            positionsList.Add(new Vector2(xPos, yPos));
        }
        
        // Return the list of valid positions
        return positionsList;
    }

    // Keep cards a minimum center-to-center distance away from one another
    private bool CheckCardPosition(float xPos, float yPos, float minC2Cdistance, List<Vector2> finalPositions)
    {
        // Save our proposed position as a vector so we can use sqrMagnitude to find the distance
        Vector2 newPosition = new Vector2(xPos, yPos);
        // Check the newly proposed position against all other acceptable positions
        foreach (Vector2 existingPosition in finalPositions)
        {
            // Check the magnitude of the squared distances between the centers of the cards
            if ((newPosition - existingPosition).sqrMagnitude < (minC2Cdistance * minC2Cdistance))
            {
                return false;
            }
        }
        return true;
    }
    
    private void SetHover(int playerIndex, CardView view)
    {
        if (hoveredViews[playerIndex] == view) return;   // same card as last frame: keep the old stamp, skip the refresh

        hoveredViews[playerIndex] = view;
        if (view != null) hoverStamps[playerIndex] = ++hoverCounter;   // stamp only when a player arrives on a new card
        RefreshHoverOverlays();
    }
    
    private void RefreshHoverOverlays()
    {
        foreach (HoverOverlay overlay in playerOverlays) overlay.Hide();
        if (!hoverEnabled) return;

        // Group the players by the card they are hovering
        foreach (var group in Enumerable.Range(0, players.Count)
                     .Where(i => hoveredViews[i] != null)
                     .GroupBy(i => hoveredViews[i]))
        {
            List<int> hoverers = group.OrderBy(i => hoverStamps[i]).ToList();   // earliest hover first
            int n = hoverers.Count;

            // Slice k covers k/n to (k+1)/n of the circle. Draw the biggest fill first so smaller ones sit on top.
            for (int k = n - 1; k >= 0; k--)
            {
                int player = hoverers[clockwiseRanks[n][k]];
                playerOverlays[player].Show(group.Key, (k + 1f) / n, k == n - 1);   // only the full-circle overlay shows the ghost
            }
        }
    }

    // Freezes/unfreezes all cursors
    private void SetFrozenCursors(bool input)
    {
        for (int i = 0; i < cursors.Count; i++)
        {
            cursors[i].SetFrozen(input);
        }
    }

    // Coroutine for fading all the cursors out
    private IEnumerator FadeCursors(float from, float to, float duration)
    {
        foreach (PlayerCursor curCursor in cursors)
        {
            StartCoroutine(UI.FadeCG(duration, curCursor.CG, from, to));
        }

        yield return new WaitForSeconds(duration);
    }

    // Gives each player their own unique starting position
    private Vector2 GetStartPosition(int playerIndex)
    {
        if (cursorStartPositions == null || cursorStartPositions.Length == 0)
        {
            return Vector2.zero;
        }
        return cursorStartPositions[playerIndex];
    }

    private void RefreshPlayerBubbles()
    {
        foreach (PlayerBubble bubble in playerBubbles)
        {
            bubble.Refresh();
            bubble.SnapPoints();
        }
    }

    public void UpdateMenu()
    {
        // Update menu is called each frame in update. By default yes/noHovers are false if someone unHovers
        bool yesHover = false;
        bool noHover = false;

        for (int i = 0; i < cursors.Count; i++)
        {
            // if the penalty is somehow still running, don't let them move. Shouldn't be possible though
            if (cursors[i].IsPenalized)
            {
                continue;
            }

            // If a menuoption is hovered over, store it in under
            MenuOption under = UIHitTester.GetAt<MenuOption>(cursors[i].ScreenPosition);

            if (under == yesOption) yesHover = true;
            if (under == noOption) noHover = true;

            // Whoever pressed select first while over an option selects it
            if (under != null && cursors[i].SelectPressedThisFrame)
            {
                under.Choose();
                return;
            }
        }
        yesOption.SetHighlighted(yesHover);
        noOption.SetHighlighted(noHover);
    }

    // Play a new game, same setup/mode
    private void OnEndYes(MenuOption option)
    {
        audioManager.PlaySoundEffect(Sfx.BeginGame);
        if (isRestarting) return;
        menuOpen = false;
        yesOption.SetHighlighted(false);
        noOption.SetHighlighted(false);
        StartCoroutine(RestartGame());
    }
    
    // Return to main settings
    private void OnEndNo(MenuOption option)
    {
        if (isRestarting) return;                    // ignore a second click during the transition
        menuOpen = false;
        yesOption.SetHighlighted(false);
        noOption.SetHighlighted(false);
        StartCoroutine(ReturnToLobby());
    }
    
    private IEnumerator ReturnToLobby()
    {
        isRestarting = true;
        SetFrozenCursors(true);
        audioManager.PlaySoundEffect(Sfx.BeginGame);

        // Fade to black, with the music fading alongside
        Coroutine fadeToBlack = StartCoroutine(UI.FadeCG(0.5f, UI.BlackoutCG, 0, 1));
        Coroutine fadeOutMusic = audioManager.FadeOutMusic(1.0f);
        yield return fadeToBlack;
        yield return fadeOutMusic;

        // While the screen is black: tear down the finished game and set up a fresh lobby
        ClearGameState();
        OpenSettings();
        lobby.Open();                                              // must reset itself, see below
        audioManager.PlayRandomMusic(lobby.LobbyMusicList);

        yield return new WaitForSeconds(0.25f);
        yield return StartCoroutine(UI.FadeInFromBlack(1f));
        isRestarting = false;
    }

    private IEnumerator RestartGame()
    {
        isRestarting = true;
        SetFrozenCursors(true);
        
        // Fade screen to black
        Coroutine fadeToBlack = StartCoroutine(UI.FadeCG(0.5f, UI.BlackoutCG, 0, 1));
        Coroutine fadeOutMusic = audioManager.FadeOutMusic(1.5f);
        yield return fadeToBlack; // Just wait for blackout, music can continue fading into the 'loading screen'
        yield return fadeOutMusic;
        
        // Reset the board
        UI.HideEndMenuCG();
        foreach(Transform card in cardParent) Destroy(card.gameObject);
        foreach(Transform xMark in xMarkParent) Destroy(xMark.gameObject);
        for (int i = 0; i < hoveredViews.Count; i++)
        {
            hoveredViews[i] = null;
        }

        // Reset all variables
        round = 0;
        targetCard = null;
        targetView = null;
        roundWinner = null;
        gameWinnerIndex = -1;
        board.Clear();
        foreach (Player player in players)
        {
            player.ResetForNewGame();
        }
        RefreshPlayerBubbles();
        
        OpenGameplay();

        yield return new WaitForSeconds(1.5f);
        yield return StartCoroutine(UI.FadeCG(0.5f, UI.BlackoutCG, 1, 0));
        isRestarting = false;
    }
    
    // Everything that belongs to the finished game. The per-player lists are parallel, so clear them together.
    private void ClearGameState()
    {
        foreach (Transform card in cardParent) Destroy(card.gameObject);
        foreach (Transform xMark in xMarkParent) Destroy(xMark.gameObject);
        currentViews.Clear();

        foreach (PlayerCursor c in cursors) Destroy(c.gameObject);
        foreach (PlayerBubble b in playerBubbles) Destroy(b.gameObject);
        foreach (HoverOverlay o in playerOverlays) Destroy(o.gameObject);
        cursors.Clear();
        playerBubbles.Clear();
        playerOverlays.Clear();
        hoveredViews.Clear();
        hoverStamps.Clear();
        players.Clear();   // so OpenGameplay builds players from the new lobby
        hoverCounter = 0;

        round = 0;
        targetCard = null;
        targetView = null;
        roundWinner = null;
        gameWinnerIndex = -1;
        roundInProgress = false;
        hoverEnabled = false;
    }

    // private ICursorInput CreateInputForPlayer()
    // {
    //     foreach (Joystick js in Joystick.all)
    //     {
    //         if (js.displayName.Contains("Joy-Con"))
    //         {
    //             return new JoyConInput(js, new[] {"trigger", "button2", "button3", "button4"}, 0f);
    //         }
    //     }
    //     // No Joy-Con detected, so use keyboard
    //     return new KeyboardInput(Keyboard.current);
    // }

    private void AddPlayer(PlayerSlot slot)
    {
        // Make a new player and add to the list of players
        Player player = new Player(slot.Id, slot.Name);
        players.Add(player);
        
        // Set up the player bubble
        int bubbleIndex = slot.Id - 1;
        if (bubbleIndex >= 0 && bubbleIndex < bubbleSlots.Length)
        {
            PlayerBubble bubble = Instantiate(bubbleSlots[bubbleIndex].bubblePrefab, bubbleSlots[bubbleIndex].anchorPoint);
            // Connect the player to a bubble
            bubble.Bind(player);
            playerBubbles.Add(bubble);
        }
            
        // Instantiate a new cursor
        PlayerCursor cursor = Instantiate(cursorPrefab, cursorParent);
        // Give the cursor its player
        cursor.Init(player, cursorParent, slot.Input);
        // Add the cursor to the list of cursors
        cursors.Add(cursor);
        
        // Per-player hover bookkeeping (these lists must stay parallel to players)
        hoveredViews.Add(null);
        hoverStamps.Add(0);
        HoverOverlay overlay = Instantiate(hoverOverlayPrefab, hoverOverlayParent);
        overlay.SetBorderSprite(cursor.Style.hoverBorderSprite);
        playerOverlays.Add(overlay);
    }

    // Returns the fraction (0 to 1) of the target card's area that isn't covered by cards drawn above it.
    // 1.0 = fully visible, 0.0 = completely hidden. Returns -1 if the target isn't on the board.
    // It works by sampling: lay a grid of points over the target card and count how many
    // of them sit underneath another card. More samples give a more precise answer.
    private float CalculateVisibility(CardView targetView, int samplesX = 50, int samplesY = 75)
    {
        // currentViews is in stack order (index 0 = bottom, last = top), so the target's
        // index tells us which cards are drawn above it: everything after it in the list
        int targetIndex = currentViews.IndexOf(targetView);
        if (targetIndex < 0)
        {
            Debug.LogWarning("CalculateVisibility: target not in currentViews");
            return -1f;
        }

        // rect is the card's rectangle in its OWN local space (before rotation or position).
        // The card's rotation and position are applied later by TransformPoint
        RectTransform targetRt = (RectTransform)targetView.transform;
        Rect r = targetRt.rect;

        // How many sample points land under some other card
        int covered = 0;

        // Walk a samplesX by samplesY grid across the card's face
        for (int ix = 0; ix < samplesX; ix++)
        {
            for (int iy = 0; iy < samplesY; iy++)
            {
                // Turn grid indices into a point in the target's local space.
                // (ix + 0.5f) / samplesX is a 0-to-1 fraction across the card; the 0.5 puts the point in the
                // centre of its grid cell instead of on an edge. Multiplying by width/height and adding
                // xMin/yMin scales that fraction to the card's actual size and offset.
                Vector2 local = new Vector2(
                    r.xMin + (ix + 0.5f) / samplesX * r.width,
                    r.yMin + (iy + 0.5f) / samplesY * r.height);

                // Convert that point from the target's local space into world space.
                // This applies the card's position, rotation, and scale for us, so the point
                // ends up exactly where it appears on the board
                Vector3 world = targetRt.TransformPoint(local);

                // Is this point covered by any card drawn above the target?
                for (int j = targetIndex + 1; j < currentViews.Count; j++)
                {
                    RectTransform other = (RectTransform)currentViews[j].transform;

                    // Convert the world point into the OTHER card's local space, undoing that card's
                    // rotation and position. In its own local space the card is just an upright
                    // rectangle, so checking whether the point is inside it is simple
                    Vector3 inOther = other.InverseTransformPoint(world);

                    if (other.rect.Contains(inOther))
                    {
                        // Covered. One covering card is enough, so skip the rest
                        covered++;
                        break;
                    }
                }
            }
        }

        // Visible fraction = 1 minus the covered fraction
        return 1f - (float)covered / (samplesX * samplesY);
    }
    
    private void OnLobbyFinished(LobbyResult result)
    {
        StartCoroutine(LobbyToGameplay(result));
    }
    
    private IEnumerator LobbyToGameplay(LobbyResult result)
    {
        playerSlots = result.Slots;
        gameMode = result.GameMode;
        pointsToWin = result.PointsToWin;
        deckType = result.Deck;

        // TESTING MULTIPLE PLAYERS:
        // while (playerSlots.Count < 4)
        //     playerSlots.Add(new PlayerSlot(playerSlots.Count + 1, "Test" + (playerSlots.Count + 1), new KeyboardInput(Keyboard.current)));

        // Fade to black and fade out the lobby music before opening gameplay
        Coroutine fadeToBlack = StartCoroutine(UI.FadeCG(0.5f, UI.BlackoutCG, 0, 1));
        Coroutine fadeOutMusic = audioManager.FadeOutMusic(1.0f);
        yield return fadeToBlack; // Just wait for blackout, music can continue fading into the 'loading screen'
        yield return fadeOutMusic;
        
        UI.HideSettingsCG();

        yield return new WaitForSeconds(1f);
        OpenGameplay();
        
        yield return new WaitForSeconds(0.5f);
        yield return StartCoroutine(UI.FadeCG(0.5f, UI.BlackoutCG, 1, 0));
    }

    private bool IsGameOver()
    {
        switch (gameMode)
        {
            case GameModes.AllCards:
                return round >= totalCardsInRound;
            case GameModes.FirstToPoints:
                // First, handle running out of cards on the board
                if (round >= board.Count)
                {
                    return true;
                }
                // If someone has enough points, end the game
                foreach (Player p in players)
                {
                    if (p.points >= pointsToWin)
                    {
                        return true;
                    }
                }
                return false;
            default:
                return true;
        }
    }

    // Returns the index (in the players list) of the player with the most points
    private int DetermineGameWinner()
    {
        int topIndex = 0;
        for (int i = 1; i < players.Count; i++)
        {
            if (players[i].points >= players[topIndex].points)
            {
                topIndex = i;
            }
        }
        return topIndex;
    }
}
