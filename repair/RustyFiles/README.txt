Maple Bar | RustyFiles theme repair for Windows x64

This optional MapleBar modification is for portable RustyFiles running
beside Windows Explorer. It restores live palette switching in open file
windows, fixes menu contrast and keeps dock artwork legible. It does not
install RustyFiles, replace Windows Explorer or change automatic updates.

Start with a standard portable installation in
%LOCALAPPDATA%\Programs\RustyFiles. Turn on Maple's RustyFiles sync and
set One bar as described in the MapleBar README.

1. When Maple reports missing support, choose Repair RustyFiles themes
   in the Maple menu. The helper checks your current release.
2. For the supported 1.3.4 build it can request the matching unsigned
   MapleBar modification from the v0.3.3 GitHub release and verify the
   executable's SHA-256. To work offline, download the separate repair ZIP
   first, verify its SHA-256 against SHA256SUMS.txt, extract all files and
   run Repair Maple Dock.cmd from that folder. Keep Payload beside the
   launcher. Do not launch the executable in Payload yourself.
3. Save work and finish file transfers. Type YES to restart RustyFiles and
   its dock. Any other answer cancels before replacement. Maple stays open.
   In an already repaired install the helper exits without a restart.
4. Keep a file window open and select Tokyo Night, then Pepsi Light in Maple.
   Right-click an empty area. The menu should use navy text on pale blue.

The original executable is saved under
%LOCALAPPDATA%\MapleBar\DockRepair\backup-<version>-<id>.
The helper changes only current\rustyfiles.exe in the portable installation.
For manual recovery, quit RustyFiles and its dock, check the installed
version and restore the original executable from the matching backup.
Never restore an older executable over a newer version. Remove the
SyncRustyFiles value in HKCU\Software\MapleBar to stop Maple theme sync.

RustyFiles updates can replace the modification. Maple checks for a marker
about every 20 seconds while sync is enabled. The 1.3.5 repair uses BUILD
the first time. Later repairs of the same stock release can reuse the tested
local build. Newer releases may require a new patch. If the patch no longer
fits, check for a Maple update. BUILD uses Git, Rust 1.100.1 and Windows C++
build tools. It runs the matching upstream source, applies the bundled
patch and checks the theme and icon tests. Allow 20 minutes or more.
A missing release, a changed source layout or a failed test stops repair.
If local policy blocks PowerShell, keep the stock app and reopen file windows
after changing themes. Do not change security policy to run the helper.

Based on RustyFiles v1.3.4 and v1.3.5 by gelenmedya under the MIT license.
https://github.com/gelenmedya/rustyfiles/tree/2b7940947639e814be8354182bf47145d4df56d2
https://github.com/gelenmedya/rustyfiles/tree/f64254b4266e63ea3f983492613996b239dc37a7
Maple changes are provided in RustyFiles-Maple-appearance.patch.
Source and releases at https://github.com/falabellamichael/MapleBar
