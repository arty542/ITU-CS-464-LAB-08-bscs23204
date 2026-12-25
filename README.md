# Apex: Toy Grand Prix 2026, Lab 08

CS 464 Lab 08, roll number bscs23204. This lab turns the Lab 07 menus into a complete playable game: a real loading screen, sound for every action, music that follows the race, four saved volume sliders, and a race that announces what happens with C# events.

**Demo video (2 minutes, with sound):** [Documentation/apex-lab08-demo.mp4](Documentation/apex-lab08-demo.mp4)

## Contents

1. [Setup and run](#setup-and-run)
2. [Loading flow](#loading-flow)
3. [Audio Mixer](#audio-mixer)
4. [Sounds](#sounds)
5. [Music](#music)
6. [C# events](#c-events)
7. [How it was built](#how-it-was-built)
8. [Credits](#credits)

## Setup and run

- **Unity version:** 6000.3.24f1, Universal Render Pipeline.

1. Clone or download this repository.
2. In Unity Hub choose **Add project from disk**, select the folder and open it with Unity 6000.3.24f1. The first import takes a few minutes.
3. Open `Assets/Scenes/GrandPrix.unity`.
4. Set the Game view to a landscape size such as 1920 x 1080, then press **Play**.

| Action | Touch or mouse | Keyboard |
| --- | --- | --- |
| Press buttons | Tap | |
| Steer | Hold the two arrow buttons | Left and right arrows, or A and D |
| Back or Pause | On-screen button | Escape (Back on Android) |

The car accelerates by itself. A sprint race is two laps. A Grand Prix is three laps with one pit stop.

## Loading flow

![Loading screen at 45 percent](Documentation/loading.jpg)

The menus and the race are two scenes. `GrandPrix.unity` stays loaded the whole time. `Race.unity` is added on top of it when you start a drive and removed when you leave.

1. **Start:** a button calls `ScreenManager.StartRace`, which opens the loading screen.
2. **0 to 40%:** `LoadingScreen` calls `SceneManager.LoadSceneAsync("Race", LoadSceneMode.Additive)` with `allowSceneActivation = false` and shows `AsyncOperation.progress`.
3. **40 to 100%:** the circuit is built a few objects per frame. Each step reports how much is done.
4. **Enter:** the race opens only when the bar has reached 100%. Back does nothing until then.

The bar never runs ahead of the real progress. It also has a top speed, so it can still be read when loading is very quick.

## Audio Mixer

![Audio Mixer with Master, Music, SFX and UI](Documentation/audio-mixer.png)

One mixer, `Assets/GrandPrix/Audio/GameMixer.mixer`, with Music, SFX and UI running into Master. Every AudioSource is routed to one of them.

| Group | What plays through it | Exposed parameter |
| --- | --- | --- |
| Master | Everything | `MasterVolume` |
| Music | Menu, race and results music | `MusicVolume` |
| SFX | Engine, countdown, places, off track, pit stop | `SfxVolume` |
| UI | Buttons, screens, pause, success and error | `UiVolume` |

### Volume mapping

![The four volume sliders in Settings](Documentation/volume-sliders.jpg)

A slider goes from 0 to 1, but we hear loudness in decibels, so the value is converted with a logarithm:

```csharp
public static float ToDecibels(float value) => value <= SmallestValue ? SilentDecibels : Mathf.Log10(value) * 20;
```

| Slider | 100% | 50% | 10% | 0% |
| --- | --- | --- | --- | --- |
| Mixer | 0 dB | -6 dB | -20 dB | -80 dB (mute) |

The logarithm of 0 does not exist, so the bottom of the slider is a fixed mute. The values are saved with `PlayerPrefs` and sent to the mixer again in `Start` when the game opens. Letting go of a slider plays a sample, so you can hear the new level.

### While the race is paused

- `Time.timeScale` is 0, so the race stops. Menus use unscaled time and keep moving.
- `AudioListener.pause` freezes every race sound in the middle.
- Music and menu sounds set `ignoreListenerPause`, so they keep playing.
- The mixer changes to the **Paused** snapshot, which has a low-pass filter on Music. The music sounds as if it comes from the next room.

## Sounds

There is no AudioSource on any button. `OneShotPlayer` takes turns between a few shared sources and uses `PlayOneShot`, so sounds can overlap. Sounds that repeat get a small random change in pitch and volume.

| Moment | Sound | Group |
| --- | --- | --- |
| Tap a button | press | UI |
| Choose a team, tyre, round or tab | select | UI |
| Back | back | UI |
| A screen or Settings opens or closes | open, close | UI |
| Pause and resume | pause, resume | UI |
| Great pit stop, or through in qualifying | success | UI |
| Locked button, slow pit stop, knocked out | error | UI |
| Countdown and start | countdown, go | SFX |
| New lap | new lap | SFX |
| Gain or lose a place | place gained, place lost | SFX |
| Leave the track | off track | SFX |
| Pit stop | pit stop | SFX |
| Driving | engine loop, pitch follows speed | SFX |

## Music

`MusicPlayer` has two of everything, because in a crossfade the old track is still fading out while the new one fades in. The fade is equal power (cosine down, sine up), so the loudness does not dip in the middle. All tracks were set to the same loudness.

| Game state | Music | Change |
| --- | --- | --- |
| Menus and loading | Funked Up | Crossfade, 1.2 s |
| On the grid | Silence, so the countdown is clear | Fade out, 0.8 s |
| "Go!" | Pure Raceway | Crossfade, 0.6 s |
| Final lap | Final Lap jingle, then the faster Pure Raceway climax | Jingle starts at once, old track fades in 0.35 s |
| Results | Jingle and loop for a podium, points or no points | Same as the final lap |

## C# events

![Leaving the track: message, sand and a red tint](Documentation/off-track.jpg)

`RaceSession` is the core of the game: it moves the car and keeps the running order. It announces what happened and does not know who is listening. Leaving the track, for example, is one event with six independent listeners.

| `RaceSession` event | Listeners |
| --- | --- |
| `LinedUp` | `RaceMusic`, `CameraShake`, `OffTrackDust` |
| `CountdownTicked` | `DriveScreen`, `RaceSounds` |
| `Started` | `DriveScreen`, `RaceSounds`, `RaceMusic` |
| `LapStarted` | `DriveScreen`, `RaceSounds`, `RaceMusic` |
| `PlaceChanged` | `DriveScreen`, `RaceSounds`, `ScreenFlash` |
| `WentOffTrack` | `DriveScreen`, `RaceSounds`, `CameraShake`, `ScreenFlash`, `OffTrackDust`, `RaceHaptics` |
| `CameBackOnTrack` | `OffTrackDust` |
| `PitWindowOpened`, `PitCalled` | `DriveScreen` |
| `Finished` | `DriveScreen`, `RaceMusic`, `OffTrackDust` |

The menus work the same way:

| Publisher | Events | Listeners |
| --- | --- | --- |
| `ScreenManager` | `ScreenChanged`, `PauseChanged`, `BackKeyPressed` | `UiSounds`, `MenuMusic`, `PauseAudio` |
| `ToyButton` | `Pressed`, `Refused` | `UiSounds` |
| `PitScreen` | `Stopped` | `UiSounds`, `PitSounds` |
| `QualifyingScreen` | `LapJudged` | `UiSounds` |
| `VolumeSlider` | `Released` | `UiSounds` |

### One event from start to finish

Declared and raised in [`RaceSession.cs`](Assets/GrandPrix/Scripts/Race/RaceSession.cs):

```csharp
public event Action WentOffTrack;

if (off && !OffTrack) { OffTrack = true; WentOffTrack?.Invoke(); }
```

Subscribed in `OnEnable` and unsubscribed in `OnDisable` in [`CameraShake.cs`](Assets/GrandPrix/Scripts/Feedback/CameraShake.cs):

```csharp
void OnEnable()
{
    race.WentOffTrack += Bump;
    race.LinedUp += Settle;
}

void OnDisable()
{
    race.WentOffTrack -= Bump;
    race.LinedUp -= Settle;
    Settle();
}
```

The pair matters here, because the race is switched off during a pit stop and removed when you leave. Without `-=`, old listeners would stay in memory and answer twice.

**Reduced motion** in Settings turns off the camera shake, the screen tint and the menu tweens.

## How it was built

- The menus, their design and the screens come from [Lab 07](https://github.com/arty542/ITU-CS-464-LAB-07-bscs23204). New in Lab 08: the loading screen, the separate race scene, the mixer, all audio, the events and the off-track effects.
- In the demo video a script presses the real buttons and steers. The game is closed and opened again near the end, to show that the volumes are saved.

| Folder | Contents |
| --- | --- |
| `Assets/GrandPrix/Audio` | Mixer, music, menu sounds and race sounds |
| `Assets/GrandPrix/Scripts/Audio` | Volume, music, menu sounds and pause behaviour |
| `Assets/GrandPrix/Scripts/Feedback` | Camera shake, screen flash, dust and vibration |
| `Assets/GrandPrix/Scripts/Race` | The race, its events, circuits, race sounds and race music |
| `Assets/GrandPrix/Scripts/Menus` | One script per screen, the loading screen and the screen manager |

## Credits

### Audio

| Used for | Source | Author | Licence |
| --- | --- | --- | --- |
| Menu music | [Funked Up](https://opengameart.org/content/funked-up) | Joth | CC0 |
| Race and final lap music | [Pure Raceway](https://opengameart.org/content/pure-raceway) | MintoDog | CC0 |
| Final lap jingle and results music | [Racing Game Finish & Jingle](https://opengameart.org/content/racing-game-finish-jingle) | MintoDog | CC0 |
| Menu sounds, place gained and place lost (marimba and log drum) | [VCSL](https://github.com/sgossner/VCSL) and [VSCO 2 CE](https://github.com/sgossner/VSCO-2-CE) | Versilian Studios | CC0 |
| Countdown, go, new lap, off track, pit stop and engine | Generated with a script for this project | | |

The music was only changed in volume, and Funked Up was trimmed by a fraction of a second so it loops cleanly. The menu sounds were made by trimming, tuning and layering single recorded notes.

### Everything else

- **Fonts:** Barlow and Barlow Condensed by Jeremy Tribby, [github.com/jpt/barlow](https://github.com/jpt/barlow), SIL Open Font License 1.1. Licence files are in `Assets/APEX/Fonts`.
- **Season data:** formula1.com, formulaonehistory.com, crash.net, Wikipedia (2025 winners) and PlanetF1 (2027 calendar).
- **Invented for this game:** team strengths, rival results, lap times and circuit shapes.

This is a student project. It is not linked to Formula 1 or its teams. Team names belong to their owners.
