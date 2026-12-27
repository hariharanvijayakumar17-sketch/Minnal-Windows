# Execution rebuild (0.4.0)

## Public behavior research

- [Skydive announcement and demos](https://openai.com/index/meet-skydive/): steer while working, direct interaction across apps, visible cursor and distinct action/model latency.
- [OpenAI demo video](https://www.youtube.com/watch?v=suIHOhNhgao) and [short demo](https://www.youtube.com/watch?v=OA4coY6IbQ4): published descriptions show real-time computer work. These are reference links, not a claim that we independently watched frame-by-frame or benchmarked them.
- [Skydive help](https://help.openai.com/en/articles/20001745-using-skydive-on-mac-and-windows): interruptibility, speed control and user steering.
- [Microsoft UI Automation cache](https://learn.microsoft.com/en-us/windows/win32/winauto/uiauto-cachingforclients): bulk properties reduce cross-process overhead.

## Implementation

The execution path now separates target resolution, bounded accessibility reads, input and independent observations. The semantic find action resolves by a unique exact visible label instead of requiring a model to guess pixels. A matched control is re-resolved before sending input. Screenshot-only grounding remains available when accessibility fails. Exact label verification performs a read-only check of the selected window. Standard focused native Edit controls support a bounded WM_GETTEXT fallback with password/read-only style checks. Local typed text receives independent before/after readback from the focused field, when accessible, with field identity and unchanged surrounding text checks. Other input is explicitly counted as unverified. No automatic replay of previously delivered input. The accessibility lane permits at most one outstanding worker even after timeout. Cached UIA properties are requested together.

Basic Tamil and Tanglish explicit commands are normalized offline. Free-form tasks still require a user-configured provider and appropriate window sharing. Model proposals do not confer authority to bypass safety or application scope. A visible label is evidence of that label only, not proof of arbitrary goal completion. No model API keys or screenshot uploads were used to implement or test the offline engine.

## Test gates

- Existing parser, policy, coordinate, mock provider and native input regressions.
- New verification, exact label, language normalization and unavailable-accessibility checks.
- Real Notepad in an isolated Windows runner, with typed text readback and timing.
- Browser/editor tab navigation and installer install/launch/uninstall on Windows CI.
- Practice UI success and deliberately failed verification.

## Remaining gaps

This version is an original Windows assistant, not Skydive's proprietary streaming model or interface. It does not promise parity with live duplex audio/video inference. Model calls remain HTTP request-response and their latency depends on the user's provider. No live provider benchmark is possible without a user-configured accessible free endpoint; mocks are not independent AI task accuracy. CapCut edits, Office editing, arbitrary graphical canvases, modal transitions, elevated software, multi-monitor capture, battery life and low-spec laptop performance are not verified here. Text readback may be unavailable in custom controls. Unknown or consequential actions require review. Timed-out read workers cannot be forcibly canceled in .NET Framework; the slot remains occupied until they return or the app restarts.
