# Minnal 0.3 · engineering notes

## Scope and reference behaviour

Minnal is an independent Windows implementation. It uses the public behaviour described in [OpenAI's product announcement](https://openai.com/index/meet-skydive/) and [Skydive help article](https://help.openai.com/en/articles/20001745-using-skydive-on-mac-and-windows). The help article describes a pointer, guidance and edit modes, keyboard access, preferences, speed and redirection. It describes the top-center placement specifically for macOS. Minnal brings that layout to Windows with an original glass command bar.

[REA](https://github.com/morluto/rea) is an inspection tool. [Valen's published REA study](https://valen-team.github.io/blogs/open-skydive-duplex/) describes concurrent streams, the age of an image when a command runs, and changing speech instructions. That study informed the stale-view and cancellation checks. This project does not include or extract Skydive binaries, prompts, credentials or model weights. Its architecture and performance are different.

| Capability | Minnal implementation | Important limit |
| --- | --- | --- |
| Pointer and notes | Click-through overlay animates to normalized coordinates, draws boxes, arrows and notes | Real clicks and drags temporarily use the Windows system pointer |
| Voice | Windows desktop speech engine, wake phrase and optional spoken feedback | Recognition depends on local speech support. No continuous cloud audio or partial-speech execution |
| Steering | F9 cancels work and reopens the instruction field. Mouse or keyboard activity interrupts guarded execution | A delivered event cannot be recalled |
| App control | Selected window, local controls, keyboard and pointer events, cloud vision | User-named app transitions, with approval before sharing a new window. Elevated and secure desktops are outside scope |
| Planning | Bounded milestones, one visual step per inference, fresh observation after continuing, repeated-step detection | Local commands verify the target and send input. They do not establish semantic completion |
| Autonomy | First-step approval, then limited local operations and matched navigation | Uncertain coordinates, drags, AI-generated typing, edits and consequential actions can require review |
| Cost | Local commands first, one selected cloud provider, attempt counter, no automatic quota retries | Quotas and free-tier availability are provider decisions |

## Control and performance

1. Parse known local commands. Exact labels use [Windows UI Automation](https://learn.microsoft.com/en-us/dotnet/framework/ui-automation/ui-automation-threading-issues) on a worker thread. A missing or non-unique result fails closed for local-only mode.
2. An opt-in visual request sends a single JPEG of the selected client area, with a 1024 or 1600 pixel long edge. The context includes the task, optional preferences and recent history. This avoids an always-on video stream. It also means that dynamic video must be paused to inspect a precise frame.
3. Model output is restricted to a small set of structured actions. For a supported point action a nearby, matching Windows label can refine its aim. A label far from the proposed point does not override the image. See [Gemini image coordinates](https://ai.google.dev/gemini-api/docs/image-understanding) and [NVIDIA vision endpoint](https://build.nvidia.com/nvidia/nemotron-3.5-super-vl-120b-a12b).
4. Before input, check foreground process/window, geometry, title and sampled visible changes. For keyboard operations check input focus and accessible password state. A changed image, a long-running UI query, a covered target, activity or a switched window can pause the task. Sampling can miss small changes. Review remains necessary.
5. [SendInput](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-sendinput) and real pointer placement deliver inputs. A drag releases the button in a finally block. [Last input timing](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-getlastinputinfo) helps detect user activity without recording keystrokes. See also [screen scaling](https://learn.microsoft.com/en-us/windows/win32/winauto/uiauto-screenscaling).
6. For a continuing task, wait for the app to settle, capture the new view, then choose the next step. Network delay is independent of action pacing. Use the local benchmark only for image-processing costs. It cannot predict cloud model latency or end-to-end success.

## App profiles and coding

Default mappings follow the [VS Code reference](https://code.visualstudio.com/docs/reference/default-keybindings), [Chrome shortcuts](https://support.google.com/chrome/answer/157179?hl=en) and [Word shortcuts](https://support.microsoft.com/en-us/office/keyboard-shortcuts-in-word-95ef89dd-7142-4b50-afb2-f762f663ceb2). The name of the foreground process is checked before sending a mapped chord. An explicit local switch must match one allowed window, resets screen sharing and pauses for review. The model can suggest a known shortcut within the selected app and propose transitions to apps explicitly named in the current goal. It cannot send arbitrary key chords, execute a draft or write a file on its own. Opening resolves a unique Start menu shortcut or fixed system app. Closing sends the standard close message after review and checks window visibility.

In the Windows checks, two local test pages and two source documents with unique names are opened in disposable profiles. The runner verifies that the active title changes to the expected document after navigation. [VS Code user data isolation](https://code.visualstudio.com/docs/configure/command-line) keeps tests separate from a developer profile. These tests do not cover every desktop program or customized key map.

## CapCut workflow

[Split](https://www.capcut.com/features/how-to-split-a-video-capcut-workflow), [range markers](https://www.capcut.com/help/export-clip-of-video), [undo](https://www.capcut.com/resource/how-to-undo-a-split-in-capcut) and [desktop controls](https://www.capcut.com/resource/capcut-desktop-tutorial) inform the local mappings. The selected window must belong to CapCut. These commands operate through the focused editor, without modifying internal project files.

To mark a section on a duplicate draft, pause playback and choose two visible positions on the time ruler. Set A with Ctrl + Shift + Alt + 1 and B with Ctrl + Shift + Alt + 2. Keep zoom, scroll, clip selection and window position unchanged. Choose **CapCut → Mark range between A and B**. The plan clicks A, sets the In marker, clicks B and sets Out. Check each position in Review first. The split variant splits at both points. It never automatically discards the middle section. Range boundaries are spatial markers, not timecode detection. Key mappings and timeline focus can differ by release. Confirm the visible result in CapCut before exporting manually.

## Testing and remaining uncertainty

The [Windows workflow](https://github.com/hariharanvijayakumar17-sketch/Minnal-Windows/actions) compiles the app, exercises simulated provider responses and input guards, builds the NSIS installer, installs, launches and removes the app, and sends actual input in a controlled practice process. The panel test exercises task selection, review, Auto, guide and cancellation. It must run only on a disposable Windows test desktop. The process never requires cloud keys.

Live Gemini and NVIDIA model quality, microphone recognition, CapCut version compatibility, multi-display edge cases, battery usage and comparative throughput need separate device measurements. For a repeatable evaluation, duplicate a draft, test ten known tasks from identical starting views and record correct first target, successful end state, cloud calls, corrections and wall time. Keep the original draft intact.


## 0.3 autonomy implementation and remaining boundaries

- The user can request installed application names, and match existing windows by process/profile/title. The planner can propose named transitions. The controller confirms a unique target and makes a new sharing decision before sending images from another window.
- Compare a new view before input. When Auto with a cloud provider detects a stale image before input, or a repeated proposal, request a fresh step at most twice within the request budget. Do not replay an action already sent. Stop on focus changes, input interruption, quota errors, permission errors and unresolved dialogs.
- After cloud input, compare a new frame with the old frame and pass an observation to the planner. This is evidence of screen change only. A semantic completion claim is still model-reported.
- Fast mode reduces inter-action delay. No background polling or paid model calls at idle. Opted-in shared windows may include a bounded list of visible accessibility button, menu and tab names as grounding hints. No editable values or password fields are deliberately read. Provider requests remain discrete, not a live audio/video connection. This release does not claim Skydive performance or universal task success.
- Known limits: Start menu shortcut names and process titles may differ. UWP activation and duplicate windows can require selection. The current capture is limited to a visible client area on one monitor. Closing and sensitive operations remain reviewed. Voice is Windows recognition, not streaming speech reasoning. Live provider performance, memory, battery and broad app compatibility still need real device tests.
