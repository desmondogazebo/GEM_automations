# DeathChecker

DeathChecker watches Granado Espada M for the death screen and posts a report
with a screenshot to Discord, so you can be notified when your character dies.

## Before you start

You must be whitelisted. Message me on Discord with your Discord user ID
(17-20 digits) and wait for my confirmation before using the client.

## Requirements

- Windows 11
- PowerShell 7 or later (the launcher installs it automatically when needed)
- Windows OCR for English (`en-US`)
- Granado Espada M, running and visible
- Administrator permission (you will be prompted)

## Setup

1. Download `DeathCheckerClient.exe` from the
   [latest release](https://github.com/desmondogazebo/GEM_boat_automation/releases/latest).
2. Run it once. It creates `config.json` beside the exe and exits.
3. Edit `config.json` with your Discord ID and how often to check:

   ```json
   {
     "monitorIntervalMinutes": 30,
     "discordId": "123456789012345678",
     "gameExecutable": ""
   }
   ```

   `gameExecutable` is optional. Leave it empty to detect the normal GE M
   process names, or set it to a process name such as `GranadoEspadaM` or the
   full path to the game executable.

4. Run it again and accept the administrator prompt. Keep the game running.
   Press `P` to pause or resume and `Q` to quit.

## Privacy

The server only receives your IP address and Discord ID, plus the report and
screenshot when you die. Your API key is stored encrypted under your Windows
profile, and screenshots are deleted after each check.

## Troubleshooting

- **Authentication fails:** check your Discord ID, then message me on Discord to
  confirm you are whitelisted.
- **OCR cannot read the game:** make sure the English Windows OCR language is
  installed and the game window is visible.
- **Service unavailable:** message me on Discord.
