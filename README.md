# Alarmy

An alarm clock for **KSP2 Redux**, modelled on the stock Alarm Clock app of KSP1. Set alarms on universal time, get a warning when one is due, and stop time warp before you fly past a maneuver, an apoapsis or a sphere of influence change.

## Features

- **Alarm Clock window** in the flight app bar. It lists your alarms with the time remaining, can filter to active alarms or to the active vessel, and shows the selected alarm's vessel, crew count and situation. The window can be moved and resized.
- **Alarm types:** Manual, Maneuver node, Apoapsis, Periapsis, Ascending node, Descending node and SOI change. Maneuver alarms follow their node if you move it.
- **Create and Edit window:** title, notes, an event margin (the alarm rings that long before the event), and the actions below.
- **When an alarm rings:** you can kill time warp, pause the game, or do nothing. A popup can appear with "Dismiss" and "Dismiss and jump to ship". An optional sound plays, and the alarm can delete itself.
- **Create from the map:** hover a map marker (apoapsis, periapsis, nodes, SOI change) or a maneuver node, then click the small clock icon that appears. The Create Alarm window opens already filled in for that event.
- **Warp Next** warps to the next alarm. **Switch To** jumps to the selected alarm's vessel.
- **Saved with the game:** alarms are stored in the save file, so they are back when you load it.

## Requirements

- KSP2 Redux. Tested on build `0.2.9-26w47a`.
- Space Warp 2, which is part of Redux. Alarmy lists it as a dependency.

## Installation

1. Download `Alarmy.zip` from the Releases page.
2. Create a folder named `Alarmy` inside your game's `Mods` folder.
3. Extract the zip into it, so that `Alarmy.dll` and `swinfo.json` sit directly in `Mods/Alarmy/`.
4. Start the game. Alarmy is switched on per campaign: enable it in the Mods menu before you start a campaign, or accept the prompt when you load an existing save.

To uninstall, delete the `Alarmy` folder. Alarms stay in the save file, and the game ignores them without the mod.

## Using it

1. In flight, click the **Alarm Clock** button in the app bar.
2. Press **Create Alarm**, choose a type and an event margin, then **Apply Changes**.
3. Or open the map, hover an event marker, and click the clock icon next to it.
4. When an alarm rings, use the popup to dismiss it, or to dismiss it and switch to its vessel.

## Known limitations

- Transfer window alarms are not included in this version.
- Event alarms (apoapsis, nodes and so on) use the active vessel's current orbit. If you change the orbit afterwards, the alarm keeps its old time. Maneuver alarms are the exception: they follow their node.
- The map icons work by reading the game's map interface, so a Redux update may break them. If that happens, the Create Alarm window still works.
- Alarmy was built and tested on one game build. Please report problems with the build number and the game log (`Player.log`).

## Building from source

The mod's source is in `AlarmyProject/Assets/Alarmy`. It is built with the Redux SDK, which is not included here because it contains game files:

1. Create a mod project with the Redux SDK Manager.
2. Copy the `Alarmy` folder into the project's `Assets` folder.
3. Select `Alarmy.asset` and use **Deploy To Zip File**.

## Credits

Inspired by the stock Alarm Clock of KSP1 and by the Kerbal Alarm Clock mod by TriggerAu, which was used as a reference for how alarms are timed. No code was copied from either. Built with Space Warp 2 and UitkForKsp2.

## License

MIT. See `LICENSE`.
