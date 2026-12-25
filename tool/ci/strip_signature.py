"""Copies an app bundle without its signature, so that it can be signed again.

Usage: strip_signature.py <input.aab> <output.aab>
"""
import re
import sys
import zipfile

SIGNATURE = re.compile(r"META-INF/(MANIFEST\.MF|[^/]+\.(SF|RSA|DSA|EC))")

with zipfile.ZipFile(sys.argv[1]) as source, zipfile.ZipFile(sys.argv[2], "w") as target:
    for item in source.infolist():
        if not SIGNATURE.fullmatch(item.filename):
            target.writestr(item, source.read(item))
