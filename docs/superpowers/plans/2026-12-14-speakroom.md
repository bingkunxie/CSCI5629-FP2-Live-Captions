# SpeakRoom VR Implementation Plan
Use subagent-driven development for independent components. Goal: launch a bilingual seated oral interview on Quest without changing FP2. Unity 6, OpenXR, TMP, C#, UMN HTTPS or existing USB relay. Use a new scene, app ID and local branch. Scene coordinates in metres, seated eyes (0,1.22,0), facing +Z. No custom package dependencies.
- [x] Build original procedural examiner and seated learner in Assets/SpeakRoom/SpeakHumans.cs. Verify pose and mouth in preview, tracked hands in headset.
- [x] Build room in SpeakRoomEnvironment.cs. Inspect camera render for obstruction and materials.
- [x] Build SpeakInterview.cs around existing speech helper, add structured bilingual responses, error recovery and feedback. Check synthetic English and Mandarin round trips.
- [x] Integrate SpeakApp.cs with world-space ray controls, setup, whiteboard, automatic/manual listening, pause and feedback. Test voice gating, language independence, board visibility and cancellation.
- [x] Generate SpeakRoom.unity and build via SpeakBuild.cs. Run EditMode tests, render and inspect, package loopback policy, install separate app and verify startup. Keep keys out of source, preserve original app and its pending English edits. Document controls and validation.

## Validation
Unity EditMode passed 10 SpeakRoom tests including Touch and Touch Plus input layouts, UI independence, mock board visibility, final answer handling, retry deduplication and noisy speech boundaries. All 59 Python helper tests passed. Editor checks passed against the live course gateway using synthesized English and Mandarin audio, including follow-up generation and coaching. The Android build and USB packaging passed. The Quest 3 installed the separate app and logged Setup ready. Physical interaction, microphone quality, latency and perceived animation quality still need a wearer check.
