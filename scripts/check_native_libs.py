"""Read ELF load alignment from APK/AAR archives. Does not modify artifacts."""
import argparse
import struct
import zipfile

parser=argparse.ArgumentParser()
parser.add_argument("archive")
args=parser.parse_args()
found=0
with zipfile.ZipFile(args.archive) as archive:
    for name in archive.namelist():
        if not name.endswith(".so") or "arm64-v8a/" not in name:
            continue
        data=archive.read(name)
        assert data[:4]==b"\x7fELF" and data[4]==2 and data[5]==1, name
        offset=struct.unpack_from("<Q", data, 32)[0]
        size,count=struct.unpack_from("<HH", data, 54)
        alignments=[]
        for i in range(count):
            entry=offset+i*size
            if struct.unpack_from("<I",data,entry)[0]==1:
                alignments.append(struct.unpack_from("<Q",data,entry+48)[0])
        assert alignments and min(alignments)>=16384, f"Not 16 KB ELF aligned: {name}: {alignments}"
        found+=1
        print("PASS:", name, "LOAD alignments", alignments)
assert found, "No ARM64 shared libraries found"
print(f"PASS: {found} ARM64 ELF libraries. ZIP page alignment and real-device compatibility require separate checks.")
