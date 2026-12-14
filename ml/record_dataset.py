import os
import time
import wave
import csv
from pathlib import Path

try:
    import sounddevice as sd
    import numpy as np
except ImportError:
    print("Please run: pip install sounddevice numpy")
    exit(1)

# Configuration
SAMPLE_RATE = 16000
DURATION = 0.975  # seconds
SAMPLES = int(SAMPLE_RATE * DURATION)
OUT_DIR = Path("dataset")

def record_audio(filename, prompt):
    print(f"\n>> {prompt}")
    print("Recording in 3 seconds... Get ready!")
    time.sleep(1)
    print("2...")
    time.sleep(1)
    print("1...")
    time.sleep(1)
    print("🔴 RECORDING NOW (Speak for 1 second) 🔴")
    
    # Record mono audio at 16kHz
    recording = sd.rec(SAMPLES, samplerate=SAMPLE_RATE, channels=1, dtype='int16')
    sd.wait()  # Wait until recording is finished
    print("✅ Done!")
    
    # Save as WAV
    with wave.open(str(filename), 'wb') as wav:
        wav.setnchannels(1)
        wav.setsampwidth(2)
        wav.setframerate(SAMPLE_RATE)
        wav.writeframes(recording.tobytes())

def main():
    OUT_DIR.mkdir(exist_ok=True)
    manifest_path = OUT_DIR / "manifest.csv"
    
    print("=== ECHOGLYPH NAME DATASET BUILDER ===")
    print("You need to record your name and background noise to train the AI.")
    
    rows = []
    
    # Record positive samples (Name)
    print("\n--- RECORDING 'NAME' ---")
    for i in range(15):  # Record 15 samples of the name
        filename = OUT_DIR / f"train_name_{i}.wav"
        record_audio(filename, f"Say your name normally (Sample {i+1}/15)")
        rows.append({"path": filename.name, "label": "NAME", "speaker_id": "user1", "source_id": f"rec_{i}", "split": "train", "consent": "yes"})
        
    for i in range(5):  # 5 Validation samples
        filename = OUT_DIR / f"val_name_{i}.wav"
        record_audio(filename, f"Say your name differently (Sample {i+1}/5)")
        rows.append({"path": filename.name, "label": "NAME", "speaker_id": "user1", "source_id": f"val_{i}", "split": "val", "consent": "yes"})

    # Record negative samples (Unknown words)
    print("\n--- RECORDING 'UNKNOWN' WORDS ---")
    print("Say random words (like 'Hello', 'Apple', 'Stop') so the AI knows what NOT to trigger on.")
    for i in range(15):
        filename = OUT_DIR / f"train_unknown_{i}.wav"
        record_audio(filename, f"Say a random word (Sample {i+1}/15)")
        rows.append({"path": filename.name, "label": "UNKNOWN", "speaker_id": "user1", "source_id": f"unk_{i}", "split": "train", "consent": "yes"})

    for i in range(5):
        filename = OUT_DIR / f"val_unknown_{i}.wav"
        record_audio(filename, f"Say a random word (Sample {i+1}/5)")
        rows.append({"path": filename.name, "label": "UNKNOWN", "speaker_id": "user1", "source_id": f"val_unk_{i}", "split": "val", "consent": "yes"})

    # Record background noise
    print("\n--- RECORDING 'BACKGROUND' NOISE ---")
    print("Stay completely silent so the AI learns what silence sounds like.")
    for i in range(10):
        filename = OUT_DIR / f"train_bg_{i}.wav"
        record_audio(filename, f"Stay silent... (Sample {i+1}/10)")
        rows.append({"path": filename.name, "label": "BACKGROUND", "speaker_id": "user1", "source_id": f"bg_{i}", "split": "train", "consent": "yes"})

    # Write manifest
    with open(manifest_path, 'w', newline='', encoding='utf-8') as f:
        writer = csv.DictWriter(f, fieldnames=["path", "label", "speaker_id", "source_id", "split", "consent"])
        writer.writeheader()
        writer.writerows(rows)
        
    print("\n🎉 Dataset created successfully at:")
    print(f"Directory: {OUT_DIR.resolve()}")
    print("You can now run the training script!")

if __name__ == "__main__":
    main()
