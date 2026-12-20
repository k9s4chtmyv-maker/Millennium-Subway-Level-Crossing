# Millennium Subway Level Crossings

A mod for Cities: Skylines II that lets subway (metro) tracks cross roads at ground level.

![A bus waiting at a subway level crossing](crossing-in-use.png)

In the base game, a subway track drawn across a road turns into a small bridge. With this mod it becomes a level crossing, like the ones train tracks have.

## What it does

- Subway tracks and roads cross at ground level, with barriers, lights and stop lines.
- Vehicles and pedestrians wait for the subway.
- The crossing gets the concrete panels that train crossings use.
- The third rail stops on both sides of the road.
- Tunnels and viaducts still pass under and over roads.

![Crossings on different road types, next to a train track](overview.jpg)

## Install

The easiest way is Paradox Mods: search for **Millennium Subway Level Crossings** in the game, or open [the mod's page](https://mods.paradoxplaza.com/mods/173139/Windows).

To install it by hand instead (don't use both):

1. Close the game.
2. Download the zip from the Releases page.
3. Open `%USERPROFILE%\AppData\LocalLow\Colossal Order\Cities Skylines II` and create a `Mods` folder if there isn't one.
4. Unzip into `Mods`, so you end up with `Mods\MetroCrossings\MetroCrossings.dll`.

**This is a beta. Back up your saves before using it.**

To use it, draw a subway track across a road with the elevation set to 0.

## Known issues

- Crossing panels can stop short where a road bends. Train crossings in the base game do the same.
- Footpaths and bike paths can't cross subway tracks.
- Bulldoze your subway crossings before removing the mod, or they may look broken.
- Compatibility with other mods hasn't been tested systematically.

## Reporting a bug

Open an issue with a screenshot, your list of mods, and `MetroCrossings.log` from the game's `Logs` folder. Check the log for personal details first.

## Build it yourself

1. In the game, go to Options > Modding and run the automatic install.
2. Open `MetroCrossings.csproj` in Visual Studio 2022 or newer, or in Rider.
3. Build. The mod is copied to your local `Mods` folder.

- `Mod.cs` lets roads and subway tracks cross, and leaves tunnels and viaducts alone.
- `Visuals.cs` adds the panels and removes the third rail and its holders at crossings.

## Credits and licence

Created and tested in-game by Millennium. The code was written with AI (Claude by Anthropic).

The code is released under the [MIT licence](LICENSE). The licence does not cover the pictures. They show Cities: Skylines II, and the train in the picture with the blue bus is from the Generic S-Bahn Pack by UnMaestro, which is not part of this mod.

This is an unofficial, free, non-commercial fan project. It is not made or endorsed by Paradox Interactive or the developers of the game. No game files are included here.
