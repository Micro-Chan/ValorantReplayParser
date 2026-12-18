import json
import unittest

from efficient import catalog, escalation, request, validate_drafts, verified_selection, verify_events


class EfficientTests(unittest.TestCase):
    def setUp(self):
        self.player = "Sova A"
        self.packet = dict(round=1, live=10, end=45, route=[], angles=[], sight=[], switch=[],
                           pressure=[], objectives=[], spike=[], events=[
                               [20, "4v3", "Jett B", "kill", "Omen A", "A Main", None]],
                           support=[[20, "A Main", 5, [], "Melee", None]])
        record = [dict(n=1, live=10, end=45), [], [[19, {self.player: ["A Main", 0, 0, 0]}, "Melee", None]]]
        self.items = catalog(self.player, [self.packet], [record], [])
        self.row = ["1.1", "Draw early.", "Count ready peeks."]

    def test_readiness(self):
        self.assertEqual(self.items["1.1"]["topic"], "readiness")
        self.assertIn("Omen", self.items["1.1"]["story"])
        self.assertEqual(self.items["1.1"]["cues"][0][0], 19.85)

    def test_wrong_viewer(self):
        viewer = dict(players=[dict(agent="Jett", team="B"), dict(agent="Omen", team="A")],
                      kills=[[19.99, 0, 1]], rounds=[{}])
        verify_events(viewer, [self.packet])
        viewer["kills"][0][0] = 19.9
        with self.assertRaises(ValueError):
            verify_events(viewer, [self.packet])

    def test_reference_checks(self):
        for bad in [[self.row, self.row], [["1.2", "x", "y"]], [["1.1", "At 20:23", "x"]]]:
            with self.assertRaises(ValueError):
                validate_drafts(bad, self.items)
        self.items["1.1"]["positive"] = True
        with self.assertRaises(ValueError):
            validate_drafts([self.row], self.items)

    def test_review(self):
        drafts = validate_drafts([self.row], self.items)
        veto = ["1.1", "veto", "Already done"]
        for bad in [[], [veto, veto], [["1.2", "keep", "ok"]]]:
            with self.assertRaises(ValueError):
                verified_selection(self.items, drafts, bad)
        self.assertEqual(verified_selection(self.items, drafts, [veto]), {})
        self.items["1.1"]["review"] = False
        self.assertEqual(escalation(self.items, drafts), {})
        self.assertEqual(verified_selection(self.items, drafts, []), drafts)

    def test_compaction(self):
        self.items["1.2"] = self.items["1.1"].copy()
        self.items["2.1"] = dict(self.items["1.1"], round=2)
        packets = [self.packet, dict(self.packet, round=2)]
        brief = json.loads(request(self.player, "Map", packets, self.items))
        self.assertEqual(brief["recurring"], {"readiness": 2})
        targeted = json.loads(request(self.player, "Map", packets, self.items, {"1.1": self.row[1:]}))
        self.assertEqual(list(targeted["rounds"]), ["1"])
        self.assertEqual(list(targeted["decisions"]), ["1.1"])
        self.assertEqual(targeted["rounds"]["1"]["support"][0][0], 10)
