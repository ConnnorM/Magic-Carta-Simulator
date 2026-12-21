public class PlayerSlot
{
        public int Id { get; }
        public string Name { get; set; }
        public ICursorInput Input { get; }
        public PlayerCursor LobbyCursor { get; set; }    // the hand shown on the lobby screen
        public int JoinedFrame { get; set; }           

        public PlayerSlot(int id, string name, ICursorInput input)
        {
                Id = id;
                Name = name;
                Input = input;
        }
        
        
}