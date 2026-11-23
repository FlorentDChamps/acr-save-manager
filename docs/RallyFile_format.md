# Rally file format (`acr-rally`, version 1)

A rally of the Rally tab's library is one JSON file, `rallies\<name>.json` next to
the app. It holds every option of the game's Rally Weekend menus, offline and
online alike, so that one file can be written into either Rally Weekend of the
save, or into both, and into Single Stage. **Save to library** writes it,
**Import…** copies one in; it is meant to be read, edited by hand and shared.

This page lists every field. The READMEs show the same format more briefly; how
the save stores a weekend is in
[`PlayerDataSaveSlot_structure.txt`](PlayerDataSaveSlot_structure.txt).

## Example

A one-day rally in Sweden, three stages, a service park before the first and
the third:

```json
{
  "format": "acr-rally",
  "version": 1,
  "name": "Sweden sprint",
  "game": "0.7.0",
  "calendar": "SwedenWeekendShort",
  "rules": {
    "hardcore": false,
    "damage": true,
    "graphicalDamage": true,
    "collisions": "Realistic",
    "wear": "Realistic",
    "mechanicalFailures": "Realistic",
    "respawn": "Full",
    "penalty": "Light"
  },
  "offline": {
    "opponents": 10,
    "skill": 0.8,
    "consistency": "Default",
    "spread": "Default",
    "raceCraft": 0.1,
    "opponentCars": "Automatic",
    "runningOrder": "Random",
    "startPosition": 1
  },
  "online": {
    "maxPlayers": 16,
    "cars": "Any"
  },
  "days": [
    {
      "stages": [
        {
          "stage": "swedens1vargasencut1reverse",
          "servicePark": "ServiceParkDefault",
          "start": "08:00",
          "weather": {
            "preset": "WT_HEAVY_SNOW",
            "randomPreset": false,
            "dynamic": false,
            "forecast": "WT_HEAVY_SNOW",
            "randomForecast": false,
            "forecastProbability": "Medium",
            "persistency": "Standard",
            "timeSpeed": "WT_SPEEDREALISTIC",
            "grip": "Optimal",
            "wetness": 0,
            "snow": 0.8
          }
        },
        {
          "stage": "swedens3fredriksbergcut1forward",
          "start": "13:00",
          "weather": {
            "preset": "WT_LIGHT_SNOW",
            "randomPreset": false,
            "dynamic": false,
            "forecast": "WT_LIGHT_SNOW",
            "randomForecast": false,
            "forecastProbability": "Medium",
            "persistency": "Standard",
            "timeSpeed": "WT_SPEEDREALISTIC",
            "grip": "Optimal",
            "wetness": 0,
            "snow": 0.7
          }
        },
        {
          "stage": "swedens1vargasenfullforward",
          "servicePark": "ServiceParkDefault",
          "start": "16:00",
          "weather": {
            "preset": "WT_BLIZZARD",
            "randomPreset": false,
            "dynamic": false,
            "forecast": "WT_BLIZZARD",
            "randomForecast": false,
            "forecastProbability": "Medium",
            "persistency": "Standard",
            "timeSpeed": "WT_SPEEDREALISTIC",
            "grip": "Optimal",
            "wetness": 0,
            "snow": 0.9
          }
        }
      ]
    }
  ]
}
```

## Reading, then checking

A file goes through two steps.

1. **Reading.** The file must be a JSON object, with no key given twice. Every
   field listed below is required unless it says otherwise; a field the app
   does not know is ignored. The first field that is missing or does not read
   is named with its path, e.g. `days[1].stages[0].start: "25:00" is not a time
   of day (HH:MM)`, and the file does not open: the library lists it with that
   message.
2. **Checking.** A file that reads opens in the editor even when it holds what
   the game would not take: a stage of another location, a day without a
   service park, a value out of range… The editor lists each problem, and
   nothing is written to the save until they are all put right. The limits in
   the tables below are the ones this step checks.

## Top level

