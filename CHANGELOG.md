# Changelog

## Unreleased

- Each file being downloaded gets its own bar on the install page, with MB done of its size and its speed. The main bar keeps counting mods ("mod 42 of 911") instead of spinning while files download.

- Install health no longer says a mod was "unpacked without its FOMOD choices" just because its archive keeps a `fomod` folder. It now flags a mod only when none of its plugins sit at the mod root (they're all in option folders MO2 never reads).

- An add-on's page now looks like the Home page: a banner with its picture, name and "Revision · downloads · endorsements · mods" line, then status, stats, voting and buttons on the left, and the full changelog with the mod list under it on the right.
- Endorse the base list and each add-on from its page, and say whether a revision worked for you (👍 / 👎) once 48 hours have passed since you started installing it, the same wait Vortex uses. Each revision is asked once. Installed add-ons list their mods, each with an Endorse button. You can't endorse or rate your own collection, and your own mods show no Endorse button. Nothing is ever endorsed or rated without a click.
- An update run no longer checks the files of a mod that is still the same Nexus file it was installed from (its `meta.ini` says so). Your own edits to it are kept, and BA2s the installer patched to version 8 are no longer reinstalled on every run. "Reinstall / repair" still checks every mod. A mod with no `meta.ini` (installed before this) is checked as before.
- SS2's Far Harbor Expansion 2.0 (new in the current list) is part of the Sim Settlements 2 group again. Left out with SS2, it was installed with its plugin switched off.
- The Sim Settlements 2 group now also knows each mod's Nexus mod id, so a mod whose file a new revision replaces (new name and md5, like SS2 Chapter 2 in r287) stays in the group. A Nexus mod with several files in the list (A StoryWealth's Assorted Patches) is still matched file by file.
- "No reusable archive in the Vortex folder" is an info line now, not a warning: Vortex keeping an older version of a file is normal.
- Optional page: Luxor's Fallout 4 HD Overhaul 2k (its 15 files, the Assorted Patches 2k file and the More Feral Ghouls Luxor fix) is one row instead of 17. Ticking it installs whichever of them you don't have yet. Bundles are an installer-only setting (`Bundles` in the base list's optional file); the Nexus collection is unchanged. A bundle row has no Remove button yet.
- The Add-ons tab lists the add-ons posted in the Discord forums, grouped by each post's forum tag. Every post in the Official forum is listed; a Community post needs the moderator-only "." tag. An Official / Community switch at the top of the tab picks which list you see. An add-on you have installed stays listed (marked "Not listed") after its post or tag goes. A GitHub Action reads the forums every hour (`tools/discord-addons/README.md` has the setup). Until the list exists, the tab shows every team collection as before.
- The download status shows every file downloading at once ("Downloading 2: A 40%, B 12%"). Before, it flipped between them, which looked like the install was stuck.
- Game stores, groundwork for GOG: the installer now finds every Fallout 4 install (Steam libraries, GOG, the Bethesda launcher), names the store on the Setup page, lets you pick when there are several, and logs and reports the store. Steam installs install exactly as before. GOG is not supported yet: what a GOG install needs is listed in `docs/game-stores.md` and has to be tested on a real GOG copy.

- BA2 archives are patched to version 8 at the end of every install, base list or add-on, with no button to press. Only the BA2s of the mods that run installed are looked at, and each file changed is recorded, so Home's "Undo BA2 patch" can put them back. The Home button is still there for installs made earlier.
- Every mod the installer installs now gets a `meta.ini` with its Nexus mod id, file id and version (taken from the collection), the same file MO2 writes for mods it installs itself. MO2 then knows each mod's Nexus page, and tools that read it can tell which Nexus file a mod is. A `meta.ini` that already has the ids is left alone, and other settings in one are kept.
- Home: "Add Nexus info to mods" does the same for mods installed earlier, from the collections the install kept. Press once to count, again to add. It asks you to close MO2 first.
- The Combined Arms MK12 patch in the Scourge + True Damage add-on is now optional and waits for the Tacti-Cool add-on, which contains Combined Arms (the Modern Weapon Pack and Expansion Pack; its master is `CombinedArmsNV.esp`). Before, the patch installed with no master and its plugin stayed off.
- An install now stops at the start if Mod Organizer 2 is open in the install folder. Before, it only warned at the very end: MO2 then rewrote the mod list when it closed, and every mod and plugin the install had added came back switched off. A copy of MO2 running from another folder doesn't block it.
- LK's Modular Beret is installed with its "Packed" option. The collection saved no FOMOD choice for it, so it was unpacked as a plain archive and its plugin never loaded (which kept `LK-ArmorPack-01-Extras-LKB.esp` off). A choice the collection does carry always wins; ours is a fallback in `src/Core/Data/fomod-choices.json`. An install that already has the plain-archive copy is redone on the next run.
- Install health flags a mod that was unpacked as a plain archive although it ships a FOMOD installer (the collection saved no choices for it). Its plugins sit in a folder MO2 doesn't read, and plugins that need them stay off. Today that is LK's Modular Beret, and it is why `LK-ArmorPack-01-Extras-LKB.esp` stays disabled. It needs the collection to save a choice (Packed or Loose).
- Install health no longer counts mods that an install left out on purpose (an unticked group such as SS2, optional mods) as disabled. They are named separately as "off on purpose". Any other disabled mod is still a failure.
- Fixed: Bethini Pie's changes didn't reach the profile's INIs. Its own `Bethini.ini` kept the folders from whoever made the collection. It now points at your profile and your game folder.
- Fixed: a cancelled or crashed Mod Organizer 2 unpack could look finished, because `ModOrganizer.exe` is unpacked early. A marker file written at the end now says it is complete; an install without one is unpacked again.
- Fixed: updating an add-on left a mod the new revision dropped installed with nothing owning it. It stays on the add-on's record, so removing the add-on cleans it up.
- Fixed: a mod folder that failed the collection's hash check was deleted and unpacked again, losing anything you had changed in it. It is now moved to `.asw\replaced` first (the newest copy of each mod is kept).
- Fixed: downgrading your own Steam install in place now keeps the next-gen files as `.asw-orig` next to the new ones. The private Stock Game copy isn't backed up.
- Fixed: a FOMOD condition on a game file (such as Fallout4.esm) or the game's version was never checked. Conditions on the game's own files and version are now evaluated. Conditions on other mods are left as they were, because mods unpack in parallel and the answer would change from run to run.
- Home: "Check BA2 archives" finds BA2s that are still version 1 and, when you press again, changes them to version 8. That is known to load a little faster and to stop endless loading screens with many BA2s. Only the version number in the file header changes; "Undo BA2 patch" puts it back. The collection includes the Backported Archive2 Support System (BASS) plugin, which is what lets the game read version 8. Only normal general and texture archives are touched.
- The install log colours warnings amber and errors red, and has a "Problems only" box. Text can still be selected and copied.
- Endorse: each row of the Archives list has an Endorse button. It endorses that one mod when you press it, and says why if Nexus refuses (for example, the mod wasn't downloaded yet).
- Install health can offer a fix from a list shipped inside the app (an INI value, a plugin switched on, or a file moved aside). Nothing runs a program, and the old file is kept as .asw-backup. The list is empty for now.
- FO4Edit and FO4EditQuickAutoClean start with `-D:` pointing at your install's own Stock Game Data folder, so they don't find the Steam copy through the registry. Entries made earlier get it on the next run if their arguments are empty; arguments you set are kept.
- Fixed: Mod Organizer 2 showed its Category Migration prompt the first time a new install was opened. The instance now records the MO2 version it was made for.
- Install health checks the mod folders: a mod in the list with no folder or an empty one, and half-built `.part` or `.raw` folders left by a stopped install, are named.
- On a hard drive the game downgrade waits until the downloads finish instead of competing with them. If downloads fail, the downgrade finishes first rather than running on in the background.
- Hard drives are used one thread at a time. If the downloads folder, the install folder or the folder of reused archives is on a hard drive, downloads and unpacking that touch it run one at a time, whatever the thread numbers say. SSDs, network drives and drives Windows can't identify are not limited. Settings says which folders were found on a hard drive.
- Fixed: updating an add-on installed the old revision again. A saved copy was used without asking Nexus which revision is the latest.
- Fixed: a mod's FOMOD installer could be made to write outside its own folder. Destinations are now checked.
- Fixed: a download that went quiet hung forever. It now stops after 60 seconds without data and retries.
- Fixed: a FOMOD mod is built in a `.part` folder and renamed when complete, so a crash can't leave a half-copied mod that looks finished. Leftover `.part` and `.raw` folders are cleaned up at the next install.
- Fixed: a mod made of only an `AAF`, `Video`, `Fonts`, `Misc`, `Seq`, `Grass` or `LightPlacer` folder lost that folder, as if it were a wrapper.
- Fixed: a plugin the collection doesn't mark as off is now on. Before, a missing `enabled` meant off.
- Fixed: when a new revision adds a second mod with the same name, the one already installed keeps its folder.
- Fixed: a missing master named like "CCTV.esp" was treated as a Creation Club file and never flagged.
- Fixed: the add-on record is saved safely, and a locked or damaged one is no longer read as empty. A locked `install.json` is no longer moved aside.
- Fixed: removing an add-on before the mod list has loaded is refused (shared mods could be mistaken for the add-on's). A failed removal shows a message instead of closing the app, and any unexpected error in a button no longer closes the app.
- Fixed: if your Nexus sign-in ends during an install, you get "sign in again, then Resume". Only a refused sign-in (400 or 401) signs you out, not a busy Nexus.
- Fixed: a half-loaded or empty add-on list was kept for an hour. The saved mod list now loads when Nexus can't be reached.
- Fixed: a failed self-update brings the old version back instead of leaving nothing open. The automatic restart waits for a removal or sign-in to finish.
- Fixed: a wrong or missing 7-Zip no longer sticks until restart; "Use recommended INIs" keeps every older backup; the report can read a mod list that MO2 has open; the sign-in page copes with a request that arrives in pieces or a silent connection.
- Hardening: FOMOD files are read without their DTD, tool names with line breaks are refused, collection ids are checked before they become folder names, download links keep their signed parameters out of the logs, and the log no longer holds your Nexus name.
- The code is now licensed under GPL-3.0 (`LICENSE`). The collection content, the logo and the app icon are not covered; see the README.
- Nexus sign-in is now OAuth in your browser (Nexus's required method), replacing the pasted API key. Sign in to Nexus opens Nexus, you allow the app, and you're back. The sign-in renews itself, is stored encrypted on your PC, and Sign out cancels it on Nexus too. A key saved by an older build is deleted. For now it uses Nexus's test client until the app is registered.
- The Nexus sign-in is only sent to Nexus's API address, never to a download address.
- The report zip hides your Windows user name, PC name and Nexus account name in the logs and summary. The mod and plugin lists are left as they are.
- Docs: a roadmap and a decisions page.
- Fixed: an add-on with a "/" in its title (aSW harder / survival) made a nested folder instead of its separator, so MO2 showed a disabled "A StoryWealth aSW harder" mod at the top and dropped the separator. The title is now made safe first.
- Fixed: dark text on buttons and boxes when Windows is in light mode. The app is now always dark.
- Fixed: an add-on with two mods that share a file name (Pickman's Passion has two "Main File") stopped at "installAs collision". Each now gets its own folder.
- The resume log no longer calls a file "missing" when it is only being looked up again in the Vortex folder.
- Nexus account: the API key box is gone. Sign in to Nexus opens the Nexus key page and takes the key in a small dialog; Sign out forgets it. Browser sign-in replaces the dialog once Nexus approves the app.
- New app icon: the exe, the window and the taskbar use the aSW artwork.
- Fewer Nexus requests: the add-on listing is one request instead of 16, the team's member ids are looked up once, and the listing is reused for an hour. Requests now carry the real app name, version and repository link.
- Fixed: the Archives title was hidden behind the sort and filter boxes on a narrow window. The controls now sit under the title.
- A StoryWealth page: dropped the repeated mod count and download size (they are in the numbers row), and the ~ in front of the download and storage sizes.
- A green dot next to Modlist when the base list has an update (the latest list differs from the one you installed), and next to Add-Ons when an installed add-on has one. The A StoryWealth page then offers Update.
- Add-Ons: the redundant All filter is gone.
- Play moved to the bottom of the left rail, with a short install summary above it, so Launch with F4SE and Open Mod Organizer 2 are on every page once the base list is installed.
- Home: What's new is at the top right; the Nexus link button is now just Nexus page.
- UI pass: files under 1 KB show as <1 KB, long archive names have a tooltip, the install progress bar is taller with a percentage, Remove buttons are red, the Optional page uses the card colour and its button shows the selection count, and Install health names what needs attention.
- Layout: the Add-Ons cards fill the page width, the banners share one height, and Settings uses the full page width.
- The Done page has a summary (mods, plugins, add-ons, time taken, log path) and a Go to Home button.
- The Modlist tab opens the A StoryWealth page directly (no card to click first).
- Archive list shows each mod's own name instead of the install folder name.
- Modlist page: the archive list is always shown (the Archives button is gone).
- Game settings: a new install sets the game's resolution to your main display. Install health has an INI settings line. It reads your Fallout4.ini, Fallout4Prefs.ini and Fallout4Custom.ini each time and names any setting that differs from the recommended one (volume, controls, window mode and similar are ignored). It also shows when the resolution differs from your display, with a Match display button.
- Install health: Use recommended INIs replaces those three files with the recommended ones and sets the resolution. Your old files are kept as .asw-backup.
- A new install gets the recommended Fallout4.ini, Fallout4Prefs.ini and Fallout4Custom.ini (tuned in BethINI). A profile that already has its own is never overwritten.
- Home tab: banner with the base list's revision and stats, an install health check (disabled mods or plugins, missing masters, game version, F4SE), an install summary, and links to the Nexus page and the install, mods, downloads and logs folders.
- Settings > Updates > Include test builds: testers get pre-release builds (such as 0.5.0-beta.1) automatically. Off by default.
- Latest changelog from Nexus: "What's new" on the Home tab for the base list, and on each add-on's page.
- Home tab (shown once the base list is installed): open Mod Organizer 2, or launch the game with F4SE through MO2.
- Fixed: plugins inside installed mods that the collection's plugin list leaves out (for example KCI.esp) were added by MO2 switched off. They are now switched on.
- Plugins turned off for a missing master are turned back on on a later run once the master is there.
- Fixed: FOMOD configs saved as UTF-16 (Strong Power Armor) failed to read, so their plugins went missing.
- Fixed: mods with a folder inside a wrapper folder (Simple Esp Replacer) installed one level too deep, so their plugin was missing.

## 0.4.6

- Faction add-on: the SS2 mods (IT_SS2, SS2 and ITOv2 Integration Patch, RGE Concord SS2 Patch) are optional. They install when the SS2 group is installed, and otherwise show greyed out on the Optional tab.

## 0.4.5

- Plugins whose master isn't installed (an optional mod, or the SS2 group left out) are now turned off, so MO2 no longer warns about missing masters. The log lists them.
- Add-ons page: installed add-ons get a green border and an Installed badge.

## 0.4.4

- Add-on mods are named after their add-on, without the A Storywealth / aSW prefix (for example "Atmosphere - Mod name"). Each add-on uses its own title. Folders from earlier versions are still recognised.

## 0.4.3

- Settings > Save report: one zip with the install logs, mod list and basic PC details to send when something goes wrong. Your Nexus key is left out.
- Remove an add-on (Add-Ons page) or an installed optional mod (Optional tab). Mods another add-on needs are kept.
- App icon
- Fixed: installing a new add-on after a failed one resumed the failed install instead.
- Add-on mods are named after their add-on. Add-ons already installed keep their current folders.
- Fixed: a download failed verification when a collection listed the file a few bytes off its real size (Nightmare Deathclaw redux in Creature Madness). The md5 now decides.

## 0.4.1

- Fixed: a finished install wasn't recorded on a PC with no settings file, so the app acted as if nothing was installed
- Fixed: an interrupted install couldn't resume on a fresh PC
- Added: Settings > Existing install, to point the app at an install it lost track of

## 0.4.0

- Add-ons install on top of the base list, each in its own section
- Optional tab for optional mods and groups, greyed out when an add-on is missing
- Optional groups at setup: Sim Settlements 2 on, HD textures off
- Free accounts download in the browser, one mod at a time
- Vortex downloads are used first
- Downloads, endorsements, rating and size shown on the base list and add-ons
- Structured MO2 order with separators and an "Added mods" section
- Mod Organizer 2 2.5.2 and Root Builder 5.1.1 pinned
- F4SE and root mods go through Root Builder; tools go in `<instance>/Tools`
- Built-in Downgrader step
- Setup checks paths, game folder and free disk space
- Resume and Back after a stopped install
- Game folder picker (Steam, Bethesda launcher and GOG detected)
- 7-Zip bundled
- Updates itself from GitHub releases
- Sign-in with a Nexus personal API key
