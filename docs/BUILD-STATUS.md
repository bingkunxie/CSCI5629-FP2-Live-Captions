# v0.11.2 · Second regression series

All five runs passed. The final run passed 160 Unity and 59 Python tests. See [results](second-ux-checks.json) and [coverage](Second-Checks.zh-CN.md). No new live speech measurement.

# v0.11.1 · December 12, 2026

Five sequential full EditMode and Python regression runs passed after fixes. The final run passed 155 Unity and 59 Python tests. Android code 15 installed over code 14 and reached Ready with the checked private files preserved. The streaming probe timed out and the USB relay returned HTTP 502 on a separate ordinary translation request. No online latency improvement has been established.

[Five rounds and limitations](Final-Checks.zh-CN.md) · [Device and test results](final-ux-checks.json)

# v0.10.0 meeting terminology — December 10, 2026

Bundled 215 original reviewed Mandarin/English meeting terms. One-time local preload; longest relevant phrases, English boundaries, at most 8 hints / 1536 additional characters per request. Exact utterance and existing review/records preserved. UI unchanged from v0.9.

- **146/146 Unity tests and 59/59 Python tests passed.** Independent read-only review corrected booking/concern ambiguity; no remaining important findings.
- Android **0.10.0 / code13**, APK **116617834 bytes**, SHA256 `ad628cae035e69e83066ea6ca0023ae231690e149c443128f2629a11d92c5370`.
- Build succeeded; credential/private-data archive scan and shader check passed. Bundled glossary text located inside the APK resources.
- Update installation succeeded, four checked private-file hashes preserved, version verified and cold launch reached **[FP2] Ready**. This is startup validation, not a real speech trial.
- Explicit live synthetic comparison: first baseline request **HTTP 502**, zero completed translations. No demonstrated translation-quality or latency gain, and no PSC/IELTS level certification. Desktop local matching timing is not an end-to-end or Quest benchmark.

[Full glossary](Meeting-Terminology.zh-CN.md) · [Validation and limits](Terminology-Validation.md) · [Machine-readable evidence](terminology-validation.json).

No new UI render, human study, ASR trial or two-real-headset acceptance. Existing v0.9 screenshots remain current. Keep existing campus/VPN access for online speech services.

---

# v0.9.0 simpler first use — December 10, 2026

Preparation now guides microphone permission and real short-phrase recognition/translation in an isolated session. A/X read saved records continuously across pages/turns. X opens a single correction choice with rerecord, system input, computer input and optional VR keys. Existing review, storage and report handoff remain intact.

- **132/132 Unity tests passed**, zero failures. New coverage includes preflight never publishing notes, cancellation/late results, failed trial rejection, new-check invalidation, explicit computer correction/retranslation, source-language notice refresh and reversible record page boundaries.
- **59/59 Python tests passed**; companion/relay implementation unchanged.
- **59 screenshots**: 55 actual Unity Editor views plus 4 unchanged browser captures. Synthetic data only. New trial/check/failure, correction inputs, English and large-type states inspected; no unexpected non-paginated overflow.
- Android **0.9.0 / code 12**, APK **116596396 bytes**, SHA256 `376bf6acbfd0ca01e7a6ba3106a9d1e36a97f215821d89fd44affd93cab2edbd`. Credential/private-data archive scan and APK shader check passed.
- `adb install -r` succeeded; checked private-file hashes preserved, package version verified and cold launch reached **[FP2] Ready**.
- Independent source review identified pointer-trigger precedence, retry access and language-refresh issues; all fixed and rechecked without remaining important/critical findings. Post-test changes were presentation-only label/alignment polish, included in final render/build.

[Guide](UI-Guide.zh-CN.md) · [First-use journey](First-Use-Walkthrough.zh-CN.md) · [59 screenshots](Screenshots.md) · [Machine-readable evidence](first-use-validation-2026-12-10.json).

No new human/controller/comfort or two-headset acceptance test, and no new live campus speech trial. Real preflight implementation is present; synthetic screenshots are not evidence of a successful live service call. Quest keyboard availability and language depend on OS settings. Trial pass is session-local and invalidates on language change, pause/audio-route change or new meeting; it does not guarantee future network availability.

---

# v0.8.1 question icon — December 10, 2026

