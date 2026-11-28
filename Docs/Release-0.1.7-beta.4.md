# ChudOS V0.1.7 Beta.4

**This is a BETA, even though GitHub shows it as Latest. Things can be buggy or unfinished. The full 0.1.7 release is still being worked on.**

Download **ChudOS.dll**, close Gorilla Tag, and replace your existing ChudOS DLL in BepInEx/plugins. Keep only one installed copy.

## Tag settings from the screenshot

For the extended-reach tag behavior shown in the screenshot, select:
- **Modded Tag Guard: OFF**
- **Tag Method: Extended Reach**

The guard is OFF in the screenshot, not ON. With the guard enabled, tag tools require a private MODDED room. Extended Reach changes the tag method; room/game-mode requirements, tag eligibility, host limitations and server validation still apply. These settings do not guarantee every tag tool will work in every room. Use tag tools in agreed private sessions and take responsibility for your settings.

## Changes since 0.1.6 Beta

- Performance Mode and improvements to menu updates, cached window callbacks, visual updates and Discord activity handling.
- Categorized Settings with navigation back to Settings, plus palm alignment on startup for this beta.
- Main Leaderboard with player pages, player details and report controls; Report Gun and configurable experimental report-zone behavior.
- Revised tag tools, selectable tag methods and the optional Modded Tag Guard.
- Movement additions including Gorilla Legs, movement practice tools and route helpers.
- Expanded tools across Movement, Player, Rig, Room, Safety, Visuals, Fun, OP, Macros, Soundboard, Holdables, Spammers, Main, Settings and Detected. Weather was left unchanged.
- The current catalog has **765 registered buttons**, including mods, actions and settings. Beta.4 adds 153 buttons/features over the earlier 0.1.7 development catalog; that number is not 765 separate mods.
- Holdable categories, favorites, 33 built-in models and 15 embedded country flags, including pride/country/other flag groups.
- Optional networked holdables for other compatible ChudOS users. Disabled by default; custom assets must also be loaded locally on the receiving client. No asset downloads are transmitted.
- Optional shared menu/ghost-hand visuals for compatible clients.
- Builder/native gadget tools, local practice games, player/rig study tools, macro tools, sound tools and experimental room utilities. Some require the relevant mode or host permissions.
- Independent throwable-spam request budget and report-zone anchor fixes.
- Jarvis headset/local-command recognition improvements. **GPT Jarvis has been temporarily removed** because its retired service is unavailable. Voice Assistant and all 14 ChudGPT model choices remain.
- Fixed the corrupted character in the Experimental Room Guard warning.

## Coming in the final 0.1.7 release

The focus is testing and fixing issues reported during this beta: tag tools, throwable tools, microphone recognition, report-zone detection across maps, shared visuals/holdables, and performance. More polish and compatibility fixes are planned; these are targets, not a promise that every feature already works.

Menu Servers remains a separate planning item, not a working feature in this release. It is not a ban bypass and must honor official authentication/moderation decisions.

## Known limits and validation

- Experimental network features can be buggy. Discord Rich Presence can cause FPS instability; turn it off if you notice stuttering.
- Shared features require compatible clients and their respective settings to be enabled.
- Release build: **0 warnings, 0 errors**. **858 automated catalog/browser/protocol/audio/registration checks passed**, covering all 765 registered buttons.
- Automated checks do not replace live Unity, VR, microphone, map or two-client testing. No guarantee of perfect FPS, working tags in every lobby, or account protection.

Full development notes and the addition inventory are in MENUNOTES.md and Docs/Beta4Additions.json in the source repository.
