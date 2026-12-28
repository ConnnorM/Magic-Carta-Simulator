using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System.Linq;
using TMPro;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Utilities;

public class Lobby : MonoBehaviour
{
    [SerializeField] private PlayerCursor cursorPrefab;
    [SerializeField] private RectTransform cursorParent;   // same parent Game uses, so the coordinates match
    [SerializeField] private CharacterRow[] rows;
    private String[] characterList = { "Hubert", "Pascal", "Sophie", "Asbel" };

    private readonly List<PlayerSlot> slots = new List<PlayerSlot>();
    private bool keyboardEnabled = true;
    private bool isOpen;
    private IDisposable joinListener;
    
    [SerializeField] private AudioClip[] lobbyMusicList;
    public AudioClip[] LobbyMusicList => lobbyMusicList;
    [SerializeField] private AudioManager audioManager;

    [SerializeField] private TMP_Text modeText;
    private GameModes gameMode = GameModes.FirstToPoints;
    [SerializeField] private int pointsToWin = 300;

    [SerializeField] private TMP_Text deckTypeText;
    private DeckTypes deckType = DeckTypes.Standard;

    [SerializeField] private TMP_Text playTimeText;
    [SerializeField] private TMP_Text encountersText;
    private Coroutine playTimeRoutine;


    private void StartListeningForJoins()
    {
        StopListeningForJoins();
        joinListener = InputSystem.onAnyButtonPress.Call(OnAnyButtonPressed);
    }

    private void StopListeningForJoins() { joinListener?.Dispose(); joinListener = null; }
    private void OnDisable() => StopListeningForJoins();   // so a stale listener can't keep firing
    
    public event Action<LobbyResult> Finished;
    
    public void Open()
    {
        joinListener?.Dispose();                  // don't stack a second listener on the first
        foreach (PlayerSlot s in slots)
            if (s.LobbyCursor != null) Destroy(s.LobbyCursor.gameObject);   // normally already gone after FinalizeLobby
        slots.Clear();                                             // otherwise old devices count as "already joined"

        isOpen = true;
        StartListeningForJoins();
        RefreshBadges();                            
        RefreshModeText();
        RefreshDeckTypeText();
        encountersText.text = SaveManager.Instance.Data.encounters.ToString();
        if (playTimeRoutine != null) StopCoroutine(playTimeRoutine);
        playTimeRoutine = StartCoroutine(UpdatePlayTimeText());
    }

    public void Close()
    {
        isOpen = false;
        StopListeningForJoins();
    }

    public void FinalizeLobby()
    {
        if (slots.Count == 0) return;
        foreach (PlayerSlot ps in slots)
        {
            // Assign name
            if (ps.CharacterIndex > -1)
            {
                ps.Name = characterList[ps.CharacterIndex];
            }
            else
            {
                ps.Name = $"Player {ps.Id}";
            }
            // Destroy the temporary lobby cursors
            if (ps.LobbyCursor != null)
            {
                Destroy(ps.LobbyCursor.gameObject);
            }
            // set to null after destroying
            ps.LobbyCursor = null;
        }
        // Shut down the event listener
        Close();
        // Distribute slots in correct order of player number
        Finished?.Invoke(new LobbyResult
        {
            Slots = slots.OrderBy(s => s.Id).ToList(),
            GameMode = gameMode,
            PointsToWin = pointsToWin,
            Deck = deckType
        });
        
    }

    private void Update()
    {
        if (!isOpen) return;
        UpdateLobby();
    }
    
    private void OnAnyButtonPressed(InputControl control)
    {
        InputDevice device = control.device;
        if (slots.Count >= 4) return;
        if (slots.Any(s => s.Input.Device == device)) return;                       // already joined
        if (device is Keyboard kb && (!keyboardEnabled || control != kb.spaceKey)) return;
        ICursorInput input = CursorInputFactory.Create(device);
        if (input == null) return;                                                  // mouse, etc.
        JoinLobby(input);   // makes the slot (Id = slots.Count + 1, Name = null) and spawns its lobby cursor
    }
    
