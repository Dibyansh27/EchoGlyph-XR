# Engineering notes

## Ownership and files

| Component | Source | Responsibility |
| --- | --- | --- |
| Presentation | `unity-app/Assets/EchoGlyph/Presentation` | Programmatic responsive uGUI, procedural Guardian, labelled simulations, settings and local event feedback |
| State | `unity-app/Assets/EchoGlyph/Core/AppState.cs` | JSON preferences; typed Java bridge; desktop-only demo history |
| AR | `unity-app/Assets/EchoGlyph/AR/ARGuardian.cs` | Optional provider initialization, camera session, surface raycast, avatar placement and teardown |
| Native bridge | `unity-app/Assets/Plugins/Android/EchoGlyphBridge.java` | Commands, snapshots, SharedPreferences history/config, notification channels and vibration |
| Audio service | `ListeningService.java` | Microphone capture, inference worker, mapping and experimental enrollment |
| Policy | `EventPolicy.java` | Testable score filtering, consecutive evidence and duplicate cooldown |
| Optional keywords | `KeywordDetector.java` | Hash/shape/word-contract validation and separate fixed-vocabulary inference |
| Build entry points | `unity-app/Assets/EchoGlyph/Editor/BuildTools.cs` | Scene creation, optional AR configuration and reproducible APK/desktop builds |

## Audio and policy

The native worker requests 16 kHz, mono PCM16 from `AudioRecord` using `VOICE_RECOGNITION`. The code converts PCM values to float32 by dividing by 32768, maintains a 15,600-sample sliding window and requests 7,680-sample chunks. Nominal hop is 0.48 seconds; startup requires a complete input window. Device buffering and inference time add latency and must be measured, not assumed.

The model returns 521 independent sound scores. The maximum score among configured YAMNet labels forms each category score. Examples: Knock/Doorbell/Ding-dong → DOOR; Beep, bleep/Buzzer → BEEP; Clapping → CLAP; Telephone/Ringtone → PHONE. This does not identify which appliance produced a beep.

Balanced thresholds: ALARM .50, DOOR .45, HORN .50, BEEP .55, WATER/DOG .65, CROWD .45, PHONE .50, BABY .45, CLAP .55, SPEECH .60. Sensitive shifts by -.15; Selective by +.15, clamped to .20–.90. These are initial engineering thresholds, not validated operating points.

Sustained categories require two above-threshold observations and an exponential average (.35 previous, .65 current) over threshold. DOOR/BEEP/CLAP/PHONE can use one strong impulse (threshold+.10, capped .95), or two hits. Each accepted category has a seven-second cooldown. Evidence older than 1.2 seconds is reset. Invalid scores/thresholds are rejected.

Only one general category emits per decision window, in the configured order (alarm, door, horn, beep, water, dog, crowd, phone, baby, clap, speech). This prioritization is a basic MVP rule, not a complete multi-sound model. Normal decisions pause during personal-sound capture and for self-vibration plus one second. Suppression reduces self-triggering but can miss overlapping real sounds.

## Service lifecycle and privacy

The app does not auto-start listening or auto-restart after process death. User action starts a microphone foreground service. Its persistent notification has a Stop action. A partial wake lock is held only for the worker's lifetime and released in cleanup; actual background behavior and battery effects still need phone testing. Stop/permission failure releases the recorder and interpreter. Repeated start commands are ignored while STARTING/LISTENING/STOPPING.

Raw microphone data stays in fixed memory buffers; it is not written to disk or uploaded. Stored items are preferences, up to 150 event records, feedback, and optional numerical personal-sound signatures/background. Android app backup is disabled. “Delete all personal data” stops listening and clears these personal records. Uninstall removes app-private data under normal Android behavior. Event notifications use private lock-screen visibility. Camera frames are used for AR rendering and not recorded by this code. Installing Google Play Services for AR may require internet.

Unity polls compact state/history every .35 seconds. Audio never crosses JNI into Unity. This separates Unity render stalls from native capture, though the device still shares CPU and memory. Snapshot inference milliseconds measure one YAMNet call, **not end-to-end alert latency**. On-device window count is a liveness indicator, not an accuracy score.

## Personal-sound prototype

Each explicit capture averages 12 YAMNet score vectors (~six seconds excluding pauses). At least three positive captures plus one background capture are needed. A later score vector is compared with the positive and background signatures using cosine similarity. Initial acceptance needs positive similarity ≥.90, margin over background ≥.12 and temporal policy confirmation. This representation is deliberately described as a **score signature**; it is not YAMNet's learned 1,024-dimensional embedding. Similar source classes can collide. Capture fresh test examples before enabling it, and replace this baseline with evaluated embeddings/transfer learning for a stronger final submission.

## Names and limits

The keyword model is optional and independent of YAMNet. See `NAME_TRAINING.md`. Both configured words must match the trained model's metadata; enabling the toggle without a matching model cannot enable fake detections. Initial keyword threshold .90, margin .15 over UNKNOWN/BACKGROUND, two-hit policy and cooldown. The packaged MVP has no keyword model. A model added later remains experimental until evaluated on continuous speech and held-out speakers.

## Accessibility and gamification
 
Urgency is expressed in words and 8 distinct haptic patterns, not color alone. The default Guardian is also shown in alert dialogs, now featuring chest-light color changes for additional visual feedback. Professional mode removes the avatar; reduced-motion mode removes periodic motion while retaining distinct static reactions. EchoLab rehearsal and pattern-review progress are optional learning mechanics. Real alerts never award points, require levels or penalize missed responses. Live captions provide real-time speech-to-text transcription as an independent accessibility feature.
 
Unity uGUI is not automatically equivalent to native Android TalkBack semantics. Screen-reader support, scalable text, touch target testing, notification accessibility and user co-design are explicit remaining work. AR is a presentation layer, not a sound-localization instrument.
