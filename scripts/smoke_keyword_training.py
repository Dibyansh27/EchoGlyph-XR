"""Generate non-speech synthetic fixtures solely to test training/export wiring.

Never copy the resulting keyword model to the app. It recognizes test tones,
not people or names. The script labels every output directory accordingly.
"""
import csv
from pathlib import Path
import subprocess
import sys
import wave
import numpy as np

root=Path(__file__).resolve().parents[1]
out=root/'Builds'/'synthetic-training-NOT-A-NAME-MODEL'
out.mkdir(parents=True,exist_ok=True)
manifest=out/'manifest.csv'
rng=np.random.default_rng(56)
rows=[]
for split,count in [('train',20),('val',5),('test',5)]:
    for label,frequency in [('NAME',300),('NICKNAME',700),('UNKNOWN',1200),('BACKGROUND',2200)]:
        for i in range(count):
            t=np.arange(15600)/16000
            signal=.1*np.sin(2*np.pi*(frequency+rng.uniform(-20,20))*t)+rng.normal(0,.002,len(t))
            path=out/f'{split}-{label}-{i}.wav'
            with wave.open(str(path),'wb') as f:
                f.setnchannels(1);f.setsampwidth(2);f.setframerate(16000)
                f.writeframes((signal*32767).astype('<i2').tobytes())
            rows.append(dict(path=path.name,label=label,speaker_id=f'synthetic-{split}',source_id=path.stem,split=split,consent='yes'))
with manifest.open('w',newline='',encoding='utf-8') as f:
    writer=csv.DictWriter(f,fieldnames=list(rows[0]));writer.writeheader();writer.writerows(rows)
subprocess.run([sys.executable,str(root/'ml'/'train_keyword.py'),str(manifest),
                '--name','SYNTHETIC-TONE-NOT-A-NAME','--nickname','SYNTHETIC-OTHER-TONE',
                '--epochs','1','--out',str(out/'export')],check=True,cwd=root)
print('PASS: synthetic training/export pipeline. No speech accuracy claim. NEVER deploy this toy model.')
