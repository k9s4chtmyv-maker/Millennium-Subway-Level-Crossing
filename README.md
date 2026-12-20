# Millenniums Metro Level Crossings

A mod for Cities: Skylines II that lets metro tracks cross roads at ground level.

![A bus waiting at a metro level crossing](images/crossing-in-use.png)

In the base game, a metro track drawn across a road turns into a small bridge. With this mod it becomes a level crossing, like the ones train tracks have.

## What it does

- Metro tracks and roads cross at ground level, with barriers, lights and stop lines.
- Vehicles and pedestrians wait for the metro.
- The crossing gets the concrete panels that train crossings use.
- The third rail stops on both sides of the road.
- Tunnels and viaducts still pass under and over roads.

![Crossings on different road types, next to a train track](images/overview.jpg)

## Install

1. Close the game.
2. Download the zip from the Releases page.
3. Open `%USERPROFILE%\AppData\LocalLow\Colossal Order\Cities Skylines II` and create a `Mods` folder if there isn't one.
4. Unzip into `Mods`, so you end up with `Mods\MetroCrossings\MetroCrossings.dll`.

**This is a beta. Back up your saves before using it.**

To use it, draw a metro track across a road with the elevation set to 0.

## Known issues

- Crossing panels can stop short where a road bends. Train crossings in the base game do the same.
- Footpaths and bike paths can't cross metro tracks.
- Bulldoze your metro crossings before removing the mod, or they may look broken.
- Not tested with other mods yet.

## Reporting a bug

Open an issue with a screenshot, your list of mods, and `MetroCrossings.log` from the game's `Logs` folder. Check the log for personal details first.

## Build it yourself

1. In the game, go to Options > Modding and run the automatic install.
2. Open `MetroCrossings.csproj` in Visual Studio 2022 or Rider.
3. Build. The mod is copied to your local `Mods` folder.

- `Mod.cs` lets roads and metro tracks cross, and leaves tunnels and viaducts alone.
- `Visuals.cs` adds the panels and removes the third rail and its holders at crossings.

## Credits

Created and tested in-game by Millennium. The code was written with AI (Claude by Anthropic).

Released under the [MIT licence](LICENSE). This is an unofficial fan project. Cities: Skylines II belongs to its respective owners, and no game files are included here.
