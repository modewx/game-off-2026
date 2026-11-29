# Rewind

Hold **T** (gamepad **LB**) to go back in time. The clock, the NPCs, the player and the rule system go back with you, and when you let go, play goes on from that moment. Whatever happened after it never happened.

## Controls and settings

| | |
|---|---|
| Rewind | hold `T` / `LB` (`Rewind` action in `Assets/Input/InputActions.inputactions`) |
| Speed | `Rewind.speed`, seconds of history per second held (default 3) |
| Sampling | `Rewind.sampleSeconds`, how often values are recorded (default 0.1) |

`NpcWorld` adds the `Rewind` component to Main Character when a scene has none. Add it yourself to tune the speed and sampling.

You can only start a rewind while time is running. It can't start during a conversation or with the song menu open. It stops at the start of the cycle.

## How it works

**Values are recorded, never inputs.** NavMesh and the CharacterController aren't deterministic, so replaying inputs would drift. Snapshots don't.

- `Rewind` (`Assets/Scripts/Rewind/Rewind.cs`) runs first each frame (`[DefaultExecutionOrder(-100)]`).
  - **While playing:** every `sampleSeconds` it records everything at `Rewind.Now`, the history clock. It's unscaled, and it doesn't run while you scrub or while the song menu is open.
  - **While held:** time is `TimeState.Rewinding`, `Now` goes back, and `Restore(Now)` puts every value back. Nothing ticks; it only shows.
  - **On release:** `Cut(Now)` deletes the history after now, and `Rewind.Epoch++` tells systems to work themselves out again from the restored values.
- **History types** (`Assets/Scripts/Rewind/Track.cs`):
  - `Track<T>` is one value over time, stored only when it changes.
  - `Motion` is a position over time. A still stretch keeps only its first and last sample, so blending never makes a standing character slide.
  - `IRewindable` is for objects that keep their own track: waits and triggers.
- **Systems react by checking `Epoch` each frame, not through callbacks.** For example, Execute Schedule sees a new epoch, picks its entry again and walks the rest of the way from where it was put back.
- **Most systems already stop when time isn't `Running`,** so `Rewinding` pauses them without extra code. `NpcWorld.LateUpdate`, Execute Schedule and `PlayerFall` check for it explicitly.

## What rewinds

| What | Where it's recorded | Notes |
|---|---|---|
| World clock (hour) | `Rewind.m_Clock` | `AdvancingClock.Seconds` |
| Each NPC's state | `Rewind.m_States`, by role | `InternalStateData` is copy-on-write, so a struct copy is a snapshot |
| Positions (NPCs, player) | `CharacterTime.motion` | on release the agent is warped and the CharacterController resynced |
| Where an NPC set off and arrived | `InternalStateData.startedOn` / `arrivedOn` | a restored NPC halfway along its route isn't sent back to its start |
| Waits (Set nodes under a Conversation Interaction) | `InteractionWait` (`WaitState`) | finished waits are kept so a rewind can make them pending again |
| On Player triggers | `PlayerTrigger`, `TriggeredConversation` | a trigger can fire again; a queued conversation is un-queued |
| Heard conversations | `Rewind.m_Heard` (a count) | only ever added to, so going back trims the list |
| Player state | `Rewind.m_Player` (`PlayerState`) | seen bubbles, coherence, the last fall (`landedAt`) |

## What never rewinds (on purpose)

| What | Why |
|---|---|
| Journal and songs (`PlayerProgress`) | taking a bubble is knowledge the player keeps. Only a hard reset clears it |
| Devil memory (`ConversationRunner.heard`) | the Devil remembers what it told you, as it does across reset cycles |

## Reset cycles

- **A reset cycle** puts everyone back to how they started the scene (`NpcWorld.m_InitialConditions`) and clears the rewind history.
- **A hard reset** is Reset Cycle with Keeps Devil Progress and Keeps Journal Progress both off. It also resets the Devil (and the other `KeepAcrossCycles` roles), clears Devil memory, and empties the journal and songs.
- **`m_InitialConditions` stays,** even though the history could replace it for most NPCs. The history only goes back to the current cycle's start, while a hard reset needs the Devil as it was when the scene started.

## Adding something that should rewind

