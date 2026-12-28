# MusicMod

Adds playable musical instruments to Sailwind: a **lute**, a Chinese **xiao flute**, a pair of hand drums (**nakers**), a **hurdy-gurdy**, a **square piano**, a **kalimba**, a Japanese **shamisen**, a **cello**, a **natural trumpet**, a **rope drum**, a **darbuka** and a Vietnamese **dan tranh zither**. Buy them, take them in your hand and play your own melodies.

## Where to buy them

| Instrument | Where | Region |
|---|---|---|
| Lute | Siren Song (market stall) | Aestrin |
| Xiao flute | Crab Beach | Emerald Archipelago |
| Nakers | Neverdin (market stall) | Al'Ankh |
| Hurdy-gurdy | Aestra Abbey (the tavern) | Aestrin |
| Square piano | Happy Bay | Aestrin |
| Kalimba | Al'Nilem | Al'Ankh |
| Shamisen | Kicia Bay (next to the ship models table) | Fire Fish Lagoon |
| Cello | Firefly Grotto | Aestrin |
| Natural trumpet | Mirage Mountain (the tavern) | |
| Rope drum | Fey Valley (the tavern) | Aestrin |
| Darbuka | Albacore Town (market stall) | Al'Ankh |
| Dan tranh zither | Dead Cove (the tavern) | Emerald Archipelago |

The price is shown in the local currency. A new one is put on sale a couple of minutes after you buy one.

## How to play

1. Take the instrument in your hand.
2. Press the activate key (**R** by default) to start playing. Press it again to stop.
3. Use the note keys:

