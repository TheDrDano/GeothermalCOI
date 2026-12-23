# Geothermal

![Geothermal](images/cover.png)

A mod for Captain of Industry 0.8.8 or newer that adds geothermal power. Hot spots are hidden under your island: find them with a survey rig, pump cold water down, and get high pressure steam back.

This is a test version. Try it on a copy of your save.

This Mod includes short excerpts or references to Captain of Industry Game Code. Any such Game Code is © MaFi Games and is used only under the Captain of Industry Modding Policy.

## Buildings

| Building | Size | Water in and steam out, per 10 seconds |
|---|---|---|
| Survey rig | | finds hot spots, closest first |
| Small geothermal plant | 4 x 6 tiles | up to 12 |
| Geothermal steam plant | 14 x 12 tiles | up to 32 |

![Geothermal steam plant](images/Plant_front.png)

![Small geothermal plant](images/Small_plant_front.png)

They are in the Geothermal tab of the Power production menu. Research starts with "Geothermal wells", after Water recovery. [README.txt](README.txt) has the full player guide.

## Build

1. Set `COI_ROOT` to the game's install folder.
2. Run `dotnet build -c Release` in `src`.
3. Copy `Geothermal.dll` (from `src/bin/Release/net48`), `manifest.json`, `README.txt`, `LICENSE.txt` and `thumbnail.png` to `%APPDATA%\Captain of Industry\Mods\Geothermal`.

To use the .NET that comes with Windows, add `-p:FrameworkPathOverride=C:\Windows\Microsoft.NET\Framework64\v4.0.30319` to step 2.

## How it works

- `GeothermalMod.cs`: registers the buildings, recipes, research and menu tab.
- `HotSpot.cs`: heat, reheating and survey reach, with the numbers to tune at the top.
- `HotSpotGenerator.cs`, `HotSpotInstaller.cs`: pick the spots from the map's seed and add them to new and saved games.
- `Survey.cs`: lets survey rigs find spots.
- `WaterSupply.cs`: uses up the water, and adds water inlets to plants from older versions.
- `PlantModel.cs`, `WellModel.cs`, `RigModel.cs`, `ModelKit.cs`, `Textures.cs`, `WellAssets.cs`, `FanSpinner.cs`: build and animate the models in code, so no game files are shipped.

## Removing the mod

Do not. Saves made with this mod need it from then on.

## License

CoI-Open 1.0, see [LICENSE.txt](LICENSE.txt).
