# Discord add-on list

The Add-ons tab lists the add-ons posted in the team's two Discord forums (Official and Community), grouped by each post's forum tag.
A GitHub Action reads both forums every hour and publishes `addons.json` on the `addons-data` branch. The installer downloads that file.

## Setup (repo owner, once)

1. Open the Discord developer portal and create an application. Add a bot to it.
2. On the bot page, turn on the MESSAGE CONTENT intent.
3. Invite the bot to the server with the View Channel and Read Message History permissions, on both forum channels only.
4. In Discord, turn on Developer Mode. Right-click the server and Copy ID (guild id). Right-click each forum channel and Copy ID (official forum id, community forum id).
5. In the Community forum settings, create a tag named "." (a single dot) and tick "Only allow moderators to apply this tag". A moderator puts it on a post to approve it. Official posts need no tag.
6. In this repo, go to Settings, Secrets and variables, Actions. Add the secret `DISCORD_BOT_TOKEN`. Add the variables `DISCORD_GUILD_ID`, `DISCORD_OFFICIAL_FORUM_ID` and `DISCORD_COMMUNITY_FORUM_ID`. To use another approval tag name, add the variable `DISCORD_APPROVED_TAG`.
7. Go to the Actions tab, pick "Discord add-on list", and run it once by hand.

Until the secrets are set the Action prints "Discord sync not configured" and ends without error. If only one forum id is set, only that forum is read.

## How posts become add-ons

- A post counts when its first message links a Fallout 4 Nexus collection. Posts without a link are skipped.
- Every Official post is listed. A Community post is listed only when it has the approval tag.
- The group is the post's first tag, except "Official", "Unofficial", "Community" and the approval tag. No other tag means "Other".
- Community add-ons show a small "Community" label on the card.
- If a collection is posted twice, the Official post wins; within one forum the oldest post wins.
- An add-on someone has already installed stays listed, marked "Not listed", if its post loses the approval tag or is deleted.

## Test without Discord

    python tools/discord-addons/sync.py --fixture tools/discord-addons/fixture --out addons-test.json
