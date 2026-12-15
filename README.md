# DreamScreen-BLE

🇬🇧 English | [🇩🇪 Deutsch](README.de.md)

A lightweight Windows remote control for the **DreamScreen HD** over Bluetooth Low Energy: a portable EXE with no installation or cloud services required.

<img src="docs/ansicht.png" alt="Remote control" width="300">

## Features

- **Power:** turn off or return to the last mode
- **Mode:** Video, Color (static ambient lighting), Show (ambient light show)
- **Brightness:** −/+ (press and hold), mouse wheel, or click the bars
- **Colors:** 8 color buttons and “…” to open the Windows color picker with live preview (Cancel restores the previous color)
- **Show:** browse the 8 built-in shows using ◀ ▶
- **Zones:** four arcs around the power button toggle the top, bottom, left, and right zones
- **LED** in the top-left corner: green = connected, yellow = searching, red = disconnected (hover for details, click to reconnect)
- **📌** always on top, **✕** exits the app
- Automatically reconnects after a connection loss and remembers the device and window position

## Requirements

- Windows 10 (version 2004) or later, 64-bit
- Bluetooth 4.0 (BLE)
- The DreamScreen device must not be connected to your phone at the same time.
- The EXE is unsigned. On first launch, SmartScreen prompts you to select “More info” → “Run anyway”.

## Local data

`%LOCALAPPDATA%\DreamScreen-BLE` stores the window position (`fenster.txt`) and the device address (`box.txt`).

## Build

```
dotnet publish src/DreamScreenBle -c Release -o dist
```

## Protocol

Service `ff60`, ASCII commands sent to `ff61`, responses received via notifications on `ff62`.
Source: [legioner0/dreamscreen-btle](https://github.com/legioner0/dreamscreen-btle) (based on the official DreamScreen BLE command list).

## Credits

- Graphics (remote control, app icon): SHODAN, templates and briefings in `docs/`
- © 2026 Dennis D., license: [MIT](LICENSE)

## 🍺 Buy me a beer

This remote control is free and always will be. If it makes your movie nights a little better and you'd like to say thanks, I'd happily accept an after-work beer:

[![Buy me a beer on Ko-fi](https://ko-fi.com/img/githubbutton_sm.svg)](https://ko-fi.com/cl4wndy)

No obligation. A ⭐ on the repo is just as appreciated.
