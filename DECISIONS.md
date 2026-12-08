# Decisions: aSW Installer

One bullet per decision: date, what we chose, what we rejected, and why.

- 2026-12-08: Keep MO2 as the runtime. Rejected: turning the installer into its own mod manager. Why: the add-on bugs were in our install step, not MO2, and replacing its virtual file system and tools would take months (parked in PARKING-LOT.md).
- 2026-12-08: Installer-only curator data (bundles and the like) must not need curators to sign in to GitHub. Not yet decided how it is published; open options are a Discord channel the existing sync reads, or a small hosted function that checks the curator's Nexus sign-in.
- 2026-12-08: The add-on list comes from the Discord add-ons forum (hourly GitHub Action to the `addons-data` branch). Groups come from forum tags. Two forums: every Official post is listed; a Community post needs the moderator-only "." tag (not "Verified", which reads as an endorsement). Installed add-ons stay listed after their post or tag goes. Rejected: Nexus categories (17 of 30 are "Miscellaneous", 12 "Themed") and Nexus tags (16 of 30 have none) for groups; a hand-kept list (the owner wants no manual upkeep).
