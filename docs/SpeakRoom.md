# SpeakRoom VR

Open Assets/Scenes/SpeakRoom.unity in Unity 6000.6.0f1. The scene builds the studio and avatars at runtime. Put on the Quest while seated and facing forward. To realign, hold the Meta button on the right controller.

## Choose who to talk to

**Talk to a person** opens Quest passthrough with a small caption panel below the other person's face. No room scan or AI examiner is involved. Choose the language direction to select what the other person speaks, English or Mandarin. Tell them that the headset sends speech to the course transcription and translation services and get their agreement. Choose **Start captions**, grant microphone permission if asked, then press Start again if necessary. The translation appears above the original words.

- Captions update by phrase after about 0.64 seconds of quiet or up to nine seconds of speech, plus network time. The microphone can collect the next phrase while previous phrases translate. If three phrases are waiting, capture pauses until the service catches up. If translation fails after transcription, **Retry translation** uses the retained words before processing any later phrases already waiting in memory. If recognition returns no words, restart captions and repeat the missed phrase. Pausing, leaving or switching languages clears pending speech.
- Choose **Pause** to stop the microphone or **Back** to leave. Removing the headset pauses capture. Changing direction cancels pending phrases, clears the old caption and restarts only if you were listening. The app does not save this mode as a meeting recording. It uses one microphone and a manually selected source language, so take turns and avoid overlapping speech.

**Practice with AI** opens the room choice first. After choosing the environment, select the language and practice options. Use **Modes** on that screen to change who you talk to.

## From a conversation to AI practice

1. Ask the other person before saving or reusing their words. In **Talk to a person**, choose **Save for AI** when both lines are visible. This saves the displayed text pair on this headset. It works while captions are running or paused. Only a completed translation can be saved. A saved line is marked **Saved**.
2. Choose **Back → Practice with AI**, then either room. On the setup screen choose the language you want to speak. **Saved lines** appears beside **Get ready** only when you have saved something.
3. Browse with **Previous** and **Next**. Your practice language is on top. **More** pages through a long pair. Choose **Practice in English** or **Practice in Mandarin** to send that side of this one pair to the course AI service. The AI plays a conversation partner, asks a related question and follows up on your answer. The usual exam topic stays available when you return to setup. Level, session type, duration, voice style and whiteboard settings still apply.
4. Use **Remove** and confirm to delete one pair. Removing the last pair restores the original setup screen.

Saving uses the app's private files on the headset. This collection contains only the text pairs you select, with no audio, conversation history, timestamps or room data. Identical pairs are stored once, newest saves first. Up to 50 pairs fit, each side at most 1,024 UTF-16 code units. A full collection requires removing a pair before saving another. A read or write failure does not replace a damaged collection with an empty one. Saving adds no network request. Normal captioning still uses speech and translation services. During rehearsal the selected line is included with your AI questions and coaching, never with unrelated sessions. Test with sample text if you share a headset.


## AI room choice on Quest 3

**Virtual room** opens the interview studio without a scan. To place an examiner in your surroundings, choose **Real room**. Use **Back** on the scan screen to return to the room choice.

1. Choose **Scan room** and grant spatial data access when Quest asks. Follow Space Setup around the room and include the floor and furniture. If you already mapped this room, **Use saved scan** loads that map. Scan again after moving furniture.
2. Aim the right controller at clear floor at least 75 cm away. Hold the trigger and drag to move the standing examiner. Release at a valid spot to keep that position. You can drag again before selecting **Done**.
3. To seat the examiner, aim at a low scanned surface or drag within 20 cm of its edge. An orange outline marks the top. The examiner snaps near the edge facing you. Drag back onto open floor to stand, or switch **Auto-sit on** to **Stand only**. A usable top must be more than 2 cm above the floor, strictly below half the 1.78 m avatar height and at least 35 cm wide and deep. Only horizontal planes and volumes identified in Quest's room model count. The outline is for the virtual character and does not assess whether a real object can support a person.
4. Choose **Done**, then **Get ready**. To reposition before an interview, open the room field again and choose **Real room**. Choose **Virtual room** to return to the studio. The room choice and position last for the current app session. Existing language, task and interview settings stay in place.

