"""Pull the game's art out to out/<category>/<name>.png for describing, with out/manifest.json listing
each picture's key (the key its description has in assets/looks), file and size, and writes
assets/looks/aliases.json for the keys whose picture is another key's.

extract.py [category ...]   (all categories when none is given)
"""
import json, os, re, sys
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
from gamedata import GameData
from PIL import Image

OUT = HERE + "/out"
MAIN_KINGS = ["Blood", "Greed", "Nature", "Nomads", "Nothing", "Progress", "Spells", "Stone", "Time", "Joker"]


def save(man, im, cat, name):
    # Pixel art: scaled up by a whole number, without smoothing, to about 800 pixels on its long side.
    size = im.size
    k = max(1, 1000 // max(size))
    if k > 1:
        im = im.resize((size[0] * k, size[1] * k), Image.NEAREST)
    os.makedirs(f"{OUT}/{cat}", exist_ok=True)
    fn = f"{cat}/" + re.sub(r"[^\w\-. ()']", "_", name) + ".png"
    im.save(f"{OUT}/{fn}")
    man[f"{cat}/{name}"] = dict(file=fn, size=size)


def kings(g, man):
    # The pictures of a king a player meets: the king's card, the round face, the backdrop of the
    # king select screen, the rebellion card, and the ground of the king's kingdom (and of the enemy's,
    # seen across the battlefield).
    for o in g.models("KingSo"):
        f = g.fields(o)
        if f["m_Name"] not in MAIN_KINGS:
            continue
        for field, label in [("KingPreviewCard", "card"), ("Face", "face"), ("SelectionScenario", "backdrop"),
                             ("RebellionCard", "rebellion"), ("Ground", "ground"), ("EnemyGround", "enemy ground")]:
            s = g.deref(o.assets_file, f.get(field))
            if s:
                save(man, s.read().image.convert("RGBA"), "kings", f"{f['m_Name']} {label}")


# Every class deriving from CardSo (from the decompiled game): buildings, troops, spells, castles,
# bosses, wildcards.
CARD_CLASSES = """Accumulator Adrenaline Aggression Balance BossSo BuildSo Carnage CastleSo ChaosClone ChaosEarthworks
ChaosMigration ChaosMortgage ChaosOblation ChaosOffering ChaosOverhaul ChaosOverinvest ChaosProcreate ChaosRegression
ChaosRewind ChaosSacrifice ChaosShields ChaosSwords ChaosWildcard Clone Combustion Diffract Earthworks Echoform
Extraction Freeze Gigantify Haste Mantra MidasTouch Migration Mortgage Oblation Offering Osmosis OverInvest Overhaul
Patronage Precision Procreate Randomfy Razing Regression Reinforce Rewind Sacrifice Shields Singularity Smite SpareChange
SpellSo Static SteelCoat Suppression Surge Swords TempNull Trash TroopSo Unify Vampirism Venom WCardSo Wildcard XRay""".split()


# The player's card, where cards share a picture with a unit that is not a card.
PREFERRED = {"Soldier", "Imp", "Spore", "Demon's Altar", "Castle", "Vampirism", "Spire"}


def cards(g, man):
    # Each card's own picture (ItemSo._itemSprite), keyed by the card's asset name. Cards that share
    # a picture (enemy copies, units borrowing a card's picture) get one description, under the name
    # of a player's card; the others are aliases of it. Old unused cards ("zOLD...") are left out.
    import hashlib, io
    found = []
    for cls in CARD_CLASSES:
        for o in g.models(cls):
            f = g.fields(o)
            s = g.deref(o.assets_file, f.get("_itemSprite"))
            if s and not f["m_Name"].lower().startswith("z"):
                im = s.read().image.convert("RGBA")
                found.append((f["m_Name"], cls, im, hashlib.md5(im.tobytes()).hexdigest()))
    groups = {}
    for item in found:
        groups.setdefault(item[3], []).append(item)
    for items in groups.values():
        items.sort(key=lambda i: (i[0] not in PREFERRED, "enemy" in i[0].lower(), i[0]))
        name, cls, im, _ = items[0]
        save(man, im, "cards", name)
        man["cards/" + name]["class"] = cls
        for other in items[1:]:
            man["cards/" + other[0]] = dict(same_as="cards/" + name, **{"class": other[1]})


def unique(man, cat, items):
    """Save (name, image) pairs under cat, one file per distinct image; repeats become aliases."""
    import hashlib
    seen = {}
    for name, im in items:
        h = hashlib.md5(im.tobytes()).hexdigest()
        if h in seen:
            man[f"{cat}/{name}"] = dict(same_as=f"{cat}/{seen[h]}")
            continue
        seen[h] = name
        save(man, im, cat, name)


def units(g, man):
    # A troop as it stands on its plot and fights: one picture per level ("Soldier 1" to "Soldier 4").
    items = []
    for cls in ["TroopSo"]:
        for o in g.models(cls):
            f = g.fields(o)
            if f["m_Name"].lower().startswith("z"):
                continue
            for i, field in enumerate(["Level01", "Level02", "Level03", "Level04"]):
                s = g.deref(o.assets_file, f.get(field))
                if s:
                    items.append((f"{f['m_Name']} {i + 1}", s.read().image.convert("RGBA")))
    unique(man, "units", items)


def buildings(g, man):
    # A building as it stands on its plot, at each level: its back and front pieces together, as
    # render-buildings.cs draws them in the running game (POST it to the dev server's /eval) into
    # out/buildings-live/"Farm 1.png". Repeats become aliases of the plainer name.
    import glob
    prefer = ("Castle ", "Spire ", "Stronghold Tower ")
    files = sorted(glob.glob(OUT + "/buildings-live/*.png"), key=lambda f: (not os.path.basename(f).startswith(prefer), f))
    unique(man, "buildings", [(os.path.basename(f)[:-4], Image.open(f).convert("RGBA")) for f in files])


DECREE_CLASSES = """Abrakadabra Agronomy ArcanePinnacle Archaeology Armory Athenaeum Augur BabyBoom Bargain Barricade BigBang
BlackMarket Blight Blitzhaste Bloodbath Bootcamp Bounty Brickmaster BrokenFastforward BrokenInterest
BrokenLoot BrokenProvisions BrokenPunctuality BrokenRecovery Bulldozers Burglary CatchUp Catharsis
Conscription Covenant Darkness DeathPool Debris DemolitionCrew Development Devolve Diplomacy Dismantling
Distillery Diversification Dragonborn Dynamites Embalming Empower Engineering Enrage Enrichment Exploration
Eyeglass Farshot Fireball Fireworks Flux Foreclosure Fracture Frankensteinian Freshmen Frostbite Futurism
Garrison Gigafunghi Gigasaur GoldenHour Grace Gunpowder Havoc Heartvine Homeschooling Horticulture
Imperialism Implication Imports Infinitykeep Invisibility IronFist Journeymen Jumpstart Junkyard Khanate
Kintsugi Loan Longtermism Loophole MagicBricks Marketplace Mecenate Megaminion MenAtArms MinimumWage Monopoly
Multiculturalism Nativism Necromancy Nettle Nullify Oddity Outsourcing Overgrowth Payroll Perforation Pillage
Plunder Polemology Populate PowerGrid PrimeMeat Proliferation Providence Purification Qualification Rambo
Rapine RareGoods Rebirth Rebound Redo Refraction Reinforce Relics Repurpose Resilience Revitalize Ritual
Sabotage Salvage Scimitar Scopes Sectarism Servitude Settlement Shuffle SmithTower Smithy Solitude
Speculation Spikes Spiremania Splicing Splurge Supplies Swiftfire Tempest Tinkering Towerdome Transcendence
Transmutation TravelBoots Twinshot Ultragravity Upcycling Venom WarHorns Weakspot Wilderness WishingWell
Witchcraft Witchdoctor Wormhole Yield""".split()


def decrees(g, man):
    # Each decree's icon (Policy._itemSprite), keyed by the decree's asset name; repeats are aliases.
    items = []
    for cls in DECREE_CLASSES:
        for o in g.models(cls):
            f = g.fields(o)
            s = g.deref(o.assets_file, f.get("_itemSprite"))
            if s and not f["m_Name"].lower().startswith("z"):
                items.append((f["m_Name"], s.read().image.convert("RGBA")))
    unique(man, "decrees", sorted(items, key=lambda i: i[0]))


def achievements(g, man):
    # Each achievement's icon (AchievementSO.activeIcon, as an unlocked one shows), keyed by its
    # asset name; the locked icon (inactiveIcon) is the same picture in gray.
    items = []
    for o in g.models("AchievementSO"):
        f = g.fields(o)
        s = g.deref(o.assets_file, f.get("activeIcon"))
        if s:
            items.append((f["m_Name"], s.read().image.convert("RGBA")))
    unique(man, "achievements", sorted(items, key=lambda i: i[0]))


def skins(g, man):
    # The parts a multiplayer king's face is put together from (KingSkinItemSO.Sprite): heads, eyes,
    # mouths and backgrounds, keyed by the part's asset name; repeats are aliases.
    items = []
    for o in g.models("KingSkinItemSO"):
        f = g.fields(o)
        s = g.deref(o.assets_file, f.get("Sprite"))
        if s:
            items.append((f["m_Name"], s.read().image.convert("RGBA")))
    unique(man, "skins", sorted(items, key=lambda i: i[0]))


PERK_CLASSES = """Admiral Aggressive Agile Agricultural Ambitious Arcane Armored Authoritarian Ballisteer Banisher Benevolent
Blighted Brewer Brutal Butcher Castellan Cold Cultist Defensive Destructive Diabolical Draculian Ecofriendly
Eldritch Electric Elevated Elven EmptyPerk Entrepreneur Exiler Expander Expansionism Explosive Farsighted
Fixer Fortifier Gardener Goon Hardy Healer Heir Hoarder Holy Horizontalist Horologist Hunter Hurler Immigrant
Impervious Incendiary Ingenious Innovator Invoker Jurassic Khan Leader Leftist Lucky Lunatic Mad Manipulative
Martyr Mauler Moderate Mystic Nationalist Nurturer Offerer Oligarch Opportunist Oracle Outlaw Pagan Patron
Peddler Persistent Physicist Planner Politician Pollinator Prodigious Progressive Protector Quick Ranger
Rebellious Recruiter Reptilian Resilient Ruthless Scavenger Scholar Scientific Scrollmaster Seasoned Seer
Sentinel Settler Smuggler Sorcerous Spreader Stubborn Sturdy Summoner Swift Tactician Tamer Tenacious
Thorough Toxic Trashy Tycoon Vain Valiant Verticalist Vigilant Visionary Warden Wise Wrathful""".split()
BLESSING_CLASSES = """BabyBoom Blizzard Cornucopia Desertion Earthquake Feudalism Hegemony Illuminism Inflation MartialLaw
Nostalgia PeaceTime Prosperity Reclamation""".split()


def icons(g, man, cat, classes, field):
    # Each asset's icon from one of its fields, keyed by the asset's name; repeats are aliases.
    items = []
    for cls in classes:
        for o in g.models(cls):
            f = g.fields(o)
            s = g.deref(o.assets_file, f.get(field))
            if s and not f["m_Name"].lower().startswith("z"):
                items.append((f["m_Name"], s.read().image.convert("RGBA")))
    unique(man, cat, sorted(items, key=lambda i: i[0]))


def perks(g, man):
    # The perks a king carries into a run (Perk.Sprite).
    icons(g, man, "perks", PERK_CLASSES, "Sprite")


def blessings(g, man):
    # The prophet's blessings (Cataclysm.Sprite).
    icons(g, man, "blessings", BLESSING_CLASSES, "Sprite")


def quests(g, man):
    # Each quest's picture on its page (ChallengeSO.Sprite), keyed by the quest's asset name. The game
    # tints it with the king's color (ChallengePreviewColor), so it is described in tones.
    icons(g, man, "quests", ["ChallengeSO"], "Sprite")


def write_aliases(man):
    aliases = {k: v["same_as"] for k, v in sorted(man.items()) if "same_as" in v}
    path = os.path.join(HERE, "..", "assets", "looks", "aliases.json")
    json.dump(aliases, open(path, "w"), indent=1)
    open(path, "a").write("\n")


CATEGORIES = {"kings": kings, "cards": cards, "units": units, "buildings": buildings, "decrees": decrees, "achievements": achievements, "skins": skins, "perks": perks, "blessings": blessings, "quests": quests}

if __name__ == "__main__":
    wanted = sys.argv[1:] or list(CATEGORIES)
    path = OUT + "/manifest.json"
    man = json.load(open(path)) if os.path.exists(path) else {}
    g = GameData()
    for cat in wanted:
        man = {k: v for k, v in man.items() if not k.startswith(cat + "/")}
        CATEGORIES[cat](g, man)
    os.makedirs(OUT, exist_ok=True)
    json.dump(man, open(path, "w"), indent=1, sort_keys=True)
    write_aliases(man)
    print(len(man), "pictures")
