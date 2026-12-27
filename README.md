<p align="center"><img src="assets/Minnal.png" width="108" alt="Minnal glass lightning logo"></p>
<h1 align="center">Minnal for Windows</h1>
<p align="center">A top-of-screen assistant for pointing, typing and working through visible desktop tasks.</p>

[Engineering notes and sources](docs/Engineering.md) · [Releases](https://github.com/hariharanvijayakumar17-sketch/Minnal-Windows/releases) · [Windows checks](https://github.com/hariharanvijayakumar17-sketch/Minnal-Windows/actions)

**0.3 preview** for Windows 10/11 with .NET Framework 4.8. This independent project uses Windows input APIs, optional models and an original interface. It does not connect to a ChatGPT account or require a model running on your PC.

## First five minutes

Download the installer from Releases, review the publisher information and run it as your regular Windows user. This preview is unsigned. Use the included source to inspect or build it yourself. There is no Windows service or startup task.

1. Click **Practice**. A local sample window opens. Run the suggested command. Click **Apply + continue** to send the first click, then check and apply the proposed text. You can try this without an API key.
2. Point at the mint square in Practice and press **Ctrl + Shift + Alt + 1**. Move your mouse to the destination inside the same window and press **Ctrl + Shift + Alt + 2**. Open the bar and run **drag A to B**. Review both ends. A left click corrects the start, a right click adjusts the destination.
3. Select **—** to fold the panel into the short glass command bar. Select **•••** or the Minnal icon for details. Press **Ctrl + Alt + Space** over another application to select it. Use the window list if another tool reserves that shortcut. Drag the Minnal name to dock at the left, middle or right of a display.
4. Use **Guide** to see the target without sending input. **Review** pauses before each step. In **Auto**, review the initial action and plan, then choose **Start auto** to allow limited navigation. Use **F8** to stop and **F9** to revise. Movement, typing, a changed view or a focus change can interrupt work. Use the Stop button if shortcuts are unavailable.

## Coding and other desktop tasks

Open **Tools** to see shortcuts for VS Code, browsers, Word, Excel, PowerPoint, Notepad, Explorer and CapCut. Any supported, visible window can also use general clicking, typing, scrolling, drag, pointing and screen questions. Press Ctrl + Alt + Space in the app before starting. Keyboard shortcuts assume their default Windows bindings.

| Try typing | What to expect |
| --- | --- |
| quick open main.py | Opens VS Code Quick Open and types the file name |
| go to line 42 | Opens Go to Line, enters the number and waits for approval of Enter |
| format document | Invokes your configured VS Code formatter |
| toggle line comment | Comments or uncomments the selected VS Code lines using the default US keyboard mapping |
| move line up | Moves the current VS Code line or selected block after review |
| switch to Chrome then next tab | Selects one uniquely matching open browser and requests review |
| find on page deadline | Opens the browser's Find bar and fills the search term |
| bold then center text | Applies Word formatting to the current selection |
| next sheet | Changes the active worksheet in Excel |
| /code Write a Python function to group records by date | Asks the selected AI provider for an editable draft |
| /draft Rewrite the following paragraph in plain English | Paste the paragraph after the request and review the result |
| /revise Add a test for an empty list | Revises the current draft after a separate confirmation |

To revise existing code, choose **Tools → Open draft editor**, paste the code, choose **Revise with AI** and describe your change. Pick Gemini or NVIDIA, then press Run. Confirm only after reviewing the full draft for secrets. This sends a text-only request. **Tools → Swap with previous draft** lets you compare the last two versions. **New task** clears both. You can use the editor, copy text and save locally without connecting a model.

Local commands do not need an API key. Use **open Notepad**, **open Google Chrome** (exact installed Start menu name), **switch to Chrome**, or **close Notepad**. Opening and switching resolve one matching window or installed shortcut. Closing always requires review and respects native save dialogs. A model may propose a named app transition only when the app is explicitly named in your instruction. Sharing a new window requires approval. Local switching turns off cloud sharing. Use **Draft** to review, edit or copy generated content. **Save new file** writes UTF-8 without replacing an existing file. Drafts are not executed. Never paste secrets or share private code without permission. MINNAL cannot silently inspect a repository or run a terminal session.

## CapCut Desktop

Work on a duplicate draft. Pause playback, select a timeline clip and position the playhead. Capture the CapCut window with the shortcut. Use **Tools → CapCut timeline** or try **split clip then next frame**. Verify that your shortcuts match CapCut defaults before sending input. Split uses Ctrl+B. Undo uses Ctrl+Z. I and O set range boundaries. For spatial work, pin the source and destination and review the drag. A changing preview or pop-up can interrupt an action.

For a pinned range, pause the playhead and pin two positions in the same time ruler. Select **Tools → CapCut timeline → Mark range between A and B**. Review each position and make sure clicking the ruler actually seeks on your layout. **Split at A and B** sends two splits. Keep the draft zoom and selection stable. Under **More editing tools** you can add text, add or visit keyframes, adjust the timeline view, open the crop or speed panel, rotate a clip and toggle audio. Check the selected clip and the app's custom key mapping before applying.

For more complex requests, turn on cloud vision and ask the assistant to locate a text tool, suggest the next edit or guide you through the visible controls. Keep the editor on one monitor. You choose source media, verify edits and handle final export. Minnal cannot infer exact timestamps from a static image or guarantee compatibility with every CapCut version.

## Providers and voice

Add a key in Settings and choose Gemini or NVIDIA. Keep sharing off and ask **Reply with Ready** for a text check. Check **Share window** only after hiding sensitive data. Model IDs, request limits, instructions, opening shortcut and action speed are configurable.

Choose **Settings → Action speed → Fast** for shorter animations, typing in one batch and a shorter settling delay between actions. With the default NVIDIA model this also requests a direct answer without extra reasoning. Select Balanced or Deliberate if the target app takes longer to redraw.
 
- [Google AI Studio](https://aistudio.google.com/apikey) · gemini-3.5-flash-lite. [Pricing and free-tier data use](https://ai.google.dev/gemini-api/docs/pricing).
- [NVIDIA](https://build.nvidia.com/nvidia/nemotron-3.5-super-vl-120b-a12b) · nvidia/nemotron-3.5-super-vl-120b-a12b. [Development and testing terms](https://docs.api.nvidia.com/nim/docs/product).

Use an unbilled project for zero spend. Quotas, latency and access depend on the provider. The local cap counts attempts per launch. Failed calls count and no quota errors are automatically retried. There is a separate limit of 32 model calls per task. **New task** clears the current conversation, pins and sharing. Stop ends pending work but cannot undo input already sent.

**Mic** uses the installed Windows desktop speech recognizer. Accept the prompt only when you intend to listen. Say “Minnal, scroll down” or “stop”. Click Mute to end listening. Recognition depends on installed languages and audio devices. For dictation, click the command box and use Win + H. You can type Tamil, Tanglish or English with the AI providers. Optional spoken replies use a Windows voice.

## Safety and privacy

- Local commands include opening installed applications by exact Start menu name, closing one matching window after review, click File, point to File, press tab, type Hello, scroll down, drag A to B. Exact launch commands open or select the installed application outside Guide. Other inputs have a review stage. Simple command sequences use “then”. Text after “type” is literal.
- Cloud mode shares the prompt, preferences, recent task context and, if enabled, a visible client-area image. Follow-up steps may expose newly opened content. Window coverage checks are sampled. Keep private screens and notifications away. Screenshot and plan data remain in memory locally. Remember settings protects saved keys using Windows DPAPI for the current account. Uncheck Remember and apply to remove saved settings.
- Check every proposed action. Auto performs eligible inputs and named app transitions after initial approval. It can replan up to twice after a stale view before input or a repeated proposal. It never automatically replays a delivered input. Literal user-provided text can be typed automatically into a verified editable control. Risky actions remain reviewed. Confirm clicks that cannot be matched, drags and AI-generated typing manually. Avoid sensitive tasks, elevated apps, terminals, financial information and credentials. F8 can stop a sequence but cannot reverse changes. No input guard is foolproof.

## Independent result verification (0.4)

Try `click Start then type Hello Minnal then verify text Typed 12 characters` in Practice. Accessibility-visible labels are checked locally and literal text input is read back when the focused field supports it. A failed verification stops the local task. The result distinguishes input delivered from independently verified input. Try `Notepad open pannu` or `திற Notepad` without API access. These are limited explicit language patterns, not an offline natural-language model.

See [execution design, evidence and limitations](docs/Execution-v04.md).

## Build

From a Windows command prompt with .NET Framework 4.8 and desktop reference assemblies, run **build.cmd**. Run **Benchmark.cmd** for local synthetic image comparison and request preparation times. For a setup executable, compile **packaging/Minnal.nsi** with NSIS 3. The [engineering notes](docs/Engineering.md) describe the design, known limitations, and CapCut references. The Windows CI workflow tests setup, launch and uninstall on a disposable runner, then exercises input on a dedicated practice window. Never run those native checks during other desktop work.
