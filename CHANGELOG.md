# Changelog

All notable changes to Alarmy are listed here. The format follows [Keep a Changelog](https://keepachangelog.com/), and versions follow [Semantic Versioning](https://semver.org/).

## [1.0.0] - 2026-12-12

First release. Tested on Redux build 0.2.9-26w47a.

### Added
- Alarm Clock window, opened from the flight app bar: a list of alarms with time remaining, filters for "Active alarms only" and "Active vessel only", the current date, and a section showing the selected alarm's vessel, crew and situation. The window can be moved and resized.
- Create and Edit Alarm window with title, notes, warp action (do nothing, kill warp, pause game), message option, sound option, delete-when-done option, and an event margin.
- Alarm types: Manual, Maneuver node, Apoapsis, Periapsis, Ascending node, Descending node and SOI change. Maneuver alarms follow their node if it is moved.
- A popup when an alarm rings, with "Dismiss" and "Dismiss and jump to ship".
- Hover a map marker or maneuver node and click the small clock icon to create an alarm for that event.
- "Warp Next" warps to the next alarm. "Switch To" jumps to the selected alarm's vessel.
- Alarms are saved in the save game and come back when it is loaded.
