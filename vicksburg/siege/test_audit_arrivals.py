"""Regression tests for the Vicksburg arrival audit's route guarantees."""
from __future__ import annotations

import importlib.util
import tempfile
import unittest
from pathlib import Path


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


if __name__ == "__main__":
    unittest.main()
