# v0.6 UI redesign — implementation draft

> Historical feature notes / 历史说明：v0.7 的当前页面、按键和电脑入口请以 [使用指南](UI-Guide.zh-CN.md)及[完整截图](Screenshots.md)为准。此前许可证阻塞已解除，旧设计草图不代表当前界面。

Status (2026-12-10): code implemented and offline-compiled; Unity execution blocked by `No valid Unity Editor license found` (exit198), including after normal Unity Hub startup. **Not a released or installed APK.** Main/release v0.5.0 remains the last verified build.

## Implemented direction

- Preparation has three choices: Start meeting, Meeting settings, Previous records. The primary action spans the page width; optional configuration is moved into settings.
- Settings and records use the same page shell as meeting home. Settings have three groups: Meeting, Speech and saving, Display and interaction. Record detail retains original/translation and paginates long text.
- Common heading/body/helper typography, fixed action positions, separate status area, ellipsis for long titles, preserved user content.
- Menus: A next, X previous, B select, Y back; right grip returns home. Live Y opens home instead of switching language; live X goes to the previous caption page instead of moving the panel; idle B no longer toggles voice. Draft review intentionally retains B confirm/retry and X edit, shown in contextual hints. Language, voice and height live in settings. Existing trigger recording and cancellation remain.
- Status distinguishes unconfirmed, confirmed without a local saved entry, confirmed and locally saved, and existing pending partner synchronization. Errors retain the service-specific reason. Export explains that a file is on the headset and must be copied using the computer tool.
- End confirmation defaults to keeping the meeting open.

## Design previews

These are HTML design previews using synthetic content, **not Unity/Quest runtime screenshots**. Unity rendering and actual text-fit checks remain pending.

![Preparation design](images/ui-redesign-draft/01-prepare.png)
![Settings design](images/ui-redesign-draft/02-settings.png)
![Caption design](images/ui-redesign-draft/03-caption.png)
![Records design](images/ui-redesign-draft/04-records.png)
![Review design](images/ui-redesign-draft/05-complete.png)

## Verification

- Offline C# compilation succeeded for runtime, Editor and test assemblies using the existing Unity references. This is a compile check, not an EditMode/runtime test pass.
- Python tests: 37/37 passed; relay unchanged in this revision.
- Eight new interaction regressions added: three-entry home; settings group/back navigation; explicit source-language setting; live Y/X behavior; scoped history export; truthful save status; safe default end confirmation; long-record page preservation.
- Unity tests, actual UI renders (11 views prepared in `MeetingWorkflowPreview.Render`), Android build, device installation and release are blocked pending valid Unity licensing.

## Next evaluation targets

1. Brief first-use practice for recording/review, then hide it for repeat users.
2. In-headset comfort checks for text size, panel distance and visual angle.
3. Meeting-level history browsing instead of one combined sequence of turns.
4. A single computer helper for Chinese input, connection status and copying reports.

Do not claim these previews as real headset captures or the historical 103 passing tests as validation of this draft.