1. **Put its runtime values in a struct** that implements `IEquatable<T>`, and never edit its lists in place: make a new list on change, like `InternalStateData.Heard` does.
2. **Store when something ends or started on a clock that rewinds, never the time elapsed.** `PlayerState.landedAt` uses `Rewind.Now`, and the stun is worked out from it each frame. A rewound timestamp restores the timer exactly, and pausing the clock pauses the timer.
3. **Record it:**
   - A single value goes in a `Track<T>` added to `Rewind.Record`, `Restore` and `Cut`.
   - A plain object can own its track and implement `IRewindable`; then add it to `NpcWorld.Rewindables`.
4. **Don't act while `CharacterTime.World == TimeState.Rewinding`.** Things that react to a change (grounded to airborne, stunned to free) see fake changes while values jump around. Check once after release instead.
5. **Check `Rewind.Epoch`** if the system keeps a step or a cached decision that has to be worked out again after a rewind.

## Phases

| Phase | What | Status |
|---|---|---|
| 1 | Clock, NPC states, positions, Execute Schedule resuming | done, tested |
| 2 | Waits, triggers, heard count, PlayerState (coherence, fall) | done, fall fix to retest |
| 3 | Idle chatter (Say Autos): `ChatterState` per NPC; first version: `Forget()` on a new epoch | planned |
| 4 | Conversations as data: a `TalkState` tick plus a bubble view, so you can rewind during a conversation | planned |

### Planned: bubbles untype on rewind (phases 3 and 4)

The bubble shows the letters itself instead of the typewriter typing them:
- **Visible letters come from the line's age,** for example `Reveal(age)` on `SpeechBubble`. Text Animator's `SetVisibilityChar(i, visible, canPlayEffects: true)` plays the appearance effect when a letter shows and the disappearance effect when it hides.
- **Forward and rewind are the same code:** the age only goes up or down. Rewinding into a closed bubble brings it back fully typed, takes the letters away, and removes it once the age goes below 0.
- **The bubble never changes size,** because `FitTo` already sizes it for the full text.
- **Ages:**
  - Chatter: `AdvancingClock.Seconds - since` (phase 3).
  - Conversations: `Rewind.Now - shownAt` (phase 4).
- **Speed:** a steady rate from `typewriter.GetApproximateShowDuration()`. The typewriter's pauses on punctuation are lost.
- **Letter count:** use `CharactersCount`, not the string's length, so tags don't count.
- **Sounds:** none of the typewriter's events are hooked up in the prefab today. If typing sounds are added, play them only while letters are being added and time isn't rewinding.
- **Disappearances:** set them to mirror the appearances so it reads as typing in reverse.

## Testing

1. **Positions and clock:** walk around for 20–30 s, then hold `T`. Everyone slides back and the hour goes back. Release: the console logs `[Rules] rewound to Xs, hour H`, and NPCs walk on from where they are.
2. **Across an hour (30 s):** NPCs go back to the earlier rule and its destination.
3. **Set nodes:** hear a conversation whose Set nodes change a storyline, then rewind to before it. The storyline goes back, and hearing it again applies the Set again.
4. **One Shot:** it's offered again after rewinding to before it.
5. **On Player:** fire one, leave its range, rewind to before it fired, then come back. It fires again.
6. **Coherence:** sing a wrong song, then rewind to before that conversation. The ring in the P menu is full again.
7. **Fall:** fall, wait out the stun, do something else, then rewind to before the fall. On release there's no stun, and you don't keep walking.

## Footnotes (future work)

1. **Releasing inside a stun.** Releasing `T` within `stunSeconds` of a landing puts you back mid-stun: no moving for the rest of it. But the squash and dizzy visuals (`CharacterEffects`) run on their own timers and don't rewind, so no effect shows. Later: replay the dizzy effect for the seconds left, or cancel the stun on release.
2. **`Motion.At` blending** (TODO in `Track.cs`). Positions jump between 0.1 s samples. At speed 3 that's about 30 steps a second, so it looks smooth; slower rewinds will need blending.
3. **Fire effect timers** (`EffectApplier`): a coroutine counting `Time.deltaTime`, not rewound. A Player Effect Time check can disagree with the restored world.
4. **Idle chatter** isn't rewound until phase 3. After release a Say Auto goes on from the line it was on, unless the restored state changes which Say Autos apply.
5. **FMOD one-shot sounds** never rewind. Don't play sounds while `Rewinding`.
6. **Day over:** `AdvancingClock` stops counting at the end of the day, so a Say Auto's Wait Timeout stops too.
7. **`TrySelect` while scrubbing:** a few callers can still pick an entry while you scrub. Restore overwrites the result every frame, so it's harmless, but the `[Rules]` log can show extra lines.
