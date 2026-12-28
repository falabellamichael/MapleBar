# Maple Bar for Windows in Blood

The native Windows x64 port uses Blood 0.0.23. A separate preview runs with simulated connections.

## Changes in 0.13.2

- Windows and app color modes now follow Maple together. In Start and the taskbar, apps that supply both icon variants can switch to a dark logo on light themes and a light logo on dark themes. This works with or without Windhawk. Separate notification icons can use a fixed image.
- If an app's monochrome notification icon stays white, see **Guide\Maple-Tray\README.md** in the ZIP. The optional Windhawk mod leaves the clock, system colors and colored app icons alone. The installer includes its source for review and does not enable it.
- Existing Maple Windhawk users can run **Update Maple colors.cmd** from the extracted ZIP. Approve the Windows prompt, then select your Maple theme again. Check Start, Recent searches, toolbar icons and hover colors in Pepsi Light and Tokyo Night. The updater keeps the existing task and respects custom styles.
- RustyFiles updates can replace Maple's live theme and dock icon support. Use **Repair RustyFiles themes** when Maple detects the missing support. On 1.3.5, **BUILD** requires Git, Rust 1.100.1 and Windows C++ build tools. Let file operations finish before confirming the separate restart. The original executable is backed up.

## Changes in 0.13.1

- Chat keeps the dimensions of completed messages and recalculates them when the panel width or display scale changes. Streaming text and editable local results are measured as they change.
- Maple hides incomplete tool markers while replies arrive. Both chat paths and Discord check the size of each decoded text fragment before appending it. Usage and completion events still work at the exact text limit.
- The loaded-models diagnostic gets process counts and VRAM figures from the same Windows snapshot.

## Top bar shortcuts

