# Working on this project

This is the owner's hub: one website with a page per game or project. They say "add <game>", and you do the rest.

To add one: make `games/<slug>/game.json` + `img/*.webp`, add the slug to `hub.json`, run `py -3 build.py`, add a row to `README.md`. Give each game its own colours. Look at the page at desktop and phone width before calling it done.

- `docs/` is generated. Never edit it by hand.
- Installers: `installers/sm64/make_installers.py` builds both Mario ones into `dist/`. The patches are `git diff d7ca2c0 <commit>` in the sm64ex source folder, without `mods/`, `mk*.sh` and `levels/menu/mods_button.inc.c` (that one is a recoloured ROM texture; `make_button.py` makes it during setup).
- Stoner Life has its own repository and release; its page here links to that installer. `installers/stoner-life/make_exact.py` makes a private installer from one exact game zip, kept outside this folder.

Never publish: ROMs, a built Mario exe, anything extracted from a ROM, songs without a licence that allows it, saves, or the owner's email and local paths. Commit with the GitHub no-reply address. Publishing or updating the public site needs the owner's OK each time.
