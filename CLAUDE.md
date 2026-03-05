# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project Overview

HHGame is a first-person narrative visual novel / interactive experience built in Unity 6 (URP 17.2.0). The player controls a first-person character in a 3D environment and interacts with an NPC named Lina through a sequence-driven story system.

## Unity Version & Rendering

- **Unity 6** with **Universal Render Pipeline (URP 17.2.0)**
- **New Input System** (com.unity.inputsystem 1.14.2) — do not use the legacy `Input` class
- **TextMesh Pro** for all UI text
- **VRM format** (via UniGLTF/UniHumanoid) for the Lina character model

## Build & Development

Open the project in Unity Hub using the `C:/Unity/HHGame` folder. There are no CLI build scripts; build via Unity Editor (`File > Build Settings`). Scenes are in `Assets/Scenes/` and registered in `EditorBuildSettings.asset` as Scene1–Scene4.

To open C# scripts, use the `.sln` file (`HHGame.sln`) with Visual Studio or Rider.

## Code Architecture

All game scripts are in `Assets/Scripts/`. There are 7 scripts total:

### Core Systems

**`SceneDirector.cs`** — Central narrative orchestrator. Holds a `List<GameAction>` (set in the Inspector) that drives the entire scene. It loops through actions, waits for a trigger, executes the action, then advances. Key concepts:
- `ActionType` enum: `Dialog`, `Mission`, `SpawnCharacter`, `Walk`, `PickUp`, `Wait`, `SceneStart`, `SceneFinish`, `MovePlayer`
- `TriggerType` enum: `Click`, `Distance`, `LookAtTarget`, `Auto`
- Controls player freedom via `canMove`/`canLook` flags on `FirstPersonController`
- Coroutine-based: each action runs as a coroutine, advancing the sequence when complete

**`GameAction.cs`** — Serializable data container for a single narrative step. All fields are set in the Unity Inspector. Key fields: `actionName`, `type`, `trigger`, `actor`, `dialogText`, `targetObject`, `animations`, `expressions`, `mission descriptions`, `waitDuration`.

**`UIManager.cs`** — Singleton (`UIManager.Instance`). Manages dialog panels, mission UI, character name display, and fade transitions. Character-specific text coloring: Lina = purple, Player = dark blue. Distinguishes thought (italic) vs. spoken (bold) dialog.

**`FirstPersonController.cs`** — FPS movement using the new Input System. Supports walk/run/crouch/jump. Disabled by `canMove` and `canLook` booleans (set by `SceneDirector` during cutscenes).

**`CharacterControllerLina.cs`** — NPC behavior for Lina (VRM humanoid). Handles: head tracking toward player (with angle limits), blend-shape-based lip sync (vowel-mapped), expression system via blend shapes, body animation triggers, and object grabbing via a hand socket transform.

**`BodyModifier.cs`** — Runs in `LateUpdate` to apply post-animation IK corrections (e.g., tiptoe: foot rotation + hip height).

**`MissionZoneVisualizer.cs`** — Shows/hides a sphere trigger zone for mission objectives.

### Key Patterns

- **Sequence execution**: `SceneDirector` drives everything. New story beats = new `GameAction` entries in the Inspector list.
- **Singleton**: Only `UIManager` uses singleton; access via `UIManager.Instance`.
- **Coroutines**: Used for all timed/animated transitions — do not block on the main thread.
- **LateUpdate for IK**: `BodyModifier` must run in `LateUpdate` after the animator to correctly override bone positions.
- **Blend shapes**: Lina's expressions and lip sync are driven entirely by `SkinnedMeshRenderer` blend shape weights, not separate animations.
