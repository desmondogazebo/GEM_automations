# Granado Espada M Tools

This repository contains two independent Windows tools distributed together
in version-tagged releases. Their prerequisites differ:

## DeathChecker

Monitors the game for the death screen and posts a report with a screenshot to Discord.
Message me on Discord with your Discord user ID and wait to be whitelisted **before first use**.
Requires Windows 11, English (en-US) Windows OCR, and administrator permission.
The launcher installs PowerShell 7 automatically when it is missing.
Setup and troubleshooting are in [DeathChecker/README.md](./DeathChecker/README.md).

## DailyShipHelper

Automates the ship trade-route workflow using Windows OCR and game-window input.
It requires Python 3.11 or later on first run to create its adjacent `.venv`,
available through `py.exe` or `python.exe` on `PATH`, and asks for administrator
permission. Build and usage instructions are in
[DailyShipHelper/README.md](./DailyShipHelper/README.md).

Download both executables from the
[latest release](https://github.com/desmondogazebo/GEM_boat_automation/releases/latest).
