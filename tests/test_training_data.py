import csv
from pathlib import Path
import tempfile
import unittest
import wave
from ml.train_keyword import load_dataset, read_wave


class TrainingDataTests(unittest.TestCase):
    def setUp(self):
        self.temp=tempfile.TemporaryDirectory()
        self.root=Path(self.temp.name)
        self.wav=self.root/'sample.wav'
        with wave.open(str(self.wav),'wb') as f:
            f.setnchannels(1);f.setsampwidth(2);f.setframerate(16000)
            f.writeframes(b'\x01\x00'*8000)
    def tearDown(self):self.temp.cleanup()
    def manifest(self,rows):
        path=self.root/'manifest.csv'
        with path.open('w',newline='',encoding='utf-8') as f:
            writer=csv.DictWriter(f,fieldnames=['path','label','speaker_id','source_id','split','consent'])
            writer.writeheader();writer.writerows(rows)
        return path
    def row(self,**changes):
        r=dict(path='sample.wav',label='NAME',speaker_id='s1',source_id='original1',split='train',consent='yes')
        r.update(changes);return r
    def test_padding_preserves_contract(self):
        self.assertEqual(read_wave(self.wav).shape,(15600,))
    def test_consent_is_required(self):
        with self.assertRaisesRegex(ValueError,'consent'):
            load_dataset(self.manifest([self.row(consent='no')]))
    def test_shared_speaker_is_rejected(self):
        with self.assertRaisesRegex(ValueError,'leakage'):
            load_dataset(self.manifest([self.row(),self.row(split='test')]))
    def test_duplicate_bytes_cannot_cross_splits(self):
        with self.assertRaisesRegex(ValueError,'digest'):
            load_dataset(self.manifest([self.row(),self.row(split='test',speaker_id='s2',source_id='other')]))
    def test_tiny_dataset_does_not_train(self):
        with self.assertRaisesRegex(ValueError,'at least'):
            load_dataset(self.manifest([self.row()]))

if __name__=='__main__':unittest.main()
