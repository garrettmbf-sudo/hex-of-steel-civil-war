"""Regression tests for the Vicksburg arrival audit's route guarantees."""
from __future__ import annotations

import hashlib
import importlib.util
import json
import shutil
import subprocess
import sys
import tempfile
import unittest
import zlib
from pathlib import Path
from zipfile import ZipFile


SCRIPT = Path(__file__).with_name("audit-arrivals.py")
SPEC = importlib.util.spec_from_file_location("audit_arrivals", SCRIPT)
assert SPEC and SPEC.loader
AUDIT = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(AUDIT)


class ArrivalRouteTests(unittest.TestCase):
    def setUp(self) -> None:
        self.city = AUDIT.CITY_ID
        self.union = sorted(AUDIT.UNION)
        self.confederate = sorted(AUDIT.CONFEDERATE)
        self.graph = {self.city: set()}
        for node in self.union + self.confederate:
            self.graph[node] = {self.city}
            self.graph[self.city].add(node)
        rows = []
        for index in range(27):
            side, anchors = ("us", self.union) if index < 18 else ("cs", self.confederate)
            anchor = anchors[index % len(anchors)]
            rows.append(f"ANA Test Formation {index}|{side}|{index}|{2 + index}|{anchor}")
        self.schedule = tempfile.NamedTemporaryFile(mode="w", encoding="utf-8", delete=False)
        self.schedule.write("\n".join(rows) + "\n")
        self.schedule.close()

    def tearDown(self) -> None:
        Path(self.schedule.name).unlink()

    def test_current_side_split_and_connected_candidates_pass(self) -> None:
        self.assertEqual(
            AUDIT.audit_schedule(Path(self.schedule.name), self.graph, self.city),
            {"us": 18, "cs": 9},
        )

    def test_isolated_candidate_is_rejected(self) -> None:
        isolated = self.union[0]
        self.graph[self.city].remove(isolated)
        self.graph[isolated].clear()
        with self.assertRaisesRegex(ValueError, "without a road path to Vicksburg"):
            AUDIT.audit_schedule(Path(self.schedule.name), self.graph, self.city)

    def test_candidate_from_other_army_is_rejected(self) -> None:
        rows = Path(self.schedule.name).read_text(encoding="utf-8").splitlines()
        fields = rows[-1].split("|")
        fields[-1] = str(self.union[0])
        rows[-1] = "|".join(fields)
        Path(self.schedule.name).write_text("\n".join(rows) + "\n", encoding="utf-8")
        with self.assertRaisesRegex(ValueError, "other army"):
            AUDIT.audit_schedule(Path(self.schedule.name), self.graph, self.city)


class NativePackageTests(unittest.TestCase):
    def setUp(self) -> None:
        self.root = SCRIPT.parents[2]
        self.full = self.root / "vicksburg/dist/Vicksburg 1863 - Native Mod 0.6.zip"

    def test_package_checks_both_native_campaigns(self) -> None:
        result = subprocess.run(
            [sys.executable, str(SCRIPT), "--full-zip", str(self.full)],
            capture_output=True, text=True,
        )
        self.assertEqual(result.returncode, 0, result.stderr)
        self.assertEqual(json.loads(result.stdout)["nativeArrivalEventsChecked"], 54)

    def test_packages_with_different_siege_dlls_fail(self) -> None:
        patch = self.root / "vicksburg/dist/Vicksburg 0.6 - First Convoy Update.zip"
        with tempfile.TemporaryDirectory() as tmp:
            changed = Path(tmp) / "changed.zip"
            with ZipFile(patch) as source, ZipFile(changed, "w") as target:
                for item in source.infolist():
                    payload = source.read(item)
                    if item.filename == AUDIT.MOD_DLL:
                        # Keep the MZ signature and valid ZIP CRC, change only the payload.
                        payload += b"x"
                    target.writestr(item, payload)
            result = subprocess.run(
                [sys.executable, str(SCRIPT), "--full-zip", str(self.full), "--patch-zip", str(changed)],
                capture_output=True, text=True,
            )
            self.assertNotEqual(result.returncode, 0)
            self.assertIn("full mod and update packages contain different siege DLLs", result.stderr)

    def test_native_event_with_renamed_prefix_fails_even_with_matching_digest(self) -> None:
        title = "ANA - Vicksburg 1863 - Campaign - Union"
        with tempfile.TemporaryDirectory() as tmp:
            patched = Path(tmp) / "renamed.zip"
            with ZipFile(self.full) as source, ZipFile(patched, "w") as target:
                for item in source.infolist():
                    blob = source.read(item)
                    if item.filename == f"ANA-Vicksburg/Maps/{title}.sav":
                        raw = zlib.decompress(blob, -15)
                        self.assertEqual(raw.count(b"Arrival: Hovey Division"), 1)
                        raw = raw.replace(b"Arrival: Hovey Division", b"Delayed: Hovey Division")
                        encoder = zlib.compressobj(wbits=-15)
                        blob = encoder.compress(raw) + encoder.flush()
                        digest = hashlib.sha256(blob).hexdigest()
                    target.writestr(item.filename, blob)
            verification = Path(tmp) / "Verification.json"
            data = json.loads((self.root / "vicksburg/Verification.json").read_text())
            data[title]["sha256"] = digest
            verification.write_text(json.dumps(data))
            schedule = self.root / "vicksburg/siege/Siege/arrivals.txt"
            with self.assertRaisesRegex(ValueError, "runtime event prefix"):
                AUDIT.audit_native_campaigns(patched, schedule, verification, None)

    def test_valid_but_wrong_arrival_day_fails(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            for relative in ("vicksburg/siege/Siege/arrivals.txt",
                             "vicksburg/siege/Siege/corridors.txt", "vicksburg/Verification.json"):
                destination = root / relative
                destination.parent.mkdir(parents=True, exist_ok=True)
                shutil.copyfile(self.root / relative, destination)
            manifest = root / "vicksburg/siege/Siege/arrivals.txt"
            rows = manifest.read_text().splitlines()
            row = rows[0].split("|")
            name = row[0]
            row[3] = str(int(row[3]) + 1)
            rows[0] = "|".join(row)
            manifest.write_text("\n".join(rows) + "\n")
            result = subprocess.run(
                [sys.executable, str(SCRIPT), "--root", str(root), "--full-zip", str(self.full)],
                capture_output=True, text=True,
            )
            self.assertNotEqual(result.returncode, 0)
            self.assertIn("native arrival differs for " + name, result.stderr)


if __name__ == "__main__":
    unittest.main()
