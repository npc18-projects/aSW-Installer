#!/usr/bin/env python3
"""Builds addons.json from the posts in the team's Discord forum channel (stdlib only).

Env: DISCORD_BOT_TOKEN, DISCORD_GUILD_ID, DISCORD_FORUM_ID.
Each forum post that links a Fallout 4 Nexus collection becomes one entry, grouped by the post's forum tag.
Offline test: --fixture <dir> reads the same API responses from local JSON files.
"""
import argparse
import json
import os
import re
import sys
import time
import urllib.error
import urllib.request
from datetime import datetime, timezone

API = "https://discord.com/api/v10"
UA = "DiscordBot (https://github.com/npc18-projects/aSW-Installer, 1.0)"
LINK = re.compile(r"nexusmods\.com/(?:games/)?fallout4/collections/([a-z0-9]+)", re.I)
SKIP_GROUP = {"official", "unofficial", "verified"}


class Source:
    """Discord REST, or local files shaped like the same responses."""

    def __init__(self, token=None, fixture=None):
        self.token, self.fixture = token, fixture

    def get(self, path, name):
        if self.fixture:
            with open(os.path.join(self.fixture, name), encoding="utf-8") as f:
                return json.load(f)
        req = urllib.request.Request(API + path, headers={"Authorization": "Bot " + self.token, "User-Agent": UA})
        for _ in range(5):
            try:
                with urllib.request.urlopen(req, timeout=30) as r:
                    return json.load(r)
            except urllib.error.HTTPError as e:
                if e.code == 429:
                    try:
                        wait = float(json.load(e).get("retry_after", 1))
                    except Exception:
                        wait = 1.0
                    time.sleep(wait + 0.1)
                    continue
                raise RuntimeError(f"Discord API {e.code} for {path}") from None
        raise RuntimeError(f"Discord API rate limited too long for {path}")


def collect(src, guild, forum):
    tags = {t["id"]: t["name"] for t in src.get(f"/channels/{forum}", "channel.json").get("available_tags", [])}

    threads = {}
    for t in src.get(f"/guilds/{guild}/threads/active", "active.json").get("threads", []):
        if str(t.get("parent_id")) == str(forum):
            threads[t["id"]] = t
    before, page = None, 0
    while True:
        path = f"/channels/{forum}/threads/archived/public?limit=100" + (f"&before={before}" if before else "")
        data = src.get(path, f"archived{page}.json" if page else "archived.json")
        for t in data.get("threads", []):
            threads[t["id"]] = t
        if not data.get("has_more") or not data.get("threads"):
            break
        before = min(t["thread_metadata"]["archive_timestamp"] for t in data["threads"])
        page += 1

    found = {}  # slug -> entry; the oldest thread (smallest id) wins
    for tid in sorted(threads, key=int):
        t = threads[tid]
        msg = src.get(f"/channels/{tid}/messages/{tid}", f"messages/{tid}.json")
        text = (msg.get("content") or "") + " " + " ".join(e.get("url") or "" for e in msg.get("embeds", []))
        m = LINK.search(text)
        if not m:
            print(f"skipped (no collection link): {t.get('name')}")
            continue
        slug = m.group(1).lower()
        if slug in found:
            continue
        names = [tags[i] for i in t.get("applied_tags", []) if i in tags]
        lower = {n.lower() for n in names}
        group = next((n for n in names if n.lower() not in SKIP_GROUP), "Other")
        found[slug] = {
            "slug": slug, "group": group, "tags": names,
            "unofficial": "unofficial" in lower, "verified": "verified" in lower,
            "title": t.get("name", ""), "post": f"https://discord.com/channels/{guild}/{tid}",
        }
    return sorted(found.values(), key=lambda a: (a["group"].lower(), a["title"].lower(), a["slug"]))


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--out", default="addons.json")
    ap.add_argument("--fixture")
    a = ap.parse_args()

    token, guild, forum = (os.environ.get(k, "").strip() for k in ("DISCORD_BOT_TOKEN", "DISCORD_GUILD_ID", "DISCORD_FORUM_ID"))
    if a.fixture:
        guild, forum = guild or "1", forum or "2"
    elif not (token and guild and forum):
        print("Discord sync not configured; nothing to do.")
        return 0

    try:
        addons = collect(Source(token, a.fixture), guild, forum)
    except Exception as e:  # never print the token; the messages above carry none
        print(f"Discord sync failed: {e}", file=sys.stderr)
        return 1
    if not addons:
        print("No add-ons found; leaving the file alone.", file=sys.stderr)
        return 1

    if os.path.exists(a.out):
        try:
            with open(a.out, encoding="utf-8") as f:
                if json.load(f).get("addons") == addons:
                    print(f"{len(addons)} add-ons, unchanged.")
                    return 0
        except Exception:
            pass
    doc = {"schema": 1, "updatedUtc": datetime.now(timezone.utc).strftime("%Y-%m-%dT%H:%M:%SZ"), "addons": addons}
    with open(a.out, "w", encoding="utf-8", newline="\n") as f:
        json.dump(doc, f, indent=2, ensure_ascii=False)
        f.write("\n")
    print(f"{len(addons)} add-ons written to {a.out}.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
