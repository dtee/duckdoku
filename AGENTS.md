# AGENTS.md

## Available Skills

Before creating any new Godot subsystem (UI, animation, input, audio, etc.),
**check the available Godot skills first** using `/skill:<name>`:

- `/skill:godot-project-setup` — project structure, C# conventions
- `/skill:godot-ui` — Control nodes, themes, responsive layout
- `/skill:godot-code-review` — review before committing
- `/skill:csharp-godot` — C#-specific Godot patterns
- `/skill:csharp-signals` — C# signal/event patterns
- `/skill:godot-testing` — test setup and patterns
- `/skill:godot-debugging` — debugging techniques
- `/skill:godot-optimization` — performance tuning
- `/skill:scene-organization` — scene tree best practices
- `/skill:using-godot-prompter` — how to use the skill system

## Project Context

- **Duckdoku** is a kid-friendly grid puzzle game
- Root project: HTML/JS implementation in `../` (sibling of this folder)
- Godot port lives in this `godot/` folder
- Engine: **Godot 4.7 C# (Mono)**, binary at `/Applications/Godot_mono.app`
- Target: single-screen puzzle, offline, no external dependencies
- Keep it simple: prefer `_Draw()` + `_GuiInput()` over complex scene trees

## Conventions

- C# namespace: `Duckdoku`
- Scripts in `scripts/`, scenes in `scenes/`
- Use `_Draw()` for the grid (no per-cell nodes needed)
- Use `_GuiInput()` for input handling
- Keep the puzzle engine (`PuzzleEngine.cs`) pure logic, no Godot dependencies
