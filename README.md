# ruckshuq's games

The website and installers for my games and mods: **https://ruckshuq.github.io/games/**

| Game | What it is | Page |
|---|---|---|
| SM64 PC | Super Mario 64 as a Windows game, 60 FPS | [open](https://ruckshuq.github.io/games/sm64/) |
| SM64 Disposables | The same, with five working vapes | [open](https://ruckshuq.github.io/games/sm64-vapes/) |
| Stoner Life Src | Half-Life: Source with three vapes and a blunt | [open](https://ruckshuq.github.io/games/stoner-life/) |

No ROMs and no Nintendo game data are in here. The Mario installers hold a patch, and build the game on your PC from your own ROM and the public [sm64ex](https://github.com/sm64pc/sm64ex) source.

## How it's put together

- `hub.json`: the site's title and the order of the games
- `games/<name>/`: one game each, with a `game.json` (all the text) and `img/`
- `build.py`: makes the website in `docs/` from those
- `installers/`: the source of each installer
- `dist/`: the finished installers, which go on the Releases page when a `v*` tag is pushed

## Adding a game

1. Copy a folder in `games/`, rename it, and change its `game.json` and pictures (`.webp`).
2. Add the folder's name to `order` in `hub.json`.
3. Run `python build.py`.

These are fan projects, not made or approved by Nintendo or Valve.
