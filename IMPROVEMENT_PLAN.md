# HHGame Improvement Plan

This document is a living checklist for improving HHGame across multiple sessions.
Each section is self-contained so any session can pick up where the last one left off.
Status legend: `[ ]` pending · `[~]` in progress · `[x]` done

---

## Phase 1 — Bug Fixes (Code Only, No Editor Needed)

These can be fully implemented by editing C# scripts. Do these first — some are active defects.

### 1.1 Cache `CharacterController` in `SceneDirector`
**File:** `Assets/Scripts/SceneDirector.cs`
**Problem:** `playerScript.GetComponent<CharacterController>()` is called every frame inside `GetDistancePlayerSkinToSphere()` (line 509) and again inside `PlayAction()` (line 92). GetComponent is slow and should never run in Update.
**Fix:**
- Add `private CharacterController playerCC;` field.
- Assign in `Start()`: `playerCC = playerScript.GetComponent<CharacterController>();`
- Replace all `playerScript.GetComponent<CharacterController>()` calls with `playerCC`.
- [x] Done

### 1.2 Delete dead method `GetSmartDistance`
**File:** `Assets/Scripts/SceneDirector.cs`
**Problem:** `GetSmartDistance()` (line 306) is never called. `GetDistancePlayerSkinToSphere()` is the one used. The dead method causes confusion.
**Fix:** Delete `GetSmartDistance()` entirely (lines 306–346).
- [x] Done

### 1.3 Fix mouse look `Time.deltaTime` multiplication
**File:** `Assets/Scripts/FirstPersonController.cs`
**Problem:** Lines 61–62 multiply raw mouse delta by `Time.deltaTime`. Raw mouse delta from the New Input System is already per-frame (pixels moved this frame), not per-second. Multiplying by deltaTime makes look feel sluggish at high FPS and inconsistent.
**Fix:**
- Remove `* Time.deltaTime` from `lookX` and `lookY` calculations.
- Reduce `mouseSensitivity` default value to `0.15f` (was `10.0f`) to compensate.
- [x] Done

### 1.4 Fix `SetExpression` killing lip sync
**File:** `Assets/Scripts/CharacterControllerLina.cs`
**Problem:** `SetExpression()` (line 164) loops ALL blend shapes and zeros them before setting the expression. If Lina is currently talking, this instantly snaps her mouth closed mid-animation.
**Fix:**
- Add `private int activeExpressionIndex = -1;` field.
- In `SetExpression()`: only reset `activeExpressionIndex` (the previously set one), not all shapes.
- Store the new index in `activeExpressionIndex` after setting it.
- [x] Done

### 1.5 Cache blend shape indices in `CharacterControllerLina`
**File:** `Assets/Scripts/CharacterControllerLina.cs`
**Problem:** `ResetMouth()` calls `faceRenderer.sharedMesh.GetBlendShapeIndex()` in a loop every time it runs (line 155–159). Blend shape name lookups are a linear string search — expensive when called frequently at end of every talking sequence.
**Fix:**
- Add `private int[] cachedVowelIndices;` field.
- In `Start()`, populate it: `cachedVowelIndices[i] = mesh.GetBlendShapeIndex(vowels[i])`.
- Replace all `GetBlendShapeIndex` calls in `ResetMouth()` and `AnimateMouthProcess()` with `cachedVowelIndices[i]`.
- [x] Done

### 1.6 Fix `UIManager` singleton destroyed on scene load
**File:** `Assets/Scripts/UIManager.cs`
**Problem:** `Instance = this` is set in `Awake()` with no `DontDestroyOnLoad`. When `SceneManager.LoadScene()` fires, `UIManager.Instance` becomes null and the fade panel in the new scene throws NullReferenceExceptions.
**Fix:**
- Add singleton guard in `Awake()`:
  ```csharp
  if (Instance != null && Instance != this) { Destroy(gameObject); return; }
  Instance = this;
  DontDestroyOnLoad(gameObject);
  ```