The app uses the Meta XR Scene API and MR Utility Kit locally. The app does not include room geometry or passthrough images in speech requests. If permission is denied, allow spatial data in Quest app settings, or use the studio. If the floor or a seat is missing, finish a new scan that includes the relevant furniture. Space Setup and optical alignment must be checked on the headset.

## Quick interview

1. Point the right controller and squeeze its front trigger to select an option. With Quest hand tracking enabled, put both controllers down and keep your hands in view. Point with your right hand and pinch your thumb and index finger to select. The interface starts in English. The language button changes the interface independently of the interview.
2. Start with English, IELTS, Practice and 3 minutes. **More settings** contains the level, examiner style and whiteboard. The setup screen shows these three choices together. For Mandarin try HSKK. For a custom topic select Other and use the letter keyboard or Dictate in your practice language.
   Practice and mock exam remember separate whiteboard settings for this visit. Select **Other** to enter a topic. **Cancel** preserves your previous task and text. **Use topic** confirms your changes.
3. Choose **Get ready**. The gateway prepares the opening and audio. The ready screen identifies your examiner. Sarah, Marcus, Lin and David each use a distinct English and Mandarin voice. All four appear in shuffled order before the next rotation, with no consecutive repeats. The app remembers the most recent examiner across launches. Changing setup before starting or retrying a failed request keeps that assignment. The examiner’s appearance is independent of the selected interaction style. Choose Start practice when ready. If asked, allow microphone access and press Start again.
4. Wait for the examiner to finish. Answer naturally. A pause of about 1.55 seconds submits the turn. For deliberate control, choose Use left trigger, hold it to talk, and release to send. Use auto restores automatic listening. The app also returns to automatic listening when it detects bare hands. A single recording is limited to about one minute.
5. Look right for the full transcript. Larger originals appear above smaller translations as each turn completes. Either thumbstick scrolls up or down. You can also pinch the board and drag the text with your right hand, or drag with the right trigger. Older turns stay in place while you read. Scroll to the bottom or select Back to latest to follow new turns again. Hide board / Show board changes visibility during the session. Mock exam defaults to hidden captions and uses more formal prompts. Both modes are timed practice, without official grading.
6. Pause to take a break. Repeat replays the current question. When a request fails, the retry message identifies the stage. Retry can reuse the current answer clip, request the next question or play the question again. Finish requests coaching based on the most recent six answers. Speech and text go through the UMN course services. Session answers are temporary. Feedback explanations follow your interface language, while suggested phrasing follows the language you practice. The app checks that the quoted phrase appears in your transcript and retries once if the response cannot be used. If both attempts fail, a labeled local exercise uses your latest answer. Use **Refresh** to request coaching again, or **Retry feedback** if the request failed. **Practice again** keeps the same topic, including a selected saved line, and starts a fresh conversation with a new examiner. If a refresh fails, the last readable feedback stays on screen, including your current page. **Edit setup** returns to the options.

## Avatars and studio

The four examiners use the same animated portrait in both room modes. The project generates their faces, hair, clothing and skin textures in Unity. The existing Meta XR hand models are still used. Brief glances, blinks, breathing and changes in posture follow the interaction cues. These motions use no camera input.

The studio combines the furniture, flowers, pottery and window scenery into five static meshes. The foreground pines provide parallax as you lean, while the distant lake and the framed print share a texture. The oak desk remains 75 cm high for hand placement.

The studio has 34,456 triangles. The player prepares the four examiners at scene load and activates one at a time. This trades a longer load and additional resident meshes for smoother transitions. Inactive participants do not animate, render or subscribe to hand tracking. The desk controls keep their existing canvas when only the status text changes.

### Distance and detail

The active examiner has three adjustable surfaces. The face, crown and jacket use the same parametric models at both distances. Skin creases, iris shading, a tapered hairline and coat folds add local detail. At 1.72 m from the face, a background task starts sampling the close surfaces. The app uploads one mesh per frame, then swaps the existing renderers below 1.38 m. It retains the current expression. The normal meshes return beyond 1.55 m. Four seconds outside 1.72 m release the extra buffers. Hiding or changing the examiner also releases them. The hands and room stay at their usual resolution.

