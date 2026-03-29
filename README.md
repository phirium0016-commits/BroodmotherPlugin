# Broodmother Helper Plugin for Divine

This is a C# plugin for Divine that implements the Broodmother helper functionality from the Lua script.

## Features

- Gather Spiders (keybind)
- Juggle Spiders (keybind, hold/toggle mode)
- Auto Follow (configurable count and radius)
- Auto Chase (attack nearby enemies)
- Auto Split (distribute spiders on multiple targets)
- Auto Farm (farm creeps and camps)
- Auto Stack (TODO: implement stacking logic)
- Lane Pull (TODO: implement pull)
- Web Helper (TODO: show web points)
- Auto Soul Ring (use on spawn spiderlings)
- Smart Bloodthorn (with Manta delay)

## Installation

1. Install .NET SDK from https://dotnet.microsoft.com/download
2. Build the project: `dotnet build`
3. Copy the resulting BroodmotherPlugin.dll to the Divine Plugins folder.
4. Load the plugin in Divine.

## Usage

Configure the toggles and keybinds in the Divine menu under "Broodmother Helper".

Note: Some features like stacking, pull, and web helper are not yet implemented.