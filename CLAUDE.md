# CLAUDE.md

Big Column is a RimWorld mod that lets columns support the roof further away. Its expected behaviour is described in `README.md`.

## Rules

- Keep the mod simple: only implement what the "Behaviour" section of `README.md` describes.
- At the vanilla distance, the mod changes nothing.
- No game files, decompiled game code or other mods' assets are committed to this repository.
- Before changing a patch, read `Docs/game-internals.md`. After an update of RimWorld, check the facts you rely on against the current code, and update that file when something changed.

## Performance and reliability

- Know how often the code runs: the game checks the support of a cell thousands of times in a row when a gravship leaves. Do not allocate memory there, check the cheapest conditions first, and return as soon as the answer is known.
- A mistake can collapse a mountain on a colony, or leave roof up without support. Only add support to what the game decides, never remove any.
- Prefer a Harmony postfix to a prefix that skips the original method or to a transpiler, to stay compatible with other mods and with game updates.
- When something is missing, fall back to the vanilla behaviour. Do not hide errors with an empty or catch-all `catch`. A `catch` that cleans up and rethrows is fine.
- Cover each rule and edge case of `Logic/` with a unit test, and check changes to patches in game with `Docs/manual-tests.md`, including the cases that the mod must leave unchanged.

## Conventions

- Code, comments, docs and commits are in English.
- Say "column", as the game does, for what gets the longer distance, and "roof holder" for anything that supports the roof.
- Apply every change to the texts of `Languages/` to both English and French, in the same commit.
- Keep `README.md` to what players need to know.
- Commits follow [Conventional Commits](https://www.conventionalcommits.org/): `type(scope): message`, one intention per commit, no body.
- Versions follow [Semantic Versioning](https://semver.org/). While the version is 0.x, a breaking change only raises the minor version.
- Never add a `Co-Authored-By` trailer or any other Claude attribution to commit messages or pull request descriptions.
- Only commit when the user asks.

## Development

@CONTRIBUTING.md
