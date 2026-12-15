# SpeakRoom VR

Open Assets/Scenes/SpeakRoom.unity in Unity 6000.6.0f1. The scene builds the studio and avatars at runtime. Put on the Quest while seated and facing forward. To realign, hold the Meta button on the right controller.

## Choose who to talk to

**Talk to a person** opens Quest passthrough with a small caption panel below the other person's face. No room scan or AI examiner is involved. Tap the language direction to select what the other person speaks, English or Mandarin. Tell them that the headset sends speech to the course transcription and translation services and get their agreement. Choose **Start captions**, grant microphone permission if asked, then press Start again if necessary. The translation appears above the original words.

- Captions update by phrase after about 0.64 seconds of quiet or up to nine seconds of speech, plus network time. The microphone can collect the next phrase while previous phrases translate. If three phrases are waiting, capture pauses until the service catches up. If translation fails after transcription, **Retry translation** uses the retained words before processing any later phrases already waiting in memory. If recognition returns no words, restart captions and repeat the missed phrase. Pausing, leaving or switching languages clears pending speech.
- Choose **Pause** to stop the microphone or **Back** to leave. Removing the headset pauses capture. Changing direction cancels pending phrases, clears the old caption and restarts only if you were listening. The app does not save this mode as a meeting recording. It uses one microphone and a manually selected source language, so take turns and avoid overlapping speech.

**Practice with AI** opens the room choice first. After choosing the environment, select the language and practice options. Use **Modes** on that screen to change who you talk to.

## From a conversation to AI practice

1. Ask the other person before saving or reusing their words. In **Talk to a person**, choose **Save for AI** when both lines are visible. This saves the displayed text pair on this headset. It works while captions are running or paused. Only a completed translation can be saved. A saved line is marked **Saved**.
2. Choose **Back → Practice with AI**, then either room. On the setup screen choose the language you want to speak. **Saved lines** appears beside **Prepare interview** only when you have saved something.
3. Browse with **Previous** and **Next**. Your practice language is on top. **More** pages through a long pair. Choose **Practice in English** or **Practice in Mandarin** to send that side of this one pair to the course AI service. The AI plays a conversation partner, asks a related question and follows up on your answer. The usual exam topic stays available when you return to setup. Level, session type, duration, voice style and whiteboard settings still apply.
4. Use **Remove** and confirm to delete one pair. Removing the last pair restores the original setup screen.

Saving uses the app's private files on the headset. This collection contains only the text pairs you select, with no audio, conversation history, timestamps or room data. Identical pairs are stored once, newest saves first. Up to 50 pairs fit, each side at most 1,024 UTF-16 code units. A full collection requires removing a pair before saving another. A read or write failure does not replace a damaged collection with an empty one. Saving adds no network request. Normal captioning still uses speech and translation services. During rehearsal the selected line is included with your AI questions and coaching, never with unrelated sessions. Test with sample text if you share a headset.


## AI room choice on Quest 3

**Virtual room** opens the interview studio without a scan. To place an examiner in your surroundings, choose **Real room**.

1. Choose **Scan room** and grant spatial data access when Quest asks. Follow Space Setup around the room and include the floor and furniture. If you already mapped this room, **Use saved scan** loads that map. Scan again after moving furniture.
2. Aim the right controller at clear floor at least 75 cm away. Hold the trigger and drag to move the standing examiner. Release at a valid spot to keep that position. You can drag again before selecting **Done**.
3. To seat the examiner, aim at a low scanned surface or drag within 20 cm of its edge. An orange outline marks the top. The examiner snaps near the edge facing you. Drag back onto open floor to stand, or switch **Auto-sit on** to **Stand only**. A usable top must be more than 2 cm above the floor, strictly below half the 1.78 m avatar height and at least 35 cm wide and deep. Only horizontal planes and volumes identified in Quest's room model count. The outline is for the virtual character and does not assess whether a real object can support a person.
4. Choose **Done**, then **Prepare interview**. To reposition before an interview, open the room field again and choose **Real room**. Choose **Virtual room** to return to the studio. The room choice and position last for the current app session. Existing language, task and interview settings stay in place.

