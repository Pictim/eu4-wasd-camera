"""Package the standalone EU4 WASD Camera helper (NOT part of the gameplay mod)."""
from __future__ import annotations
import hashlib
import shutil
import zipfile
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
TOOLS = ROOT / "tools"
DIST = ROOT / "dist"
VERSION = "2.1.0"
NAME = f"WASD_Camera_for_EU4-{VERSION}"
PAYLOAD = {
    "EU4_WASD_Camera.exe": TOOLS / "EU4_WASD_Camera.exe",
    "wasd_camera.ico": TOOLS / "wasd_camera.ico",
    "boosty.png": TOOLS / "boosty.png",
    "WASD_Camera.cs": TOOLS / "WASD_Camera.cs",
    "build_wasd_camera.cmd": TOOLS / "build_wasd_camera.cmd",
    "Start_EU4_with_WASD.cmd": TOOLS / "Start_EU4_with_WASD.cmd",
    "Create_Desktop_Shortcut.cmd": TOOLS / "Create_Desktop_Shortcut.cmd",
    "create_desktop_shortcut.ps1": TOOLS / "create_desktop_shortcut.ps1",
    "LICENSE.txt": TOOLS / "LICENSE.txt",
    "BOOSTY_NOTICE.txt": TOOLS / "BOOSTY_NOTICE.txt",
    "README.md": ROOT / "docs" / "wasd-camera-README.md",
    "TECHNICAL_ru.md": ROOT / "docs" / "wasd-camera.md",
}


def sha256(path: Path) -> str:
    h = hashlib.sha256()
    with path.open("rb") as f:
        for chunk in iter(lambda: f.read(1 << 20), b""):
            h.update(chunk)
    return h.hexdigest()


def main() -> None:
    assert all(p.exists() for p in PAYLOAD.values()), [str(p) for p in PAYLOAD.values() if not p.exists()]
    stage = DIST / NAME
    if stage.exists():
        shutil.rmtree(stage)
    stage.mkdir(parents=True)
    for name, src in PAYLOAD.items():
        shutil.copy2(src, stage / name)
    sums = "".join(f"{sha256(stage / name)}  {name}\n" for name in sorted(PAYLOAD))
    (stage / "SHA256SUMS.txt").write_text(sums, encoding="ascii", newline="\n")
    archive = DIST / f"{NAME}.zip"
    if archive.exists():
        archive.unlink()
    with zipfile.ZipFile(archive, "w", zipfile.ZIP_DEFLATED, compresslevel=9) as z:
        for p in sorted(stage.iterdir()):
            z.write(p, f"{NAME}/{p.name}")
    (DIST / f"{NAME}.zip.sha256").write_text(
        f"{sha256(archive)}  {archive.name}\n", encoding="ascii", newline="\n"
    )
    print(f"wrote {archive} ({archive.stat().st_size} bytes)")
    print("sha256", sha256(archive))
    for name in sorted(PAYLOAD):
        print(name, sha256(stage / name))


if __name__ == "__main__":
    main()
