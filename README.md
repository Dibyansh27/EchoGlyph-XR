# EchoGlyph XR

An Android assistive-awareness prototype for Deaf and hard-of-hearing users. It turns **possible sound events** into readable alerts, phone vibration and a reacting Guardian. AR is optional; normal sound awareness does not require a camera or a headset.

**This is a capstone MVP, not a certified safety device or a finished accessibility product.** A successful build is not evidence of detection accuracy. Never depend on it for emergency warnings, traffic decisions, or infant monitoring.

## Android preview

| Listening controls | Sound preferences | Door alert |
| --- | --- | --- |
| ![Guardian and listening status](docs/echo1.jpg) | ![Sound categories](docs/echo3.jpg) | ![Door alert with a model score](docs/echo6.jpg) |

These screens illustrate the app flow. A model score represents a prediction, and an alert still needs independent confirmation.

## Start here

Open the unity-app project in Unity 6000.2.2f1 after running the pinned dependency fetch script in the Windows build section. This source distribution excludes generated builds, private audio and downloaded model/runtime binaries. Run the desktop preview for simulated events or build for a compatible Android phone to try live recognition. Check the [device test plan](docs/DEVICE_TESTS.md) before a demonstration.

## What is implemented

| Area | Implementation and boundary |
| --- | --- |
| Environmental AI | Bundled YAMNet inference, 16 kHz mono input; maps scores to 11 categories: alarm/siren, knock/doorbell, horn, beep, running water, dog bark, crowd/cheering, phone ring, baby cry, clapping, and speech. Predictions, not verified events. Water, dog, and crowd cards start disabled. |
| Listening | User-started Android foreground service, persistent status notification with Stop, bounded in-memory audio, microphone state and inference diagnostics. No automatic listening on app launch. |
| Alerts | Text, category labels, distinct vibration timings, Guardian reactions, local Android notifications. No sound-direction or speaker-identity claim. |
| Guardian and AR | Procedural 3D avatar, different poses for sound categories; optional ARCore surface placement and standard-mode fallback. Phone validation is required. |
| Light gamification | EchoLab practice examples, eight-pattern review progress, Guardian interaction. No points for dangerous events, streak penalties, or withholding alerts behind rewards. |
| Personal sound | Explicit-consent capture of three or more examples plus background. Stores averaged **521-score signatures**, not raw recordings. Experimental similarity matching; not a trained custom classifier or YAMNet embedding model. |
| Names | Optional local keyword-model loader, target-word matching, model hash validation, opt-in setting and a training/export pipeline. **No trained name model or voice dataset is bundled. Name demonstrations are simulated.** |
| User controls | Home/College/Travel/Night presets, per-category toggles, sensitivity, reduced motion, avatar-free professional mode, feedback and local data deletion. |

## New Features (Track 5 Update)

- **11 sound categories** (expanded from 6)
- **8 distinct vibration patterns** (expanded from 4)
- **Live captions tab** for real-time speech-to-text
- **Category-specific icons** for easier visual identification
- **Enhanced Guardian gestures** with chest-light color changes

## First Android trial

1. Use a physical 64-bit Android phone, Android 8/API 26 or later. Check actual compatibility using the device checklist. For AR, use an ARCore-supported phone with Google Play Services for AR.
2. Install the APK using Android's trusted local-file installation workflow, or `adb install -r "Builds/Android/EchoGlyph-XR.apk"` after you authorize USB debugging on your phone.
3. Read the welcome notice. Start listening on Home and grant microphone permission. Allow notifications if you want background event notices.
4. Verify **Settings → Device diagnostics**: microphone granted, processing windows increasing, nonzero inference timings. Use the phone's existing vibration motor; no separate “haptic sensor” is required.
5. First test a normal-volume knock or repeatable beep. Observe the screen and independently record missed/false detections. Do not stage dangerous events or play damaging sound levels.
6. Use EchoLab for labelled interface examples and vibration review. Simulated events must never be presented as AI detections to your supervisor.
7. Stop using Home, Settings, or the listening notification. The service is not designed to survive force-stop or task removal.

## Build on Windows

Unity Hub must have Unity 6000.2.2f1 and its Android Build Support, SDK/NDK and OpenJDK modules installed. Internet access is needed for the first package/Gradle restore. The app's environmental inference does not need internet after installation.

```powershell
.\scripts\Fetch-Dependencies.ps1
.\scripts\Build.ps1 -Target Windows
.\scripts\Build.ps1 -Target Android
.\scripts\Test.ps1
```

Builds use Unity's local development signing configuration. Do not publish this APK as a production release; create and protect a release signing key, review dependency licenses and meet store requirements first.

## Architecture in plain language

```text
Microphone → native Android service → 0.975-second audio window
                                      ↓
                           YAMNet / optional keyword model
                                      ↓
                  enabled cards → threshold / persistence / cooldown
                                      ↓
                   local event history + phone vibration + notification
                                      ↓
                     Unity polls compact metadata (not raw audio)
                                      ↓
                        text alert + Guardian + optional AR
```

See `docs/ARCHITECTURE.md` for exact behavior, `docs/DEVICE_TESTS.md` for evaluation, and `docs/NAME_TRAINING.md` for the remaining research work. Source attribution is in `THIRD_PARTY_NOTICES.md`.

## Important limitations

- Accuracy, phone latency, battery life, notification delivery, screen-off behavior and AR stability have to be measured on real devices. No percentages are invented.
- Background restrictions, microphone privacy switches, permission changes, phone calls, DND and manufacturer battery policies can interrupt or suppress awareness.
- Audio is still classified during self-vibration, but event decisions are suppressed during the vibration pattern plus one second to reduce self-triggering. **This creates a blind interval.** Capturing a personal sound also suspends normal event decisions for that capture.
- Android vibration can only be felt while the device is in contact with the user. DND is respected; EchoGlyph does not bypass it.
- A name model requires consented positives, unrelated speech, similar-sounding names and background negatives. Typing a name changes configuration, not the model. This baseline uses short words that fit in 0.975 seconds.
- Text is English-only in this MVP. Native screen-reader semantics, large-font accessibility testing, localization, co-design with Deaf users and formal consent research remain work for the group.
- No cloud service, account, automated emergency calling, clinical validation, exact localization, or speaker identification is included.

## Capstone next steps

1. Run the phone checklist and fix any device failures before presenting live recognition.
2. Evaluate real recordings on held-out sessions, rooms and devices; report precision/recall, false alerts/hour, misses, median/p95 event latency, CPU/RAM and battery drain.
3. Collect consented voice data and train/evaluate name recognition separately.
4. Co-design alert wording, haptic distinguishability and the avatar's usefulness with intended users. Record feedback with consent.
5. Produce a reproducible report, measured results and an honest live demonstration. 
