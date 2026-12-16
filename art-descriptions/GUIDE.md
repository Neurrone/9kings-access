# Writing the descriptions

The reader is a blind player of 9 Kings. They press F2 on a thing in the game (a king, a card, a unit, a decree) and hear what its picture looks like; Shift+F2 describes the picture behind the screen. They cannot check you, so accuracy comes first: write only what you can see in the image. Leave out what you cannot make out. Never fill in from knowledge of the game or from the thing's name.

The pictures are small pixel art, scaled up without smoothing, so they look blocky. Describe what the pixels show, not the blockiness: never mention pixels or resolution. Parts of a picture can be see-through (a torn edge, the space around a figure); the viewer may show them as white or checkered, but in the game the screen shows through. Call them gaps, notches or holes, never white.

## Say what it is

The owner's second rule, as strong as the first below: no abstractions. "A cluster of orange shapes rises to a spiky top edge, and a band of yellow streaks runs to the right" was written for a warrior in armor firing a blast to the right. The listener could build nothing from it.

1. Look at the picture at the size the game shows it first, before any zoom. Small pixel art reads as a figure at its own size and falls apart into blocks when blown up. Work out what it is (a warrior, a tower, a sword, a coin) at that size, then zoom in for details.
2. Name things: a person, a creature, a building, a weapon, a tree. Words like shape, cluster, mass, blob, block, band, streak, patch, fragment and mark are a last resort for one small part you truly cannot read, never for the main subject.
3. If you can make out what the thing probably is but not for sure, name it plainly once with "probably" or "what looks like" ("a round shield, or a shoulder guard"), rather than retreating to shapes. A reasonable reading helps the listener; a list of shapes does not.

## Say it plainly

The owner's rule, and it outranks everything else in this file. They are blind, and metaphors made them picture the wrong thing: "a small Stonehenge wearing a turtle shell" for a stone shelter with a domed roof.

1. Say what is there in ordinary words. No "like a", "as if", "as though", "as X as a Y", "wearing" (for things that are not people), "crossed with", "fit for", "something out of".
2. A comparison may stay only when it names a shape or a hybrid faster than plain words: "shaped like an L", "horseshoe-shaped", "a bird with wings like a bat's", "half man, half tree". Never two for one thing, and never as decoration. Most descriptions need none. First try the plain word: rounded, domed, pointed, curved, forked, hooked, ribbed, star-shaped.
3. Things do not act or feel like people. A building is not cheerful, proud, snug, menacing or dignified. A tower does not loom, a roof does not hug. They stand, lie, hang, lean, rise, curve, stick out, cover, lead up to. Legs, feet and arms belong to creatures: a building has posts.
4. A creature or person may have a real expression, pose and action that the picture shows: angry, grinning, crouching, shouting, raising a sword. A backdrop may say in one plain sentence what the light or mood is. No decorative comparisons there either.
5. Plain adjectives: bright red, not blazing. Dark red, not blood red. Large, not enormous, unless it truly is.
6. Short sentences, one idea each where possible. Plain does not mean choppy: vary how they begin, and let some run on.
7. Leave out the story: not "as if it had tumbled out", only where it lies.
8. Keep the details that make the thing itself. Plain is not vague: material, color, shape, number and place all stay. Text gets shorter because the decoration goes, not the facts.

## Form

1. Start straight with the description, never with "X is" or the thing's name: "A tall, thin king made of tree bark, sitting cross-legged on a mass of roots." That opening may be a phrase. Everything after it is full sentences.
2. The finished text is one flowing paragraph. Order it as an eye would travel: what it is, overall shape and pose first, then top to bottom or front to back.
3. Present tense, this moment only. Banned: now, still, already, yet, again, no longer, has become, new, also, instead, upgraded, extra.
4. Every description stands alone. The player may hear only this one, in any order. Never refer to another description or picture ("the same king as on the card"), and never name a style the player would have to know. Describe the thing itself.
5. Color is welcome, in plain words.
6. Length: 60 to 140 words for a king's card, a unit, a building or a backdrop. 30 to 80 for a small or simple thing: a face, an icon. 12 to 40 for a tiny icon or a cosmetic part. Detail is wanted; padding is not.
7. Never "image", "picture shows", "sprite", "pixel", "render", "asset", "model", "texture". Do not explain what the thing does in play.
8. No "seems to", "appears to be", "we see". No em dashes. American spelling.
9. Two versions of nearly the same thing (a card and its damaged rebellion copy, a unit at two levels) each get a full description of their own.

## Can the listener build it?

This is the test that matters most. The listener has no picture. They build the thing in their head, in the order you say it. Every sentence must give them something they can place.

1. The first one or two sentences give the frame: what the thing is, its overall shape, and its main parts and how they sit together. Not a mood, not a riddle, not a striking detail.
2. Every later part is attached to a part already named: on top of, in the right hand, behind the head, along the bottom edge. Nothing floats. If you cannot say where a detail is, drop it.
3. Finish one part before starting the next, and go in an order a hand could follow. Do not jump from head to feet and back.
4. One or two facts to a sentence. Do not pack material, color, number, position and a likeness in front of one noun.
5. Use the plainest name for a part. A gorget, a pauldron or a finial needs a few words of where and what, or a plainer word.
6. No cleverness that has to be solved, and nothing said for effect that is not there to be seen.

For a person or creature: what it is, its build and pose first, then head, body, limbs, tail, then what it holds. For a card: the card itself in a few words (its color, the letter and suit in its corners), then the figure on it as above, then what is around the figure. For a backdrop: what the place is, then what is near and far, left to right, then light and mood.

## File format

`assets/looks/en/<kind>.json`, one object: each key is the picture's name within its kind, and its value the sentences in order. The key "kings/Nature card" lives in `kings.json` as:

    {"Nature card": ["Opening phrase.", "A sentence.", "A sentence."]}

Check a file with `python3 art-descriptions/check.py assets/looks/en/<kind>.json`. The pictures and their keys are listed in `art-descriptions/out/manifest.json` after `extract.py` has run.
