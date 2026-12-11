# Magic Carta Simulation: Players with Imperfect Recall
## Description: 
This project contains 3 parts:
1. A replica of Magic Carta from Tales of Graces f (based on the card game, Karuta: [Karuta Wikipedia Page](https://en.wikipedia.org/wiki/Karuta))
3. Data collection for each player. Various statistics are tracked for each player in order to generate the player's behavior profile
4. Magic Carta Solver. Given the state of the game (the player, the set of cards on the board, each card's position, etc.), predict how long it will take the player to select the target card.
In this repository are the files needed to run the Unity project for the Magic Carta simulation. Presentation files, data analysis, and the prediction model are contained in the zip file I will submit on Canvas.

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

### Post-Project Features:
- Tune card placement on board
- Target spins away from hand on select
- Hand-cursor shadow
- P1/2/3/4 wins graphics
- Animate points
- Menu sounds
- Main menu, playerid setting, mode, etc.
- Fix song looping (base song is quiet at the end)
- Text fonts
- Return cursor graphic vs where the click registers
- Add local multiplayer mode
- Online multiplayer
- Use player behavior profiles to make AI opponents based on real players' behaviors
