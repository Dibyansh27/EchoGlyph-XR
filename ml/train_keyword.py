"""Experimental fixed-vocabulary keyword baseline. No recordings are bundled.

CSV columns: path,label,speaker_id,source_id,split,consent
Labels: NAME,NICKNAME,UNKNOWN,BACKGROUND. Splits: train,val,test.
Sources and speakers must be disjoint across splits. 16 kHz mono PCM16 WAV.
This script does not establish real-world name-calling accuracy.
"""
import argparse
import csv
import hashlib
import json
import os
from pathlib import Path
import wave

os.environ.setdefault("TF_CPP_MIN_LOG_LEVEL", "2")
import numpy as np

LABELS = ["NAME", "NICKNAME", "UNKNOWN", "BACKGROUND"]
SAMPLES = 15600


def read_wave(path):
    with wave.open(str(path), "rb") as wav:
        if (wav.getframerate(), wav.getnchannels(), wav.getsampwidth()) != (16000, 1, 2):
            raise ValueError(f"Expected 16 kHz mono PCM16: {path}")
        x = np.frombuffer(wav.readframes(wav.getnframes()), dtype="<i2").astype(np.float32) / 32768
    if len(x) > SAMPLES:
        raise ValueError(f"Clip longer than 0.975 seconds; segment without cutting the word: {path}")
    if len(x) < 1600:
        raise ValueError(f"Clip too short: {path}")
    return np.pad(x, ((SAMPLES-len(x))//2, SAMPLES-len(x)-(SAMPLES-len(x))//2))


def load_dataset(manifest):
    with manifest.open(newline="", encoding="utf-8-sig") as source:
        rows = list(csv.DictReader(source))
    required = {"path", "label", "speaker_id", "source_id", "split", "consent"}
    if not rows or not required.issubset(rows[0]):
        raise ValueError(f"CSV must contain {sorted(required)}")
    groups = {k: {} for k in ("speaker_id", "source_id", "digest")}
    batches = {s: ([], []) for s in ("train", "val", "test")}
    for row in rows:
        split, label = row["split"], row["label"]
        if split not in batches or label not in LABELS or row["consent"].lower() != "yes":
            raise ValueError("Invalid split/label, or recording lacks explicit consent=yes")
        path = (manifest.parent / row["path"]).resolve()
        row["digest"] = hashlib.sha256(path.read_bytes()).hexdigest()
        for field, seen in groups.items():
            key = row[field].strip()
            if not key or (key in seen and seen[key] != split):
                raise ValueError(f"Missing group or train/test leakage: {field}={key}")
            seen[key] = split
        batches[split][0].append(read_wave(path))
        batches[split][1].append(LABELS.index(label))
    for split, (x, y) in batches.items():
        minimum = 20 if split == "train" else 5
        if any(y.count(i) < minimum for i in range(4)):
            raise ValueError(f"Need at least {minimum} clips of EACH label in {split}; these are smoke-test floors, not an accuracy guarantee")
    return {s: (np.asarray(x)[..., None], np.asarray(y)) for s, (x, y) in batches.items()}


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("manifest", type=Path)
    parser.add_argument("--name", required=True)
    parser.add_argument("--nickname", required=True)
    parser.add_argument("--out", type=Path, default=Path("Builds/keyword-research"))
    parser.add_argument("--epochs", type=int, default=35)
    args = parser.parse_args()
    if not args.name.strip() or args.name.casefold().strip() == args.nickname.casefold().strip():
        raise ValueError("Supply two distinct target words; this baseline has two positive classes")
    data = load_dataset(args.manifest)
    import tensorflow as tf
    tf.keras.utils.set_random_seed(42)
    model = tf.keras.Sequential([
        tf.keras.layers.Input(shape=(SAMPLES, 1), batch_size=1),
        tf.keras.layers.Conv1D(24, 80, strides=16, activation="relu"),
        tf.keras.layers.MaxPooling1D(4),
        tf.keras.layers.Conv1D(48, 5, activation="relu"),
        tf.keras.layers.MaxPooling1D(4),
        tf.keras.layers.Conv1D(64, 3, activation="relu"),
        tf.keras.layers.GlobalAveragePooling1D(),
        tf.keras.layers.Dense(32, activation="relu"),
        tf.keras.layers.Dense(4, activation="softmax"),
    ])
    model.compile(optimizer="adam", loss="sparse_categorical_crossentropy", metrics=["accuracy"])
    model.fit(*data["train"], validation_data=data["val"], batch_size=1, epochs=args.epochs,
              callbacks=[tf.keras.callbacks.EarlyStopping(patience=6, restore_best_weights=True)])
    args.out.mkdir(parents=True, exist_ok=True)
    converter = tf.lite.TFLiteConverter.from_keras_model(model)
    converter.target_spec.supported_ops = [tf.lite.OpsSet.TFLITE_BUILTINS]
    payload = converter.convert()
    model_path = args.out / "keyword.tflite"
    model_path.write_bytes(payload)
    interpreter = tf.lite.Interpreter(model_path=str(model_path)); interpreter.allocate_tensors()
    input_info, output_info = interpreter.get_input_details()[0], interpreter.get_output_details()[0]
    confusion = np.zeros((4, 4), dtype=int)
    for x, expected in zip(*data["test"]):
        interpreter.set_tensor(input_info["index"], x[None].astype(np.float32)); interpreter.invoke()
        predicted = int(np.argmax(interpreter.get_tensor(output_info["index"])))
        confusion[expected, predicted] += 1
    report = {"labels": LABELS, "confusion_rows_actual_columns_predicted": confusion.tolist(),
              "held_out_clip_accuracy": float(np.trace(confusion) / confusion.sum()),
              "warning": "Clip accuracy is NOT continuous-stream false alerts/hour. Evaluate noisy continuous audio and phone latency separately.",
              "manifest_sha256": hashlib.sha256(args.manifest.read_bytes()).hexdigest()}
    (args.out / "evaluation.json").write_text(json.dumps(report, indent=2), encoding="utf-8")
    metadata = {"version": "experimental-kws-v1", "name": args.name.strip(), "nickname": args.nickname.strip(),
                "labels": LABELS, "sampleRate": 16000, "samples": SAMPLES,
                "sha256": hashlib.sha256(payload).hexdigest(), "threshold": .90}
    (args.out / "keyword.json").write_text(json.dumps(metadata, indent=2), encoding="utf-8")
    print(json.dumps(report, indent=2))
    print("Exported research model. Do not deploy until held-out stream testing is acceptable.")


if __name__ == "__main__":
    main()
