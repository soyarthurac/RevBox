# Files: send between the phone and the computer

The **Files** widget (Computer) moves photos, files, text and links between the phone and the computer over the
same USB or paired Wi-Fi link the panel already uses. Nothing goes through the internet or a cloud service.

## From the phone to the computer

Add the widget to a page and tap one of its buttons:

| Button | What it sends |
|---|---|
| 📷 Photo | Opens the camera; the picture is sent as soon as you take it |
| 🖼️ Gallery | One or more photos or videos |
| 📄 File | Any file from the phone or a cloud app (several at once) |
| 📋 Clipboard | The phone's clipboard text; it lands on the computer's clipboard |
| 🔗 Link | A link from the phone's clipboard; it opens in the computer's browser |

Any app's **Share › RevBox** sends to the computer too. RevBox asks before sending.

Files land in **Downloads\RevBox** unless you choose another folder under **Settings › Widgets & data › Files**. A name that is
already taken gets " (2)", " (3)"… Big files go in 4 MB pieces: if the connection drops, the next try picks up where
it stopped. The size limit is 2 GB by default (Settings › Widgets & data › Files › Largest file (MB)). The tray shows a balloon when a
file arrives; **Open the folder when a file arrives** opens Explorer on it instead.

## From the computer to the phone

- Right-click one or more files in Explorer › **Send to › RevBox (phone)** (turn it off under Settings › Widgets & data › Files).
- Or right-click the tray icon › **Send a file to the phone…**

The phone fetches the files while the panel is open and saves them in **Download/RevBox** (Android 10 and newer; in the
app's own folder on Android 9 and older). Tap **Open** next to a file in the widget to open it with any app. An offer
the phone has not fetched expires after one day.

## Notes

- The widget lists the last transfers in both directions (up to 30, kept in memory until the agent restarts).
- **Show on PC** opens Explorer with the file selected.
- The browser preview of the panel can send files too; it uploads from the browser and downloads offered files.
- Receiving on the computer works on Windows, macOS and Linux (the folder defaults to `~/Downloads/RevBox` there).
  **Send to › RevBox (phone)** and the tray's **Send a file to the phone…** are Windows only.
