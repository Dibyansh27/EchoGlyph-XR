# Name-calling research track

The current APK must not be described as having a trained personal-name detector. The optional runtime loader and training script are infrastructure; there is no consented voice dataset or trained keyword model in this repository.

## Collect the right data

Use signed/informed consent appropriate to your institution. Record two distinct short target words (name and nickname), unrelated speech, phonetic confusers, recordings where a name occurs in TV/background speech, and environmental background/silence. This is keyword detection, not speaker identification or proof that someone is addressing the user.

Use many speakers, distances, devices and rooms. Split **speakers and original recordings** into train/val/test before creating clips. Never let adjacent clips from the same recording leak into different splits. The script checks speaker IDs, source IDs and exact duplicate-file hashes for cross-split leakage. A speaker-free noise recording still needs a unique group ID, e.g. `background-session-07`.

The initial raw-waveform Conv1D baseline expects 16 kHz mono signed PCM16 WAV, at most 15,600 samples (0.975 seconds), with the complete word retained. Do not silently cut long names to fit; a longer-window model plus matching runtime buffer design is required for those. Shorter clips are center-padded. This small baseline is a starting experiment, not a state-of-the-art name recognizer.

Create a CSV relative to its own directory:

```csv
path,label,speaker_id,source_id,split,consent
clips/s01-name-01.wav,NAME,s01,session01,train,yes
clips/s01-nick-01.wav,NICKNAME,s01,session01,train,yes
clips/s01-other-01.wav,UNKNOWN,s01,session01,train,yes
clips/noise01.wav,BACKGROUND,noise01,noise01,train,yes
```

This is a schema example, not a complete dataset. Every split needs every class. The script's 20 training / 5 validation / 5 test clips per class are merely input-validation floors; they are **not enough to claim broad reliability**. Aim for substantially more diverse data and learning curves, not a magic recording count.

## Train and export

Use Python 3.11 with a separate environment. The training dependencies are pinned for conversion reproducibility and are separate from the Android inference runtime.

```powershell
python -m venv .venv
.\.venv\Scripts\python.exe -m pip install -r ml/requirements.txt
.\.venv\Scripts\python.exe ml/train_keyword.py data/private/manifest.csv --name Dibyansh --nickname Dib --out Builds/keyword-research
```

Training uses validation early stopping. The script exports `keyword.tflite`, `keyword.json` (including target words, tensor contract and model SHA-256) and `evaluation.json` containing a held-out **clip** confusion matrix. No recording is uploaded by the script. Clip accuracy is not a continuous-stream false-alert rate.

Evaluate long continuous speech with similar names, TV, silence and no-target sessions before enabling the feature. Window overlap and the two-hit rule can reject short words even when isolated clip accuracy looks good. Test this explicitly; tune using validation streams, never the final test streams. A stronger next iteration may use log-mel features or pretrained speech embeddings, with exactly matching phone preprocessing.

## Integrate only after evaluation

1. Review the output confusion matrix and independent continuous-stream evaluation.
2. Copy only `keyword.tflite` and `keyword.json` into `unity-app/Assets/StreamingAssets/`.
3. Rebuild the Android APK.
4. Start listening so the optional model loads; read its diagnostic status in Settings.
5. Enter the exact matching name and nickname from metadata, then opt in to experimental name alerts.
6. Test on unseen speakers and devices. Changing the typed target words does not retrain the model; a mismatch disables keyword alerts.

The runtime expects float32 input with 15,600 elements and four output scores in order NAME, NICKNAME, UNKNOWN, BACKGROUND. It validates sample rate, window size, label order, SHA-256 and tensor element counts. It requires target score ≥.90, a .15 margin over UNKNOWN/BACKGROUND, temporal confirmation and cooldown. These are initial, unvalidated thresholds. Other sound awareness continues if the optional keyword model is absent or invalid.
