# Storyboard narration and subtitles

The Level 1 scene is wired to `Assets/_Testing/Timelines/OpeningCutscene.playable`.
The original 13 voice clips and their timing are preserved on **Narration (SFX)**.
The bound Audio Source uses the existing SFX setting, including mute. Its dedicated
`Assets/_Game/Audio/StoryboardVoice.mixer` adds **+2 dB** without changing the recordings.
Music volume does not affect narration.

The storyboard plays once per app launch. Starting it counts as that launch's viewing,
including when the player skips it or returns to the menu partway through. Later
New Game starts bypass it, including after scene reloads. A fresh app launch (or
fresh Editor Play session) allows it again; no preference is saved to disk.
**Press L To skip** appears in the top-right corner throughout playback and hides
when the storyboard stops. `StoryboardSkip` controls this non-interactive hint.

## Author the subtitles

1. Edit `Assets/_Game/Dialogue/OpeningCutscene.yarn`. Replace the placeholder lines
   and add the remaining dialogue in playback order. Keep `title: OpeningCutscene`.
   Each spoken line should occupy one Yarn line; longer lines wrap in the UI.
   `Narrator: Your words here.` includes the speaker name. Plain text omits it.
2. In Level 1, select **Cutscene Timeline** under the storyboard hierarchy and open
   its Timeline. **Subtitle Cues** is already bound to its Signal Receiver.
3. Add a **Signal Emitter** to that track at each subtitle start. Set **Emit Signal**
   to `Assets/_Game/Dialogue/Signals/Advance Dialogue.signal`. The first starts the
   Yarn node and displays its first line. Each subsequent signal advances one line.
4. For a gap between lines, emit **Hide Subtitle** at the end of the spoken line.
   This hides the text without consuming another line. The next **Advance Dialogue**
   displays the next line.
5. Emit **Stop Dialogue** when the final subtitle should disappear. A final advance
   also clears the UI if there are no more lines. Cutscene completion, the L skip
   shortcut, and returning to the menu automatically stop and clear dialogue.

Enable **Emit Once** and leave **Retroactive** off on the emitters for normal
forward playback. No emitters are pre-placed; align them to the existing voice clips.
The same signal assets are reused for every line, with their reactions already set.
You can also call the presenter's public methods from UnityEvents or other triggers.

The runner does not auto-start, use keyboard advancement, pause the Timeline, or
play another copy of the voice audio. Subtitles are visible only after the first
signal in Play mode. Pausing/resuming retains the current line; stopping and
replaying resets to the first line. Scrubbing backwards during playback is not a
subtitle seek operation: start a fresh Play session to replay the dialogue sequence.
Use sequential Yarn dialogue here; interactive choices need a separate options UI.

## Scene wiring

**Cutscene Timeline** contains the Playable Director, SFX Audio Source,
Audio Volume Channel, Dialogue Runner, Timeline Dialogue Presenter, and Signal Receiver.
Its child **Storyboard Subtitles** is a screen-space canvas with a bottom subtitle
panel and TextMesh Pro label, plus the top-right **Storyboard Skip Prompt**.
Change their layout or font in the scene as needed.
Yarn Spinner is pinned to 3.3.2 in the package manifest and lock file.

## Verified

Play-mode checks covered SFX volume/mute and independence from Music; signal-driven
line holding and advancement; real Timeline Signal Emitters; hidden gaps; stop and
immediate replay; natural cutscene completion; and the L skip shortcut. The subtitle
UI was captured and visually inspected at 1920 x 1080. Scene-local references were
checked for missing and duplicate IDs, and original voice clip references, start
times, durations, and clip offsets were compared against the incoming branch.
