STOP PLAYING GOD! – v0.1 (archive build @TAG@)
==============================================

This is the first prototype, from November 2026. It is here so you can see how the game started.
It is an archive: it gets no updates. To play the current game, go to
https://billeclipse.itch.io/stop-playing-god

Two people arrive in an empty valley and become a town. You shape it with four laws and three divine powers
(Bless, Smite, Inspire), and answer its prayers. It always spirals out of control. When you press THE RESET, or
the town tears itself apart, the hidden Verdict tells you whether you were a good god.

One thing is different from the original v0.1: people come of age at 18, and children grow up faster than the
calendar. The towns play out exactly as they did before.

Built from commit @COMMIT@. Source: https://github.com/Billeclipse/stop-playing-god

Run
---
Windows: unzip and run StopPlayingGod.exe (keep the data_* folder next to it).
Linux:   unzip, then  chmod +x StopPlayingGod.x86_64 && ./StopPlayingGod.x86_64
No install, no network, no account. There are no saves: a run lasts one sitting.

Where files go
--------------
Everything is local, in a folder of its own, so it never touches the current game's files:
  Windows: %APPDATA%\Godot\app_userdata\STOP PLAYING GOD! v0.1 (archive)\
  Linux:   ~/.local/share/godot/app_userdata/STOP PLAYING GOD! v0.1 (archive)/
  runs/    one JSON file per finished run (its Verdict and stats)
  ui.cfg   remembers that you have seen the legend
Nothing is ever sent anywhere.

Controls
--------
Time      Space pause · 1/2/3/4 = 0.75x / 1x / 2x / 4x
Camera    mouse wheel zoom · right- or middle-drag, WASD or arrows pan · C re-centre
Powers    click a villager to select · B bless · X smite the selected villager · I inspire · Esc deselect
Laws      right panel, free to decree and repeal
Other     V villager board · L legend · hover anything for a tooltip · THE RESET ends the run for its Verdict

Credits and licences
--------------------
Code and icon: MIT licence, (c) 2026 Vasilios Giogourtsoglou – LICENSE.txt.
Graphics: drawn in code. Text uses the Godot Engine's built-in font (see GODOT-COPYRIGHT.txt).
Engine: Godot Engine 4.7.2 (MIT licence) – GODOT-LICENSE.txt, GODOT-COPYRIGHT.txt (its third-party notices).
Runtime: .NET 8 (MIT licence) – DOTNET-THIRD-PARTY-NOTICES.txt.