Question artwork now uses a curved constant-width stroke and separate dot inside the existing blue circle. This fixes the concave polygon's incorrect triangle-fan fill. [Actual UI screenshots](Question-Icon-Fix.md).

- 124/124 Unity tests passed. Palette and local feedback preview visually checked; no text overflow.
- Android0.8.1/code11 built and scanned; APK116584260 bytes, SHA256 `4bb0691ed0d93bd7beaf96aaed2e80ee5fdfffad1bcc4dc9216cf6ac49aa39b4`.
- Installed-r with checked private hashes retained; cold launch reached Ready. No new speech, two-headset or human study was performed.
- Only question artwork changed at runtime; other reactions, controls and data formats remain unchanged. Independent source review found no issue.

[Machine-readable evidence](question-validation-2026-12-10.json).

---

# v0.8.0 reading hierarchy — December 10, 2026

Live translation, draft review and saved-record reading now have distinct text hierarchy within the existing pages. Larger captions, quiet source/translation labels and a taller record area put content first; compact controls and contextual auxiliary text reduce competing information. [Guide](UI-Guide.zh-CN.md) · [44 UI screenshots](Screenshots.md).

- **124/124 Unity tests passed**, zero failures (`reading-tests-final.xml`). Tests include literal markup rendering in both UI languages, preservation of raw confirmed/exported text, long-record pagination, page-count correctness after layout, default layout restoration and retained save warnings.
- **59/59 Python tests passed**. Computer companion code is unchanged in this release; real USB handoff and browser interaction evidence from v0.7 remains historical below.
- Actual Unity UI rendered in 40 screenshots using synthetic data. Chinese/English, long text and large reading size inspected. Only expected paginated overflow remains; initial long-record page totals were corrected to follow the settled active layout. Four unchanged computer screenshots are retained from v0.7.
- Android **0.8.0 / code 10** built; APK **116585884 bytes**, SHA256 `f986de77da859145c6ebdcf03dedcc05c04a9cb6708348054f3be1a71a3f8d25`. Decompressed credential/private-data scan and obsolete-shader check passed.
- Installed with `adb install -r`; checked private-file hashes match immediately before/after installation. Version verified and cold launch reached **[FP2] Ready**. This is startup evidence, not physical reading acceptance.
- Focused independent source review found no blocking/important defect. Final screenshots also check the compact English action labels.

[Machine-readable evidence](reading-validation-2026-12-10.json). No new human reading/comfort study, two-real-headset trial or speech-quality measurement. No changes to confirmation, stored content, export schema or network protocol. Long text remains paginated; previous notebook and replay limits still apply.

---

# v0.7.0 simple settings and report handoff — December 10, 2026

Common settings are directly accessible, with less-used controls in named categories. Ending a meeting leads to one explicit save action; the USB computer companion retrieves the immutable current-meeting report, verifies its contents, and acknowledges completion. Pending requests survive disconnects and subsequent meetings. [Guide](UI-Guide.zh-CN.md) · [38 UI screenshots](Screenshots.md).

- **120/120 Unity EditMode tests passed**, zero failures (`handoff-tests-final.xml`).
- **59/59 Python tests passed**, including failed acknowledgements, changed requests, hash mismatches, existing-file conflicts, malformed paths and background processing without a browser.
- Actual Quest USB synthetic report probe passed: background copy, content verification, matching receipt and idempotent retry. Probe-only files removed; original private data hashes unchanged.
- Actual browser UI with synthetic data passed editing, pending headset confirmation, automatic report status, folder-button invocation, local report reading and language switching. The folder opener was mocked in the browser fixture.
- Android **0.7.0 / code 9** built; APK **116582748 bytes**, SHA256 `67a7706c1f97c495b217ac6ab7cf613f2708869cf28d936e5866bbfe64d83e69`. Decompressed credential/private-data scan and obsolete-shader check passed.
- Installed using `adb install -r`; immediate pre/post-install private hashes matched. Cold launch logged **[FP2] Ready. Route=USB / laptop VPN relay**. This is startup evidence, not physical controller or speech acceptance.
- All **38 screenshots** (34 Unity Editor, 4 browser) use actual application UI with synthetic content; no text overflow detected. They are not headset photographs or human evaluation.
- Focused independent source review found no blocking/important issue. Practice is a full learning flow and still exits to meeting home; settings categories, comfort and computer help return to common settings.

