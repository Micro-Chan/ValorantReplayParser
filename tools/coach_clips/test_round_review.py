import unittest

from round_review import candidates, disputed, grades, markers, objections, final_check


class RoundTests(unittest.TestCase):
    def setUp(self):
        self.p = dict(round=3, live=25, end=60, route=[[30], [34]], events=[], spike=[], objectives=[])
        self.row = [3, "fix", "rotate", 29, 34, "Title", "Facts", "Action", "Practice"]
        self.empty = dict(reviewed=[3], cards=[])
        self.draft = dict(reviewed=[3], cards=[self.row])
        self.prop = [(0, self.row)]
        self.keep = [[0, "keep", "Good"]]
        self.veto = [[0, "veto", "Insufficient"]]

    def test_requires_full_round_inventory(self):
        with self.assertRaises(ValueError):
            candidates([self.p], [dict(reviewed=[], cards=[]), self.empty])
        self.assertEqual(candidates([self.p], [self.draft, self.empty]), self.prop)

    def test_invalid_spans_ids_and_missing_practice(self):
        for i, bad in ((3, 24), (4, 70), (4, 28), (6, "R3E1"), (8, "")):
            card = self.row.copy()
            card[i] = bad
            self.assertFalse(candidates([self.p], [dict(reviewed=[3], cards=[card]), self.empty]))

    def test_only_split_fix_goes_to_revision(self):
        for votes in ([self.keep, self.keep], [self.veto, self.veto]):
            self.assertFalse(disputed([self.p], self.prop, votes))
        self.assertEqual(disputed([self.p], self.prop, [self.keep, self.veto]), [self.p])
        with self.assertRaises(ValueError):
            grades(self.prop, [self.keep, []])

    def test_prior_objection_bound_to_event(self):
        stage = dict(cases=[dict(item=dict(anchor="R3E9", time=27))])
        audit = dict(stages=[stage, [[["R3E9", "object", "coverage", "reason"]], []], {}, []])
        self.assertEqual(objections(audit), [(27, "coverage")])

    def test_spike_marker_and_bounded_clock(self):
        self.p["spike"] = [[26, "Sova A", "spike_pickup", "Spawn"], [30, "Sova A", "spike_drop", "Site"]]
        self.assertEqual([t for t, _ in markers(self.p, "Sova A", 29, 32)], [29, 30, 32])

    def test_factual_veto_removes_only_new_card(self):
        old = dict(tip="Keep")
        new = dict(tip="", topic="utility", clip=dict(rounds=[dict(n=3)]))
        report = dict(lessons=[old], highlights=[new], roundReview=dict(added=1))
        final_check(report, [[[3, "pass", "ok"]], [[3, "reject", "wrong"]]])
        self.assertEqual(report["lessons"], [old])
        self.assertEqual(report["highlights"], [])
        self.assertEqual(report["roundReview"]["added"], 0)