| Instrument | Keys | Notes |
|---|---|---|
| Lute | 6 7 8 9 0 Y U I | C major scale (C D E F G A B C). One note per key press. |
| Xiao flute | 6 7 8 9 0 Y U I | D major scale (D E F# G A B C# D). The note sounds while you **hold** the key. |
| Nakers | 6 7 8 9 | Big drum centre, big drum edge, small drum centre, small drum edge. |
| Hurdy-gurdy | 6 7 8 9 0 Y U I O P | E major scale over 10 notes (E F# G# A B C# D# E F# G#). The note sounds while you **hold** the key, over a constant drone, and the crank turns while you play. |
| Kalimba | 6 7 8 9 0 Y U I O P | C major scale over 10 notes (C D E F G A B C D E). One note per key press. |
| Shamisen | 6 7 8 9 0 Y U I | Japanese *in* scale (G Ab C Db F G Ab C). One note per key press. |
| Cello | 6 7 8 9 0 Y U I O P | G major scale over 10 notes (G A B C D E F# G A B). The note sounds while you **hold** the key. |
| Natural trumpet | 6 7 8 9 0 Y U I O P | The natural notes of a trumpet without valves (G C E G C D E F G A). The note sounds while you **hold** the key. |
| Rope drum | 6 7 8 9 0 Y U | Centre (left stick), centre (right stick), edge (left), edge (right), rim (left), snare off (right), and **hold U** for a roll. |
| Darbuka | 6 7 8 9 | Dum (deep, centre), tek (sharp, edge), ka (sharp, other hand), and **hold 9** for a roll. |

**Octave shift:** hold **Left Shift** while playing and the notes sound **one octave higher**; hold **Left Alt** and they sound **one octave lower**. It works with the lute, flute, hurdy-gurdy, kalimba, shamisen, piano and zither, so each of them has three times as many notes. On the flute and the hurdy-gurdy you can hold a note and press Shift or Alt to jump octave without stopping. The cello only goes up (Shift plays real recordings one octave higher). The trumpet has no octave shift: its notes are already the whole range of a natural trumpet. Both keys can be changed in the settings (section *General - Octave*), in case they clash with another mod.

**Hit strength (rope drum and darbuka):** on the drums the same keys change how hard you hit: hold **Left Shift** for a strong hit and **Left Alt** for a soft one.

**Flute, hurdy-gurdy and cello tip:** to play smoothly, you don't need to release one key before pressing the next. Keep a key held and press another one: the instrument glides to the new note. Release it and it goes back to the note you are still holding.

### Instruments played where they stand: the square piano and the zither

The piano and the dan tranh zither are not played in your hands. You leave them somewhere and play them there.

1. Place it on your deck, on a table, a crate or the floor.
2. Look at it and press **R** to start playing. Press **R** again (or walk away) to stop. You cannot walk while you play.
3. Piano only: look at it and press **T** to open or close the big lid and admire the inside. The keyboard lid opens by itself when you play.

**Square piano:** one full octave with sharps, laid out like a real keyboard on two rows:

| Notes | Keys |
|---|---|
| White keys (C D E F G A B C) | C V B N M , . - |
| Black keys (C# D# F# G# A#) | G H J K L |

**Dan tranh zither:** keys **6 7 8 9 0** play the low notes and **Y U I O P** the high ones. It is tuned to a five-note scale (B C# D# F# G#), so almost anything you play sounds nice.

All instruments can be left on tables and boats and are saved with your game. They float if they fall into the water (except the piano). If you have [HooksHangMore](https://thunderstore.io/c/sailwind/p/RadDude/HooksHangMore/) installed, the lute, the flute, the shamisen, the cello and the trumpet can be hung on hooks (the nakers, the hurdy-gurdy, the piano, the kalimba, the rope drum, the darbuka and the zither cannot). HooksHangMore is optional.

## Installation

- **With a mod manager** (Gale, r2modman, Thunderstore Mod Manager): install MusicMod and you are done. BepInEx is installed automatically.
- **Manually**: install [BepInExPack](https://thunderstore.io/c/sailwind/p/BepInEx/BepInExPack/), then copy `LaudMod.dll` and `laud_bundle` together into a folder inside `BepInEx/plugins` (for example `BepInEx/plugins/MusicMod/`). Both files must be in the same folder.

## Configuration

The settings file is `BepInEx/config/com.vikingdmike.musicmod.cfg` (it is created the first time you start the game with the mod). There are sections for every instrument (*Keys* and *Sound*). You can change:

- **The key of every note** (for example `Alpha6`, `Y`, `Z`, `Keypad1`, `F5`).
- **The volume** (0 to 1).
- **DroneVolume** (hurdy-gurdy only): the volume of the drone, from 0 (no drone) to 1.
- **Piano keys**: the keys to play and to open the lid (the play key is also used for the zither).
- **Octave keys** (section *General - Octave*): the keys to play one octave higher or lower (`None` turns them off).

You can also change them in game with the ConfigurationManager mod (F1).

## Compatibility

- The instruments use fixed slots in the game's prefab list (from 20391 to 20403). If another mod uses the same slot, that instrument will not be registered and a message is written to the BepInEx log.
- Works together with my other mods.

## Uninstalling

**Important:** if you remove the mod, any save that contains one of these instruments will get stuck on the loading screen.

To remove the mod safely, install **Save Cleaner** before loading those saves. It removes the missing items when the save loads. Always keep a backup copy of your saves before installing or removing mods.

## Credits

Made by Viking D. Mike. All the 3D models were made by the author.

Sounds:

- Xiao flute: from the track "Xiao Chinese Bamboo Flute on the Bridge of Avignon" by nourishedbymusic on [Pixabay](https://pixabay.com/) (Pixabay Content License), edited into single notes.
- Hurdy-gurdy: from the recordings "secondo cantino" and "primo bordone" by freesound_community on Pixabay (Pixabay Content License), edited into notes and a drone.
- Square piano: based on "acoustic piano c4 medium" and "acoustic piano c4 pianissimo" by **nanliu_music** on [Freesound](https://freesound.org/) ([CC BY-NC 4.0](https://creativecommons.org/licenses/by-nc/4.0/)), edited into notes.
- Kalimba: based on "cedar kalimba in c" by **ultradust** on [Freesound](https://freesound.org/) ([CC BY-NC](https://creativecommons.org/licenses/by-nc/4.0/)), edited into notes.
- Shamisen: based on the "Shamisen" SoundFont shared by **Gubotom** on [Polyphone](https://www.polyphone.io/) (public domain), tuned and edited.
- Cello and natural trumpet: recordings from the [University of Iowa Electronic Music Studios](https://theremin.music.uiowa.edu/MIS.html) (Musical Instrument Samples, free to use), edited into notes.
- Rope drum, darbuka and dan tranh zither: from the [Versilian Community Sample Library (VCSL)](https://github.com/sgossner/VCSL) by Versilian Studios (CC0), edited.
- Some notes are based on [VSCO 2 Community Edition](https://github.com/sgossner/VSCO-2-CE) by Versilian Studios (CC0).
- The lute and nakers sounds were synthesized for this mod.

The piano and kalimba sounds are licensed for non-commercial use only. This mod is free and always will be.