[Machine-readable evidence](handoff-validation-2026-12-10.json). No new human usability/comfort evaluation, two-real-headset trial or campus speech-quality test. A successful transfer receipt records a completed copy, not continuous backup. Existing notebook/replay limits remain documented in the guide.

---

# v0.6.0 guided meetings — December 10, 2026

Simplified meeting pages, contextual controls/status, microphone-free first-use practice, persistent reading preferences, and one USB computer companion are implemented. Reaction artwork now explicitly requires its CanvasRenderer dependency, fixing missing icons. [Guide](UI-Guide.zh-CN.md) · [All UI screenshots](Screenshots.md).

- **116/116 Unity EditMode tests passed**, zero failures (`experience-tests-final.xml`).
- **47/47 Python tests passed**, including companion HTTP/origin checks, Unicode/length validation and report handling.
- Actual Quest USB probe passed: title/source transport, length rejection, report retrieval/copy; original configuration and notebook hashes unchanged. Probe-only data removed.
- Actual browser UI with synthetic data passed loading/editing/sending, explicit pending-headset-confirmation feedback, report list/copy and language switching.
- Android **0.6.0 / code 8** built, APK **124125116 bytes**, SHA256 `90eefa6e7095aa37ae6ab00bb5e663ce9fb315d271a56d058d3aee383a60d16a`. Decompressed credential/private-data scan and obsolete-shader check passed.
- Installed with `adb install -r`; original private data hashes matched immediately before/after installation. A verified cold launch logged **[FP2] Ready. Route=USB / laptop VPN relay** at device time 10:23:53.541. This verifies startup, not physical controller or speech acceptance.
- All 35 screenshots are actual-code Editor/browser captures with synthetic data, not headset photographs. Floating overlays are framed separately to show their complete contents.
- No new human comfort evaluation, two-real-headset trial or campus speech-quality requests. Previous historical evidence below remains historical. Preferences improve configurability; subjective comfort is not yet measured.

[Machine-readable evidence](experience-validation-2026-12-10.json). First-use practice does not write meeting notes or access the microphone/network. The computer tool checks configuration presence, not speech-service availability. Draft/record/replay limits remain as documented in the guide.

---

# v0.5.0 meeting workflow — December 8, 2026

Prepare → Converse → Review is implemented across the application and paired relay. [Workflow guide](Meeting-Workflow.md) · [中文使用说明](Meeting-Workflow.zh-CN.md).

- **103/103 Unity EditMode tests passed**, 0 failures (`build/workflow-tests-release.xml`).
- **37/37 Python tests passed**, including actual TCP clients and persistent relay metadata/sequence.
- Chinese/English actual runtime UI rendered in Editor with synthetic sample data and visually inspected; screenshots are explicitly labeled as Editor previews.
- Android **0.5.0 / versionCode 7** built; APK **116553992 bytes**, SHA256 `e5d488e1ebc9422cb165f5539f63c374d425ebb46fcfc3c557bf527d9feb7d17`. Saved-credential/decompressed APK scan and obsolete-shader checks passed.
- Installed using `adb install -r` on the connected Quest, retaining existing private app data. Current launch logged [FP2] Ready using the retained USB relay. Original private configuration hashes matched before/after installation. This is startup evidence, not human interaction acceptance.
- No new campus gateway requests, real two-headset user trial or human evaluation were performed. Historical checks below remain historical.

Meeting metadata and sequence now survive restarts; replay remains bounded to 500 memory-only messages. Local notebook retains up to 500 turns. User-confirmed archiving can preserve stranded outgoing packets without sending them into a new meeting. Reports include saved turns and agenda, not inferred summaries. See [machine-readable evidence](workflow-validation-2026-12-08.json).

---

# v0.4.0 meeting records — December 8, 2026

Implemented both-speaker meeting records, source correction/retranslation and translation-only retry. A pages, B confirms/retries and X edits during review; agenda is collapsed by default. See [workflow](Meeting-Records.md), [中文操作说明](Meeting-Records.zh-CN.md), and [项目简报](Project-Brief.zh-CN.md).

