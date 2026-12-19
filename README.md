<p align="center">
  <img src="Assets/Icons/ChudGPT.png" width="120" alt="ChudGPT logo" />
</p>

# ChudOS

> **0.1.7 Preview is available [here](https://github.com/ASTRA228b/ChudOS/releases/tag/v0.1.7-preview).** This is a preview of the final update. New features still need in-game and multiplayer testing.

**Gorilla Tag mod menu — made by Astra.**

ChudOS is a customizable mod menu for **Gorilla Tag on Windows PCVR**, with an in-game VR menu and mouse controls on desktop. Movement tools, player visuals, rig mods, music, macros, and local holdables are brought together in one menu.

**0.1.7 Preview includes 700 mods and actions**, excluding settings and selectors. The full catalog has 962 buttons, including 251 settings and 11 other selectors. This is a catalog count, and live testing is still needed.

[Download 0.1.7 Preview](https://github.com/ASTRA228b/ChudOS/releases/tag/v0.1.7-preview) · [Preview release notes](Docs/Release-0.1.7-preview.md) · [Full button list and menu notes](MENUNOTES.md)

## What's in the menu

- **Jarvis:** spoken local menu commands and ChudGPT Jarvis with 14 model choices. Say the selected wake word, wait for the tone, then speak.
- **Movement:** platforms, flight, Wall Walk, Spider Man, Long Arms, Pull Mod, and more.
- **Visuals and players:** name tags, highlights, tracers, particles, voice level bars, and an information overlay.
- **Rig:** poses, animations, and player-targeting guns.
- **Practice and effects:** local physics toys, traversal tools, projectile previews, and a dedicated Spammers category.
- **Optimize Game:** a reversible low-quality graphics toggle under Visuals.
- **Soundboard:** local and microphone playback, music controls, audio downloads, F9/controller bindings, and desktop media controls.
- **Macros:** record and replay movement, manage saved routes, and import supported macro files.
- **Customization:** built-in and JSON custom themes, gradients, pressed colors, fonts, alignment, languages, sounds, vibrations, and custom boards.
- **Holdables:** twelve premade models, including Wooden Cross, Bisexual Flag, Gay Pride Flag, and Trans Flag. Cameras, toys, a flashlight, and a measuring tape are also included. Custom visual bundles are optional.
- **Discord Rich Presence:** ChudOS activity details, the ChudGPT logo, elapsed time, and download/source buttons. It turns itself off with a notification if Discord is unavailable. It can cause FPS instability; turn it off if you notice stuttering or FPS drops.
- **OP:** mode-dependent Guardian/team controls and locally owned Lucy tools, with ownership and availability requirements.

Search for buttons, save favorites, and use the array list to see enabled mods. Settings lets you customize the menu and individual mods without editing source code.

## Compatibility

These DLLs target **Gorilla Tag on Windows PC / PCVR with BepInEx 5**. A Quest or Pico headset must connect to the Windows PC game; the DLL is not a standalone-headset installation.

**Status key:** ✅ Supported target / implemented input path · ⚠️ Setup or feature restrictions · ❌ Unsupported native target · ❔ Untested.

A supported code path is not a completed hardware test. Headsets below stay untested unless a specific headset/controller setup has been verified. Compatibility can also change after game updates.

### Operating systems

| Operating system / mode | Desktop menu | PCVR menu | Mods and integrations |
| --- | :---: | :---: | --- |
| Windows 10 | ✅ Targeted | ✅ Targeted | ⚠️ Feature-dependent |
| Windows 11 | ✅ Targeted | ✅ Targeted | ⚠️ Feature-dependent |
| Linux through a Windows compatibility layer | ❔ Untested | ❔ Untested | ⚠️ Windows integrations are not verified |
| Native Linux | ❌ No native build | ❌ No native build | ❌ Not a supported target |
| Native macOS | ❌ No native build | ❌ No native build | ❌ Not a supported target |
| Standalone Quest / Pico (Android) | ❌ PC DLL only | ❌ PC DLL only | ❌ Requires the Windows PC game |

Jarvis speech, media controls and external services depend on your Windows setup, microphone and service availability.

### Headsets and controllers

This table refers to a **Windows PCVR connection**, not standalone play. The headset name alone does not confirm its controller bindings, runtime or feature support.

| Headset | Menu | Mods | Notes |
| --- | :---: | :---: | --- |
| Oculus Rift | ❔ Untested | ❔ Untested | Verify controller bindings and PCVR runtime. |
| Oculus Rift S | ❔ Untested | ❔ Untested | Verify controller bindings and PCVR runtime. |
| Quest 1 | ❔ Untested | ❔ Untested | Windows PCVR connection required. |
| Quest 2 | ❔ Untested | ❔ Untested | Windows PCVR connection required. |
| Quest Pro | ❔ Untested | ❔ Untested | Windows PCVR connection required. |
| Quest 3 / 3S | ❔ Untested | ❔ Untested | Windows PCVR connection required. |
| Pico 4 / Pro | ❔ Untested | ❔ Untested | Windows PCVR connection and working bindings required. |
| Pico 4 Ultra | ❔ Untested | ❔ Untested | Windows PCVR connection and working bindings required. |
| Valve Index | ❔ Untested | ❔ Untested | Verify face-button bindings and PCVR runtime. |
| HTC Vive / Vive Pro / Vive Pro 2 with Wands | ⚠️ Wand Mode | ❔ Untested | Dedicated input handling exists; live hardware verification is pending. |
| HP Reverb G1 / G2 | ❔ Untested | ❔ Untested | Verify runtime availability and controller bindings. |
| Oculus Go | ❌ Not targeted | ❌ Not targeted | No standalone build or dedicated Go input support. |

Press **H** on desktop. On standard controllers, use the **left secondary button** (Y on Quest-style controllers).

For **HTC Wands**, enable **HTC Wand Mode** in Settings > Input in either companion. The left face button opens ChudOS; the right face button is reserved for ChudPad when both are loaded. Release the button after switching modes or reconnecting. This setting handles overlapping primary/secondary face-button input; it does not make every feature compatible with every controller.

To report compatibility, include the mod version, Windows version, headset, controllers, connection/runtime, and which menu or feature you tested. Do not treat a successful menu opening as confirmation that every mod works.

## Installation

1. Set up BepInEx for the Windows PC version of Gorilla Tag.
2. Download **ChudOS.dll** from the [0.1.7 Preview release](https://github.com/ASTRA228b/ChudOS/releases/tag/v0.1.7-preview).
3. Replace your previous ChudOS DLL in `Gorilla Tag/BepInEx/plugins`. Remove duplicate ChudOS copies from subfolders.
4. Restart Gorilla Tag.

The corrected build includes its Discord transport inside **ChudOS.dll**. See [Discord setup](Docs/DiscordPresence.md).

## Open the menu

- **VR:** press the **left controller's secondary button** — Y on Quest-style controllers. Use the right-hand pointer to press buttons.
- **Desktop:** press **H** to open or close the menu, then click buttons with your mouse.

## Make it yours

Open **Settings → Custom Theme Editor** to paste theme JSON or use the RGB controls. Use **Apply** to accept the theme, **Save Theme** to save a shareable file, and **Save Menu State** to keep the active theme and settings after restarting.

Open **Main → SB Control** for music, **Movement → Macros GUI** for recordings, or **Main → Discord Rich Presence** to show your ChudOS activity. The rear menu label also includes the ChudGPT logo beside the version.

Voice recognition and external services depend on your setup and their availability. Map-specific and networked mods may require compatible game modes or loaded assets. Please report bugs with the button name and relevant log message.

For every button by category, individual controls, macro settings, and update history, see **[MENUNOTES.md](MENUNOTES.md)**.

## License

ChudOS is licensed under [GPL-3.0-only](LICENSE). Included runtime license notices are in [ThirdParty](ThirdParty).

When both desktop menus are open, ChudOS fits on the left and ChudPad fits on the right with its icon dock. Close either menu to restore the other's standalone placement. Desktop keys remain H for ChudOS and O for ChudPad.

Wand compatibility: enable HTC Wand Mode in ChudOS Settings > Input or ChudPad Settings > Input. While either loaded companion enables it, the left face button opens ChudOS and the right face button opens ChudPad, independent of pad hand. Release the button after changing modes or reconnecting. Each mod saves its own switch automatically.