- Each scene must NOT have its own UIManager GameObject — only Scene1 has it, and it persists.
- **NOTE FOR EDITOR:** Remove the UIManager GameObject from Scene2, Scene3, Scene4 after this change.
- [x] Done (code) · [ ] Done (Editor: remove from scenes 2–4)

### 1.7 Replace hardcoded `"Lina"` string check in `UIManager`
**File:** `Assets/Scripts/UIManager.cs` · `Assets/Scripts/SceneDirector.cs`
**Problem:** `ShowDialog()` checks `if (characterName == "Lina")` (line 48). If the actor name ever changes, the color logic silently breaks. Also, passing an enum is cleaner.
**Fix:**
- Change `ShowDialog(string characterName, ...)` to `ShowDialog(Actor actor, string displayName, ...)`
- Check `if (actor == Actor.Lina)` instead of string comparison.
- Update the call site in `SceneDirector.cs` (line 124–125) to pass `action.actor` and the display name separately.
- [x] Done

---

## Phase 2 — Performance

### 2.1 Throttle `missionRing.ShowZone()` in Update
**File:** `Assets/Scripts/SceneDirector.cs`
**Problem:** When a Distance trigger is active, `ShowZone()` is called every frame setting position and scale even though the target isn't moving.
**Fix:** Cache the last-set radius and position; only call `ShowZone()` when they change.
- [x] Done

### 2.2 Skip `SetExpression` blend shape reset when unnecessary
**File:** `Assets/Scripts/CharacterControllerLina.cs`
**Problem:** Loops all 50+ VRM blend shapes to zero them on every expression change.
**Fix:** After fix 1.4, only one index needs to be reset. This is resolved as part of Phase 1.4.
- [x] Done (resolved by 1.4)

---

## Phase 3 — UI Improvements (Code Only)

### 3.1 Typewriter effect for dialog text
**File:** `Assets/Scripts/UIManager.cs`
**Problem:** All dialog appears instantly. Character-by-character reveal is standard in visual novels.
**Fix:**
- Add `private Coroutine typewriterRoutine;`
- In `ShowDialog()`, instead of `dialogContentText.text = text`, start a coroutine:
  ```csharp
  IEnumerator TypewriterProcess(string text, float delay = 0.03f)
  {
      dialogContentText.text = "";
      foreach (char c in text)
      {
          dialogContentText.text += c;
          yield return new WaitForSeconds(delay);
      }
  }
  ```
- Stop any running typewriter before starting a new one.
- Clicking (the Click trigger in SceneDirector) should first complete the typewriter instantly if still running, then advance on second click.
- [x] Done

### 3.2 "Click to continue" indicator on dialog panel
**File:** `Assets/Scripts/UIManager.cs` + **Editor:** add a UI element to the dialog panel
**Problem:** No visual cue that the player must click to advance.
**Fix:**
- Add `public GameObject continueIndicator;` to UIManager (a small arrow/icon).
- Show it when typewriter finishes, hide it when dialog is hidden or a new line starts.
- (Editor task: create the UI element and wire it up)
- [x] Done (code) · [ ] Done (Editor: add UI element and wire to UIManager.continueIndicator)

### 3.3 Fade dialog and mission panels in/out
**File:** `Assets/Scripts/UIManager.cs`
**Problem:** `SetActive(true/false)` is instant and jarring. Should match the scene fade style.
**Fix:**
- Add `CanvasGroup` components to `dialogPanel` and `missionPanel`.
- Replace `SetActive` calls with alpha tweens (reuse the existing `FadeProcess` coroutine pattern).
- Duration: 0.15–0.2s feels snappy enough to not slow dialog pacing.
- [x] Done (CanvasGroups added automatically at runtime via AddComponent)