When rendering repeatedly misses the 72 Hz target, the close view first reuses the desk jacket, then the desk hair. The face retains the dense mesh throughout. Each step takes 0.48 s of accumulated slow frames above 20.83 ms, with healthy frames reducing that total. Pauses above 120 ms are ignored. Stepping back past 1.55 m and approaching again allows the full model to return. In the diagnostic log, `trim=0` at the end of a close sample means full detail. A value of 1 or 2 reports which protective step was active.

| Examiner | Previous full model | Desk | Close | Increase at close range | Previous head | Close head |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Sarah | 240,124 | 193,648 | 862,336 | 259.12% | 149,756 | 611,256 |
| Marcus | 257,248 | 207,992 | 862,460 | 235.26% | 158,384 | 605,536 |
| Lin | 279,400 | 227,552 | 899,360 | 221.89% | 187,484 | 647,392 |
| David | 259,792 | 210,128 | 876,536 | 237.40% | 156,032 | 616,272 |

Counts compare active triangles at full detail with commit `a61e369`. The full seated model includes the head, torso, legs, sleeves and both OpenXR hands. The learner and studio are excluded. Head counts are a subset of the full model. The percentage measures the change in triangle count from the previous version to the highest detail level. The standard view reduces triangle counts by 18.6–19.4%. Run `SpeakRoomArtTests` in Edit Mode to check both distance budgets, expressions, desk contact, jaw clearance, mesh reuse and switching.

The microphone path writes PCM16 directly from the conditioned sample array and reuses a level-meter buffer across phrases. Typing a topic updates its text in place, keeping the keyboard and pointer targets intact.

### Reproducing the Quest frame check

Use a development build, a stationary Quest in a safe play area and a short synthetic English voice clip. The test uses the virtual studio and never opens the microphone. All test files are single-use inputs in the app's private directory. A normal launch has no test UI.

1. Copy a 16 kHz, mono, PCM16 WAV of 8 to 10 seconds into `files/frame-voice.wav` using Android `run-as edu.umn.csci5629.speakroom`. The file size limit is 2 MB.
2. In that same private directory write `replay` to `frame-check` for the four-examiner run. Use `close` for a stationary near view, with the virtual head moved forward by 80 cm. It waits for the dense mesh and checks that it remained active. The alternative value `online` uses the configured gateway for an opening question, synthetic answer, transcription and follow-up. It can consume gateway usage. Use only generated audio.
3. Cold-start the app, keep input focus and collect `adb logcat` for the SpeakRoom process. Filter for `[SpeakFrames]` and `VrApi`. A valid run ends in `[SpeakFrames] complete`. Start again with fresh inputs if interrupted. Do not count menu or background frames.
4. Each replay window lasts 18 seconds after warm-up. It includes an opening, listening, thinking, a transcript change and another spoken turn. Check frame intervals and stale frames separately. At 72 Hz, the test flags Unity intervals above 20.83 ms. The desk check samples the skinned hands after the timing window. Negative clearance in millimetres means penetration. The first examiner is already selected, so only switches 1 through 3 measure a change of examiner.

### Verification on 2026-12-16

The ARM64 development APK was installed with an in-place update on a Quest 3. Its SHA-256 matched the local package. A normal cold start reached the conversation chooser without starting a microphone recording. The headset requested physical boundary confirmation before the sustained frame test could start. There is no current measured FPS, online speech latency or worn passthrough result for this build. The December 15 figures below describe the earlier build.

In the editor, the streaming test cancelled an in-progress load, approached again, selected the close model, exercised both load protections with injected frame durations and verified that the same detailed animated face stayed attached. A separate sweep sampled 1,848 hand poses across the four examiners. The smallest sampled heights above the desk were 1.42 mm for hands and 1.42 mm for sleeves. These checks cover the tested poses only.

