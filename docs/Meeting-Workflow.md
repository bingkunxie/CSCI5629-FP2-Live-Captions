# v0.5.0 meeting workflow

> Historical feature notes / 历史说明：v0.6 的当前页面、按键和电脑入口请以 [使用指南](UI-Guide.zh-CN.md)及[完整截图](Screenshots.md)为准。此前许可证阻塞已解除，旧设计草图不代表当前界面。

The application now follows **Prepare → Converse → Review**, with one meeting home rather than separate floating tools.

- Prepare: select source language, check speech configuration and saving preference, set a title (80 characters maximum), prepare agenda, then start. Configuration presence does not prove network access.
- Converse: hold/release right trigger to record/translate; A pages, B confirms/retries, X edits a review draft. Right grip opens meeting home for current records, agenda, preferences, reactions and Finish. Resolve drafts before leaving the conversation.
- Review: confirm Finish, inspect saved A/B counts and agenda completion, review/export only this meeting, then prepare the next. Next creates a new ID and clears the next agenda while retaining old notes and metadata.

Home navigation: A next, X previous, B choose, or point/right trigger. UI follows source language; participant content is preserved. Preferences use Y/right grip to return home.

Titles can be edited in preparation with the existing USB text editor (`python Tools/edit_caption_source.py`): open Meeting title on Quest, Load/Edit/Send in the local browser, B saves on Quest. Source correction still retranslates and requires reconfirmation.

Export meeting report on the review page, then use `Tools/export_notebook.py --out <destination>`. Reports contain title, timestamps, agenda and saved published turns, without inferred summaries/decisions. All-history export remains available. Archived metadata/agenda live in private `files/MeetingSessions`; a historical per-meeting report browser is not implemented.

Both Quest APKs and the relay must be updated, including `meeting_workflow.py`. Start/end require both peers. Busy drafts, editors, processing or synchronization prevent transitions. Review freezes agenda and recording. Metadata/sequence survive relay restart; the latest 500 replayable results remain memory-only and are lost on restart. Local saved notes remain.

A stranded outgoing turn from an inactive/previous meeting has an explicit Archive locally action. It saves the original packet in private `files/UnsentMeetingRecords` before removing retry state; it is not delivered to the partner or inserted into the new meeting. Authorized ADB run-as can retrieve the archived JSON.

![English preparation screen](images/meeting-workflow/02-prepare-en.png)

This is an Editor render of actual UI with synthetic data, not a device acceptance screenshot. Automated checks do not replace human evaluation, two physical headset testing or live campus gateway validation. Captions still use up to 15-second recorded turns; there is no streaming recognition, automatic summary or speaker recognition. See [Chinese workflow](Meeting-Workflow.zh-CN.md), [pair setup](Two-Quest-Session.md) and [build evidence](BUILD-STATUS.md).
