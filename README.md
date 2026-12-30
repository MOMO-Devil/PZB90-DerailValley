# PZB 90 for Derail Valley

A PZB 90 cab panel (Punktförmige Zugbeeinflussung, the German intermittent train protection system). It watches your speed at the signals of DV Signals and stops the train if you do not react.

**Made by MOMO1Deviluke20048422** (here: MOMO-Devil) · [Download](../../releases) · [Nexus Mods page](https://www.nexusmods.com/derailvalley/mods/1963) · [Deutsche Anleitung](LIESMICH.md) · [English guide](README_EN.txt)

![PZB 90 panel in the cab](Bilder/05_ingame_85.jpg)

> **You want to publish this mod somewhere else?** You may, but the page must clearly say that the mod is by **MOMO1Deviluke20048422**, with a link to the [original](https://www.nexusmods.com/derailvalley/mods/1963). See [LICENSE.md](LICENSE.md).
>
> **Du willst die Mod auch veröffentlichen?** Das darfst du, aber es muss deutlich dabeistehen, dass sie von **MOMO1Deviluke20048422** ist, mit Link zum [Original](https://www.nexusmods.com/derailvalley/mods/1963). Siehe [LICENSE.md](LICENSE.md).

## State

Version 0.4.1 is a **beta**. The supervision logic and the brake valve pass their automated tests, and I have tested 0.4.1 in the game myself. Multiplayer has not been tested. Please back up your savegame first.

Panel, messages and settings are in German.

## Requirements

- [Unity Mod Manager](https://www.nexusmods.com/site/mods/21)
- [Custom Item Mod](https://www.nexusmods.com/derailvalley/mods/891) (built with 0.2.0)
- [DV Signals](https://www.nexusmods.com/derailvalley/mods/1636) (built with 1.1.3) and the DV Language Helper it needs

## Installation

1. Download `PZB90_0.4.1_beta.zip` from the [releases](../../releases). Do not use "Source code (zip)", it contains no finished mod.
2. Close the game, open Unity Mod Manager, tab "Mods", and drop the ZIP file there.
3. In the game buy "PZB 90 Bedienteil" in a shop, aim at a surface in the cab and place it. The electronics of the locomotive must be on.

| Key | What it does |
|---|---|
| Page Down (Wachsam) | acknowledge within 4 seconds after a signal that announces a stop or 70 km/h or less |
| End (Frei) | release from the supervision, at the earliest 700 m later |
| Delete (Befehl), hold | pass a signal at danger with up to 45 km/h |
| Shift + Page Down | train type A (automatic), O, M, U |
| Shift + End | PZB on or off |

All keys can be changed in the settings (Ctrl+F10).

![Panel in the shop](Bilder/08_ingame_shop.jpg)

## What is in this repository

| Folder or file | Content |
|---|---|
| `Quellcode/` | source code (C#), tests, and the Python scripts for the 3D model, textures and voice |
| `Daten/` | finished 3D model, textures and sounds |
| `Info.json` | mod description for Unity Mod Manager |

`Quellcode/build.sh` contains the paths of the machine it was built on. To build the mod yourself, change them to your own game folder (`DerailValley_Data/Managed`) and mod folder.

## Credits

- Track following based on [Railway Safety Gadgets](https://github.com/Vlados-Ddos/Railway-Safety-Gadgets) by Vlados-Ddos / 7Vlad7 ([its licence](Fremdlizenzen/LICENSE-Railway-Safety-Gadgets.txt))
- Voice: Thorsten-Voice by Thorsten Müller (CC0), made with Piper
- Figures after the public rules ÖBB 50.02.07 and DB 483.0101
- DV Signals by Wiz and B0SS, Custom Item Mod by Tostiman, Unity Mod Manager by newman55

Most of the program code, 3D model, textures, sounds and texts were produced with Claude (Anthropic).

This is an unofficial fan project, not made or supported by Altfuture, Deutsche Bahn or ÖBB. It is a game mod and not training material for real railway operation.