### 3.4 Pause / Settings menu
**File:** New script `Assets/Scripts/PauseMenu.cs`
**Problem:** No way to pause, adjust sensitivity, or quit.
**New script responsibilities:**
- Toggle pause on `Escape` key.
- `Time.timeScale = 0` when paused, `1` when resumed.
- Expose `mouseSensitivity` slider that writes to `FirstPersonController.mouseSensitivity`.
- Quit button (`Application.Quit()`).
- Unlock/re-lock cursor on open/close.
**Editor task:** Build the pause menu UI canvas and wire it up.
- [x] Done (code) · [ ] Done (Editor: create Canvas > Panel, add Slider + Resume/Quit buttons, attach PauseMenu.cs)

---

## Phase 4 — New Systems (Code Only)

### 4.1 Audio Manager
**File:** New script `Assets/Scripts/AudioManager.cs`
**Problem:** No audio system exists. Music, ambient, UI sounds, and footsteps all need a central manager.
**Design:**
- Singleton pattern (same as UIManager).
- Three `AudioSource` channels: `musicSource`, `ambientSource`, `sfxSource`.
- Public methods: `PlayMusic(AudioClip)`, `PlayAmbient(AudioClip)`, `PlaySFX(AudioClip)`.
- Music and ambient support crossfade (coroutine).
- Volume control from PauseMenu.
**GameAction integration:** Add `audioClip` and `audioAction` (Play/Stop/Crossfade) fields to `GameAction.cs` so the SceneDirector can trigger audio changes as part of the sequence.
- [ ] Done (AudioManager script)
- [ ] Done (GameAction.cs audio fields added)
- [ ] Done (SceneDirector handles audio actions)
- [ ] Done (Editor: wire up AudioManager in Scene1)

### 4.2 Save / Load system (scene progress)
**File:** New script `Assets/Scripts/SaveManager.cs`
**Problem:** No progress is saved between sessions.
**Design (simple, no binary serialization needed yet):**
- Use `PlayerPrefs` to store `lastScene` (string) and `actionIndex` (int).
- `SaveManager.Save(string sceneName, int actionIndex)`
- `SaveManager.Load()` → returns saved scene + index, or defaults.
- `SceneDirector.Start()` checks `SaveManager.Load()` and starts from saved index if available.
- Call `Save()` at the start of each new `PlayAction()`.
- [ ] Done

### 4.3 Player object examination (`[E] to Examine`)
**File:** New script `Assets/Scripts/InteractionSystem.cs`
**Problem:** Players can't interact with the world — only Lina can pick things up.
**Design:**
- Raycast from camera forward each frame (only when `canMove` is true).
- If ray hits an object tagged `"Interactable"`, show a UI prompt (`[E] Examine`).
- On `E` press, show a description (stored on an `Interactable` component on the object).
- Ties into `UIManager` — reuse the dialog panel with `Actor.Player` style.
**New component:** `Interactable.cs` — just holds a `string description` and optional `UnityEvent onExamine`.
- [ ] Done

---

## Phase 5 — Graphics (Requires Unity Editor — Code Not Needed)

All tasks in this phase are done entirely inside the Unity Editor.

### 5.1 Post-Processing stack setup (per scene)
- In each scene, add an empty GameObject named `PostProcessing`.
- Add a `Volume` component → set to Global → create a new `VolumeProfile`.
- Recommended effects to add and configure:
  - **Vignette** — Intensity 0.3, soft
  - **Color Adjustments** — slight warm tint (Post Exposure +0.1, Saturation +10)
  - **Bloom** — Threshold 0.9, Intensity 0.3 (subtle, not blown out)
  - **Depth of Field (Bokeh)** — subtle, focus on Lina when in dialog
  - **Film Grain** — Intensity 0.1 for mood
- Make sure URP Renderer has **Post Processing enabled** (check the URP Renderer asset).
- [ ] Done (Scene 1) · [ ] Done (Scene 2) · [ ] Done (Scene 3) · [ ] Done (Scene 4)

