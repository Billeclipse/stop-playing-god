STOP PLAYING GOD! – @VERSION@
==============================

A small god game about restraint. Two people arrive in an empty valley and become a town. You shape it with
laws and divine powers (Bless, Smite, Inspire) and answer its prayers, trials, feuds, prophets and more. When it
ends (THE RESET, or the town tears itself apart), the Verdict judges you by how you used your power. It does not
judge how big the town got.

This is a preview build (@TAG@, commit @COMMIT@). Source, docs and issues:
https://github.com/Billeclipse/stop-playing-god

Run
---
Windows: unzip and run StopPlayingGod.exe (keep the data_* folder next to it).
Linux:   unzip, then  chmod +x StopPlayingGod.x86_64 && ./StopPlayingGod.x86_64
No install, no network, no account. There are no saves: a run lasts one sitting. The window needs at least
1280x720.

Where files go
--------------
Everything is local, in Godot's user data folder for this game:
  Windows: %APPDATA%\Godot\app_userdata\STOP PLAYING GOD!\
  Linux:   ~/.local/share/godot/app_userdata/STOP PLAYING GOD!/
  runs/        one JSON file per finished run (its Verdict and stats), unless you pass --no-archive
  ui.cfg       remembers that you have seen the legend
  playtests/   only if you start the game with --playtest-log (see below)
Nothing is ever sent anywhere.

Command-line options (after the executable name)
------------------------------------------------
  --no-archive          finished runs are not archived
  --archive-dir <path>  archive finished runs in <path> instead of runs/
  --playtest-log        record a local playtest log: what you do with the cards, written to playtests/ when the
                        Verdict appears or when you quit, with three optional 1-5 questions beside the Verdict.
                        A small "REC" at the top of the side panel shows it is on. Off unless you pass this.
  --no-playtest-log     never record one (wins over --playtest-log)

Controls
--------
Time      Space pause · 1/2/3/4 = 0.75x / 1x / 2x / 4x
Camera    mouse wheel zoom · right- or middle-drag, WASD or arrows pan · C re-centre
Powers    click a villager to select · B bless · X smite the selected villager · I inspire · Esc deselect
          Shift + B or I reaches only the selected villager, for less
Laws      right panel, free to decree and repeal
Demands   cards along the bottom: Grant / Punish / Pardon / Welcome / Turn away / let the town decide.
          Find selects who a card is about; the inspector shows the facts. Countdowns run in real seconds.
          While paused you can look at everything, but only THE RESET works.
Other     V villager board · L legend · hover anything for a tooltip · THE RESET ends the run for its Verdict

Credits and licences
--------------------
Code: MIT licence, (c) 2026 Vasilios Giogourtsoglou – LICENSE.txt.
Art and fonts: CC0 (public domain) packs by Kenney – CREDITS.txt lists them with their sources.
Engine: Godot Engine 4.7.2 (MIT licence) – GODOT-LICENSE.txt, GODOT-COPYRIGHT.txt (its third-party notices).
Runtime: .NET 8 (MIT licence) – DOTNET-THIRD-PARTY-NOTICES.txt.
