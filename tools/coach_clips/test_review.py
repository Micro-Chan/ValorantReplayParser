import unittest

from review import collect, lesson


class ReviewTests(unittest.TestCase):
    def setUp(self):
        self.card = {"anchor": "R1E1", "title": "Hold", "tip": "Aim", "practice": "Try"}
        self.rows = [
            {
                "id": "R1E0",
                "round": 1,
                "t": 4,
                "before": "2v2",
                "after": "1v2",
                "actor": "Jett B",
                "type": "kill",
                "target": "Clove A",
            },
            {
                "id": "R1E1",
                "round": 1,
                "t": 5,
                "before": "1v2",
                "after": "1v1",
                "actor": "Cypher A",
                "type": "kill",
                "target": "Jett B",
                "trade": {"loss_id": "R1E0", "teammate": "Clove A"},
            },
        ]

    def test_highlight_cannot_leak_correction(self):
        card = dict(self.card, verdict="excellent")
        _, fields = lesson(self.rows, "Cypher A", card)
        self.assertEqual(fields[-2:], ["", ""])

    def test_unsupported_lessons(self):
        for verdict in ("routine", "uncertain", "execution", "decision"):
            with self.assertRaises(ValueError):
                lesson(self.rows, "Cypher A", dict(self.card, verdict=verdict))

    def test_optional_lesson_format(self):
        from build import parse_cards

        self.assertEqual(list(parse_cards("NONE")), [])
        self.assertEqual(next(iter(parse_cards("[R1E1] Trade | Well timed")))[-2:], ["", ""])
        with self.assertRaises(ValueError):
            list(parse_cards("[R1E1] Trade | Well timed | Aim"))

    def test_angular_separation_and_wraparound(self):
        from packets import snapshot

        def pose(x, y, yaw):
            return {"position": [x, y, 0], "yaw": yaw, "keys": "None", "crouching": False}

        actors = {"us": pose(100, 0, -179), "mate": pose(0, 100, 0), "enemy": pose(0, 0, 0)}
        self.assertEqual(snapshot(actors, "us", "enemy", "mate")[:3], [1, 1, 90])
        self.assertIsNone(snapshot(actors, "us", "missing"))
        self.assertIsNone(snapshot(actors, "us", "enemy")[2])

    def test_trade_candidate_requires_focus(self):
        from packets import candidates

        self.rows[1]["trade"]["delay"] = 1
        self.assertEqual(list(candidates(self.rows, "Cypher A")), [self.rows[1]])
        self.assertEqual(list(candidates(self.rows, "Sova B")), [])

    def test_paging(self):
        def query(method, **q):
            i = q["cursor"]
            return {"items": [self.rows[i]], "next": 1 if i == 0 else None}

        self.assertEqual(collect(query, "Cypher A", [1]), self.rows)
        self.rows.reverse()
        with self.assertRaises(ValueError):
            collect(query, "Cypher A", [1])

    def test_wrong_killer(self):
        refs, card = lesson(self.rows, "Cypher A", self.card)
        self.assertEqual(len(refs), 2)
        self.assertIn("1.00 seconds", card[2])
        self.rows[0]["actor"] = "Sova B"
        with self.assertRaises(ValueError):
            lesson(self.rows, "Cypher A", self.card)

    def test_uncertain_damage(self):
        shot = dict(
            self.rows[1],
            type="shared_hit",
            actor="Sova B",
            target=None,
            hits=[{"victim": "Cypher A", "killed": False}, {"victim": "Jett A", "killed": False}],
        )
        _, card = lesson([shot], "Cypher A", self.card)
        self.assertIn("survived", card[2])
        for flag in (None, True):
            shot["hits"][0]["killed"] = flag
            with self.assertRaises(ValueError):
                lesson([shot], "Cypher A", self.card)


if __name__ == "__main__":
    unittest.main()
