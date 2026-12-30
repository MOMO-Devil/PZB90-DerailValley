PZB 90 FOR DERAIL VALLEY - ENGLISH GUIDE (version 0.4.1 beta)
=============================================================

Cab panel for the German train protection system PZB 90.
The full German guide is LIESMICH.md.

STATE OF THIS VERSION
  Beta. The automated tests for the supervision logic and the brake valve
  pass, and the author has tested 0.4.1 in the game. Multiplayer has not been
  tested. Back up your savegame first.

YOU NEED
  Unity Mod Manager, Custom Item Mod, DV Signals (with DV Language Helper).
  It works with any signal pack.

INSTALLING THE PANEL IN A LOCOMOTIVE
  1. Buy "PZB 90 Bedienteil" in a shop.
  2. Aim at any surface in the cab and place it. The mouse wheel turns it in
     steps of 15 degrees. No mount and no soldering needed.
  3. The electronics of the locomotive must be on.
  To remove it: switch it off with the red button on the right side, then
  click the housing with an empty hand.

CONTROLS (all keys can be changed in the settings, Ctrl+F10)
  Wachsam   Page Down          acknowledge, within 4 s after a signal that
                               announces a stop or 70 km/h or less
  Frei      End                release, at the earliest 700 m later (yellow
                               light off), or to end a forced braking
  Befehl    Delete, hold       pass a signal at danger, up to 45 km/h
  Zugart    Shift + Page Down  train type: A (automatic), O, M, U
  Ein/Aus   Shift + End        PZB on or off (red button, pressed = on)
  Ton/Stimme                   horn or voice

LIGHTS
  55 / 70 / 85 blue            train type U / M / O
                               70 and 85 in turn: restrictive mode
  Befehl 40    white           passing a signal at danger is allowed
  500 Hz       red             500 Hz supervision active
  1000 Hz      yellow          1000 Hz supervision active, no release yet
  red and yellow together      forced braking

AFTER A FORCED BRAKING
  1. Get below 30 km/h, best wait until the train stands.
  2. Pull Frei and let go. The PZB releases when you let go.
  3. Stand within 15 s, or it brakes again until the train stands.
  4. Release the brake with the train brake lever. 45 km/h applies.
  The PZB has its own valve on the brake pipe, your lever does not move.
  On diesel and electric locomotives it also cuts the power.

WHAT IS SUPERVISED        O (85)            M (70)          U (55)
  Top speed               165               125             105
  1000 Hz                 to 85 in 23 s     to 70 in 29 s   to 55 in 38 s
  500 Hz (250 m before    65 to 45          50 to 35        40 to 25
  a stop signal)          over 153 m
  restrictive 1000/500    45 / 45 to 25     45 / 25         45 / 25

  Restrictive mode starts after 15 s of standing or crawling.
  After switching on and after every change of direction the start program
  applies: 45 km/h for 550 m, Frei ends it.
  If you release and a 500 Hz magnet still follows, the PZB brakes at once.

VOLUME
  Since 0.4.1 the voice is louder and the volume starts at 100 %. If you used
  0.4.0 before, your old value is kept. Change it in the settings, Ctrl+F10.

F4 MENU
  With the F4 menu open, a panel with the lights, the three levers, on/off
  and train type appears. Hold the mouse button on a lever to pull it. Drag
  the title bar to move the panel. It can be switched off in the settings.

BUILT-IN PZB FOR LOCOMOTIVE MAKERS
  See the table "Fest eingebaute PZB" in LIESMICH.md. Each entry is an
  "External Control Definition" in Custom Car Loader, only pzbEin is
  required.

CREDITS
  Track following based on Railway Safety Gadgets by Vlados-Ddos (MIT, see
  LICENSE-Railway-Safety-Gadgets.txt). Voice: Thorsten-Voice by Thorsten
  Mueller (CC0), made with Piper. Most of the code, the 3D model, textures
  and sounds were produced with Claude (Anthropic).
  Unofficial fan project, not for real railway operation.
