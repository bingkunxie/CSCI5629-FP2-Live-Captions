# SpeakRoom VR

This branch contains two Quest 3 experiences. **SpeakRoom VR** is a seated bilingual interview simulator with a rotating cast of four animated examiners. Practice in English or Mandarin, respond by voice, review a scrolling transcript, and get coaching based on your own answers. The earlier **FP2 Live Captions** scene overlays translated speech on Quest passthrough.

For the interview, open `Assets/Scenes/SpeakRoom.unity` in Unity 6000.6.0f1 and follow the [SpeakRoom build, test and device guide](docs/SpeakRoom.md). Both experiences require authorized UMN AI Gateway access for online features. The legacy releases below predate the interview simulator.

## FP2 meeting prototype

**v0.11.2 · Second five-round workflow review**

[按会议流程查看 79 张截图](docs/Screenshots.md) · [下载离线图册](https://github.com/bingkunxie/CSCI5629-FP2-Live-Captions/releases/download/v0.11.2-second-pass/FP2-UI-v0.11.2.zip)

Practice follows the selected language and meeting stage. Recording hints and meeting options show available actions. Interaction tools return to Advanced options. Failed history exports retain the original notes and no longer direct users to a missing file.

[Download v0.11.2](https://github.com/bingkunxie/CSCI5629-FP2-Live-Captions/releases/tag/v0.11.2-second-pass) · [第二组五轮验证报告](docs/Second-Checks.zh-CN.md) · [Evidence](docs/second-ux-checks.json)

**v0.11.1 · Earlier correction and five workflow checks**

Recognized text starts on page one. Press X during translation to cancel the pending request and correct the original. Incomplete results cannot be confirmed. Meeting prompts follow the current recording mode, and empty history offers a clear return path. Streaming is disabled pending a successful gateway check. No online speedup has been measured.

[Download](https://github.com/bingkunxie/CSCI5629-FP2-Live-Captions/releases/tag/v0.11.1-meeting-flow) · [五轮验证报告](docs/Final-Checks.zh-CN.md) · [Test evidence](docs/final-ux-checks.json)

**Previous: v0.10.0 — general meeting terminology.** Bundles 215 original Chinese/English meeting terms, preloaded locally. Each translation receives only relevant contextual hints (up to 8 terms / 1536 additional characters); the original utterance and confirmation workflow remain intact. No extra request or UI control is added. This targets consistency, not guaranteed faster translation or language-exam certification.

[Release APK](https://github.com/bingkunxie/CSCI5629-FP2-Live-Captions/releases/tag/v0.10.0-meeting-terminology) · [词库及说明](docs/Meeting-Terminology.zh-CN.md) · [验证与限制](docs/Terminology-Validation.md).

**Previous: v0.9.0 — simpler first use.** Preparation now offers a real, isolated speech trial before starting; offline practice never claims online readiness. Records use A/X to read continuously across pages and turns. X opens one correction choice: say it again, system input or computer input, with the VR keyboard optional. Trial content is never saved or sent to a partner; corrected translations still require confirmation.

[Release APK](https://github.com/bingkunxie/CSCI5629-FP2-Live-Captions/releases/tag/v0.9.0-first-use) · [使用指南](docs/UI-Guide.zh-CN.md) · [首次使用完整流程](docs/First-Use-Walkthrough.zh-CN.md) · [79 UI screenshots](docs/Screenshots.md) · [项目简报](docs/Project-Brief.zh-CN.md) · [Validation](docs/BUILD-STATUS.md).

**Previous: v0.4.0 meeting records** — both speakers' records, source correction/retranslation, and retry without recording again. **A pages; B confirms/retries; X edits during review.** Agenda is collapsed by default. [New workflow and USB Chinese editor](docs/Meeting-Records.md) · [中文项目简报](docs/Project-Brief.zh-CN.md) · [Release APK](https://github.com/bingkunxie/CSCI5629-FP2-Live-Captions/releases/tag/v0.4.0-meeting-records).

**Previous: v0.3.2 thumbstick fix** — corrected right-stick reactions and left-stick agenda input. 73 Unity tests passed; APK installed on Quest 3. [Input details](docs/Controller-Input.md) · [Release APK](https://github.com/bingkunxie/CSCI5629-FP2-Live-Captions/releases/tag/v0.3.2-thumbstick-fix).

Independent Unity project for Quest 3 Mandarin–English captions, optional translated speech, and thumbs-up effects.

- Unity: 6000.6.0f1, Universal Render Pipeline, Meta XR / OpenXR.
- Main scene: `Assets/Scenes/FP2LiveCaptions.unity`.
- Runtime source: `Assets/Script/FinalProject`.
- Tests: `Assets/Tests/FP2/Editor`.
- Android application: `edu.umn.csci5629.livecaptions`.

Reuses the course gateway HTTP/WAV helpers and Quest setup from A3. Assignment scenes and A2/A3/A4 application scripts have been removed. Caption cancellation, paging, controller mappings and UI are retained.

Choose **Start meeting** from preparation first. Hold the right trigger to record; release to translate. Left trigger cancels, A/X page through accepted captions, and Y/right grip opens meeting home. In review, B confirms and X edits the original. Voice, language and reading comfort are explicit settings; left grip toggles camera gesture detection. See [feature controls and validation](docs/Features.md).

Use the existing course key via `UMN_GATEWAY_KEY_FILE` in the Editor. No credential was copied into this project. Android setup writes the existing key into private app data using `Tools/fp2_device_setup.py`.

The prior APK had an Android startup ANR. Its loader was blocked in ZIP decompression during first-scene loading, and the APK contained a roughly 100 MB compiled compute shader from the unused A4 inference package. A clean build now excludes that package and its cached data. The app has started successfully on Quest and displayed a live English translation using direct UMN HTTPS. The observed capture-end-to-caption-frame delay was 3.04 seconds for one utterance.

Previous baseline validation (before the conversation improvements below): the independent project imported and compiled; all 35 expanded-feature EditMode/integration tests passed (`Logs/FP2/features-reviewed-tests.xml`). The assignment projects remain unchanged. Device startup and one live speech-to-caption flow have been observed; see `docs/BUILD-STATUS.md` for the exact evidence and remaining checks.

Standalone test: the user confirmed successful translation after disconnecting USB and launching the app fresh on eduroam. For the demo, unplug before launching. Changing USB while the app is running may require an app restart to recover microphone capture.

## Conversation improvements

**Progress, November 11, 2026:** the full Unity EditMode run passed 56 tests, and 12 Python relay tests passed. A development APK is available from [GitHub Releases](https://github.com/bingkunxie/CSCI5629-FP2-Live-Captions/releases). It installed and launched on Quest 3; the user confirmed the panel displays normally. Two-physical-headset and campus gateway checks remain pending. See [build and device verification](docs/BUILD-STATUS.md).

Noise conditioning, transcript review, a persistent conversation notebook and selectable speech accents are implemented from the **right grip** meeting home and Preferences. Review is on by default. Press A through draft pages, B to confirm/save, or X to correct the recognized source and translate again. After a translation failure, B retries with the retained source. Paired notes include both speakers; see [meeting records](docs/Meeting-Records.md). See [controls and limits](docs/Conversation-Improvements.md).

## Two-headset turn-taking

Optional LAN pairing gives each Quest a fixed A/B identity. While A records, B displays a waiting message in **B's selected source language** and cannot start a competing recording. A local Python relay arbitrates simultaneous requests, tracks disconnects and forwards confirmed results. The v0.4.0 relay also assigns meeting IDs/order and replays up to 500 in-memory results on reconnect. Use the updated relay with both updated APKs. This coordination works without campus gateway access; speech processing still needs the gateway. See [pair setup, controls and offline checks](docs/Two-Quest-Session.md).

## Open and run

1. Clone this repository and open its root folder in Unity Hub with Unity 6000.6.0f1 and Android Build Support installed.
2. Let Unity resolve the packages, then open `Assets/Scenes/FP2LiveCaptions.unity`.
3. Obtain your own authorized UMN course gateway access. Keep the key outside the repository and set `UMN_GATEWAY_KEY_FILE` to its private file path for Editor testing.
4. Follow the [run guide](docs/Run-Guide.md) for building, device setup, and controls.

The gateway requires campus network access or the appropriate UMN VPN route. Credentials, APKs, recordings, logs, and Unity-generated caches are intentionally excluded from this repository.

## Credits and dependencies

This course prototype reuses the instructor-provided A3 HTTP/WAV helpers and uses Unity, Meta XR, TextMeshPro, and their dependencies. Existing third-party license and notice files are retained; their terms continue to apply. No additional project-wide license is asserted here.

Expanded features: the user confirmed translated English speech, readable Chinese with Mandarin speech, voice-off behavior, the wearer thumbs-up popup, and the other-speaker camera popup. See [Features](docs/Features.md) for controls and limitations.

## Offline Emoji and meeting agenda

Implemented: a collapsible translucent controller menu with Like/Applause/Love/Question, native tracked-hand thumbs-up shortcut, 2.5-second remote popup, and a persistent six-point meeting agenda with shared manual completion. Both features work without campus services; two-headset sharing needs the local relay. Use right thumbstick for reactions and left thumbstick for agenda editing. See [controls, laptop Chinese editor and persistence](docs/Meeting-Tools.md).

## Interface language

The headset UI follows the selected **source language**: Mandarin → Chinese UI; English → English UI. Change the source language from Meeting settings; Y returns to the meeting home outside menus. This includes status/error messages, tools, notebook, agenda and reactions; participant content and translated captions keep their own language. See [UI language behavior and development rule](docs/UI-Language.md).
