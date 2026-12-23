"""Build the local UPM release using only the Python standard library."""

import gzip
import json
from pathlib import Path
import tarfile


ROOT = Path(__file__).resolve().parents[1]
SOURCE = ROOT / "Assets" / "VRLStylized"


def build():
    manifest = json.loads((SOURCE / "package.json").read_text(encoding="utf8"))
    files = {"package.json", "package.json.meta", "README.md", "README.md.meta", "Documentation~/index.md"}
    for folder in ("Editor", "Runtime", "Shaders"):
        files.add(folder + ".meta")
        for path in (SOURCE / folder).rglob("*"):
            if path.is_file() and path.suffix in {".cs", ".asmdef", ".shader", ".hlsl"}:
                name = path.relative_to(SOURCE).as_posix()
                files.update((name, name + ".meta"))
    for sample in manifest["samples"]:
        folder = SOURCE / sample["path"]
        if not list(folder.glob("*.unity")):
            raise ValueError(f"Missing sample scene in {folder}")
        for path in folder.glob("*"):
            if path.suffix in {".unity", ".mat"}:
                name = path.relative_to(SOURCE).as_posix()
                files.update((name, name + ".meta"))
    guids = set()
    for name in sorted(files):
        path = SOURCE / name
        if not path.is_file():
            raise FileNotFoundError(path)
        if name.endswith(".meta"):
            guid = next(line for line in path.read_text().splitlines() if line.startswith("guid:"))
            if guid in guids:
                raise ValueError(f"Duplicate asset GUID in {name}")
            guids.add(guid)
    output = ROOT / "dist" / f"{manifest['name']}-{manifest['version']}.tgz"
    output.parent.mkdir(exist_ok=True)
    with output.open("wb") as raw, gzip.GzipFile(filename="", fileobj=raw, mode="wb", mtime=0) as gz:
        with tarfile.open(fileobj=gz, mode="w", format=tarfile.USTAR_FORMAT) as archive:
            for name in sorted(files):
                path = SOURCE / name
                info = tarfile.TarInfo("package/" + name)
                info.size = path.stat().st_size
                with path.open("rb") as stream:
                    archive.addfile(info, stream)
    print(f"Packaged {len(files)} files in {output}")


if __name__ == "__main__":
    build()