- Click the **terminal** beside the maple leaf to start an interactive PowerShell window in your user folder. Maple prefers an installed PowerShell 7, then falls back to Windows PowerShell. It passes no command or elevation request. The chat `/ps` review flow is separate.
- Click the **box** to see models currently loaded on this PC. Maple refreshes the list every three seconds while the panel is open. Click **Refresh** or press F5 to check immediately. Scroll a longer list with the wheel, arrows or Page Up and Page Down. Press Esc to dismiss.
- The top readings are for the whole PC. For local backends exposing a process ID, the model card uses Windows dedicated GPU memory and process working set. These include engine overhead. For Ollama it uses the reported allocation split. A dash means a reading was unavailable. A shared backend or a service without separate figures may show a combined estimate or only the model name. Do not sum these as physical memory totals.
- Maple checks local Lemonade, Ollama, LM Studio and standalone llama.cpp servers. It does not load models. It uses [Lemonade health](https://lemonade-server.ai/docs/api/lemonade/), [Ollama running models](https://docs.ollama.com/api/ps), [LM Studio loaded instances](https://lmstudio.ai/docs/developer/rest/list) and [llama.cpp properties](https://github.com/ggml-org/llama.cpp/blob/master/tools/server/README.md). Other hosts, unsupported processes and nonstandard runtime ports may be absent. A server requiring authentication may report an error. Maple restricts the inherited Lemonade key to the local installed Lemonade executable. No model inventory is saved.
- The isolated preview shows sample data and never opens an external terminal. After building, `bin\Blood\MapleBar.exe --loaded-models` checks the real local services without printing model names, file paths or credentials.

| Changes in 0.13.0 | Files in `blood/` |
| --- | --- |
| Replace the two Command Palette destinations and launch PowerShell | `strip.blood`, `desktop.blood`, `shell.blood` |
| Read the local services and Windows process memory counters | `resident_models.blood`, `resident_windows.blood`, `metrics.blood`, `core_audio.blood` |
| Render the flyout, handle input and poll on a separate worker | `menus.blood`, `resident_view.blood`, `events.blood`, `sampler.blood` |
| Add the read-only diagnostic, render checks, API imports and version | `main.blood`, `check.blood`, `package.blood`, `web.blood` |
| Smooth native drawing, animate the composer while waiting for a model and respect Windows motion preferences | `antialias.blood`, `atlas.blood`, `drawing.blood`, `composer_glow.blood`, `chat_controls.blood`, `chat.blood`, `hardware_view.blood`, `history.blood`, `serum.blood`, `themes.blood`, `win.blood`, `packaging/PreviewMain.blood`, `packaging/BloodSetup/main.blood` |

## Copying a message

Choose **Copy** on a completed message to copy just that message. In the isolated preview it opens a copy preview and leaves the clipboard alone. To copy part of a message, right-click its text after the current request finishes. Drag to select, use Ctrl+C, then press Esc or choose **Back**. Ctrl+A selects the full message. Your draft and reading position stay in place. Tool cards keep their own **Details** view.

## Connections and command checks

Maple looks for the paired Vivaldi adapter at `%LOCALAPPDATA%\Vivaldi-AI-Chat\bridge\server.js` and the optional Spotify adapter at `%LOCALAPPDATA%\opencode-spotify\server.mjs`. Open **Settings → Diagnostics** to check for missing files. Finding an adapter does not verify its sign-in.

The build compares the original slash menu with the Blood menu using a fixed catalog. To repeat that check against a running, paired bridge, run these commands in PowerShell 7 from the repository root after building. The reference utility writes only menu metadata to a new folder and both programs request the tool catalog. They do not invoke any listed tool.

```powershell
$folder = Join-Path (Resolve-Path .\bin\BloodProof) ([guid]::NewGuid().ToString('N'))
$null = New-Item -ItemType Directory -Path $folder
& .\bin\BloodTools\BloodReference.exe --connected-commands $folder
if ($LASTEXITCODE) { throw "Could not export the original catalog" }
& .\bin\Blood\MapleBar.exe --check-connected-commands $folder
if ($LASTEXITCODE) { throw "Catalog comparison failed" }
```

The comparison checks paths, bindings, operations, field names, required fields and review policy. Blood adds `/connections` and `/diagnostics` and requires review for the GPU benchmark and opening Ryzen Master. The status log now distinguishes missing calls, invalid requests, missing summaries, shell failures and connector problems using fixed reason codes. No raw error text is added.

| Files under `blood/` unless specified | Changes in 0.12.0 |
| --- | --- |
| `chat.blood`, `transcript.blood`, `chat_view.blood` | Draw and handle message controls, preserve the scroll position and verify selection on long text. |
| `desktop.blood`, `events.blood`, `Install-Checkpoint.ps1` | Exercise Windows input. Report whether a restart would clear a conversation without reading its content. The existing busy check still protects drafts, dialogs and active work. |
| `bridge.blood`, `sampler.blood`, `organizer.blood`, `providers.blood`, `discord_chat.blood`, `diagnostics.blood`, `spotify.blood`, `spotify_pipe.blood` | Use the Windows profile for connector lookup across the calendar, chat, Discord, diagnostics and music controls. |
| `Build.ps1`, `Fixture.mjs`, `TestAdapter.mjs`, `TestSpotify.mjs`, `main.blood`, `media_check.blood` | Test both connector launch paths in a disposable profile with spaces and Unicode in its name. |
| `routing_fixture.blood`, `packaging/BloodReference.cs` | Compare the original and native menus with fixed or connected tool metadata. |
| `chat_view.blood`, `intent_tests.blood`, `powershell.blood`, `tool_status.blood` | Categorize failed attempts and test that private text stays out of the log. |
| `package.blood`, `web.blood` | Update the package and HTTP client version. |

## Reading long conversations

Scroll up to hold your place while Maple finishes a reply or runs a tool. Scroll back to the bottom to follow new text. Drag the scrollbar to move through long replies, or click its track to move by a page. Page Up and Page Down work with an empty composer. A draft keeps its own keyboard navigation and scrolling when the pointer is over the message box.

| Files in `blood/` | Change in 0.11.2 |
| --- | --- |
| `chat.blood`, `transcript.blood` | Keep a reading position for each provider. Measure the scrollbar, handle fractional wheel input, and test long and growing replies. |
| `chat_view.blood`, `events.blood`, `panel.blood`, `win.blood` | Route wheel input over the conversation, handle dragging and page keys, and test Windows input with a draft present. |
| `conversation.blood`, `tool_run.blood` | Follow the newest text on a fresh turn or reset. Preserve the reading position across automatic tool calls. |
| `package.blood`, `web.blood` | Update the package and HTTP client version. |

## Native setup for Windows 11 x64

Extract the complete **MapleBar Blood Setup** ZIP to a local folder. Open **Install Maple Bar.exe**, choose the optional sign-in switch, then **Install and open**. The installer uses your personal Programs and Start menu folders. To remove the same build, quit Maple from the top-left menu and reopen the installer. It leaves notes, preferences and other files alone. Keep the ZIP for removal. A different build or edited installation requires the matching installer or the developer checkpoint updater.

Maple reserves desktop space. Its default settings match Windows and app colors to the chosen theme. Existing sync preferences are respected. Removal leaves these colors in place. The installer does not add an elevated Windhawk helper, connect accounts or install Node.js. Calendar and browser data depend on Vivaldi. Optional chat, mail, Discord, Spotify and GPU features require their own services or compatible hardware.

For packaging, first complete the full desktop build in `blood/Build.ps1`. Run `./packaging/Build.ps1 -Blood` in PowerShell 7.2 or newer from the repository root with the Windows SDK and MSVC tools installed. The build compiles the native setup with the desktop file hashes embedded, verifies both shortcuts, changed files, conflicting destinations, rollback after locked files, removal and reinstall in a disposable directory, then tests the extracted ZIP. The desktop and setup run without the Blood compiler or .NET. The build uses .NET for the original artwork and Windows test harness.

| Source | Responsibility |
| --- | --- |
| `packaging/Build.ps1` | Stage and verify the native build, embed the manifest, check the extracted archive and launch an isolated preview. |
| `packaging/BloodSetup/main.blood` and `setup_window.blood` | Resolve the current user's folders, handle setup actions and refuse removal while the bar runs. |
| `packaging/BloodSetup/setup_windows.blood` | Call Windows known-folder, file and shortcut APIs. |
| `packaging/BloodSetup/setup_deploy.blood` | Verify the allowlist, stage installation and restore files on removal failure. |
| `packaging/BloodSetup/setup_view.blood` and `setup_checks.blood` | Render the setup UI, handle mouse and keyboard input, and exercise setup in a disposable folder. |
| `packaging/BloodSetup/START HERE.txt` | Give installation and removal steps in the ZIP. |

## Installed desktop

The installed build uses the existing Maple Bar Start menu and startup shortcuts. It reads the existing preferences, including YOLO mode, and uses real providers, local tools and desktop edges. Click **YOLO** in the header to switch to manual review.

Use **Settings → Connections & desktop** or type `/connections`. The provider rows let you refresh REACH, Codex and Devin, configure Cohere and an OpenAI-compatible endpoint, reconnect Vivaldi tabs, or refit the desktop. The gear next to **YOLO** also opens Settings on narrow panels.

For an API connection, enter the service base URL and a key in separate fields. Use HTTPS for remote services. Remote HTTP requires explicit confirmation and sends the key without encryption. Maple requests chat models before saving credentials. A successful setup selects the provider. The base URL is stored in `api-url.txt` and Windows protects the keys in `api.dpapi` and `cohere.dpapi` for the current Windows account. Forget requires confirmation and leaves environment settings alone.

The integrated build reads the saved provider key first. Cohere also supports `COHERE_API_KEY` and `CO_API_KEY`. The compatible API can use `MAPLE_API_KEY` with its configured URL. The general `OPENAI_API_KEY` fallback is limited to the default OpenAI v1 URL.

## Calendar

Click the clock to open the calendar in a popup. For a taller view, choose the calendar icon on the sidebar. In the preview, you can try all the steps below with sample events.

1. **Pick a day.** In Month, markers show busy dates. Taller windows have room for event names, multi-day bars and overflow counts. Select a day to see its agenda. Select it again to return to **Up next** in the current month or **This month** elsewhere.
2. **Plan the week.** Switch to Week to keep the chosen day in view. The schedule starts with 8 AM to 7 PM and expands for earlier, later or overnight entries. All-day events sit above the hours. Hover for details. Open an event to read it, or select a grouped block to see that day's agenda.
3. **Start an event.** Click an open half-hour slot in Week to draft a one-hour event, or use **+ Event**. Choose 15, 30, 60 or 90 minutes to calculate the end time, including the next date if needed. The editor uses 24-hour times.
4. **Adjust the date.** Press the calendar icon beside **Starts** or **Ends**, or press F4 while editing a date. Use arrow keys and Enter to choose a day. Moving a same-day start date moves the end date with it. Escape closes the picker and keeps the event draft. All-day events include the chosen end date.
5. **Finish.** In the installed app, **Save to Google** or Ctrl+Enter submits the event to the configured account. Escape from the editor cancels. In the isolated preview, saving displays a notice and leaves the real calendar untouched.

Scroll over the grid to move through months or weeks. Scroll over the agenda to change pages. In event details, scroll to read long descriptions and press Escape to return. With the calendar focused, M and W switch views, Page Up and Page Down move one period, T or Home returns to today, N starts an event and F5 refreshes.

## Chat goals and desktop diagnostics

1. Type `/goal` in Maple AI or click the flag beside a saved goal. The editor accepts up to 1,500 UTF-16 code units. **Save goal** or **Ctrl+Enter** makes the goal active for this provider. **Back** or **Esc** discards the edits.
2. **Start draft** activates the goal. It prepares a continuation only when the composer is empty. It keeps an existing draft and attachment. You choose when to send. **Pause**, **Resume**, **Done** and **Clear** control which goal accompanies your messages. Goals belong to the current conversation and are cleared on restart.
3. Open **Settings → Diagnostics** or type `/diagnostics`. The page shows the most recent model and browser tool lists, registered local tools, Discord reply status, helper files and theme checks. Click a highlighted row to see details. Finding a helper file does not establish sign-in or service availability. Use `/refresh` to request fresh lists. If the bridge fails, saved names remain visible for reference and its actions become unavailable until a successful refresh.
4. Maple checks enabled Windows, Windhawk and RustyFiles settings every 20 seconds. **Repair theme sync** asks before reapplying the selected theme and refitting the desktop. An optional **Repair RustyFiles** action appears only when the live refresh marker is missing. The bundled repair tool can download a matching build or require a local build and can prompt for a RustyFiles restart. Finish file operations before using it. The isolated preview shows sample settings and cannot start a repair.

From the repository root, `& .\bin\Blood\MapleBar.exe --theme-status` reads current settings without applying them. Exit code 3 means an enabled integration differs or could not be verified. The diagnostic checks Maple-managed options and the presence of theme files. It leaves custom theme content and separately managed add-ons alone.

## Usage and tool details

1. In the Maple AI composer, press **Ctrl+U** or enter `/usage`. You can also open **History → Usage**. The current provider has its own conversation, and you can return to a draft without sending anything.
2. **By model** shows the number of requests, input and output tokens and weighted output speed. Bars compare each model with the fastest measured model in this conversation. Open a row for its totals. Maple uses the provider's reported model name when available and the selected name otherwise.
3. **Requests** lists the latest provider calls first. Open a request for its speed source, time to first text, elapsed time, delivery pattern, context size and tool count. A single native turn can include discovery, a retry and a tool call. Each counts once. Click the speed or **Details** beside a reply in chat for its final request.
4. **Tools** shows separate execution times. Open a row for its runner, requester, approval mode and status. When available, **Arguments** and **Result** open the retained local text. Each page offers a separate copy action. **Discard** on the Result tab asks for confirmation. This removes the preview and its linked local copy, preserving status, already attached text and anything already sent.
5. Use Left and Right to switch tabs, the wheel or Page Up and Page Down to browse, and Escape to return. **Activity log** shows the timing history in text.

### How to read the numbers

Maple divides the total timed output tokens by the combined generation time. Provider timing takes priority. When that is missing, a visible stream estimate requires at least three text groups over 250 ms and excludes the first group. A dash means the rate could not be measured. Short one-batch replies can still contribute to the token totals. Tool time is separate from provider time.

A tilde marks an estimate. A provider total takes priority over summing its components. Missing counts are estimated from available text at roughly four characters per token. A request without text or any token measurements counts as unknown. Input can include repeated context, so these totals describe activity in the current conversation and cannot determine subscription balance.

### What you copy

**Copy conversation** or Ctrl+Shift+C copies sent messages, sent attachments, replies and public action history. **Copy JSON** or `/export` also includes totals, model summaries and request measurements. Native turns with multiple requests have a `requests` list inside their turn. Use the top-level totals for the aggregate. **Copy metadata** copies the selected request or tool's measurements without message or argument text.

Drafts, separate tool arguments and local results stay out of conversation exports. Content you explicitly sent or a provider quoted in its reply is part of the conversation. Review copies before sharing. **Copy arguments** and **Copy result** intentionally copy the selected private text to the Windows clipboard. In the portable preview the dashboard and inspection buttons leave the clipboard unchanged.

## AI chat and hardware

The header includes Settings, New chat, History, Pin and Close. Click the clock-shaped History icon to look up earlier messages without clearing your draft. Provider tabs keep their own draft and model. A completed tool card has **Details** for the recorded output, with a label for local or shared data. A blank composer shows a clickable **Ctrl K** hint when no other message, goal or attachment is using that space.

1. Open **Settings → Hardware** in Maple AI or type `/hardware`. Use the tabs to switch between Radeon, VRAM + fan and System RAM. Left and right arrows change tabs. Use the wheel or Page Down to see more rows. F5 refreshes the readings. Escape returns to the previous view.
2. **Metrics** shows the most recent saved result and available sensor traces. **Compare** groups up to 24 complete saved runs by voltage. `/gpu last` and `/gpu compare` read the same files. Neither starts a workload. A missing memory clock is labeled unavailable. Measured bandwidth, the configured limit and a stopped fan are separate values.
3. **Check** opens a form for one driver validation. It leaves the setting unchanged. **Edit** opens the corresponding tuning form. Review the target and value before approval. Even in YOLO, every tuning write, full factory reset, GPU benchmark and Ryzen Master launch requires confirmation. Full reset affects the entire card. A driver check does not establish stability.
4. **Run test** requests the existing fixed Vulkan FP32 and VRAM read workload for a single RX 6750 XT. It requires the pinned clpeak 3.1.1 install. The monitor stops the run on missing temperatures, a 90 °C hotspot, a sensor timeout or the overall 30-second limit. Only a validated score is published under `%LOCALAPPDATA%\MapleBar\Benchmarks`. A short test measures throughput. Sustained stability is untested.
5. **System RAM** uses the Windows firmware table to show the processor, board, installed modules and configured transfer rates. RAM changes stay in AMD Ryzen Master. Maple never writes BIOS settings.

The preview uses simulated hardware data. The integrated app keeps the existing native ADLX helper for Radeon operations and uses Windows CNG to verify the helper and benchmark binary. To inspect real RAM, status, two read-only driver checks and existing history with the console build, use `& .\bin\Blood\MapleBar.exe --read-hardware`. This diagnostic targets the current RX 6750 XT configuration.

## Windows audio and Spotify

Type `Windows volume` in Maple AI to read the default output level and mute state. Try `/audio` for the four Windows commands. Leave **app** blank for speakers or enter one exact process name, such as `Spotify` or `Spotify.exe`. Use whole percentages from 0 to 100. Maple prefers a single active session. If several sessions match, it asks you to check the Windows mixer.

- **Windows mixer** · `Spotify volume` reads the Windows app session. `Set Spotify mixer to 35%` changes just that session. A level change keeps the mute state. Maple reads both values after a change.
- **Spotify Connect** · `Spotify devices` lists players. `What's playing on Spotify?` shows the current item. `/spotify` has 18 choices including search, queue, playback, transfer, seek, speed and repeat. The installed build uses the existing OpenCode Spotify connector and its login.
- **Player volume** · `Set Spotify volume to 35%` checks for a matching active local computer using the existing Spotify CLI. On this PC the local player uses the Windows mixer. Other targets use Connect. A mismatched result shows the actual reported level and stops.
- **Preview** · Try `/audio volume 31`, enter `Spotify` as the app and submit. The preview only shows sample results. No volume or playback settings change.

Desktop YOLO can run these commands immediately. In review mode check the target, level and action before approving. Named play and queue requests use a catalog match. An uncertain change should be checked on the player before another attempt.

## Discord and the public web

Type `/connections` and check **Discord replies**. The installed build honors the saved on/off setting and paired owner and bot IDs. Turn replies off or on from this row. The listener uses the existing SignalREACH connector, Node.js and REACH Studio pairing. Keep Studio's own Discord chat off to avoid duplicate replies. The preview leaves the gateway offline.

- Send the linked bot `!status` from your own account to check the selected provider and model without generating a model answer. In a server, explicitly mention the bot. Other users, bot messages, webhooks, old messages and reply pings without a direct mention are ignored.
- Use `!help`, `!new`, `!search topic` or `!fetch https://example.org/`. Ordinary questions use the selected model and may incur usage charges. Only public web search and fetch are available to the Discord conversation, including when desktop YOLO is on.
- DM and server history stay separate in memory. Maple keeps up to four delivered question and answer pairs per channel for up to 16 channels per listener session. Restarting the listener clears that history.
- In desktop chat try `Discord status`, `Discord channels`, `Discord read #general 3`, `/discord` or `/web`. To draft a post use `/discord send`. Maple looks up the destination without the draft, then asks you to review the server, channel, IDs and text even in YOLO mode. **Decline** cancels the post. If delivery is uncertain, check the channel before retrying.
- The existing public web helper checks URLs, DNS addresses and redirects. Use non-sensitive searches and public URLs without credentials.

## Try it without changing your desktop setup

Double-click `bin\Blood\MapleBarPreview.exe` or extract the preview ZIP and open its executable. The preview-only build has a dedicated entry point in `packaging\PreviewMain.blood`. Command-line arguments cannot switch it into the integrated mode.

For the equivalent developer command from the repository root in PowerShell 7 use the preview switch.

```powershell
& .\bin\Blood\MapleBar.exe --preview
```

The preview sits inside the current primary work area. Use **Exit preview ×** at the right of the top strip to close it. The leaf menu changes the preview theme, the right-hand clock opens the calendar and the upper sidebar button opens Maple AI. Try `/tool pc_status {}` to review a sample tool request, then decline it or approve once. Only **Attach to message** adds a result to the composer. Use the attachment label to reopen it or × to detach.

Preview and probe modes use sample events, tasks, notes, file and clipboard previews, and chat replies. They still show live system meters. They skip real saves, provider calls, shell reservations, desktop hotkeys, preference writes, system themes and launches. A simulated save displays a notice. Closing the preview discards changes. The developer command uses a console. The portable build uses the Windows GUI subsystem when MSVC editbin is available.

**Keep the switch.** Launching without arguments or with `--desktop` starts the integrated mode, which shares the original application's preferences, shell edges, theme integrations, named handles and account configuration. The `--exit` command can signal the installed app. Neither is part of the preview workflow.

In the portable preview, open `/connections`, choose **API** and select **Test sample**. The fields are read-only, and the result is simulated. Escape returns to the previous screen.

## Try a two-step task

1. Open Maple AI and choose **Settings**. Read how the mode works and choose **Turn on YOLO**. This affects new requests across the preview chats.
2. Send `Compare PC status and running apps` exactly as shown. The preview runs two simulated tools and summarizes the sample app.
3. Enter `/usage` to see request time, time to first text and total tool time. The preview replies in a single batch, so no generation rate is shown. In the integrated build provider timing takes priority. A stream estimate requires at least three batches spanning 250 ms and excludes the first batch. The average divides total measured tokens by their combined generation time. A tilde marks an estimate.
4. Click **YOLO** in the header to restore review. Send `Check my PC status` to see a single approval request. Decline to cancel it.
5. In a fresh conversation use **Check this PC**, **Review my notes**, **Plan my day** or **Check my inbox**. The last two depend on panel height and the corresponding bridge tools. A shortcut leaves the current draft and attachment alone.

## Search commands

1. Leave a draft in Maple AI. Press **Ctrl+K** or **Ctrl+/** in the composer to open the full palette. **Tools** opens the action list directly. Type a slash at the start of a message for inline suggestions.
2. Type `/mail rec`, press **Tab** to complete it and **Enter** to open the form. In the preview, enter `0` to see the range check, then `5` to review the request. Approving shows a simulated message. Escape closes the result and your original draft remains.
3. Try `/calendar new` to prepare an event or `/notes new` for a note. Use the arrow keys, Page Up, Page Down or the mouse wheel to browse results. In a form, Tab changes fields, Page Up and Page Down change pages, and Ctrl+Enter submits the fields. Escape cancels. A double slash in chat sends a literal slash.

The browser includes 102 top-level commands and groups. The isolated preview offers 78 action choices including 26 GPU and two RAM commands. Integrated choices come from the active chat's tool list. Groups with no connected actions have an empty list. Tool forms check required fields, types, choices and supported bounds. Reopen a form if its catalog changes. Closing a window or submitting a bridge form for a write requires review even in YOLO mode.

The [SerumUI command palette, Kbd and Badge components](https://serumui.pages.dev/site/) inspired the layout and keyboard behavior. The [SerumUI project](https://github.com/rishabhx29/serumui) by Rishabh Tripathi and contributors is MIT licensed. Maple implements the patterns with its own Blood code, Win32 edit controls and themed GDI renderer. The preview has no SerumUI runtime or `pkg/ui` dependency.

## Chat tool routing

- Type `/weather Toronto, ON` or open **Web → Weather**. Enter a city with an optional province, state or country. Maple sends the city to Open-Meteo geocoding and the matched coordinates to its forecast endpoint. Results show estimated current temperature, observation time and source. Explicit regions must match. The reader rejects missing, stale or implausible temperatures. It does not provide a daily forecast.
- Type `/ps Get-Date` or open **PC → PowerShell**. Review the entire script and working directory. Choose **Decline** to cancel. **Approve once** runs the script locally with your Windows permissions, including when YOLO is on. The optional directory defaults to your user profile. Scripts arrive through standard input with a limited environment and no PowerShell profile. The worker stops waiting after two minutes and retains the first 9,000 UTF-16 units of output. Check the outcome before retrying any interrupted change.
- REACH model `nemotron-cascade-3-30b-a3b` can request one native tool at a time. Maple ranks the currently registered tools by name, slash command, fields and description, returning up to six matches across tasks. Only a completed response with a valid call can become an action. One clean reply missing its required call can be retried before execution. A recovered write needs review. Interrupted calls never retry automatically.
- Short, explicit inbox and notes requests can select an available reader directly. Inbox requests default to five messages and accept 1–20. Automatic reviews check the folder, row count and distinct message IDs before sending a result. Exact weather and PC readings can be shown directly. Tool selection and internal call IDs stay out of subsequent requests.
- Other models continue to use Maple’s existing action format. A single complete DeepSeek Discord post can open the same channel lookup and approval screen. The Discord listener remains restricted to public web tools. The portable preview simulates both weather and PowerShell.

## Local tools

Use `/tools` to see the current catalog. Try `/pc notes`, `/pc folder`, `/pc window list` or `/tool pc_note {"title":"Idea","body":"Draft"}`. In the preview these use examples and temporary editors. Declining a request cancels it. Approved results stay local until attached and sent.

The integrated build limits file creation to a new .txt, .md, .csv or .json file in a Windows dialog. It checks the target process identity when acting on a window and reports an unconfirmed outcome if Windows does not show the requested state. Direct commands and their raw results stay out of later provider requests.

Review is the default. The integrated build reads the existing `YoloMode` preference. When enabled, new tool actions can change files or external services without another prompt. A model request or shortcut can send up to 9,000 UTF-16 code units per result to that provider. Direct commands keep results local. Maple pauses for repeated actions and after 12 steps. Stop discards late results. An action that already started may still finish. Check its outcome before retrying.

Use `/copy` or `/export` for the conversation with timing and tool status. Drafts, tool arguments and raw local results are excluded. Sent messages and model summaries can still contain private information. The preview shows the export in a local read-only view. The integrated app uses the clipboard.

## Local editor

1. In Maple AI, type `/open` to load the preview document, or `/editor` to start with an empty buffer. Each provider has its own in-memory document. Use the command field at the bottom of the editor, then press Enter or click **Apply**.
2. Try `/find Maple`, `/replace Maple => Blood` and `/undo`. Use **Share** to review a selection before attaching it. Escape returns to the chat. Use `/help` in the editor to see local commands. Ctrl+S invokes Save, Ctrl+F starts a search and F3 finds the next match.
3. For a sample writing request, select `Maple 🍁` and enter `/rewrite`. Review both fields and choose **Send**. The isolated preview uses a scripted reply. **Apply to editor** replaces only the original selection. A change to the document invalidates that button. Ctrl+Z undoes an applied edit.
4. Use `/history` to search messages and `/results` for completed tool results. Both accept an optional phrase, for example `/results pc_status`. A click opens a preview. Nothing is attached automatically.

The preview opens a built-in example. **Save does not write a file in the preview.** The integrated editor reads text files up to 1 MiB, preserves the original UTF encoding, byte order mark and consistent line endings, and checks the original bytes before replacing a file. Save As requires an unused file name. Mixed line endings and common credential files are rejected. A dirty editor asks before discarding changes. The editor is local until you choose Share and then send an attachment, or submit a writing request.

Writing commands include `/rewrite`, `/proofread`, `/explain`, `/summarize`, `/translate`, `/review`, `/shorten`, `/debug`, `/refactor`, `/tests` and `/convert`. Only the two reviewed fields accompany the editing instructions. Each request excludes previous messages, unrelated attachments and tools. Submitted text and replies are part of the conversation. Changes in the source field affect just that request and disable applying the reply directly to the original document.

## Pull requests and releases

1. Branch from the latest `main`, update the app version in `blood/package.blood` and the HTTP client in `blood/web.blood`, and open a pull request. Use an unused version for each release.
2. [Windows installer](https://github.com/falabellamichael/MapleBar/actions/workflows/maple.yml) builds the app, tests it, checks installation and rollback in a temporary folder and saves a downloadable test package. The physical audio check runs in the local build. Pull requests have read-only repository permissions.
3. Merge after the check passes. Administrators can explicitly bypass the merge gate when necessary. A push to `main` still rebuilds and retests the actual commit before publishing. Use **Run workflow** on `main` to retry an unpublished build.
4. GitHub publishes the ZIP and its checksum under the app version tag. The label uses UTC year/month/revision. For example, the first installer in December 2026 is **26/12/01**, written as **26.12.01** in the filename. The counter starts at 01 each month. Test runs do not reserve numbers. A published tag is never replaced.

## Build and verify

Use PowerShell 7.2+, the Blood 0.0.23 Windows toolchain and linker, the x64 MSVC tools and Windows SDK, .NET 10 with WPF and Node.js 24 with built-in SQLite. The script loads the local Blood environment and limits compiler concurrency. Start in the repository root on Windows with Git's standard line endings for the repair kit.

1. Download [Maple Bar Compact for Windows x64 from v0.3.3](https://github.com/falabellamichael/MapleBar/releases/download/v0.3.3/Maple-Bar-Compact-Windows-x64.zip). Check its SHA-256 against the [published checksums](https://github.com/falabellamichael/MapleBar/releases/download/v0.3.3/SHA256SUMS.txt).
2. Copy only `Maple Bar\Files\MapleGpu.exe` from the ZIP into `native\MapleGpu.exe`. The build and app check this helper against SHA-256 `8218e79ea2264e007a0fed87b68bb2c8a0ddc01fc2c76013f17cb1c66b0a2fe1`. Keep the binary out of Git.
3. Run the build and checks.

```powershell
& .\blood\Build.ps1
```

For incremental development use `-Dev -SkipArt` after a full build. Run a full build after artwork or palette changes. The script checks each command's result and runs the following steps.

1. Run Blood check, test and lint. Build the C# reference and export the existing visual assets, including all 31 calendar icons. The optional day argument in `LauncherArt.cs` keeps the normal current-day behavior.
2. Build `bin\Blood\MapleBar.exe`. Keep its adjacent Art directory, Maple Mono fonts, font license, `MapleDiscord.mjs`, `MapleWeb.mjs`, `MapleGpu.exe` and `DockRepair` together. The reference project is used for builds and checks. The native app uses Win32 and GDI directly.
3. Render 55 top strips, 22 sidebars, nine menus, the event editor and calendar under `bin\BloodProof`. Check the calendar across 11 themes and four display scales. Verify the bounds of the controls and scroll a long description to the end. Render home, chat, goals, diagnostics, usage, tool details, request details, document, command palette and tool form views at 360, 426 and 620 pixels. Also render pinned light chat at 481 pixels, completed tools, waiting messages, Radeon settings, memory, metrics and comparisons. Check menu targets, display sizes, a disposable UTF-16 document and an isolated browser database. Verify the source calendar and notes hashes remain unchanged.
4. Use the same Windows user to round-trip a disposable DPAPI notebook between C# and Blood. Compare all 11 generated RustyFiles settings files against the original and preserve independent customizations. Only the generated fixture path is accepted for mutable checks.
5. Test streaming and tool calls against an ephemeral loopback server and a synthetic subprocess. Run three hidden Win32 interaction sequences and check the work area and resource counts. Launch a visible preview on a separate test desktop, check window positions, open Tools, search, complete a command, edit a field, cancel, try Start draft with an existing message, inspect the helper files, check History and Usage, open Week, choose a free slot, set a duration, try the date picker, cancel the event, check the original chat draft, open a note and click Exit preview. The test never switches the user's display to that desktop.

6. Exercise the installed connector code with temporary profiles, a synthetic gateway, sample model replies, mocked channel operations and web results. Check the approval screen and decline the draft with YOLO enabled.
7. Compare Windows default output readings against `Speaker.cs` and test changes on a silent session owned by the reference process. Verify volume, mute, unmute and restoration. Exercise the Spotify protocol with a simulated player and synthetic catalog. If the existing connector is installed, run its server factory with a synthetic executor as well.
8. Start a simulated driver and benchmark in a disposable folder. Verify the fixed arguments, reset readback, complete scores, invalid records, cancellation, thermal stop and sensor timeout. The hidden UI test uses sample hardware, opens the new chat controls and declines tuning and workload requests. No real settings or GPU workloads are needed.
9. Exercise native discovery, fragmented calls, paired results, one retry and interruption against the loopback fixture. Run fixed local PowerShell checks for Unicode, the working directory, nonzero exit, output limits and cancellation. The UI checks decline a sample script and read sample weather while preserving a draft.
10. Build the preview-only entry point, use MSVC editbin if available, and repeat the separate desktop test with no arguments. The test checks that the preview process runs without a loaded CLR.

After the full build, run `& .\blood\Package-Preview.ps1` to archive the standalone preview and run the separate desktop check on the extracted copy.

For a short smoke test after a build use `& .\bin\Blood\MapleBar.exe --probe`. For direct compiler commands first run `& "$env:LOCALAPPDATA\Programs\Blood\env.ps1"` in that PowerShell process.

## Major checkpoint installation

The full optimized build also stages a Windows GUI executable, the existing AMD helper, two Node helpers, five RustyFiles repair files, 11 theme atlases, 11 taskbar palettes, 11 RustyFiles themes, two fonts and the font license in `bin\BloodDesktop`. The desktop GUI is tested in preview mode on a separate Windows desktop. Only a successful build produces the current manifest.

From the repository root, inspect the installed app with `& .\blood\Install-Checkpoint.ps1 -Inspect`. For a major checkpoint, `& .\blood\Install-Checkpoint.ps1 -Rebuild` runs the build and verification gates, then updates the existing per-user app. The installer checks hashes, detects visible drafts and dialogs, requests a normal close, backs up replaced files and preferences in `%LOCALAPPDATA%\MapleBar\Backups\Blood-<timestamp>`, and verifies the launched native process, bar, sidebar, pinned panel and Windows work area. It attempts to restore changed program files if startup verification fails.

The installer leaves the old managed runtime files, account files, unrelated helpers and shortcuts in place. Starting in 0.5.0 the installed bar also reports whether it has active requests, hidden drafts, unsaved documents or a Discord reply in progress. The installer defers while that flag is set. Conversations are in memory and do not survive restart. The rollback copy of the previous executable belongs in the original program folder with its matching support files.

## Checking tool failures in 0.11.1

1. In **Settings → Connections & desktop**, check the Vivaldi bridge. If tab requests time out, open the **Vivaldi AI Panel** extension or use **Reconnect**. A paired local bridge can still be waiting for the browser.
2. For a linked Proton inbox, keep **Proton Mail Bridge** running and signed in. The Proton Mail desktop reader alone does not provide the mailbox connection. Ask **Check my mail**. Review mode stops on the proposed action. YOLO can run the requested read and submit the result for a summary.
3. Ask **What tabs are open in Vivaldi?** or **What is on my calendar today?**. Single-day reads use local midnight to the following midnight. A local calendar copy can omit Google changes. A saved Google grant alone does not verify live access. If the calendar helper reports a permission failure, sign in again through the existing Google Calendar helper before relying on live search or edits.
4. Open **Usage → Tools** for timing and **Details** for the selected result. After a restart, the installed desktop keeps a short status history in `%LOCALAPPDATA%\MapleBar\tool-status.log`. It records local time, provider, tool name, mode, elapsed milliseconds and outcome, or a rejected proposal or failed follow-up. Maple starts a fresh file when the next line would exceed 64 KiB. Arguments, results, messages and raw exceptions are excluded. The isolated preview skips this log.

Maple sets `tool_choice` to `none` on text-mode REACH requests. This keeps the gateway from performing its own personal tool calls before Maple can apply the local approval rules. The separate native Nemotron route still supplies its explicit function choices. Browser images require an image viewer. This version of text chat reports image-only replies as unsupported.

## Files changed for 0.11.1

All paths are relative to `blood`.

| Files | Change |
| --- | --- |
| `chat.blood`, `providers.blood`, `discord_check.blood`, `TestBridge.mjs` | Disable gateway tool selection for text-mode REACH, verify the request body and limit standalone follow-ups to their own turn. |
| `chat_view.blood`, `intent.blood`, `native_reads.blood`, `tool_run.blood` | Recognize explicit read requests across chat models, preserve approval, validate inbox counts and label cached calendar results. |
| `intent_tests.blood`, `native_check.blood` | Exercise tab questions, approval, isolated follow-ups and inbox totals. |
| `tools.blood`, `event_save.blood` | Check structured bridge failures and show recovery guidance for browser, mail, calendar and device errors. |
| `tool_status.blood`, `events.blood` | Save a bounded log with allowlisted outcomes and tool names only in installed mode. |
| `tool_audit.blood`, `routing_fixture.blood` | Extend `--audit-catalog` to validate native arguments and simulate text proposals, approval, bridge request construction and result handling in manual and automatic modes. No actions run. |
| `package.blood`, `web.blood` | Identify 0.11.1 in the project and HTTP client. |
| `README.md` | Document recovery, test coverage and the status log. |

## Files changed for 0.11.0

| File | What changed |
| --- | --- |
| `blood/usage.blood` | Groups requests by model and computes token totals, missing counts, time and weighted speed. Serializes aggregate measurements. |
| `blood/usage_view.blood` | Draws the usage dashboard and handles tabs, paging, exports and returning to History. |
| `blood/inspection.blood` | Shows request and tool details, separates private text from metadata and supports discarding a stored result. |
| `blood/chat.blood` | Stores the selected model, context counts, numeric request records and reply click targets. |
| `blood/timing.blood` | Counts prompt characters and messages in the same pass. |
| `blood/providers.blood` | Carries request measurements from the worker to the active chat. |
| `blood/native_route.blood` | Records the timing and context of each provider call during discovery, execution, recovery and follow-up. |
| `blood/conversation.blood` | Uses the same measurements for the status summary, activity log and JSON transcript. |
| `blood/tool_run.blood` | Retains the origin of approved actions, their runner and local arguments, and flags linked result copies. |
| `blood/review.blood` | Links the review window to its corresponding recorded result. |
| `blood/chat_commands.blood` | Opens the new usage page and connects tool and request details to the read-only viewer. |
| `blood/chat_controls.blood` | Shows Ctrl+U and Usage when the conversation has messages and the context row is clear. |
| `blood/chat_history.blood` | Links the active history search to Usage and identifies the selected result when discarding. |
| `blood/chat_view.blood` | Collects request measurements and handles the dashboard, shortcuts and click targets. |
| `blood/transcript.blood` | Shows clickable reply speed or Details and makes completed, failed and discarded actions inspectable. |
| `blood/panel.blood` | Routes keyboard focus to the dashboard. |
| `blood/usage_check.blood` | Tests aggregation, exports, privacy, navigation, copying and discarding with synthetic data. Renders the new pages at three widths. |
| `blood/events.blood` and `blood/check.blood` | Run the desktop and visual checks as part of the build. |
| `blood/slash_catalog.blood` and `blood/hardware_check.blood` | Restore the older `/gpu set reset` spelling. Both spellings bind to the same confirmation form. Test routing without running a reset. |
| `blood/TestBridge.mjs` and `blood/routing_fixture.blood` | Supply and check per-call measurements across a seven-request test server sequence. |
| `packaging/BloodPreview.cs` | Exercises History, Usage and the activity log with an unsent draft on a separate desktop. |
| `blood/package.blood` and `blood/web.blood` | Identify 0.11.0 in the package and web client. |
| `blood/README.md` and `blood/Preview.txt` | Explain how to review timing and manage private tool results. |

## Files changed for 0.10.0

| File | What changed |
| --- | --- |
| `blood/calendar_month.blood` | Lays out the month header, six date rows, markers, multi-day bars and overflow indicators. Shares the grid with the date picker. |
| `blood/calendar_timeline.blood` | Draws the agenda, active event, time and location labels, page controls, empty states and scrollable details. |
| `blood/calendar_week.blood` | Maps seven days to hours, groups conflicting blocks and turns a click on free time into a draft. |
| `blood/calendar_shell.blood` | Fits the views to the available space, updates time, and draws the view switch and calendar shortcuts. |
| `blood/calendar_view.blood` | Keeps the selected day, active view and detail position together across navigation. |
| `blood/calendar_input.blood` | Routes keyboard and wheel actions to the grid, agenda or open details. |
| `blood/panel.blood` | Handles the Calendar sidebar title, day icon, pointer targets and hover feedback. |
| `blood/desktop.blood` | Keeps the pinned date and time current and updates calendar popup drawing. |
| `blood/menus.blood` | Gives the clock popup more room on large screens and limits it to the available height. |
| `blood/organizer.blood` | Shares sample events with the preview, refreshes changed periods and routes new drafts. |
| `blood/events.blood` | Dispatches input and adds calendar interactions to the desktop checks. |
| `blood/event_editor.blood` | Arranges event fields, date buttons, switches and duration shortcuts, with defaults from the chosen slot. |
| `blood/editor.blood` | Routes native field input and hides the fields while a date picker is open. |
| `blood/event_dates.blood` | Selects start and end dates and calculates the end of a timed event. |
| `blood/calendar_check.blood` | Renders sample calendars at different scales and checks target bounds and long descriptions. |
| `blood/calendar_probe.blood` | Exercises the calendar, event draft, date picker and return to a chat draft on a hidden desktop. |
| `blood/check.blood` | Runs the calendar rendering checks and validates end times across a leap-day boundary. |
| `packaging/BloodPreview.cs` | Checks the visible Week view, slot selection, duration, date picker and draft preservation on a separate Windows desktop. |
| `blood/package.blood` and `blood/web.blood` | Identify version 0.10.0 in the package and web requests. |
| `blood/README.md` and `blood/Preview.txt` | Document calendar use, verification and the isolated preview. |

## Files changed for 0.9.0

The following files are under `blood` except where a relative path is shown. The final two rows cover the separate Windows test harness and repair kit.

| Files | Purpose |
| --- | --- |
| `goal_view.blood`, `conversation.blood` | Edit a provider's goal, pause and resume it, and prepare a draft while preserving existing text. |
| `chat_commands.blood`, `chat_controls.blood`, `chat_view.blood`, `panel.blood` | Connect the settings, diagnostic and goal controls to native layout, mouse, keyboard and focus handling. |
| `diagnostics.blood`, `chat.blood`, `connections.blood` | Show model and tool counts, browser names, Discord status and helper file presence. Populate the sample connection's browser list. |
| `catalog.blood`, `providers.blood`, `tools.blood`, `review.blood`, `routing_fixture.blood`, `web.blood` | Distinguish empty lists from bridge failures, keep only names for offline reference and reject unavailable actions. Exercise the loopback catalog and update the client version. |
| `slash_catalog.blood`, `serum.blood` | Register the diagnostics command and test wraparound using the current menu length. |
| `theme_status.blood`, `appearance.blood`, `windhawk.blood`, `sampler.blood` | Compare enabled settings on a worker, verify the RustyFiles marker and report drift. |
| `main.blood`, `desktop.blood`, `events.blood`, `menus.blood` | Expose the status command, connect repair controls and receive worker reports. |
| `dock_kit.blood`, `Build.ps1`, `Install-Checkpoint.ps1` | Verify and stage the five repair files and check desktop geometry when window scaling converges after restart. |
| `check.blood`, `command_probe.blood` | Render the new controls and check tool names, draft protection, cancellation and theme behavior on disposable data. |
| `package.blood`, `Preview.txt`, `README.md` | Update the version, test instructions and guide. |
| `../packaging/BloodPreview.cs` | Exercise goal editing and diagnostics through a visible preview on a separate desktop. |
| `../repair/RustyFiles/Repair Maple Dock.cmd` | Correct the displayed portable version to 1.3.4 to match the existing repair script. |

## Files changed for 0.8.0

All files below are under `blood`. Run `& .\bin\Blood\MapleBar.exe --audit-catalog` from the repository root to check names, schemas and slash paths against the active local bridge. This diagnostic lists counts and timing. It calls only the health and catalog endpoints. A zero bridge count means that only local tools were verified.

| Files | Purpose |
| --- | --- |
| `native_call.blood`, `native_route.blood`, `native_reads.blood`, `tool_search.blood` | Validate native function calls, select candidate tools, pair results and verify standalone inbox reads. |
| `stream.blood`, `providers.blood`, `chat_view.blood`, `intent.blood`, `tool_run.blood` | Connect chat and worker state, distinguish null finishes, pause recovered writes and keep exact readings local. |
| `discord_markup.blood`, `discord_chat.blood`, `tools.blood` | Normalize a single Discord draft, hide incomplete markup and validate the catalog entries. |
| `weather.blood`, `powershell.blood`, `discord_actions.blood`, `review.blood` | Add the two workers, construct the limited Windows environment and present complete approvals. |
| `chat_commands.blood`, `slash_catalog.blood`, `slash_fields.blood`, `slash_form_view.blood` | Connect both shortcuts, show the full multiline script and verify approval text. |
| `native_check.blood`, `routing_fixture.blood`, `TestBridge.mjs`, `main.blood`, `web.blood` | Exercise native routing over loopback, add catalog and PowerShell diagnostics and update the HTTP version. |
| `check.blood`, `events.blood`, `command_probe.blood`, `hardware_probe.blood`, `Build.ps1` | Render forms at three sizes, extend the hidden desktop check, share click handling and run the script checks. |
| `package.blood`, `Preview.txt`, `README.md` | Record the version, explain the controls and document test boundaries. |

## Files changed for 0.7.0

Paths are relative to `blood/` except for `packaging/PreviewMain.blood`.

| Files | Purpose |
| --- | --- |
| `chat_controls.blood`, `transcript.blood`, `shortcuts.blood` | Draw the responsive header, provider tabs, home page, message bubbles, tool results, waiting states and composer. |
| `chat.blood`, `chat_view.blood`, `panel.blood`, `chat_commands.blood` | Connect the new controls, hit targets, draft-safe navigation, settings and hardware panel. |
| `hardware_panel.blood`, `hardware_view.blood` | Load readings on a worker, show tabs and charts, and open the appropriate tool forms. |
| `hardware_commands.blood`, `hardware.blood`, `hardware_native.blood` | Recognize and normalize requests, read the SMBIOS module table, open Ryzen Master on request and verify pinned helpers through Windows CNG. |
| `gpu_scores.blood`, `gpu_runner.blood` | Read existing scores, evaluate sensor traces and execute the guarded fixed Vulkan workload. |
| `tools.blood`, `slash_catalog.blood`, `slash_fields.blood`, `tool_run.blood`, `review.blood` | Advertise commands and enforce validation and approval before action. |
| `discord_actions.blood`, `providers.blood`, `automation.blood` | Dispatch local commands to the worker and return results to the requesting chat or hardware panel. |
| `main.blood`, `sampler.blood`, `startup.blood`, `package.blood`, `web.blood`, `packaging/PreviewMain.blood` | Add Windows services, wire the diagnostic and fixture commands, and identify the release. |
| `hardware_check.blood`, `hardware_probe.blood`, `TestHardware.mjs`, `events.blood`, `check.blood` | Exercise chat and hardware paths, rejection, guardrails and offscreen renderings. |
| `Build.ps1`, `Install-Checkpoint.ps1`, `Preview.txt`, `README.md` | Test and stage the approved AMD helper, verify desktop deployment, and document installed and sample behavior. |

## Files changed for 0.6.0

Paths are relative to `blood/` except for the build-only files in `packaging/`.

| Files | Purpose |
| --- | --- |
| `core_audio.blood`, `audio.blood` | Use Windows Core Audio, match sessions by process, validate volume controls and verify readback. |
| `media_commands.blood`, `spotify.blood`, `spotify_pipe.blood` | Recognize mixer and player requests, verify the target, and talk to the installed Spotify server over a private pipe. |
| `tools.blood`, `slash_catalog.blood`, `slash_fields.blood`, `chat_commands.blood`, `chat_view.blood` | Register the actions, validate forms and provide the command help. |
| `discord_actions.blood`, `discord_tools.blood`, `providers.blood`, `review.blood`, `tool_run.blood` | Reuse the existing helper queue for local actions, keep calls off the UI thread and display readable player results. |
| `main.blood`, `startup.blood`, `sampler.blood`, `package.blood`, `web.blood`, `packaging/PreviewMain.blood` | Wire the native mixer service at startup and identify the release. |
| `media_check.blood`, `TestSpotify.mjs`, `events.blood`, `check.blood`, `Build.ps1` | Exercise the audio form, player results and queue controls, run offline tests and render samples. |
| `packaging/BloodAudio.cs`, `packaging/BloodReference.cs`, `packaging/BloodReference.csproj` | Verify the silent test session with the original C# mixer. |
| `README.md`, `Preview.txt` | Document installed and simulated controls. |

## Files changed for 0.5.0

All paths below are relative to `blood/`.

| Files | Purpose |
| --- | --- |
| `discord_listener.blood`, `discord_chat.blood`, `discord_tools.blood`, `discord_actions.blood` | Manage the paired listener, per-channel conversations, web policy, connector calls and verified destinations. |
| `chat.blood`, `chat_view.blood`, `providers.blood`, `sampler.blood`, `events.blood` | Select a model per request, keep Discord separate from desktop tools and handle updates off the UI thread. |
| `connection_view.blood`, `connections.blood`, `tools.blood`, `slash_catalog.blood`, `slash_fields.blood`, `automation.blood`, `tool_run.blood`, `review.blood` | Add the replies switch, commands, field validation, channel lookup and mandatory approval. |
| `win.blood`, `desktop.blood`, `package.blood`, `web.blood`, `Install-Checkpoint.ps1` | Expose update and listener status without chat text, check active work, and identify this release. |
| `main.blood`, `discord_check.blood`, `TestDiscord.mjs`, `Build.ps1`, `Preview.txt`, `README.md` | Run the offline checks, package the existing helpers and document installation and preview use. |

## Files changed for 0.4.1

| Files | Change |
| --- | --- |
| `blood/credential_store.blood`, `blood/connection_check.blood`, `blood/connections.blood`, `blood/connection_view.blood` | Verify provider access, manage protected keys and present the settings controls. |
| `blood/providers.blood`, `blood/web.blood`, `blood/organizer.blood`, `blood/automation.blood` | Route checks to the worker, reconnect Vivaldi and keep results out of chat history. |
| `blood/chat.blood`, `blood/chat_commands.blood`, `blood/chat_view.blood`, `blood/editor.blood`, `blood/panel.blood`, `blood/desktop.blood` | Add the settings screens, masked key input, lifecycle and focus handling. |
| `blood/slash_catalog.blood`, `blood/serum.blood`, `blood/slash_input.blood`, `blood/document_input.blood` | Add the connections command and isolate keyboard tests from physical modifiers. |
| `blood/check.blood`, `blood/events.blood`, `blood/TestBridge.mjs`, `packaging/BloodReference.cs`, `packaging/BloodPreview.cs` | Test the controls, loopback verification and protected key exchange with C#. |
| `blood/package.blood`, `blood/Build.ps1`, `blood/Install-Checkpoint.ps1`, `blood/Preview.txt`, `blood/README.md` | Version, stage, install and document the native checkpoint. |

## Files changed for the 0.4.0 command palette

| File | Change |
| --- | --- |
| `blood/serum.blood` | Draws the palette, badges and keycaps and keeps navigation and hit targets aligned. |
| `blood/slash_catalog.blood` | Maps the original command names and current tool actions and ranks search matches. |
| `blood/slash_input.blood` | Handles search, mouse selection, completion and keyboard shortcuts. |
| `blood/slash_fields.blood`, `blood/slash_form_view.blood` | Bind typed arguments and manage paged native text fields, review and cancellation. |
| `blood/chat.blood`, `blood/chat_commands.blood`, `blood/chat_view.blood`, `blood/panel.blood` | Store palette and form state, dispatch commands, paint the panel and restore focus. |
| `blood/document_input.blood` | Preserves meaningful spaces in editor command arguments. |
| `blood/catalog.blood`, `blood/tools.blood`, `blood/review.blood` | Track catalog revisions, carry input schemas forward and reject a changed schema before execution. |
| `blood/shortcuts.blood` | Supplies typed calendar and mail fixtures for the isolated preview. |
| `blood/drawing.blood`, `blood/package.blood` | Bind and allowlist GDI RoundRect and set the package version. |
| `blood/check.blood`, `blood/events.blood`, `blood/startup.blood` | Exercise the new views at three widths, test keyboard and mouse interactions, and identify failed phases. |
| `packaging/BloodPreview.cs` | Test a visible search, form and restored draft inside the preview's private Windows desktop. |
| `blood/Preview.txt`, `blood/README.md` | Explain the command workflow, preview restrictions and design credit. |

## Source map

| Area | Files under blood |
| --- | --- |
| Native windows, layout, desktop shell, input and scheduling | main, startup, win, shell, layout, desktop, events, panel, sampler, preview |
| Themes, menus and local meters | drawing, atlas, themes, strip, menus, history, metrics |
| Preferences and external theme synchronization | settings, rusty, appearance, windhawk |
| Calendar | agenda, calendar_shell, calendar_month, calendar_week, calendar_timeline, calendar_view, calendar_input, calendar_check, calendar_probe |
| Notes, tasks, calendar data and editors | vivaldi, organizer, notebook, editor, event_editor, event_dates, event_save |
| Conversations and transport | chat, chat_controls, transcript, chat_view, chat_commands, conversation, catalog, providers, stream, web, bridge |
| Command search, keycaps, badges and tool forms | serum, slash_catalog, slash_input, slash_fields, slash_form_view |
| Local documents, Windows controls and action review | attachments, documents, direct, windows, tools, review |
| Discord and public web | discord_actions, discord_chat, discord_listener, discord_tools, discord_check, TestDiscord.mjs |
| Hardware and benchmarks | hardware, hardware_native, hardware_commands, hardware_panel, hardware_view, hardware_check, hardware_probe, gpu_runner, gpu_scores, TestHardware.mjs |
| Windows audio and Spotify | audio, core_audio, media_commands, spotify, spotify_pipe, media_check, TestSpotify.mjs |
| Chat shortcuts, action checks, automation and measurements | shortcuts, intent, intent_tests, tool_run, automation, timing |
| Usage and inspection | usage, usage_view, inspection, usage_check |
| Local editor, writing and history | document_buffer, document_commands, document_file, document_input, document_view, writing, chat_history |
| Checks, packaging and comparison fixtures | check, desktop_tests, measure, Build.ps1, Package-Preview.ps1, Preview.txt, Fixture.mjs, TestBridge.mjs, TestAdapter.mjs, Measure.ps1 |

Native sources use the `.blood` extension. The build-only reference, art exporter and preview verifier live in `packaging\BloodReference.csproj`, `BloodReference.cs`, `BloodArt.cs` and `BloodPreview.cs`.

## Remaining work toward full feature parity

- Compare native routing with additional provider streams and longer multi-step requests. Recheck command metadata when the paired bridge changes.
- Check the optional RustyFiles repair on a compatible disposable installation and finish live service verification. Real Radeon writes and the live workload remain untested in Blood. Real Spotify playback and remote device writes have only been exercised with simulated players.
- Exercise the remaining real provider and shell integrations. Check multi-monitor behavior, theme changes across more machines and restoration after exit. Verify native setup and first launch on a separate clean Windows machine.

The build and synthetic checks run separately from installation. They do not establish real account access, message delivery or calendar delivery.
