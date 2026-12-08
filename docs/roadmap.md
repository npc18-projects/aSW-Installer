# Roadmap

What the installer is for, what it needs, and what comes next. Small things and bugs are tracked as GitHub issues. This page is the bigger picture.

## What it needs

- Windows 10 or 11, Fallout 4 on Steam, and a Nexus Mods account.
- Premium downloads automatically. A free account works, but each mod is downloaded in the browser.
- Space: the mods folder of a base install with two add-ons is about 107 GB. The game copy and the download archives come on top.

## Goal

A finished install has no disabled mods and no disabled plugins, and the Install health list on Home is all green. Anything else is a bug.

## Now (0.5.0)

- Fix what the beta testers find.
- Report zip hides the Windows user, PC name and Nexus account.
- Nexus sign-in through OAuth is built on Nexus's test client. Next: test it with real accounts, then register the app and switch to our own client id.
- The LK Modular Beret rule for the Faction add-on, once the curator answers.

## Next (0.6)

- Done in the next build: Install health checks mod folders. A file conflict scan was built and taken off the Home page again: a curated list overlaps by design, MO2 already shows conflicts, and it only confused people who play the collection (the code is kept for curator tools). Still to do: reading each mod's requirements.
- Profiles: male, female, and no-SS2. Needs the add-on curators to say which mods belong to which profile.
- Curator tools (`experimental/mo2-plugin`): when publishing an update, let the curator bundle optional mods into one row on the Optional page (for example all of Luxor's 2k files plus their patches). The installer already reads bundles from `Bundles` in `src/Core/Data/a-storywealth.optional.json` (by Nexus mod id or md5); the tool only has to write that list.
- Fixes after an install, from a list shipped inside the app (`src/Core/Data/fixes.json`): an INI value, a plugin switched on, a file moved aside. Built, with an empty list. The installer never runs a program.

## Maybe

- Endorse: a button per mod is built. Endorsing the collection itself is not (no documented call).
- BA2 version patcher (version 1 to 8): runs at the end of every install (base list and add-ons), for that run's mods only, and is recorded so Home can undo it. The Home button covers installs made earlier.
- Files from outside Nexus: the md5 check that finds a file in a folder is built (`ExternalFile`). It isn't used yet, because the collection has no such files.

## Not planned

- Automatic downloads from LoversLab, Discord or Google Drive. They need logins or have no API.
- Running arbitrary programs from a collection.

Ideas from testers go in the issues. See [decisions](decisions.md) for why things are the way they are.