| Field | Type | Meaning |
|---|---|---|
| `format` | text | Always `"acr-rally"`. Anything else is not a rally file. |
| `version` | whole number | The format's version, `1`. A file of a newer version is refused, with a message asking to update the app; `0` or less is refused. |
| `name` | text | The rally's name, not empty (spaces around it are dropped). The library file is named after it. |
| `game` | text | The game version of the catalog the app was built with, e.g. `"0.7.0"`. Written for information, never read. |
| `calendar` | id | The game calendar the rally started from, one of [the calendars](#calendars). The rally's stages need not be that calendar's own: when they are not, or their service parks, start times or weather differ, the save marks the calendar as changed, as the game does when its menu changes one. The rally's location is this calendar's. |
| `rules` | object | [The rules](#rules), for both weekends. |
| `offline` | object | [What an offline weekend takes](#offline): the opponents and the running order. |
| `online` | object | [What an online weekend takes](#online): the lobby. |
| `days` | list | [The calendar](#days), day by day. |

## Ids and values

- **Ids** (`calendar`, `stage`, `servicePark`) are the game's own: 3 to 64
  characters, a letter first, then letters, digits and `_`, or the file does
  not read. To be written, an id must also be one the catalog knows, in ASCII
  letters and digits only. Case does not matter.
- A `stage` may also be named by another name the catalog knows it by (an
  alias): it is read, and kept, under its id, the only name a save holds.
- **An option's value** is the game's own name for it, as in the tables below
  (`"Realistic"`, `"WT_LIGHT_RAIN"`; case does not matter), or the number the
  game stores. Either way it must be one of the values listed for that option.
- **Numbers** with a decimal point are written in their shortest exact form
  (`0.8`, not `0.800000011920929`).

## `rules`

| Field | Type | Menu | Values |
|---|---|---|---|
| `hardcore` | true / false | Hardcore Mode | On, the game forces car damage, graphical damage and the realistic penalty: the app writes them so, whatever this file says. |
| `damage` | true / false | Car Damage | |
| `graphicalDamage` | true / false | Graphical Damage | |
| `collisions` | option | Damage intensity | [Intensity](#intensity) |
| `wear` | option | Wear intensity | [Intensity](#intensity) |
| `mechanicalFailures` | option | Mechanical Failures Probability | [Intensity](#intensity) |
| `respawn` | option | Manual Respawn | `Off` (0), `Full` (1, the menu's "On"), `Realistic` (2) |
| `penalty` | option | Penalty | `Off` (0), `Light` (1), `Realistic` (2) |

### Intensity

`Off` (0), `Light` (1), `Severe` (2), `Realistic` (3).

## `offline`

| Field | Type | Menu | Values |
|---|---|---|---|
| `opponents` | whole number | Number Of Opponents | 1 to 50 |
| `skill` | number | Opponents Skill | 0.5 to 1.2, the menu's 50 to 120 |
| `consistency` | option | Opponents Consistency | `Default` (0, the menu's "Realistic"), `VeryLow` (1), `Low` (2), `High` (3) |
| `spread` | option | Opponents Skill Spread | `Default` (0, "Realistic"), `Tight` (1, "Competitive") |
| `raceCraft` | number | Opponents Racecraft | 0 to 1. The game's menu shows it locked, at 0.1. |
| `opponentCars` | option | Opponents Vehicles | `Automatic` (0), `SameClass` (1), `Identical` (2, "Same Car"), `Custom` (3) |
| `runningOrder` | option | Running Order | `Random` (0), `Custom` (1) |
| `startPosition` | whole number | Start Position | With a `Custom` running order, 1 (first on the road) to `opponents` + 1. |

## `online`

| Field | Type | Menu | Values |
|---|---|---|---|
| `maxPlayers` | whole number | Max Players | 2 to 16 |
| `cars` | option | Cars Available | `Any` (0, "Any Car"), `SameClass` (1), `SameCar` (2) |

## `days`

A list of 1 to 4 days, in order, each an object with one field, `stages`: the
list of that day's stages, in running order. A day takes any number of stages:
the game's menu stops at 4, but the game itself sets no limit.

| Field | Type | Meaning |
|---|---|---|
| `stage` | id | The stage, as the catalog's `stages` list names it: location, route, length and direction, e.g. `"swedens1vargasencut1reverse"`. Every stage must be in the location of `calendar`. |
| `servicePark` | id, optional | The service park before the stage: `ServiceParkShort` (30 minutes), `ServiceParkDefault` (60), `ServiceParkLong` (90). Left out, there is none. Each day starts with one. |
| `start` | text | The time of day the stage starts, `"08:30"` or `"08:30:15"`, before midnight. The game does not check the times: a stage may start before the one ahead of it. |
| `weather` | object | [The stage's weather](#weather). |

### `weather`

| Field | Type | Menu | Values |
|---|---|---|---|
| `preset` | option | Starting Weather | [Weather](#weather-types) |
| `randomPreset` | true / false | Starting Weather: Random | The game draws the starting weather itself. |
| `dynamic` | true / false | Dynamic Weather | The weather moves towards the forecast during the stage. |
| `forecast` | option | Weather Forecast | [Weather](#weather-types) |
| `randomForecast` | true / false | Weather Forecast: Random | The game draws the forecast itself. |
| `forecastProbability` | option | Weather Forecast Probability | `Low` (0), `Medium` (1, "Realistic"), `High` (2), `Maximum` (3, "Very High") |
| `persistency` | option | Weather Persistence | `Zero` (0, "Off"), `Decreased` (1), `Standard` (2, "Realistic"), `Increased` (3) |
| `timeSpeed` | option | Time Acceleration | `WT_SPEEDFIX` (0, fixed), `WT_SPEEDREALISTIC` (1, 1x), `WT_SPEEDACCELERATED` (2, 2x), `WT_SPEEDFAST` (3, 10x), `WT_SPEEDVERYFAST` (4, 25x), `WT_SPEEDUNREALISTIC` (5, 60x) |
| `grip` | option | Starting Grip Level | `Dirty` (0), `Slow` (1), `Green` (2), `Fast` (3), `Optimal` (4) |
| `wetness` | number | Starting Road Wetness | 0 (dry) to 1 (100 %) |
| `snow` | number | Starting Snow Level | 0 to 1 (100 %) |

### Weather types

| Value | Menu | Number |
|---|---|---|
| `WT_CLEAR` | Clear | 0 |
| `WT_LIGHT_CLOUDS` | Light Clouds | 1 |
| `WT_HEAVY_CLOUDS` | Clouds | 2 |
| `WT_LIGHT_FOG` | Light Fog | 3 |
| `WT_HEAVY_FOG` | Fog | 4 |
| `WT_LIGHT_RAIN` | Light Rain | 5 |
| `WT_HEAVY_RAIN` | Rain | 6 |
| `WT_STORM` | Storm | 7 |
| `WT_LIGHT_SNOW` | Light Snow | 8 |
| `WT_HEAVY_SNOW` | Snow | 9 |
| `WT_BLIZZARD` | Snow Blizzard | 10 |

## Calendars

The game's 15 calendars, by location: `AlsaceWeekendShort`, `AlsaceWeekendMedium`,
`AlsaceWeekendLong`, `WalesWeekendShort`, `WalesWeekendMedium`, `WalesWeekendLong`,
`MontecarloWeekendShort`, `MontecarloWeekendMedium`, `MontecarloWeekendLong`,
`GreeceWeekendShort`, `GreeceWeekendMedium`, `GreeceWeekendLong`,
`SwedenWeekendShort`, `SwedenWeekendMedium`, `SwedenWeekendLong` (1, 2 and 3 days).
Their stages, service parks and start times are in the catalog's `rallyCalendars`.

## What a file does not hold

| Not in the file | When the rally is written into the save |
|---|---|
| The car | Written on its own, with the Car field of the Rally tab. |
| The tyre and fuel options, the opponents' custom car slots, the calendar's own name and instance id | No menu shows them: they stay the save's. |
| What the menu's reset puts each stage's weather back to | Clear weather at the stage's start time, as the game's calendars set it. |
| The weather of the stage to be driven next | The first stage's. |
| The seeds and random draws of the weather and the running order | The game draws them again at each start: the app draws new ones at each write. |

Each weekend takes what is its own: the offline one `rules`, `offline` and
`days`; the online one `rules`, `online` and `days`. Single Stage takes `rules`,
`offline` (online: `online`) and the first stage, with its weather; Free
Practice `rules` and the first stage, with its weather.

## Versions

| Version | Change |
|---|---|
| 1 | The first format. |

A file of a newer version than the app knows is refused rather than half read.
