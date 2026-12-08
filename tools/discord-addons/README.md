# Discord add-on list

The Add-ons tab lists the add-ons posted in the team's Discord forum channel, grouped by each post's forum tag.
A GitHub Action reads the forum every hour and publishes `addons.json` on the `addons-data` branch. The installer downloads that file.

## Setup (repo owner, once)

1. Open the Discord developer portal and create an application. Add a bot to it.
2. On the bot page, turn on the MESSAGE CONTENT intent.
3. Invite the bot to the server with the View Channel and Read Message History permissions, on the forum channel only.
4. In Discord, turn on Developer Mode. Right-click the server and Copy ID (guild id). Right-click the forum channel and Copy ID (forum id).
5. In the forum channel settings, create a tag named "Verified" and tick "Only allow moderators to apply this tag".
6. In this repo, go to Settings, Secrets and variables, Actions. Add the secret `DISCORD_BOT_TOKEN`. Add the variables `DISCORD_GUILD_ID` and `DISCORD_FORUM_ID`.
7. Go to the Actions tab, pick "Discord add-on list", and run it once by hand.

Until the secrets are set the Action prints "Discord sync not configured" and ends without error.

## How posts become add-ons

- A post counts when its first message links a Fallout 4 Nexus collection. Posts without a link are skipped.
- The group is the post's first tag, except "Official", "Unofficial" and "Verified". No other tag means "Other".
- "Unofficial" shows a small label on the card.
- Add-ons from the team's Nexus accounts are listed as soon as they are posted. Add-ons from other authors are listed only when the post has the "Verified" tag.
- If a collection is posted twice, the oldest post wins.

## Test without Discord

    python tools/discord-addons/sync.py --fixture tools/discord-addons/fixture --out addons-test.json