The app uses the Meta XR Scene API and MR Utility Kit locally. The app does not include room geometry or passthrough images in speech requests. If permission is denied, allow spatial data in Quest app settings, or use the studio. If the floor or a seat is missing, finish a new scan that includes the relevant furniture. Space Setup and optical alignment must be checked on the headset.

## Quick interview

1. Point the right controller and squeeze its front trigger to select an option. With Quest hand tracking enabled, put both controllers down and keep your hands in view. Point with your right hand and pinch your thumb and index finger to select. The interface starts in English. The language button changes the interface independently of the interview.
2. Try English, IELTS, Intermediate, Professional, Practice, 3 minutes and Bilingual. For Mandarin try HSKK. For a custom topic select Other and use the letter keyboard or Dictate in your practice language.
3. Choose Prepare interview. The gateway prepares the opening and audio. The ready screen identifies your examiner. Sarah, Marcus, Lin and David each use a distinct English and Mandarin voice. All four appear in shuffled order before the next rotation, with no consecutive repeats. The app remembers the most recent examiner across launches. Changing setup before starting or retrying a failed request keeps that assignment. The examiner’s appearance is independent of the selected interaction style. Choose Start practice when ready. If asked, allow microphone access and press Start again.
4. Wait for the examiner to finish. Answer naturally. A pause of about 1.55 seconds submits the turn. For deliberate control, choose Use left trigger, hold it to talk, and release to send. Use auto restores automatic listening. The app also returns to automatic listening when it detects bare hands. A single recording is limited to about one minute.
5. Look right for the full transcript. Larger originals appear above smaller translations as each turn completes. Either thumbstick scrolls up or down. You can also pinch the board and drag the text with your right hand, or drag with the right trigger. Older turns stay in place while you read. Scroll to the bottom or select Back to latest to follow new turns again. Hide board / Show board changes visibility during the session. Mock exam defaults to hidden captions and uses more formal prompts. Both modes are timed practice, without official grading.
6. Pause to take a break. Repeat replays the current question. Finish requests coaching based on the most recent six answers. Speech and text go through the UMN course services. Session answers are temporary. Feedback explanations follow your interface language, while suggested phrasing follows the language you practice. The app checks that the quoted phrase appears in your transcript and retries once if the response cannot be used. If both attempts fail, a labeled local exercise uses your latest answer. Select Refresh feedback to request coaching again.

## Avatars and studio

The four examiners use the same animated portrait in both room modes. The project generates their faces, hair, clothing and skin textures in Unity. The existing Meta XR hand models are still used. Brief glances, blinks, breathing and changes in posture follow the interaction cues. These motions use no camera input.

The studio combines the furniture, flowers, pottery and window scenery into five static meshes. The foreground pines provide parallax as you lean, while the distant lake and the framed print share a texture. The oak desk remains 75 cm high for hand placement.

The studio has 34,456 triangles. The player prepares the four examiners at scene load and activates one at a time. This trades a longer load and additional resident meshes for smoother transitions. Inactive participants do not animate, render or subscribe to hand tracking. The desk controls keep their existing canvas when only the status text changes.

| Examiner | Head, previous | Head, current | Full seated model, previous | Full seated model, current |
| --- | ---: | ---: | ---: | ---: |
| Sarah | 67,824 | 149,756 | 109,180 | 240,124 |
| Marcus | 71,204 | 158,384 | 116,344 | 257,248 |
| Lin | 83,984 | 187,484 | 126,036 | 279,400 |
| David | 69,992 | 156,032 | 117,308 | 259,792 |

Counts compare active triangles against commit `aa5d0e1`. The full model includes the head, torso, seated legs, sleeves and both OpenXR hands. The learner and studio are excluded. Run `SpeakRoomArtTests` in Edit Mode to check the geometry budget, hand contact, mesh reuse, switching and desktop height.