### 5.2 SSAO (Ambient Occlusion)
- Open the **URP Renderer asset** (in `Assets/Settings/`).
- Add Renderer Feature → **Screen Space Ambient Occlusion**.
- Settings: Intensity 0.7, Radius 0.05, Falloff Distance 100.
- [ ] Done

### 5.3 Compress the large reflection probe
- Select `Assets/MinimalistBedroom/Scenes/TheMinmalist_Mian/ReflectionProbe-0.exr`.
- In the Import Settings, set **Format** to `BC6H` (HDR compression).
- Set **Max Size** to 1024 (down from likely 2048).
- This reduces the 53MB file to ~6–8MB with minimal visual difference.
- [ ] Done

### 5.4 Tune shadow settings for indoor scale
- Open the **URP Asset** (in `Assets/Settings/`).
- Set **Max Shadow Distance** to `15` (default is likely 50+, wasteful indoors).
- Set **Cascade Count** to `2`.
- On Directional Light: set **Shadow Strength** to 0.85 for softer indoor shadows.
- [ ] Done (Scene 1) · [ ] Done (other scenes)

### 5.5 Lina material / lilToon tuning
- lilToon shader is installed. Review Lina's face and body materials.
- Enable **Rim Lighting** (subtle, adds depth to the character).
- Tune **Outline Width** to ~0.05–0.08 for a clean anime look at room distances.
- [ ] Done

---

## Phase 6 — Cinemachine Cinematic Camera (Editor + Minor Code)

### 6.1 Install Cinemachine
- Unity Package Manager → search `Cinemachine` → Install `com.unity.cinemachine`.
- [ ] Done

### 6.2 Add `CinematicCamera` action type
**File:** `Assets/Scripts/GameAction.cs` · `Assets/Scripts/SceneDirector.cs`
**Design:**
- Add `CinematicShot` to `ActionType` enum.
- Add `cinemachineVirtualCamera` (Transform reference) field to `GameAction`.
- In `SceneDirector`, handle `CinematicShot`: activate the referenced Virtual Camera, wait for `waitDuration`, then re-activate the player camera and call `NextAction()`.
- [ ] Done (code) · [ ] Done (Editor: set up virtual cameras in scenes)

---

## Phase 7 — Gamepad / Controller Support

### 7.1 Add gamepad bindings to Input Actions asset
- Open `Assets/Settings/InputSystem_Actions.inputactions` in Unity.
- Add Gamepad bindings to each action (Left Stick → Move, Right Stick → Look, South Button → Jump, East Button → Interact, Start → Pause).
- [ ] Done (Editor only)

### 7.2 Update `FirstPersonController` to use Input Actions properly
**File:** `Assets/Scripts/FirstPersonController.cs`
**Problem:** Currently reads keyboard directly (`Keyboard.current.wKey`). The Input Action Asset supports both keyboard and gamepad, but the controller bypasses it with manual key reads.
**Fix:** Reference the `InputActionAsset` and read from named actions (`"Move"`, `"Look"`, `"Jump"`) instead of direct key reads. This gives gamepad support for free.
- [ ] Done

---

## Packages to Install (Summary)

| Package | Source | Phase | Status |
|---|---|---|---|
| **Cinemachine** | Unity Package Manager | Phase 6 | [ ] |
| **DOTween Free** | [dotween.demigiant.com](https://dotween.demigiant.com) | Phase 3 (optional, cleaner tweens) | [ ] |

---

## Session Handoff Notes

> Update this section at the end of each session.

**Last session:** Phase 1 bug fixes (2026-03-12)
**Completed:** All of Phase 1 (1.1–1.7) — code only
**Next session should start with:** Phase 2 performance improvements
**Pending Editor tasks after Phase 1:** Remove UIManager GameObject from Scene2, Scene3, Scene4 (required by fix 1.6)
