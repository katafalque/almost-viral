# Almost Viral

A portrait mobile tycoon game for iOS and Android, built in Unity 6 (6000.5.5f1) with Claude Code. You start with no followers, make content, and grow into a successful influencer. Working title: Influencer Tycoon.

Personal project, in development and not published yet.

## Structure

| Path | What it holds |
|---|---|
| `Assets/_Game` | Game code, art, data and tests |
| `CLAUDE.md` | Rules for the main agent, which plans and delegates |
| `.claude/agents` | The subagents (architect, implementer, artists) |
| `.claude/plans` | Plans, specs, the status log and review evidence |
| `.claude/art-bible` | Art style rules |

The code is split into `Game.Core` (simulation, no Unity dependency), `Game.Data`, `Game.Presentation` and `Game.Tests`.

## Running it

Open the folder in Unity 6000.5.5f1. Run the tests from Window > General > Test Runner, in EditMode.
