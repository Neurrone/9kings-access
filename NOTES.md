# Notes

Notes on how 9 Kings works, for players of the mod. These will become part of the readme.

## Keys

Shift+Slash (the question mark) lists the keys that work on the screen you are on, one per line: the screen's own keys first, then moving around, then the keys that work everywhere. A key that does nothing where you are is left out, such as Space with nothing to read, G with no grid, or the battle keys between battles. Escape closes the list.

## Pictures

F2 describes the picture of what you are on:

- cards, kings' cards and faces, decrees, perks, blessings and achievements: their pictures and icons;
- a plot with something on it: the building or the units as they stand there, at their level;
- an empty plot: the ground of your kingdom;
- a multiplayer king's face, or a part of it on the customize page;
- a quest's castle on the quest map, or its page: the quest's picture; the enemy kings on a quest page: their faces.

Units are drawn in shades, and the game colors them with their king's color, so their descriptions give light and dark rather than colors.

Shift+F2 describes the picture behind the screen: the main menu's backdrop (a small kingdom on the land of the king you last played), the scene behind the king select screen, your kingdom's land, or a quest page's picture.

## Adjacent plots

Two plots are adjacent when they share an edge: one step along a row or a column. Diagonals do not count. A plot has at most four adjacent plots.

Many cards act only on adjacent plots. A Forest adds health to them, a Blacksmith adds damage, a Farm adds units, and a Raptor or Boar can be ridden by an adjacent troop.

The one exception is the Distillery decree, which makes Cauldrons affect diagonal plots as well.

On the kingdom grid, the arrow keys move along rows and columns, so the plot one arrow press away is adjacent. Plots you do not own yet are in the grid too, and read as "Locked". A plot is adjacent when its coordinates differ from yours by exactly 1 in one of the two numbers, and not at all in the other.

## Placing a card

When you drop a card on an empty plot, the plot is read with its new card, level and units.

When you drop a card on a plot that already has one, such as an upgrade, an enchantment or a boost, you hear only what changed. First come the changes the game shows floating over the plots, such as "+20% Damage". A change on another plot, such as a boost to an adjacent troop, starts with that plot's card. Then comes any enchantment the plot gains, with how many it now has when that is more than one. When the game shows nothing over the plot, you hear the lines of its details that changed instead, such as "Level 2".

## Effects at the start and end of a year

Many cards act on their own as a battle begins or a year ends: a Farm adds units, a Temple boosts its neighbours. When they have finished, you hear one line, plot by plot, such as "Vault: +9 Gold. Paladin: RECRUIT!, +2% Stats Boost. Archer, Soldier: +2% Hits/Second, Damage (3x)." To keep it short:

- Numbers of the same kind on one plot are added up. Any other change heard more than once on a plot is followed by how many times it happened, such as "RECRUIT! (3x)".
- When health, damage, hits per second and move speed all rise by the same percent, you hear the game's "Stats Boost" instead.
- Changes by the same number that happened equally often are read together, with the number and the count said once.
- Plots with exactly the same changes are named together.

When the last card you play starts the battle, you first hear what the card itself changed, then this line.

## How a battle works

A battle is an automatic fight between your troops and one enemy king's army. During it you control only your base's attack and the game's speed. Everything else comes from what you built beforehand.

### When it happens

Each year you play cards from your hand onto the kingdom. When two cards are left in your hand, the year's battle starts. You fight the king named as the next enemy, the one the reroll changes. His army is made of his own unit types and grows as the years go on.

### The battlefield

The fight takes place on open ground beside the kingdom, not on the plots. The enemy forms up at the far end. Your troops leave their plots and march out between the enemy and your kingdom. Your base stays on its plot, behind your army.

### Lining up

Your troops form one block, sorted by unit type rather than by where their plots are. Melee units stand at the front, the strongest nearest the enemy. Ranged units stand behind them, the weakest at the very back. The enemy lines up the same way, facing you.

Buildings and towers do not march. They act from their plots.

The fighting starts once both sides are in place, or after 4 seconds.

### The fighting

Each unit picks a target, walks towards it until it is in range, and attacks until the target dies. Then it picks another. Melee units walk right up to their target. Ranged units stop at a distance and shoot.

Most units go for the nearest enemy, with a little randomness, and prefer enemy melee units. So the two front lines meet, and ranged units on both sides shoot at the front.

Some units break that rule:

- The Thief and the Elf target a random enemy ranged unit, so they hit the archers and casters at the back.
- The Raptor charges once at the start, straight through the enemy army to their far end, hitting every enemy it runs through.
- Towers shoot the enemy nearest your base.

The back line is the rear of the enemy army, its ranged units. It is on the battlefield like the rest of the army.

### Your base attack

Your base attack charges up, and you fire it at a group of enemies. Then it charges again. What it does depends on your king's base. The King of Nothing's castle throws a stone that lands after about a second and damages everything in a circle. The Bastion damages enemies in a circle and sends the survivors back to where the enemy army first formed up, so its melee units have to walk all the way back.

In the mod, the left and right bracket keys choose a group of enemies and Backslash fires. With auto attack on (the 4 key), the game aims and fires for you.

### How it ends

- You win when every enemy is dead. You get gold, then pick one of three cards: "Battle Won, Pick Your Loot".
- Once all your troops are dead, the enemies left stop fighting and walk straight to your base. Your towers and base attack can still kill them on the way. If one reaches your base, you lose a life and the battle ends as lost: "Battle Lost, Pick Your Spoil".
- Losing all your lives ends the run.

After a battle, each plot shows the damage it dealt. The mod reads it on the plot, for example "dealt 33 damage".

### Why placement still matters

In the battle itself, troops are sorted by type, so a plot's place in the kingdom does not change where its units fight. What placement changes is which cards are adjacent, and so which cards boost each other.
