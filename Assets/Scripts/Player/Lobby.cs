using System;
using System.Collections.Generic;
using UnityEngine;
using System.Linq;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Utilities;

public class Lobby : MonoBehaviour
{
    [SerializeField] private PlayerCursor cursorPrefab;
    [SerializeField] private RectTransform cursorParent;   // same parent Game uses, so the coordinates match
    // ...lobby CanvasGroup, name options, toggle, Start button, error text...

    private readonly List<PlayerSlot> slots = new List<PlayerSlot>();
    private bool keyboardEnabled = true;
    private bool isOpen;
    private IDisposable joinListener;

    private void StartListeningForJoins()
    {
        StopListeningForJoins();
        joinListener = InputSystem.onAnyButtonPress.Call(OnAnyButtonPressed);
    }

    private void StopListeningForJoins() { joinListener?.Dispose(); joinListener = null; }
    private void OnDisable() => StopListeningForJoins();   // so a stale listener can't keep firing


    public event Action<List<PlayerSlot>> Finished;        // raised when Start is pressed

    public void Open()
    {
        isOpen = true;
        StartListeningForJoins();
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
            // Assign default names
            ps.Name ??= $"Player {ps.Id}";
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
        Finished?.Invoke(slots.OrderBy(s => s.Id).ToList());
        
    }

    private void Update()
    {
        if (!isOpen) return;      
        // UpdateLobby();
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
    
    // private void UpdateLobby()
    // {
    //     
    // }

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
    }

    // JoinLobby, the claim logic, and the keyboard toggle go here...
}