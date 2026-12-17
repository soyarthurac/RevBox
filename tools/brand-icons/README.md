# Brand icons for shortcuts

`agent/RevBox.Agent/brand-icons.json` holds the logos the agent shows on a shortcut that opens a well-known app or site
(VS Code, Chrome, Firefox, Spotify, YouTube, Discord, Steam…) when the program has no icon of its own to read. Each entry
says which commands, addresses and key names it matches; the first match in the list wins, so put the more specific
entry first (YouTube Music before YouTube).

To add or change a brand, edit the list in `build.py` and rebuild the file:

```
npm pack simple-icons devicon
mkdir si dv && tar xzf simple-icons-*.tgz -C si && tar xzf devicon-*.tgz -C dv
python3 tools/brand-icons/build.py si/package dv/package agent/RevBox.Agent/brand-icons.json
```

The logos come from [Simple Icons](https://simpleicons.org) (CC0) and [Devicon](https://devicon.dev) (MIT). They are
trademarks of their owners, used only to show which app a shortcut opens; see THIRD-PARTY-NOTICES.txt.

Some apps (Microsoft To Do, Teams, Outlook, Word, Excel, PowerPoint, OneNote, OneDrive, Edge, Copilot, Loop, Microsoft 365,
Microsoft Store, Windows Terminal, Xbox) have no logo in those sets. For them `build.py` draws RevBox's own plain mark
(`my:` entries: a letter or a simple symbol on the app's colour), not the company's logo. A user can still upload any
image for a shortcut in Settings.
