# SpeakRoom VR

Open Assets/Scenes/SpeakRoom.unity in Unity 6000.6.0f1. The scene builds the studio and avatars at runtime. Put on the Quest while seated and facing forward. To realign, hold the Meta button on the right controller.

## Quick interview

1. Point the right controller and squeeze its front trigger to select an option. The interface starts in English. The language button changes the interface independently of the interview.
2. Try English, IELTS, Intermediate, Professional, Practice, 3 minutes and Bilingual. For Mandarin try HSKK. For a custom topic select Other and use the letter keyboard or Dictate in your practice language.
3. Choose Prepare interview. The gateway prepares the opening and audio. Choose Start practice when ready. If asked, allow microphone access and press Start again.
4. Wait for the examiner to finish. Answer naturally. A pause of about 1.55 seconds submits the turn. For deliberate control, choose Use left trigger, hold it to talk, and release to send. Use auto restores automatic listening. A single recording is limited to about one minute.
5. Look right for the most recent examiner question and learner answer. Captions update after each utterance. Hide board / Show board changes visibility during the session. Mock exam defaults to hidden captions and uses more formal prompts. Both modes are timed practice, without official grading.
6. Pause to take a break. Repeat replays the current question. Finish requests coaching based on the most recent six answers. Speech and text go through the UMN course services. Session memory is temporary.

## Build and test

Use the existing course network route and keep credentials outside the repository. Run from the project root with the Editor closed. Use your own absolute key-file path in UMN_GATEWAY_KEY_FILE. On eduroam the standalone app can use direct access. For USB, run the relay in a separate terminal on a Mac with gateway access.

```sh
UNITY_EDITOR=/Applications/Unity/Hub/Editor/6000.6.0f1/Unity.app/Contents/MacOS/Unity
"$UNITY_EDITOR" -batchmode -nographics -projectPath "$PWD" -runTests -testPlatform EditMode -testFilter SpeakRoom -testResults "$PWD/Logs/speak-tests.xml" -logFile "$PWD/Logs/speak-tests.log"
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

The single avatar uses an audio envelope for mouth motion, procedural gaze and gestures, and a seated upper-body estimate from the headset and controller grips. Fingers use a fixed grip pose. Timing, dialogue and feedback are for practice. Response times and accuracy depend on the network and models. Exam presets guide question style and do not reproduce complete official tests.
