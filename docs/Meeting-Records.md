> v0.5.0 update: start from meeting preparation; right grip opens meeting home. Meeting identity now persists across restarts. See [current workflow](Meeting-Workflow.md) / [中文说明](Meeting-Workflow.zh-CN.md). Historical controls/evidence below apply where unchanged.

# Meeting records, correction and recovery (v0.4.0)

The main workflow is **record → translate → review/correct → confirm → meeting record**. The main status shows voice, speaker and saved-turn count. Agenda is collapsed by default; its button opens the optional panel. Existing reactions, voice presets and agenda editing remain available.

## Controls

| State | A | B | X | Left trigger | Right trigger |
|---|---|---|---|---|---|
| Captions | Next page | Voice on/off | Panel height | Cancel | Hold to record; release to translate |
| Review | Next page (never accepts) | Confirm and publish | Edit recognized source | Discard draft | Record again |
| Translation failed, source retained | Next page | Retry translation only | Edit source | Discard | Record again |
| Source editor | — | Save source and translate again | — | Close editor without applying | Point/select keyboard buttons |
| Tools/notebook | Existing next-page/option controls | Select/export | Previous option/turn | — | No recording |

Y changes source/UI language outside a recoverable draft; finish/discard a draft first. Right grip opens Tools/Notebook when no turn is being processed or reviewed. Auxiliary menus cannot silently discard a current draft. All app UI follows the source language. User-written text is not translated by UI localization.

## Correct a translation

Press X during review or after a translation failure. Edit the recognized source, then select **Translate again** (or B). The previous translation is invalidated immediately when applying the edit. Check the new translation and press B again to confirm. A only pages through text; it cannot publish. The original recognition is retained alongside the corrected source in exported records.

The on-screen keyboard supports Latin characters; the Quest system keyboard depends on OS support/language configuration. For reliable Chinese or longer edits, use the optional USB laptop editor (no campus service needed to edit):

```powershell
python Tools/edit_caption_source.py --adb "D:\Meta Quest Developer Hub\resources\bin\adb.exe" --serial YOUR_QUEST_SERIAL
```

Open http://127.0.0.1:8768 on that laptop. Press X in the headset, click **Load**, edit, then **Send**. Back in the headset, inspect the source, press B to translate again, and B after review to publish. The browser never directly confirms a turn. It refuses stale draft IDs. Closing the editor leaves the previous unmodified draft. Temporary source text stays in private app storage and is removed after the editor closes; a forced process termination can leave temporary files until overwritten. No microphone audio is saved.

## Recover from failure

After successful recognition the source is retained in memory even if translation fails. B retries only translation, without recording or speech recognition again. Retries/corrections always return to review, including when automatic review is disabled. Cancellation rejects late responses. A paired disconnect or expired speaking lease suspends translation and retains source; reconnect both devices and press B. Edited source is retained even if the partner is currently busy. Source drafts do not survive an app restart; confirmed notes and pending paired publication do.

## Both sides of the meeting

With saving enabled, both headsets store both speakers' delivered turns, including source, translation, speaker, UTC time, meeting ID, confirmation origin, original recognition, relay sequence and processing time. Received confirmation means **sender confirmed**, not independently reviewed by the receiver. Paired recordings always require confirmation. Single-headset automatic mode is explicitly marked Automatic.

- Local notebook format v2 reads existing v1 notes. The next save upgrades the format; old notes are retained. Do not downgrade the APK after upgrading notes without exporting first.
- In v0.5.0, explicit preparation/start/end defines a meeting. Both standalone and paired meeting identity/stage survive normal restarts. Prepare next meeting creates a new ID; old saved turns remain in the notebook.
- Stable record IDs deduplicate sender echo/reconnect delivery. The relay stamps ordering and UTC time. A result received while Tools/Notebook is open is retained and displayed after closing the menu.
- Accepted outgoing paired records have a private persistent outbox. Recording waits while publication is unacknowledged; reconnecting both peers retries automatically. This prevents silently treating an unsent turn as synchronized.
- The relay keeps the latest **500** results in memory for reconnect replay; it does not persist conversations on the laptop. Restarting the relay loses this replay cache. Headset notes already saved remain intact. This is not unlimited or cross-relay durable synchronization.
- Each headset stores the latest **500** turns. Export before a long meeting exceeds this limit. Tools → Read notebook or Export notebook uses the existing UTF-8 Markdown export; exports group turns by meeting and show correction provenance.
- Save confirmed turns controls local saving of both speakers. Disable on either headset to stop its local notebook writes. This setting remains session-local. A replay cursor prevents cleared/skipped turns from reappearing on ordinary reconnect; backup recovery or deletion of the cursor can replay retained server entries.
- Use the updated Python relay with both updated APKs for metadata, acknowledgments and replay. The protocol still accepts legacy results, but mixed-version sessions do not provide the full guarantees.

## Verification and limits

Regression coverage includes failed translation/retry without recognition, source correction and re-confirmation, cancelled late replies, disconnect preservation, old notebook migration, two-speaker persistence, deduplication, menu-hidden results, pagination/confirmation separation and disabled saving. Python socket tests check replay/cursors and duplicate publication; HTTP tests cover Unicode editing, stale drafts and cross-origin rejection. The USB editor's Unicode round-trip is also tested on an actual connected Quest using synthetic text.

These checks do not substitute for two-human/two-headset acceptance, subjective translation quality, or actual controller/keyboard usability. The existing course gateway still needs authorized access and an appropriate campus/VPN network route. No automatic summary or real overlapping-speaker separation is claimed.
