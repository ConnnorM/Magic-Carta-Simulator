# Magic Carta Simulation
## Description: 
This project contains 3 parts:
1. A replica of Magic Carta from Tales of Graces f (based on the card game, Karuta: [Karuta Wikipedia Page](https://en.wikipedia.org/wiki/Karuta))
3. Data collection for each player. Various statistics are tracked for each player in order to generate the player's behavior profile
4. Magic Carta Solver. Given the state of the game (the player, the set of cards on the board, each card's position, etc.), predict how long it will take the player to select the target card.
In this repository are the files needed to run the Unity project for the Magic Carta simulation. Presentation files, data analysis, and the prediction model will be uploaded at a future date.

## Adding Custom Cards
- Update the [Google Sheet](https://docs.google.com/spreadsheets/d/1SYuCKL70H6rxY87ky-o2R92arbISBCX11_9KfBONd4U/edit?gid=1739546021#gid=1739546021) that stores all card data
- Download as TSV, then change the name to match the existing file in Assets/Deck_TSVs
- Change the extension manually from TSV to CSV and accept the change
- Upload the art, voice1, and voice2 files into the Bonus Cards folders in Art and Audio
  - Use photopea with the Blank Card file to create the art easily. Open the art, remove background, copy and paste the layer into the Blank Card file, rearrange, make sure to use rectangle select to delete pixels in the outer border of the card.
- In Assets/Decks/Bonus Cards, make sure the CSV is still wired up and add the new art/voices to their respective lists  
  - Making New Voices: Use OBS with an audio capture to get stuff from youtube or whatever.
  - [Convert from mov to wav here](https://www.freeconvert.com/mov-to-wav/download).
  - [If you need to remove background music, use this](https://vocalremover.org/) then use OBS to capture the sound when it lets you do a free preview of the sound (gotta pay to download).
- In the Game objects serialized fields, the last one lets you pick the ID of a card to force it to be the first target. Use this to test. You can change individual voice volumes in the audio manager object

## Notes for Future Adjustments
- Pikachu a bit too loud
- Songs can be cut a bit shorter so there's less quiet time on each loop
- Melia art doesn't look great, too grainy and art style is wonky. Find a new image
- Add a pause/resume and quit mid-game menu


## Quick Resources:
- [What is Karuta and How Do You Play It?](https://en.wikipedia.org/wiki/Karuta)
- [All official Magic Carta cards + Quotes from the Wiki](https://aselia.fandom.com/wiki/ToG_-_Magic_Carta)
- [All Magic Carta Quotes and Sound Effects Youtube Video](https://www.youtube.com/watch?v=_45cjfqUoJA)

## State Description
- From 90 possible cards, 25 are randomly selected and placed on the game board
  - Each card has a randomly generated rotation and semi-randomly generated position (cards can't be too close to one another)
- Each round, a target card is chosen from the first 5 cards selected for the board
  - When a target is correctly selected, it is removed from the board and a new target is selected. 5 Rounds are played per game)
  - 21 <= Number of Cards <= 25
- 1 player
- Fix song looping (base song is quiet at the end)
- Text fonts
- Return cursor graphic vs where the click registers
- Add local multiplayer mode
- Online multiplayer
- Use player behavior profiles to make AI opponents based on real players' behaviors