The signed package is 99,037,470 bytes. To avoid unused space from incremental APK packaging, the Gradle launcher packaging task ran again on the same compiled inputs. The SHA-256 of each of the 809 ZIP entries matched the incremental build. The size difference primarily comes from the packaging layout.

### Quest 3 measurements on 2026-12-15 (previous version)

The Android player prepares its JSON and request handlers during scene loading without sending a request. Bilingual replies batch new glyphs and update the answer translation and next question in a single layout pass.

The test headset ran at 72 Hz in the virtual studio. The baseline was `aa5d0e1` with the frame sampler enabled. A slow interval is longer than 20.83 ms. The replay P99 is the largest P99 across the four 18-second samples. FPS is the recorded frame count divided by elapsed time. Stale is the headset compositor count in the complete one-second windows.

| Run | Frames | FPS | P99 ms | Max ms | Slow intervals | Stale / windows |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Previous replay | 5,185 | 71.96 | 13.89 | 27.78 | 3 | 7 / 69 |
| Updated replay | 5,186 | 71.99 | 13.89 | 27.78 | 1 | 7 / 68 |
| Previous AI exchange | 1,637 | 71.73 | 13.89 | 55.55 | 3 | 7 / 22 |
| Updated AI exchange 1 | 1,575 | 71.81 | 13.89 | 27.78 | 4 | 7 / 21 |
| Updated AI exchange 2 | 1,450 | 71.79 | 13.89 | 27.78 | 4 | 9 / 20 |

- The three examiner switches took 1.9, 1.6 and 1.7 ms, down from 241.0, 235.8 and 278.4 ms. These timings cover the switch itself. Average replay GPU utilization rose from 71% to 80%. The first baseline run had a head angle change, so GPU measurements are approximate.
- The lowest resting hand vertices went from 5.28–12.18 mm below the desk to 1.42–3.02 mm above it. In the Editor, each of seven gestures was sampled at 33 times per hand per examiner. None of the 1,848 updated samples penetrated the desk or approximate jaw profile by more than 0.5 mm.
- The campus gateway timed out. For the AI runs, a temporary local USB test service used Windows speech recognition, Qwen2.5 0.5B Instruct and Windows speech synthesis. Sarah asked a question, the app processed a synthetic answer and the model generated a spoken follow-up. Reply waits of 7.62 and 6.20 seconds apply only to this setup. The test service is external to the APK.
- Both updated exchanges still had brief slow intervals around request and transcript transitions. The first also had one VrApi tear event. These short, stationary runs do not measure long-session thermals, physical microphone capture, head motion or passthrough placement.

## Build and test

The project uses Unity 6000.6.0f1 with Android Build Support. Enable developer mode on Quest and authorize USB debugging for device installation. Use a short extraction path, open the project once in Unity Hub, allow dependency restoration and close the Editor before batch commands. On a clean import, Unity's API Updater may migrate the GUID reference in the cached Meta XR audio package. If prompted, allow the update and wait for recompilation to finish. The class [SpeakBuild](../Assets/SpeakRoom/Editor/SpeakBuild.cs) opens the SpeakRoom scene explicitly and builds the development package `edu.umn.csci5629.speakroom`. Leave Meta XR DevAgent disabled. The build excludes its automatically injected editor connection settings.

### Windows PowerShell

From the project root, adjust the editor location if Unity Hub is installed elsewhere. The test and build commands do not require an API key.

```powershell
$unity = 'C:\Program Files\Unity\Hub\Editor\6000.6.0f1\Editor\Unity.exe'
New-Item -ItemType Directory -Force -Path Logs | Out-Null
$filter = 'SpeakRoomFlowTests;SpeakRoomConversationTests;SpeakFeedbackTests;SpeakRoomArtTests'
& $unity -batchmode -nographics -projectPath "$PWD" -buildTarget Android -runTests -testPlatform EditMode -testFilter $filter -testResults "$PWD\Logs\speak-tests.xml" -logFile "$PWD\Logs\speak-tests.log" | Out-Host
if ($LASTEXITCODE -ne 0) { throw 'Check Logs/speak-tests.log' }
& $unity -batchmode -nographics -projectPath "$PWD" -buildTarget Android -executeMethod SpeakBuild.Build -logFile "$PWD\Logs\speak-build.log" | Out-Host
if ($LASTEXITCODE -ne 0) { throw 'Check Logs/speak-build.log' }
python Tools/check_caption_apk.py build/SpeakRoom/SpeakRoom.apk
```