- Final Unity EditMode suite: **89/89 passed**, 0 failed (`build/records-tests-final.xml/log`).
- Python relay/editor suite: **26/26 passed**, including real TCP reconnect replay, duplicate-publication handling, Unicode HTTP editing and stale/cross-origin request rejection.
- Actual Quest USB source-editor probe: Unicode and shell-special characters round-tripped as data; synthetic probe files removed. This checks the USB text path, not human headset keyboard usability.
- Android **0.4.0 / versionCode 6** built successfully. APK size **116428596 bytes**; SHA256 `17cdf79075309d892d140401db83e1a40943aa2176309987b148cf5d3234b939`. Staged-key scan, decompressed APK credential/private-data scan and obsolete-shader check passed.
- Installed with `adb install -r` on the connected Quest; version verified and existing private configuration/notes retained.
- Device application-level record probe **could not complete**: Quest reported `Launch is blocked because: a Reprojected OS dialog is currently showing`, with Guardian as the reason. No `[FP2] Ready` evidence was observed for this run. The probe's original private files were restored and verified; system dialogs were not bypassed.
- No new campus gateway calls, actual two-headset human trial, or translation-accuracy evaluation in this release. Historical evidence below remains historical.

Records are capped at 500 local turns. Relay replay is bounded to 500 in-memory results and is lost on relay restart. Drafts remain in memory; accepted pending publication is stored privately. Full synchronization requires both new APKs and the updated relay.

---

# Final project build status

## Thumbstick input fix — November 12, 2026

- Fixed the reported right-thumbstick menu failure. The old control-name path does not resolve on the installed Oculus Touch/Touch Plus layouts; Primary2DAxisClick is a usage and thumbstickClicked is the control.
- Corrected right/left handed bindings and added Unity XR/Meta state fallback for runtime-created action sets. Sources are combined before edge detection to prevent hold-repeat/double toggles. Release is required after focus loss/disable.
- **73 Unity EditMode tests passed**. Isolated input tests use the actual SDK layouts, reproduce the old unresolved binding, and verify correct right-stick open/hold/release/close, left-stick agenda selection, nonactivation by A/touch, and resume behavior.
- Android **0.3.2 / versionCode 5**, 116,411,516 bytes, built and installed on the connected Quest. The app process exists, but foreground readiness was blocked by the Quest Guardian/system dialog; no Ready marker was observed during the unattended check.
- SHA-256: 464beeeda29d35d09f5b6ddec35c5ca544208d837d009595e897d4d475492c2b. Decompressed credential/private-data and obsolete-shader checks passed.
- User requested autonomous offline completion without questions. Physical button acceptance is not claimed from simulated input tests; no physical right-stick event was observed at this checkpoint. Two-real-headset wireless and remaining campus-dependent trials are outside the verified results.
- [Controller input details](Controller-Input.md). No campus gateway request was needed for this fix.

## Source-language UI — November 12, 2026

- Added a shared 154-entry UI catalog. Mandarin source selects Simplified Chinese UI; English source selects English UI, independent of the translation target.
- Localized main labels, hints, capture/gateway errors, voice names, tools/notebook controls, meeting agenda editor and reaction notices. Existing notices/toasts refresh on source change; participant content and drafts remain unchanged.
- All relevant main-panel text uses the bundled CJK font. Repository AGENTS.md records the rule for subsequent development.
- Full Unity EditMode suite: **70 passed, 0 failed**. New integration tests cover both source directions, tools/notebook/hints, capture errors, gesture statuses, existing notices, draft preservation and popup lifetime.
- Android **0.3.1 / versionCode 4** built, passed decompressed credential/private-data and obsolete-shader checks, and installed on Quest 3. The app reached Ready on the existing working USB laptop relay.
- APK: 116,406,296 bytes; SHA-256: 490ccb1bc42b52058eca507d285e83c9a4b6bebf7f2ebace373933db224bbfd1.
- Quest system dialogs/keyboards follow OS settings; participant input and translated captions are intentionally not UI-translated.
- [Language behavior and development rule](UI-Language.md).

## Campus voice checkpoint — November 12, 2026

**AI speech playback passed the user-confirmed Quest test. Work paused after this feature at the user's request.**