### Reproducing the Quest frame check

Use a development build, a stationary Quest in a safe play area and a short synthetic English voice clip. The test uses the virtual studio and never opens the microphone. All test files are single-use inputs in the app's private directory. A normal launch has no test UI.

1. Copy a 16 kHz, mono, PCM16 WAV of 8 to 10 seconds into `files/frame-voice.wav` using Android `run-as edu.umn.csci5629.speakroom`. The file size limit is 2 MB.
2. In that same private directory write `replay` to `frame-check` for the four-examiner run. The alternative value `online` uses the configured gateway for an opening question, synthetic answer, transcription and follow-up. It can consume gateway usage. Use only generated audio.
3. Cold-start the app, keep input focus and collect `adb logcat` for the SpeakRoom process. Filter for `[SpeakFrames]` and `VrApi`. A valid run ends in `[SpeakFrames] complete`. Start again with fresh inputs if interrupted. Do not count menu or background frames.
4. Each replay window lasts 18 seconds after warm-up. It includes an opening, listening, thinking, a transcript change and another spoken turn. Check frame intervals and stale frames separately. At 72 Hz, the test flags Unity intervals above 20.83 ms. The desk check samples the skinned hands after the timing window. Negative clearance in millimetres means penetration. The first examiner is already selected, so only switches 1 through 3 measure a change of examiner.

### Quest 3 measurements on 2026-12-15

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

Use the existing course network route and keep credentials outside the repository. Run from the project root with the Editor closed. Use your own absolute key-file path in UMN_GATEWAY_KEY_FILE. On eduroam the standalone app can use direct access. For USB, run the relay in a separate terminal on a Mac with gateway access.

```sh
UNITY_EDITOR=/Applications/Unity/Hub/Editor/6000.6.0f1/Unity.app/Contents/MacOS/Unity
"$UNITY_EDITOR" -batchmode -nographics -projectPath "$PWD" -runTests -testPlatform EditMode -testFilter "SpeakRoom|SpeakFeedbackTests|UiLanguageTests|CaptionGatewayTests" -testResults "$PWD/Logs/speak-tests.xml" -logFile "$PWD/Logs/speak-tests.log"
"$UNITY_EDITOR" -batchmode -nographics -projectPath "$PWD" -executeMethod SpeakBuild.Build -logFile "$PWD/Logs/speak-build.log"
SPEAKROOM_BUILD=1 python3 Tools/package_fp2_usb.py
python3 Tools/check_caption_apk.py build/SpeakRoom/SpeakRoom.apk
SSL_CERT_FILE=/etc/ssl/cert.pem python3 Tools/a3_usb_relay.py
```

In another terminal, with UMN_GATEWAY_KEY_FILE set, run:

```sh
python3 Tools/fp2_device_setup.py --speakroom --key-file "$UMN_GATEWAY_KEY_FILE" --route usb
```

Use --route direct to install for campus Wi-Fi. The separate development package edu.umn.csci5629.speakroom allows private credential provisioning. The meeting app stays installed. The optional Editor method SpeakBuild.Preview renders sample turns with synthetic content, and SpeakServiceCheck.Run sends synthetic speech through live services. The latter needs the key and consumes gateway usage.

## Scope

The examiner uses speech amplitude and waveform changes to animate the mouth. Nods, gaze, posture and gestures respond to the interview stage and selected persona. The learner uses Quest optical hand joints when available, with controller grip and trigger estimates as a fallback. Elbows and shoulders are inferred. The hand meshes come from the Meta XR Core SDK OpenXR hand models, referenced through the installed package. The new Android hand tracking settings apply across the Unity project. No camera feed is sent to the gateway for hand tracking. Timing, dialogue and feedback are for practice. Response times and accuracy depend on the network and models. Exam presets guide question style and do not reproduce complete official tests.