    private void UpdateLobby()
    {
        foreach (PlayerSlot ps in slots)
        {
            if (!ps.LobbyCursor.SelectPressedThisFrame) continue; //if they pressed nothing, do nothing
            if (ps.JoinedFrame == Time.frameCount) continue; //if they joined on this frame, don't count that as a claim
            
            // Get current cursor position
            Vector2 pos = ps.LobbyCursor.ScreenPosition;
            
            // If a character row was clicked on, claim it. otherwise, do nothing
            CharacterRow row = UIHitTester.GetAt<CharacterRow>(pos);
            if (row != null)
            {
                audioManager.PlaySoundEffect(Sfx.MenuPing);
                // have this player slot claim the given row index
                ClaimCharacter(ps, System.Array.IndexOf(rows, row));
                continue;
            }

            else if (UIHitTester.GetAt<LobbyStartButton>(pos) != null)
            {
                audioManager.PlaySoundEffect(Sfx.BeginGame);
                FinalizeLobby();
                return;
            }
            
            else if (UIHitTester.GetAt<ModeButton>(pos) != null)
            {
                audioManager.PlaySoundEffect(Sfx.MenuPing);
                if (gameMode == GameModes.FirstToPoints) gameMode = GameModes.AllCards;
                else gameMode = GameModes.FirstToPoints;
                RefreshModeText();
                return;
            }
            
            else if (UIHitTester.GetAt<DeckType>(pos) != null)
            {
                String temp = deckTypeText.text;
                audioManager.PlaySoundEffect(Sfx.MenuPing);
                if (deckType == DeckTypes.Standard) deckType = DeckTypes.Bonus;
                else deckType = DeckTypes.Standard;
                RefreshDeckTypeText();
                return;
            }
            
            else if (UIHitTester.GetAt<QuitButton>(pos) != null)
            {
                QuitGame();
                return;
            }
        }
    }
    
    public void QuitGame()
    {
        // Quit the game completely
        // Cursor.visible = true;
        #if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
        #else
            Application.Quit();
        #endif
    }

    private void JoinLobby(ICursorInput input)
    {
        // Use the lowest free id so it stays unique even if someone leaves later
        int id = 1;
        while (slots.Any(s => s.Id == id)) id++;

        PlayerSlot slot = new PlayerSlot(id, null, input);
        slot.JoinedFrame = Time.frameCount;

        // A throwaway Player, only so the cursor can read its id and pick its style
        Player temp = new Player(id, "");
        PlayerCursor cursor = Instantiate(cursorPrefab, cursorParent);
        cursor.Init(temp, cursorParent, input);
        cursor.CG.alpha = 1f;                    // Game starts cursors invisible and fades them in
        cursor.SetFrozen(false);                 // ...and starts them frozen
        cursor.GoToStartPosition(new Vector2((id - 2.5f) * 150f, 0f));   // spread them out so they don't overlap

        slot.LobbyCursor = cursor;
        slots.Add(slot);
        
        // Autoclaim a default character and display it
        slot.CharacterIndex = GetFirstOpenCharacter();
        RefreshBadges();
    }

    private void RefreshBadges()
    {
        for (int i = 0; i < rows.Length; i++)
        {
            PlayerSlot owner = slots.Find(s => s.CharacterIndex == i);   // null if nobody has this character
            // If we found a playerslot that matches this character, show the right color
            if (owner != null)
            {
                rows[i].Badge.ShowClaimed(owner.LobbyCursor.Style, owner.Id);
            }
            // if not, show default
            else
            {
                rows[i].Badge.ShowUnclaimed();
            }
        }
    }

    private int GetFirstOpenCharacter()
    {
        for (int i = 0; i < rows.Length; i++)
        {
            // If any slots don't have a matching character, return that index
            if (!slots.Any(s => s.CharacterIndex == i)) return i;
        }
        return -1;
    }

    private void ClaimCharacter(PlayerSlot claimer, int index)
    {
        if (claimer.CharacterIndex == index) return;
        PlayerSlot previousOwner = slots.Find(s => s.CharacterIndex == index); // Finds the previous owner or null if unclaimed
        claimer.CharacterIndex = index;

        if (previousOwner != null)
        {
            previousOwner.CharacterIndex = -1;
            previousOwner.CharacterIndex = GetFirstOpenCharacter();
        }
        RefreshBadges(); // redraw all the badges
    }
    
    private string GetModeText(GameModes mode)
    {
        switch (mode)
        {
            case GameModes.AllCards:      return "Mode: All Cards";
            case GameModes.FirstToPoints: return "Mode: First to 300";
            default:                      return mode.ToString();
        }
    }
    
    private string GetDeckTypeText(DeckTypes type)
    {
        switch (type)
        {
            case DeckTypes.Bonus: return "Bonus Cards";
            default:              return "Standard Deck";
        }
    }

    private void RefreshModeText()
    {
        modeText.text = GetModeText(gameMode);
    }

    private void RefreshDeckTypeText()
    {
        deckTypeText.text = GetDeckTypeText(deckType);
    }
    
    private IEnumerator UpdatePlayTimeText()
    {
        while (isOpen)                                                   // stops by itself when FinalizeLobby sets isOpen = false
        {
            playTimeText.text = SaveManager.Instance.PlayTimeText();
            yield return new WaitForSecondsRealtime(0.5f);                 // matches SaveManager, which counts unscaled time
        }
    }
}