- All five implemented voice presets returned valid, non-silent 24 kHz mono PCM WAV from the real gateway: alloy, en-GB-SoniaNeural, en-AU-NatashaNeural, zh-CN-XiaoxiaoNeural and zh-TW-HsiaoChenNeural.
- Headset direct access failed while it was connected to UofM-Guest. The laptop's gateway requests succeeded. Configured the existing USB loopback route and fixed the relay's macOS-only certificate-file path by using Python's default verified TLS context.
- Through the relay, actual headset transcription, translation and speech requests returned HTTP 200. The user confirmed audible English playback and normal behavior.
- One observed turn reached the caption in 3.02 seconds (transcription 1.20 s, translation 1.79 s); this is not a benchmark average.
- Voice availability was checked for all presets; individual subjective accent comparison inside the headset remains unverified.
- The running setup requires USB, the local relay and laptop campus/VPN access. The APK is unchanged at 0.3.0; the fix is in the laptop Python relay.
- No noisy-speech, overlapping-speaker, two-real-headset or camera-classifier acceptance was performed in this checkpoint.
- Evidence: [voice validation metadata](voice-validation-2026-11-12.json). No course credentials, user speech or notebook contents are included.

## Offline meeting tools — November 12, 2026

- Implemented four offline reactions, a collapsible translucent controller menu, native local thumbs-up shortcut, 2.5-second popup, and persistent shared six-point agenda with manual completion.
- Full Unity EditMode suite: **65 passed, 0 failed**, including actual overlay trigger consumption, draft conflict preservation, popup expiry and checkbox identity. Python: **20 passed** (7 meeting-feature tests and 13 relay tests), including real TCP clients and local HTTP editor.
- Android development APK **0.3.0 / versionCode 3** built successfully and installed on Quest 3; 116,397,352 bytes.
- SHA-256: 9a06f65a2c8dd675287c554c3878123b94f487962db733a381c0d8593589754f.
- Decompressed APK scan found neither saved course credentials nor pairing token/private app files. Obsolete A4 shader check passed.
- Actual Quest B connected over USB reverse to a simulated peer A without campus services. Runtime evidence confirmed all **four reaction displays** and **three agenda snapshots**, including an item completion update. The temporary probe restored prior private files byte-for-byte. The headset was then deliberately returned to standalone mode for immediate offline use with one available Quest; the prior pairing configuration remains backed up privately.
- The user confirmed the new agenda panel and Reactions button are visible in the headset. Physical controller selection, native thumbs-up usability and two-real-headset wireless acceptance remain separate from these automated/device-receive checks.
- Local browser rendering verified Chinese/English agenda text and checked-item strike-through.
- Campus speech/translation/TTS testing remains deferred. Sharing uses the local relay; standalone mode provides local agenda editing/checking and explicitly labeled reaction preview.
- [English controls](Meeting-Tools.md) · [中文操作说明](Meeting-Tools.zh-CN.md)

## Two-Quest implementation verification — November 11, 2026

- Implemented LAN turn arbitration, fixed device roles, source-language wait messages, peer result display and disconnect/timeout recovery. Added an optional USB pairing route for isolated Wi-Fi.
- Full Unity 6000.6.0f1 EditMode run: **56 passed, 0 failed**. This includes the prior caption/audio/notebook/voice tests, gateway request construction and new controller-level wait-language/capture-blocking tests and Android network-policy path/idempotency tests.
- Python relay tests: **12 passed**, including two real TCP clients, competing requests, Unicode result delivery, role rejection, disconnect and lease expiry.
- Android development APK built successfully: 116,377,560 bytes. The obsolete A4 shader check passed. A scan of decompressed APK entries found neither the configured course key nor the private pairing token, and no private notebook/config files.
- APK SHA-256: 5532d7feb3f37949f361336bb7bf3347457701ac77e3d0ef9612d207382fe13e.
- Installed the APK on the connected Quest 3 and provisioned private configuration. Quest-to-laptop pairing protocol connectivity passed through USB reverse (real device received state messages). Direct Wi-Fi TCP connectivity did not pass on this network; creating a narrowly scoped firewall rule was denied by Windows, so no firewall change was made.
- The initial launch was blocked by a Quest system dialog. After the user woke the headset and the previous application was closed, FP2 launched successfully. App logs confirmed localized speaking/processing and ready messages received through the paired session. The user confirmed the caption panel is clearly visible and displays normally.
- A simulated peer exercised the protocol; no synthetic conversation was added to the notebook. A second physical headset is unavailable, and the user explicitly deferred that trial. Do not treat this as two-physical-headset verification. The installed headset was returned to single-headset mode to avoid waiting for an absent peer.
- Two-physical-headset behavior and real gateway accent availability remain unverified.
- Windows build fixes: independent Android toolchain, short Gradle cache alias to avoid the 260-character Ninja limit, and a callback that accepts either Gradle-root or unityLibrary paths while preserving HTTPS-only defaults and loopback-only development HTTP.
- The Meta SDK emitted an editor telemetry Process.Kill exception after Unity reported build success. The produced APK passed structural checks and installed successfully; this exception was not an Android application crash.
- Course gateway tests remain deferred at the user's request.

