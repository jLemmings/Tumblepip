"""Checks docs/store/listing against Google Play's limits before uploading.

https://support.google.com/googleplay/android-developer/answer/9866151
"""
import struct
import sys
from pathlib import Path

# Google shows its images in languages that have none of their own.
DEFAULT = "en-US"
problems = []


def png(path):
    """Width, height, whether it has transparency, and size in bytes."""
    data = path.read_bytes()
    if data[:8] != b"\x89PNG\r\n\x1a\n":
        problems.append(f"{path} is no PNG")
        return 1, 1, False, 0
    width, height = struct.unpack(">II", data[16:24])
    return width, height, data[25] == 6, len(data)


def check(ok, message):
    if not ok:
        problems.append(message)


languages = [d for d in Path("docs/store/listing").iterdir() if d.is_dir()]
check(Path("docs/store/listing", DEFAULT).is_dir(), f"there is no listing in {DEFAULT}")
for folder in languages:
    for name, limit in ("title", 30), ("short-description", 80), ("full-description", 4000):
        file = folder / f"{name}.txt"
        length = len(file.read_text(encoding="utf-8").strip()) if file.exists() else 0
        check(0 < length <= limit, f"{file} has {length} characters, allowed are 1 to {limit}")

    for name, size, alpha in ("icon", (512, 512), True), ("feature-graphic", (1024, 500), False):
        file = folder / f"{name}.png"
        if not file.exists():
            check(folder.name != DEFAULT, f"{file} is missing")
            continue
        width, height, has_alpha, length = png(file)
        check((width, height) == size, f"{file} is {width} x {height} instead of {size[0]} x {size[1]}")
        check(has_alpha == alpha, f"{file} must {'' if alpha else 'not '}have an alpha channel")
        check(length <= (1 if alpha else 15) * 1024 * 1024, f"{file} is too large")

    for name, fewest, minimum in ("phone", 2, 320), ("tablet-7", 0, 320), ("tablet-10", 0, 1080):
        shots = sorted((folder / name).glob("*.png"))
        optional = not shots and folder.name != DEFAULT
        check(optional or fewest <= len(shots) <= 8, f"{folder / name} has {len(shots)} screenshots")
        for file in shots:
            width, height, has_alpha, length = png(file)
            short, long = sorted((width, height))
            check(short >= minimum and long <= 3840, f"{file} has the wrong size, {width} x {height}")
            check(long <= short * 2, f"{file} is more than twice as long as it is wide")
            check(not has_alpha, f"{file} must not have an alpha channel")
            check(length <= 8 * 1024 * 1024, f"{file} is too large")

if problems:
    sys.exit("\n".join(problems))
print(f"The listing is fine in {len(languages)} language(s).")
