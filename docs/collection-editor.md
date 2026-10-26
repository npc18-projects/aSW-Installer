# Collection editor: what the Nexus API allows

Checked 2026-10-26 against Nexus's published GraphQL docs (graphql.nexusmods.com) and Nexus's own client library (github.com/Nexus-Mods/node-nexus-api, GPL-3.0, the one Vortex uses).

## Publishing a collection is in the API

The docs list these operations at `https://api.nexusmods.com/v2/graphql`:

| Step | Operation | Notes |
|---|---|---|
| 1 | query `collectionRevisionUploadUrl` | Returns `{ url, uuid }`: a pre-signed upload address (Backblaze B2) and the id of the temporary file. |
| 2 | HTTP PUT of the collection archive to `url` | Not a GraphQL call. The archive is the full collection (collection.json plus bundled files). |
| 3 | mutation `createCollection(collectionData, uuid)` | New collection. Returns collection id/slug and revision id. |
| 3 | mutation `createOrUpdateRevision(collectionData, collectionId, uuid)` | New revision, or updates the draft one. `updateCollection` also exists. |
| 4 | mutation `publishRevision(revisionId, collectionStatus?, hasAdultResources?)` | Makes the revision public. |
| | mutation `editCollection(collectionId, name, summary, description, categoryId)` | Metadata. |

`collectionData` is `{ adultContent, collectionSchemaId, collectionManifest }`. The manifest is `{ info: { author, name, domainName, summary, description, gameVersions... }, mods: [{ name, version, optional, domainName, source: { type, modId, fileId, md5, fileSize, updatePolicy, logicalFilename, fileExpression, url }, author }] }`. The schema id defaults to 1.

## What is not known

- **Whether our app may call it.** The docs say "some endpoints do require an OAuth token" and that registering your own OAuth client will come later. Nothing says which scope the collection mutations need, or whether a registered public app can get it. Needs an answer from Nexus (support+api@nexusmods.com).
- **The archive's exact layout.** The docs don't describe it. Real revisions we download show the layout (collection.json at the top, plus bundles), so it can be copied.
- **Whether the schema id and manifest are enough on their own.** The manifest carries only the mod list; load order, rules and FOMOD choices live in the uploaded archive's collection.json.

## Safe first test

Once Nexus issues our OAuth client, call `collectionRevisionUploadUrl` with the user's token. It creates nothing public and returns 401/403 or a URL, which shows whether our token may publish at all.

## Rules to keep

Every upload or publish is started by a button the user presses, never in the background (Nexus API Acceptable Use Policy). The editor writes to a draft revision, and publishing is a separate, confirmed step.
