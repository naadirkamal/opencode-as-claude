# OpenCode as Claude

One small setup file that gives [OpenCode](https://opencode.ai) Desktop on Windows a warm look and a way of working
inspired by Claude Code. It works with free models.

**[Download the setup](../../releases)**

![Replies in the light and dark look](docs/look.png)

> **Beta:** this setup has not been tried on many computers yet. Please report problems under [Issues](../../issues).
>
> This is an unofficial project. It is not made, supported or endorsed by Anthropic or OpenCode. "Claude" is a
> trademark of Anthropic. The kit contains no Claude software, logo, font or model.

## What you get

| Part | What it does |
| --- | --- |
| **Claude Style look** | Cream or charcoal colours, serif replies, rounded message box, orange send button and a greeting that follows the time of day |
| **Commands** | Eight new commands, listed below |
| **Skills under `/`** | Every skill you install gets its own `/` command. OpenCode alone calls skills with `@` |
| **Humanizer skill** | Makes AI-sounding text read naturally. Made by [Siqi Chen](https://github.com/blader/humanizer) |
| **Agents** | `selffix` finds, fixes and re-tests errors. `reviewer` checks code and cannot edit files |
| **Working rules** | OpenCode keeps going until a fix is tested, plans big changes first and reports honestly |
| **Always reply in English** | Even when you write in another language |
| **Safety questions** | Asks before common delete commands, `git push`, `git reset --hard` and `git clean` |
| **Free default model** | New chats start with DeepSeek V4.1 Flash Free |

You can switch off any part in the setup window.

## Commands

| Command | What it does |
| --- | --- |
| `/fix` | Finds an error, fixes it and tests again until it passes |
| `/test` | Runs the tests, or writes tests for the code you name |
| `/simplify` | Cleans up code without changing what it does |
| `/explain` | Explains code or an error in simple words |
| `/security-review` | Looks for security problems without editing anything |
| `/remember` | Saves a preference for future chats |
| `/commit` | Reviews your changes and makes a Git commit |
| `/pr` | Prepares a pull request and opens it after you approve |

Skills work the same way: a skill called `humanizer` becomes `/humanizer`. New skills appear while OpenCode is open. If a
command already has that name, the command is kept.

`/commit` and `/pr` need [Git](https://git-scm.com). `/pr` also needs the [GitHub CLI](https://cli.github.com).

## Install

You need Windows 10 or 11 and OpenCode Desktop 2.x. The kit was made with version 2.5.1. You do not need an
administrator password.

1. Download `OpenCode-as-Claude-Setup.exe` from [Releases](../../releases) and open it.
2. Windows may say **"Windows protected your PC"**, because this setup has no paid signing certificate. If you
   downloaded it from this page, press **More info**, then **Run anyway**.
3. Press **Install**.
4. Close OpenCode fully and open it again.
5. Go to **Settings > Appearance > Theme** and choose **Claude Style**.

![The setup window](docs/setup.png)

## Quick start

1. Open your project folder in OpenCode and start a new session.
2. Check that the model under the message box is the one you want.
3. Type `/`, choose a command and describe what you need. For example:

| To do this | Type this |
| --- | --- |
| Fix an error | `/fix The login page shows "Cannot read properties of undefined"` |
| Understand code | `/explain src/auth.js` |
| Write tests | `/test the calculateTotal function` |
| Tidy up code | `/simplify src/report.py` |
| Check for security problems | `/security-review the upload form` |
| Make text sound natural | `/humanizer`, followed by your text |
| Save a preference | `/remember Use tabs in this project` |
| Save your work in Git | `/commit` |

**Tips**

- For a large change, choose **Plan** under the message box first. Read the plan, then switch to **Build**.
- Start a new session for each new task. Long sessions make free models less reliable.
- Paste the whole error message after `/fix`, not only the last line.

## What it cannot do

- It does not make a free model as capable as Claude. Results depend on the model you choose.
- Claude's own services, such as cloud sessions, Artifacts and built-in connectors, are not included.
- OpenCode's layout, menus and icons stay as they are.
- The safety questions cover common commands only. Keep a backup or use Git for important work.

## Privacy

- The kit collects nothing and does not use the internet.
- What you type in OpenCode goes to the provider of the model you use. Free models may have their own rules about using
  that data, so do not send them confidential files.

## What the setup changes

Everything is for the current user only.

- `%USERPROFILE%\.config\opencode`: new files under `plugins`, `agents`, `commands` and `skills`, a marked section in `AGENTS.md`,
  and the default model and safety questions in `opencode.json`
- `%USERPROFILE%\OpenCodeAsClaude`: a copy of the setup for removal, a list of what was added and `setup.log`
- `HKEY_CURRENT_USER`: the uninstall entry

Files and permissions you made yourself are never overwritten. Before the first change, `AGENTS.md` and `opencode.json`
are copied to files ending in `.before-opencode-as-claude`.

## Remove

Open **Windows Settings > Apps**, find **OpenCode as Claude** and press **Uninstall**. Your earlier default model comes
back, and files you changed after the setup are kept. Then choose another theme in OpenCode.

To switch off only the look, choose another theme. All of its styling belongs to that theme.

## If something does not work

| Problem | Try this |
| --- | --- |
| **Claude Style** is not in the theme list | Close OpenCode fully and open it again |
| A command is missing | Look in `OpenCodeAsClaude\setup.log` in your user folder. A command of your own with the same name is kept |
| A skill is missing under `/` | Close OpenCode fully and open it again. Skills in a project folder work only in that project |
| An older chat uses another model | Chats keep their model. Start a new chat |
| `/commit` says Git was not found | Install Git, then close OpenCode fully and open it again |
| The look changed after an OpenCode update | Please open an [issue](../../issues) with your OpenCode version |

## Build it yourself

Nothing is downloaded. The C# compiler is part of Windows.

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1
powershell -ExecutionPolicy Bypass -File test.ps1
```

The result is `dist\OpenCode-as-Claude-Setup.exe`. The tests run in temporary folders and do not touch your settings.

You can also install by hand: copy the folders in `src\opencode` to `%USERPROFILE%\.config\opencode`.

## License

[MIT](LICENSE). The humanizer skill is by Siqi Chen and has its own
[MIT license](src/opencode/skills/humanizer/LICENSE).
