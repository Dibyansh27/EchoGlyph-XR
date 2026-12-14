"""Verify bundled tensor contract and run inference. Not an accuracy evaluation."""
import argparse
import csv
import json
from pathlib import Path
import time
import numpy as np
import tensorflow as tf

parser = argparse.ArgumentParser()
parser.add_argument("--model", type=Path, default=Path("unity-app/Assets/StreamingAssets/yamnet.tflite"))
args = parser.parse_args()
model = tf.lite.Interpreter(model_path=str(args.model), num_threads=2)
model.allocate_tensors()
inp, out = model.get_input_details()[0], model.get_output_details()[0]
assert list(inp["shape"]) == [15600] and inp["dtype"] == np.float32
assert list(out["shape"]) == [1, 521]
with (args.model.parent / "yamnet_class_map.csv").open(newline="", encoding="utf-8") as f:
    labels = [r["display_name"] for r in csv.DictReader(f)]
assert len(labels) == 521
results = []
for title, signal in [("silence", np.zeros(15600, np.float32)),
                      ("seeded_noise", np.random.default_rng(42).normal(0, .02, 15600).astype(np.float32))]:
    model.set_tensor(inp["index"], signal)
    start = time.perf_counter(); model.invoke(); elapsed = (time.perf_counter()-start)*1000
    scores = model.get_tensor(out["index"])[0]
    assert np.isfinite(scores).all() and (scores >= 0).all() and (scores <= 1).all()
    best = int(np.argmax(scores))
    results.append({"fixture": title, "top_label": labels[best], "score": float(scores[best]), "desktop_inference_ms": elapsed})
print(json.dumps({"contract": "PASS", "fixtures": results, "accuracy_claim": "none"}, indent=2))
