import unittest

from packets import brief, signals
from quality import choose, validate, verified_skill


class Verification(unittest.TestCase):
    def test_reject_incomplete_or_fabricated(self):
        row = ["R1E2", "plus", "trade", "prompt follow-up"]
        for values in (
            [],
            [row, row],
            [["unknown", *row[1:]]],
            [[row[0], "maybe", *row[2:]]],
            [[*row, "extra"]],
            [row[:-1]],
            [[*row[:-1], ""]],
        ):
            with self.assertRaises(ValueError):
                validate(values, {"R1E2"})

    def test_alternative_requires_clear_projection_and_contact(self):
        from packets import earlier_angle

        def pose(x, y, t):
            return {
                "eye": [x, y, 165],
                "position": [x, y, 0],
                "sample": t,
                "yaw": 0,
                "keys": "None",
                "crouching": False,
            }

        def query(method, **args):
            t = args["t"]
            if method == "scene":
                return {
                    "geometry": True,
                    "players": {
                        "Cypher A": pose(500, 0 if t == 5 else 120, t),
                        "Jett A": pose(300, 0, t),
                        "Sova B": pose(0, 0, t),
                    },
                }
            if method == "project":
                self.assertEqual(t, 5)
                return {"clear": clear}
            return {"potential_contact": visible}

        hit = {
            "type": "shared_hit",
            "actor": "Sova B",
            "t": 5,
            "hits": [{"victim": "Cypher A"}, {"victim": "Jett A"}],
        }
        for clear, visible in [(False, True), (True, False), (True, True)]:
            opt = earlier_angle(query, 1, [hit], "Cypher A", "Sova B", "Jett A", 5.1)
            self.assertEqual(opt is not None, clear and visible)

    def test_missing_pose_does_not_erase_the_traded_teammate(self):
        window = {
            "anchor": "R1E1",
            "opponent": "Jett B",
            "place": None,
            "events": [
                ["R1E0", 1, "2v1", "Jett B", "kill", "Clove A", "Vandal"],
                ["R1E1", 1.32, "1v1", "Cypher A", "kill", "Jett B", "Vandal"],
            ],
            "frames": {},
            "visibility": [],
            "shots": [],
            "ally": "Clove A",
            "trade_delay_s": 0.32,
            "planted_by": None,
        }
        info = brief(window, "Cypher A")
        self.assertEqual(info["ally"], "Clove A")
        self.assertNotIn("aim_error_deg", info)
        self.assertNotIn("separation_deg", info)
        for t, eligible in [(0.5, False), (0.95, True), (1.0, False), (1.2, False)]:
            window["frames"] = {t: [4, 0.3, 10, "Left", False]}
            self.assertEqual(
                "last_horizontal_offset_before_loss" in signals(window, "Cypher A"), eligible
            )

    def test_empty_match(self):
        self.assertEqual(choose([], "Cypher A", [], []), ({}, []))

    def test_opposed_votes_do_not_publish(self):
        item = {"evidence": {"trade_seconds": 0.32}, "focus_action": "kill"}
        vote = ("plus", "trade")
        self.assertEqual(verified_skill(item, "Cypher A", vote, vote), "trade")
        for other in (("ask", "trade"), ("fix", "trade"), ("skip", "other")):
            self.assertIsNone(verified_skill(item, "Cypher A", vote, other))

    def test_missing_angle_or_contact(self):
        item = {
            "evidence": {"both_in_view_at_hit": [True]},
            "focus_action": "death",
            "ally": "Clove A",
            "separation_deg": [4.2, 0.2],
            "planted_by": None,
            "before": "2v1",
        }
        vote = ("fix", "spacing")
        self.assertEqual(verified_skill(item, "Cypher A", vote, vote), "spacing")
        for sample in ([None, None], [0.1, 4.2], [1, None]):
            self.assertIsNone(verified_skill(dict(item, separation_deg=sample), "Cypher A", vote, vote))
        item["evidence"]["both_in_view_at_hit"] = [False]
        self.assertIsNone(verified_skill(item, "Cypher A", vote, vote))

    def test_tower_exposure_timing(self):
        w = {
            "anchor": "R1E3",
            "opponent": "Jett B",
            "ally": None,
            "events": [
                ["R1E1", 1, "5v3", "Cypher A", "use", None, "Spycam (E)"],
                ["R1E3", 1.8, "5v3", "Jett B", "kill", "Cypher A", "Operator"],
            ],
            "visibility": [["Jett B", "Cypher A", [[0.5, 1.1, "blocked"], [1.2, 1.8, "contact"]]]],
        }
        evidence = signals(w, "Cypher A")
        self.assertNotIn("ability_during_possible_contact", evidence)
        w["events"][0][1] = 1.3
        item = {
            "evidence": signals(w, "Cypher A"),
            "focus_action": "death",
            "planted_by": "Jett A",
            "before": "5v3",
            "time": 1.8,
        }
        votes = (("fix", "utility"), ("fix", "exposure"))
        self.assertEqual(verified_skill(item, "Cypher A", *votes), "camera")
        for field, value in (("time", 2.9), ("before", "1v3"), ("planted_by", "Sova B")):
            self.assertIsNone(verified_skill(dict(item, **{field: value}), "Cypher A", *votes))


if __name__ == "__main__":
    unittest.main()