### macOS shell

```sh
UNITY_EDITOR=/Applications/Unity/Hub/Editor/6000.6.0f1/Unity.app/Contents/MacOS/Unity
mkdir -p Logs
"$UNITY_EDITOR" -batchmode -nographics -projectPath "$PWD" -buildTarget Android -runTests -testPlatform EditMode -testFilter "SpeakRoomFlowTests;SpeakRoomConversationTests;SpeakFeedbackTests;SpeakRoomArtTests" -testResults "$PWD/Logs/speak-tests.xml" -logFile "$PWD/Logs/speak-tests.log"
"$UNITY_EDITOR" -batchmode -nographics -projectPath "$PWD" -buildTarget Android -executeMethod SpeakBuild.Build -logFile "$PWD/Logs/speak-build.log"
python3 Tools/check_caption_apk.py build/SpeakRoom/SpeakRoom.apk
```

### Install and verify

Check for a passed XML test run and a successful build log. The APK is at `build/SpeakRoom/SpeakRoom.apk`. With Android platform-tools on PATH, `adb devices` should list one authorized Quest 3. For the chooser and setup screens alone, install with `adb install -r build/SpeakRoom/SpeakRoom.apk` and launch SpeakRoom VR on Quest.

Live captions, generated questions and personalized coaching use the UMN AI Gateway. Set `UMN_GATEWAY_KEY_FILE` to the absolute path of your own one-line key file outside the repository. The provisioning tool installs the build, writes the credential into the app's private data and launches it. For campus Wi-Fi with service access, use the direct route.

```powershell
python Tools/fp2_device_setup.py --speakroom --key-file "$env:UMN_GATEWAY_KEY_FILE" --route direct
```

```sh
python3 Tools/fp2_device_setup.py --speakroom --key-file "$UMN_GATEWAY_KEY_FILE" --route direct
```

Allow microphone access on Quest and select Start again if asked. For a real-room AI session, grant spatial access and use a saved scan or scan the room. Select **Virtual room** if spatial setup is unavailable. If the gateway is unreachable, check campus connectivity and the key file. Editor tests still run offline once packages are available.

### Optional USB relay on macOS

Only the localhost relay needs the additional packaging step. The packaging helper assumes Unity Hub's default macOS installation and the Gradle project produced above. Run it after the SpeakRoom build. Use an authorized Mac with gateway access and keep the relay terminal open.

```sh
SPEAKROOM_BUILD=1 python3 Tools/package_fp2_usb.py
python3 Tools/check_caption_apk.py build/SpeakRoom/SpeakRoom.apk
SSL_CERT_FILE=/etc/ssl/cert.pem python3 Tools/a3_usb_relay.py
```

In a second terminal at the project root, run `python3 Tools/fp2_device_setup.py --speakroom --key-file "$UMN_GATEWAY_KEY_FILE" --route usb`. To return to direct service access, provision with `--route direct`.

The optional Editor method `SpeakBuild.Preview` renders synthetic examples. `SpeakServiceCheck.Run` consumes live gateway usage and requires authorization.

## Scope

The examiner uses speech amplitude and waveform changes to animate the mouth. Nods, gaze, posture and gestures respond to the interview stage and selected persona. The learner uses Quest optical hand joints when available, with controller grip and trigger estimates as a fallback. Elbows and shoulders are inferred. The hand meshes come from the Meta XR Core SDK OpenXR hand models, referenced through the installed package. The new Android hand tracking settings apply across the Unity project. No camera feed is sent to the gateway for hand tracking. Timing, dialogue and feedback are for practice. Response times and accuracy depend on the network and models. Exam presets guide question style and do not reproduce complete official tests.
