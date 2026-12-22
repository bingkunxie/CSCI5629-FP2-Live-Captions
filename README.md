# SpeakRoom VR for Meta Quest 3

**CSCI 5629, Fall 2026, Team 05**

Tianlin Lu and Bingkun Xie

Use [feature/speakroom-vr](https://github.com/bingkunxie/CSCI5629-FP2-Live-Captions/tree/feature/speakroom-vr) for the final project. **Talk to a person** displays English/Mandarin captions in passthrough. **Practice with AI** lets you answer a virtual examiner, review your turns and rehearse a sentence you chose to save.

## Review without a headset or course key

1. Extract the source ZIP to a short path. In Unity Hub, add the folder containing `Assets`, `Packages` and `ProjectSettings`. Use **Unity 6000.6.0f1** with Android Build Support, SDK, NDK and OpenJDK. Let Unity restore its locked dependencies on the first import. Keep the embedded Meta XR package in `Packages`.
2. Open [Assets/Scenes/SpeakRoom.unity](Assets/Scenes/SpeakRoom.unity) and press Play. The room and avatars appear at runtime. In Game view, use the mouse to select **Practice with AI → Virtual room**. Inspect the setup and **More settings**, then return with **Modes**. Stop before **Get ready** without gateway access.
3. To check offline behavior, open **Window → General → Test Runner → EditMode**. Run `SpeakRoomFlowTests`, `SpeakRoomConversationTests`, `SpeakFeedbackTests` and `SpeakRoomArtTests`. These cover input, retry, coaching and mesh switching. From the repository root, run `python -m unittest discover -s Tools -p "test_*.py"` for the companion tools.

## Run on Quest 3

The standard Build Settings list still points to the earlier meeting app. Use **SpeakBuild.Build** to select the FP3 scene and package. The [build and device guide](docs/SpeakRoom.md#build-and-test) gives commands for Windows and macOS, including microphone access, the campus route and optional USB relay. The direct installation uses Python 3, ADB on PATH, one authorized Quest 3 and your own authorized UMN AI Gateway key outside the project. The ZIP includes no keys or compiled player.

On the headset, point and squeeze the right trigger or use hand tracking to pinch. For the shortest demo choose **Practice with AI → Virtual room → Get ready → Start practice**. Answer after the opening question. Pause to submit, or select **Use left trigger**, hold it while speaking and release to send. Choose **Finish** to review. For live captions, ask the other person for consent before starting or saving a sentence. Speech processing needs a working service connection.

## Where to look

| Review question | Entry point |
| --- | --- |
| How do mode choice, recording and retries work? | [Application](Assets/SpeakRoom/SpeakApp.cs), [person mode](Assets/SpeakRoom/SpeakApp.Chat.cs), [audio](Assets/SpeakRoom/SpeakApp.Audio.cs) |
| How does a translated line become a practice prompt? | [Saved lines](Assets/SpeakRoom/SpeakApp.Saved.cs), [session and feedback](Assets/SpeakRoom/SpeakInterview.cs) |
| How does the avatar move and change detail? | [Acting](Assets/SpeakRoom/SpeakHumans.Acting.cs), [distance and load](Assets/SpeakRoom/SpeakHumans.Proximity.cs), [room placement](Assets/SpeakRoom/SpeakApp.Room.cs) |
| What was tested? | [Editor tests](Assets/Tests/FP2/Editor), [verification and limitations](docs/SpeakRoom.md#verification-on-2026-12-16) |

Tianlin Lu developed the FP2 WebXR prototype and drafted the presentation. Bingkun Xie developed the Unity client, integrated speech services and tested the system. See the [Noto font notice](Assets/Fonts/NotoSansSC/SOURCE.txt), [font license](Assets/Fonts/NotoSansSC/OFL.txt) and [Meta XR package license](Packages/com.meta.xr.sdk.all/LICENSE.md). The legacy notes below document the course A3 helpers and earlier meeting tools.

<details>
<summary>Earlier FP2 meeting prototype, old releases and setup</summary>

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

</details>
