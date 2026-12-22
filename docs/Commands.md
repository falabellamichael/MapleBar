# Maple AI command guide

Type `/` in chat or press **Ctrl+/** in the editor. You can also choose **PC tools → Slash commands**. The palette shows commands as you type. Use ↑ and ↓ to browse, **Tab** to complete, **Enter** to choose and **Esc** to dismiss. Use `//` for a message that begins with a literal slash.

Maple has **100 top-level commands**. The 19 workspace commands, 40 editor commands, 22 assistant commands, 17 tool menus and two direct shortcuts are listed below. Individual tool actions are counted separately.

<p>
  <img src="images/commands-spotify.png" height="520" alt="Spotify actions in the Maple AI composer">
  <img src="images/commands-volume.png" height="520" alt="Volume and device fields on a narrow panel">
</p>

## Workspace

| Purpose | Commands |
|---|---|
| Goals and next steps | `/goal` `/continue` |
| Open a view | `/editor` `/help` `/chat` `/hardware` |
| Manage the current conversation | `/new` `/usage` `/history` `/results` `/copy` `/export` |
| Choose a provider or model and check connections | `/provider` `/model` `/settings` `/refresh` `/status` |
| Inspect or remove context | `/attach` `/detach` |

Try `/goal Finish the project README` and then `/continue`. An active goal accompanies regular requests for this provider chat. Use `/goal start` to prepare the next message, `/goal pause` to suspend the goal, `/goal resume` to reactivate it, `/goal done` to mark it complete or `/goal clear` to remove it. A goal never starts a background job. Messages already sent stay in the conversation.

Use `/history release` to filter messages, or `/results` to revisit local tool output. `/copy` and `/export` put text and JSON respectively on the Windows clipboard. `/attach` lets you inspect an attachment or pick a file. `/new` asks before clearing this provider's chat.

## Local editor

| Purpose | Commands |
|---|---|
| Document and undo history | `/blank` `/open` `/save` `/saveas` `/revert` `/undo` `/redo` |
| Search and navigate | `/find` `/findnext` `/findprev` `/replace` `/replaceall` `/goto` `/selectall` `/selectline` |
| Edit lines | `/duplicate` `/deleteline` `/moveup` `/movedown` `/indent` `/outdent` `/comment` `/uncomment` |
| Transform text | `/uppercase` `/lowercase` `/titlecase` `/sort` `/sortdesc` `/unique` `/trim` `/unblank` `/join` `/split` |
| JSON, display and statistics | `/json` `/minify` `/wrap` `/stats` |
| Insert or share text | `/insert` `/append` `/share` |

1. Open `/editor`. Type or paste text, or use **Ctrl+O** for a UTF text file up to 1 MiB. Use **Ctrl+S** to save or **Ctrl+Shift+S** to save a copy. Maple checks whether the original changed on disk.
2. Press **Ctrl+/** and enter `/find TODO`, `/replaceall TODO => DONE` or `/goto 12`. Find and replace use exact, case-sensitive text. **F3** and **Shift+F3** navigate results.
3. Select text for a scoped change. `/json` formats the selection or the document. `/comment #` uses a custom prefix. `/split ,` separates comma-delimited text. Use **Ctrl+Z** and **Ctrl+Y** for undo and redo.
4. `/share` previews selected text or the current document. Attaching and sending are separate steps. Select an excerpt of at most 9,000 characters for sharing.

One document per provider chat stays in memory when you close the panel. Save your changes before quitting Maple. Mixed line endings, binary files, invalid text encodings and common credential file extensions are rejected.

## Assistant drafts

| Purpose | Commands |
|---|---|
| Revise prose | `/rewrite` `/proofread` `/simplify` `/expand` `/shorten` `/translate` |
| Understand material | `/ask` `/explain` `/summarize` `/review` `/compare` `/critique` `/extract` |
| Organize ideas | `/outline` `/brainstorm` `/plan` |
| Work with code | `/debug` `/refactor` `/tests` `/document` `/optimize` `/convert` |

Select text and try `/rewrite Make this friendlier`. Check the instructions and the source before sending. Without a selection, the source defaults to the open document if it fits. You may type a new source instead. Existing chat attachments and history stay out of the editor request. Tool calls are disabled for this request.

**Apply to editor** replaces the original selection or document if the reviewed source matches it and the document has stayed unchanged. It creates an undo step. Save separately when ready.

## Tool menus and shortcuts

Use `/tools` to search the current catalog, including raw tool names. The 16 other menus are listed below. Type a menu name such as `/spotify` to open it. Click an action to see the argument form and its required fields. Type a complete command and press **Enter** to dispatch it directly with the current review settings.

- `/spotify search jazz` searches the catalog. `/spotify volume 35` sets Spotify volume. `/spotify queue-move 1 3` supplies two queue positions.
- `/pc status` requests a snapshot. `/gpu last` reads a saved score. `/gpu benchmark` runs the GPU-only benchmark.
- `/mail list-messages {"folder":"INBOX","limit":5}` passes named arguments. Use the form when a tool needs several fields. Arrays and objects use JSON.
- The two direct shortcuts are `/weather Ottawa` for `/web weather` and `/ps Get-Date` for `/pc powershell`.

| Menu | Subcommands in the expanded catalog |
|---|---|
| `/spotify` | `now`, `devices`, `search`, `queue`, `play`, `pause`, `resume`, `next`, `previous`, `volume`, `seek`, `transfer`, `shuffle`, `repeat`, `speed`, `queue-add`, `queue-move`, `queue-remove` |
| `/discord` | `status`, `servers`, `channels`, `read`, `send` |
| `/pc` | `status`, `apps`, `launch`, `powershell` |
| `/audio` | `status`, `volume`, `mute`, `unmute` |
| `/gpu` | `status`, `benchmark`, `last`, `compare`, `check min`, `set min`, `check max`, `set max`, `check voltage`, `set voltage`, `check power`, `set power`, `check preset`, `set preset`, `check auto`, `set auto`, `check reset`, `reset`, `check vram`, `set vram`, `check timing`, `set timing`, `check zero`, `set zero`, `check fan`, `set fan` |
| `/ram` | `status`, `open` |
| `/window` | `list`, `focus`, `minimize`, `maximize`, `restore`, `close` |
| `/files` | `open`, `list`, `save` |
| `/clipboard` | `read`, `write` |
| `/notes` | `list`, `new` |
| `/calendar` | `new`, `status`, `search`, `get`, `create`, `update`, `delete`, `list`, `events` |
| `/mail` | `list-folders`, `list-messages`, `get-message`, `search-server`, `thread`, `list-drafts`, `find-attachments`, `read-attachment`, `contacts`, `counts`, `digest`, `reply`, `forward`, `mark-read`, `mark-unread`, `flag`, `unflag`, `move`, `archive`, `delete`, `save-draft`, `update-draft`, `delete-draft`, `send-draft`, `create-folder`, `rename-folder`, `apply-label`, `remove-label`, `get`, `recent`, `search`, `send` |
| `/vivaldi` | `close-tab`, `back-tab`, `forward-tab`, `duplicate-tab`, `reload-tab`, `list-tabs`, `open-tab`, `navigate`, `switch-tab`, `read-page` |
| `/edge` | `list-tabs`, `open-tab`, `navigate`, `switch-tab`, `close-tab`, `read-page`, `screenshot` |
| `/mobile` | `list-tabs`, `open-tab`, `navigate`, `switch-tab`, `close-tab`, `read-page`, `screenshot` |
| `/web` | `search`, `fetch`, `weather` |

The menus reflect the local tool definitions and the current bridge. Browser, mobile, calendar and mail entries vary by connection. Use `/refresh` after connecting a bridge. Local adapters still require their corresponding apps or services. See [connection setup](../README.md#connect-your-apps).

**Review and privacy.** A slash tool goes directly to the selected tool. The language model does not choose or execute it. Review mode asks before the call. YOLO can execute a complete command immediately. PowerShell, Discord posts, Radeon writes, closing windows and bridge actions without read-only metadata still require confirmation. Requests go to the selected service as needed. Results stay local until you choose to share them with a model. Check conversation exports and previews before sharing.
