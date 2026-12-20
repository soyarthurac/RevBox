# RGB lights with OpenRGB

RevBox can switch your keyboard, mouse, fans and LED strips between lighting scenes through
[OpenRGB](https://openrgb.org), the free program that controls RGB devices of many brands.

## Set up OpenRGB

1. Install OpenRGB and set up your lights in it.
2. Save each scene you want as a **profile** (OpenRGB › Profiles › Save profile), for example `Work`, `Gaming`, `Off`.
3. Start OpenRGB's SDK server: **SDK Server › Start Server** (port 6742). In OpenRGB's settings you can have it start
   with the server on, minimized to the tray, each time you sign in.

## Add a key

Settings › Shortcuts › a new key › *Pick a preset…* › **Built-in: RGB lights, an OpenRGB profile**, and type the
profile's name in **Arguments** (any letter case). The editor lists the profiles OpenRGB has saved.

- One key per scene, or a **Cycle** key that steps through several of them.
- With rules (Settings › Rules) a scene can follow what you do: an app in front, a call, the evening hours.
- In a macro: `shortcut:<id of the RGB key>`, also inside `if:` … `endif`.

## Privacy

RevBox only talks to OpenRGB on this computer (127.0.0.1:6742): it asks for the list of profiles and loads one.
Nothing leaves the computer.

## When it does not work

- *OpenRGB does not answer*: OpenRGB is closed, or its SDK server is not started.
- *OpenRGB has no profile named …*: the name differs from the saved profile; the message lists the ones it has.
