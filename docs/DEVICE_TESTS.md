# Physical-device acceptance and evaluation

Do not mark a row PASS without doing it. Record phone, Android version, build hash, date and tester. No physical phone was attached during initial implementation.

## Functional checklist

- [ ] Install/launch on the intended 64-bit phone; no native-library, Unity or Java exceptions in logcat.
- [ ] First launch does not access microphone/camera before explicit user actions.
- [ ] Deny microphone: clear explanation, no crash, EchoLab still usable.
- [ ] Grant microphone: service notification appears, windows advance, signal level responds.
- [ ] Deny notifications: app continues visibly, and explains that background notices can be suppressed.
- [ ] Stop from Home, Settings and notification: recording indicator/service disappear; no more inferred events.
- [ ] Rapidly start/stop ten times; no orphan worker, duplicated alerts or stuck STOPPING state.
- [ ] Revoke permission mid-session, enable microphone privacy, answer a phone call, and force-stop: inspect expected interruption and recovery.
- [ ] Lock screen for 5/30/60 minutes; independently check capture continues when permitted and stops on command. Check manufacturer battery restrictions without silently changing user settings.
- [ ] Test DND and vibration hardware absence. Never require overriding DND.
- [ ] Distinguish four vibration patterns while the phone is in a pocket/in contact. Record mistakes and preferred timings with user consent.
- [ ] Test each enabled real sound at safe volume, different rooms/distances, with speech/TV noise and with a silent/no-event control.
- [ ] Verify same-category cooldown, multiple simultaneous sounds, self-vibration blind intervals and false positives.
- [ ] Capture three positive personal-sound examples and background; test *new* examples and similar distractors; delete signature and verify it no longer detects.
- [ ] Name toggle without model never generates a real NAME event. Demo NAME event always shows SIMULATED.
- [ ] AR-supported device: explicit camera permission, live background, surface placement, correct Guardian facing/reaction; close camera releases AR. Also test camera denial and unsupported device fallback.
- [ ] History survives restart; feedback persists; clear-history and delete-all actually remove the expected data.
- [ ] Portrait layouts, small screen/notch, keyboard editing, large font/display settings, reduced-motion and professional modes remain usable. Record screen-reader gaps honestly.
- [ ] Offline run: environmental recognition works in airplane mode after dependencies/AR services are installed.

## Measure instead of estimating

Use independent ground-truth annotations with consent. Record onset and offset of each event; record emitted alerts and the device-clock mapping. Agree on a matching tolerance *before* evaluation. Match at most one alert to each ground-truth event; extra unmatched alerts count as false alerts. Report misses even if the UI looks convincing.

- Per-class event precision = matched emitted alerts / all emitted alerts for that class.
- Per-class recall = detected ground-truth events / all ground-truth events for that class.
- False alerts/hour = unmatched alerts / evaluated recording duration in hours. Include long no-target/distractor sessions.
- Latency = emitted alert time − actual event onset for matched events; report median and p95 plus number of samples. Measure visible/haptic onset separately if possible.
- Battery/CPU/RAM: compare equal-duration baseline, listening-only and listening+AR sessions at comparable brightness/network conditions. Report device/OS/build details and thermal behavior.
- Haptics: confusion between patterns and comfort rating, not “100% accessible.”

Keep train, validation and test recordings disjoint by original session/source. For keywords, also separate speakers. Do not tune thresholds on the final test set. Include miss examples, not just successful demo clips. Respect participant consent and institutional ethics requirements; do not record private conversations secretly.

## Supervisor demonstration (about four minutes)

1. Explain the accessibility need and the prototype's limits.
2. Start **real** microphone processing and show advancing diagnostics.
3. Demonstrate a controlled, safe environmental sound; show its prediction, vibration and Guardian. If it misses, report the miss instead of secretly pressing a demo button.
4. Open EchoLab and explicitly say “this is a simulated interface example” when showing name/avatar reactions.
5. Show an AR placement only on a tested supported phone; standard mode remains the fallback.
6. Show feedback, stop listening, then data deletion. End with measured results and the remaining name-model research.
