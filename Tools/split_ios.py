"""Turns Builds/ios-export.zip into parts under 10 MB, for uploads that have a size limit.
Run Tools/pack_ios.ps1 first. Usage: python Tools/split_ios.py. Output: Builds/ios-parts."""
import concurrent.futures, hashlib, io, lzma, pathlib, tarfile, zipfile

builds = pathlib.Path(__file__).resolve().parent.parent / "Builds"
out = builds / "ios-parts"
out.mkdir(exist_ok=True)
for old in out.glob("ios-export.*"):
    old.unlink()

tar = io.BytesIO()
with zipfile.ZipFile(builds / "ios-export.zip") as source, tarfile.open(fileobj=tar, mode="w") as target:
    # Similar files next to each other compress better.
    for name in sorted(source.namelist(), key=lambda n: (n.rsplit(".", 1)[-1], n)):
        if "/build/deploy_x86_64/" in name:
            continue  # Compiler for Intel Macs; GitHub's macos-26 machine is Apple silicon.
        data = source.read(name)
        info = tarfile.TarInfo(name)
        info.size, info.mode = len(data), 0o755 if name.endswith(".sh") else 0o644
        target.addfile(info, io.BytesIO(data))

raw, block = tar.getbuffer(), 64 << 20
with concurrent.futures.ThreadPoolExecutor(4) as pool:  # lzma releases the interpreter lock
    packed = b"".join(pool.map(lambda i: lzma.compress(raw[i:i + block], preset=6), range(0, len(raw), block)))

size = 9_500_000
for i in range(0, len(packed), size):
    (out / f"ios-export.part{i // size:02d}").write_bytes(packed[i:i + size])
(out / "ios-export.sha256").write_text(hashlib.sha256(packed).hexdigest() + "  ios-export.tar.xz\n", newline="\n")
print(f"{len(packed) / 2**20:.0f} MB in {-(-len(packed) // size)} parts")
