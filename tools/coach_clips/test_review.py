import unittest

from review import collect, lesson


class ReviewTests(unittest.TestCase):
    def setUp(self):
        self.card = dict(anchor="R1E1", title="Hold", tip="Aim", practice="Try")
        self.rows = [
            dict(id="R1E0", round=1, t=4, before="2v2", after="1v2", actor="Jett B",
                 type="kill", target="Clove A"),
            dict(id="R1E1", round=1, t=5, before="1v2", after="1v1", actor="Cypher A",
                 type="kill", target="Jett B", trade=dict(loss_id="R1E0", teammate="Clove A")),
        ]

    def test_paging(self):
        def query(method, **q):
            i = q["cursor"]
            return dict(items=[self.rows[i]], next=1 if i == 0 else None)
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
        shot = dict(self.rows[1], type="shared_hit", actor="Sova B", target=None,
                    hits=[dict(victim="Cypher A", killed=False), dict(victim="Jett A", killed=False)])
        _, card = lesson([shot], "Cypher A", self.card)
        self.assertIn("survived", card[2])
        for flag in (None, True):
            shot["hits"][0]["killed"] = flag
            with self.assertRaises(ValueError):
                lesson([shot], "Cypher A", self.card)


if __name__ == "__main__":
    unittest.main()
