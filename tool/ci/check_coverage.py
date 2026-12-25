"""Fails if too few lines are covered by tests.

Usage: check_coverage.py <folder with Unity's coverage report> <minimum percent>
"""
import sys
import xml.etree.ElementTree as ET
from pathlib import Path

folder, minimum = Path(sys.argv[1]), float(sys.argv[2])
reports = list(folder.rglob("Summary.xml"))
if not reports:
    sys.exit(f"No coverage report in {folder}.")
summary = ET.parse(reports[0]).getroot().find("Summary")
covered = int(summary.findtext("Coveredlines"))
total = int(summary.findtext("Coverablelines"))
percent = 100 * covered / total if total else 0
print(f"Coverage: {percent:.1f}% ({covered} of {total} lines, minimum {minimum:g}%)")
if percent < minimum:
    sys.exit(1)
