# Escape From Dungeon 2

Co-op survival horror for 1–4 players (in the spirit of Lethal Company, with its own idea).
This is a rewrite/sequel of Escape From Dungeon v1 — the original state is tagged `v1.0`.

## Tech
- Unity 6.4 (6000.4.4f1), URP, C#
- Multiplayer (planned): Netcode for GameObjects + Unity Relay / Lobby, listen-server (host + up to 3 clients)
- Dependency injection (planned): VContainer
- Input: migrating from the legacy Input Manager to the Input System package
- Tests: Unity Test Framework (EditMode for pure logic, PlayMode only when needed)

## Architecture rules
- No singletons, no `static Instance`, no `FindObjectOfType` for wiring. Dependencies come in through
  VContainer (constructor injection for plain C#, `[Inject]` method for MonoBehaviours).
- Solo play = host with no clients. There is no separate offline code path.
- Gameplay state is server-authoritative. Clients send input/requests, the server decides.
- Level generation must be deterministic from a seed: use `System.Random(seed)`, never `UnityEngine.Random`
  inside generation code. Only the seed is synced over the network.
- Enemy AI must handle multiple players (target selection), never assume a single player.
- Tunable data (enemy stats, difficulty scaling by player count, room sets) lives in ScriptableObjects.
- Keep game logic in plain C# classes where possible so it can be unit-tested without a scene.

## Files — what not to touch
- Do NOT edit `.unity`, `.prefab`, `.asset`, `.controller`, `.mixer` or anything in `ProjectSettings/`
  unless explicitly asked. These are edited in the Unity Editor.
- Never create, delete or edit `.meta` files by hand. Unity generates them.
- Never touch `Library/`, `Temp/`, `Logs/`, `obj/`.
- Third-party asset packs in `Assets/` (e.g. ChestFree, Mushroom Forest, SapphiArt, TextMesh Pro and other
  imported packs) are read-only. Own code lives in `Assets/Scripts/`.

## Workflow
- For any change touching more than one or two files: propose a plan first and wait for approval.
- Make small, focused changes. One task = one branch.
- Explain *why* a change is needed before showing it.
- Do not commit or push. The developer reviews the diff and commits himself.
- After changing logic that has tests, say which tests should be run.

## Code style
- Standard C# conventions: PascalCase for types/methods/properties, camelCase for locals,
  `_camelCase` for private fields.
- `[SerializeField] private` instead of public fields.
- Code, comments and identifiers in English.

## Communication
- Reply in Ukrainian. Be direct, no over-explaining.