## Earlier source checkpoint — November 11, 2026

This checkpoint adds audio conditioning and quality gates, review-before-publish, a private persistent conversation notebook with Markdown export, regional TTS voice selection and a right-grip tools menu. Existing bidirectional translation and gesture features are retained in source.

Verification for this checkpoint:
- 39 standalone core NUnit cases passed, 0 failed, covering existing caption/voice/gesture logic and the new audio, review and notebook logic.
- Regional voice HTTP request tests were added but have not yet run in Unity.
- Full Unity EditMode compilation/tests and Android APK build are pending. The initial Unity import failed in editor-shipped render-pipeline dependencies; missing files were traced to installer path length. Repair using a shorter D-drive installation alias is underway.
- The new checkpoint has not been installed or verified on Quest 3. Earlier device results below apply to previous builds.
- Course gateway voice checks timed out. Campus-network tests are deferred at the user's request. Regional voice availability and audible accents remain unverified.
- Audio filtering is conservative high-pass/gap attenuation, not speaker separation. Review and manual speaker labels help manage mixed speech; overlapping-speaker recognition accuracy is not established.
- Audio-route recovery logic was added, but physical USB hot-plug recovery remains unverified.

This is a source progress checkpoint, not a validated APK release. See [new controls and limitations](Conversation-Improvements.md).

## Earlier build history

Date: November 10, 2026.

The independent project passed 12 EditMode tests. The course transcription and translation endpoints passed a synthetic Mandarin test on eduroam: transcription 2.255 seconds and translation 1.505 seconds, with the time correction and library floor preserved. Those are computer-to-gateway results, not headset latency.

The previous APK produced a reproducible Android ANR. Android main thread waited in GameActivity.surfaceDestroyed; Unity main thread waited for first-scene asynchronous loads; the active loading thread was in ZipFile.InflateRead. No caption script startup marker appeared.

The new project removes the unused A4 inference package, including a roughly 100 MB compiled compute-shader resource seen in the previous APK. This is a targeted candidate fix, not yet a confirmed resolution. The new Android build and subsequent device test are in progress.

## Device verification after clean build

The initial incremental APK retained the obsolete shader despite the source package removal. A clean Android build removed it; `Tools/check_caption_apk.py` rejects the old artifact and passes the new artifact. Unity data fell from about 187.6 MB to 76.9 MB uncompressed.

The new app reached its Ready state and rendered the caption panel over Quest passthrough. A live microphone capture of 2.48 seconds produced the displayed English caption “Hello, may I ask what your name is?” using direct UMN HTTPS. Measured capture-end to caption frame: 3.04 seconds (transcription 1.32 s, translation 1.70 s). This is one observed utterance, not a benchmark average. A very quiet initial capture was rejected locally.

Evidence: `Logs/FP2/live-device.log`, `quest-caption-panel.png`, `quest-live-translation.png`, and `validation.json`. USB-disconnected confirmation and the speaker's meaning check are pending.

## Standalone confirmation and microphone limitation

The user confirmed that Mandarin-to-English translation works. Disconnecting USB while the app was already running caused repeated “too short” messages; reconnecting restored normal recordings. The user then fully closed the app, disconnected USB, and launched it from the headset. Translation worked in that untethered run on eduroam.

Standalone operation is therefore confirmed for a fresh launch without USB. Hot-plug microphone recovery remains unresolved. Demo procedure: disconnect USB before opening the app; restart the app after a USB/audio-route change if capture reports “too short.” Do not claim the hot-plug bug is fixed.

Additional capture metadata diagnostics were added (elapsed hold duration, microphone active state, sample position, clip frequency, and cancellation state). They do not log speech or credentials. The diagnostic source build retains `BuildOptions.Development`, because device credential provisioning depends on `adb run-as`; a release-build change would require separate fresh-install provisioning validation.
