# Crimson Survivors

A Vampire Survivors-like game built in **C# (Blazor WebAssembly)** — all game logic is C#; JavaScript is used only for canvas drawing, input, and the animation loop.

## Play

- **Online (once deployed):** https://karimomarshawky.github.io/crimson-survivors/
- **Locally from the published build:** unzip `crimson-survivors-web.zip`, then serve the folder:
  ```bash
  cd crimson-survivors-web
  python3 -c "import http.server,mimetypes; mimetypes.add_type('application/wasm','.wasm'); http.server.ThreadingHTTPServer(('127.0.0.1',8899),http.server.SimpleHTTPRequestHandler).serve_forever()"
  ```
  Open http://127.0.0.1:8899
- **From source:** install the .NET 8 SDK, then `dotnet run` in this folder.

## Controls

- Move: **WASD** / arrow keys / touch drag (virtual joystick)
- Weapons fire automatically — just survive, grab XP gems, and pick upgrades on level-up.

## Features

- 3 auto-weapons: Magic Bolt (nearest-enemy projectiles), Holy Aura (damage ring), Orbit Blades
- 3 enemy types (Ghoul, Bat, Brute) with time-scaled spawn rate & HP
- XP gems with magnet pickup, level-up choice of 3 upgrades (weapons + stats)
- Floating damage numbers on every hit, crits in big yellow
- HUD (timer, level, XP/HP bars, kills), start & game-over screens, restart

## Deploy to GitHub Pages

1. Create a public repo named `crimson-survivors` on GitHub.
2. Push this source to its `main` branch.
3. The included workflow (`.github/workflows/deploy.yml`) builds the game and deploys it to GitHub Pages automatically (it also enables Pages via `configure-pages`). After ~2 minutes the game is live at the URL above.
