import json
import unittest

import hybrid


class HybridReviewTests(unittest.TestCase):
    def setUp(self):
        self.p = "Sova A"
        self.packet = dict(round=1, live=10, end=38, winner="B", objectives=[], switch=[], angles=[],
                           events=[[22, "4v3", "Jett B", "kill", self.p, "A Main", None]],
                           support=[[22, "A Main", 0, [], "Sheriff", "reload_completed"]],
                           route=[[21, "A Main", "Sheriff", None, []]], pressure=[], spike=[], sight=[])
        self.row = [1, 12, "movement", "Check the route", "You crossed.", "Wait.", "Check cover."]

    def test_discovery_cannot_see_local_proposals_or_stale_events(self):
        data = json.loads(hybrid.scan(self.p, "Map", [self.packet]))
        self.assertEqual(set(data), {"player", "map", "rounds"})
        self.assertIsNone(data["rounds"]["1"]["help"][0][-1])
        self.assertEqual(hybrid.equipment_state("equipping"), "equipping")
        self.assertIsNone(hybrid.equipment_state("ammo_changed"))

    def test_discovery_must_anchor_to_replay(self):
        items = {}
        bad = [1, 13, *self.row[2:]]
        extra, skipped = hybrid.discoveries(self.p, [self.packet], [bad, self.row], items, "find")
        self.assertEqual(skipped, [bad])
        self.assertEqual(list(extra), ["1.find"])
        self.assertTrue(items["1.find"]["review"])
        self.assertEqual(items["1.find"]["start"], 12)

    def test_depth_counts_distinct_lost_skills(self):
        packets = [dict(self.packet, round=n) for n in range(1, 7)]
        items = {str(n): dict(round=n, positive=False, topic=t)
                 for n, t in enumerate(["recovery", "readiness", "weapon-readiness"], 1)}
        self.assertTrue(hybrid.needs_depth(self.p, packets, items, items))
        items["3"]["topic"] = "coverage"
        self.assertFalse(hybrid.needs_depth(self.p, packets, items, items))
        self.assertFalse(hybrid.needs_depth(self.p, packets[:4], {}, {}))

    def test_conflict_and_positive_priority(self):
        items = {"x":dict(round=1, positive=False), "y":dict(round=1, positive=True)}
        self.assertEqual(hybrid.choose(items, {"y":1, "x":2}), {"x":2})
        items["y"]["positive"] = False
        with self.assertRaises(ValueError):
            hybrid.choose(items, {"y":1, "x":2})

    def test_group_keeps_each_clip(self):
        cards = [dict(topic=t, clip=i) for i, t in enumerate(["readiness", "weapon-readiness", "disengage"])]
        report = hybrid.group_examples(dict(lessons=cards, roundReview={}))
        self.assertEqual(report["roundReview"], dict(corrections=2, examples=1))
        self.assertEqual(report["lessons"][0]["examples"][0]["clip"], 1)

    def test_unlisted_skill_still_reaches_review(self):
        stages = []
        def provider(stage, system, task):
            stages.append(stage)
            if stage == "find":
                return [self.row]
            self.assertNotIn("reload_completed", task)
            return [["1.find", "veto", "Not supported"]]
        from unittest.mock import patch
        record = [dict(n=1, live=10, end=38), [], []]
        with patch.object(hybrid.base, "render", return_value=dict(lessons=[], roundReview={})):
            _, audit = hybrid.coach({}, self.p, "Map", [self.packet], [record], [], provider, provider)
        self.assertEqual(stages, ["find", "review"])
        self.assertEqual(audit["accepted"], {})

    def test_simultaneous_drop_and_kill(self):
        from round_review import markers
        self.packet["spike"] = [[22, self.p, "spike_drop", "A Main"]]
        label = dict(markers(self.packet, self.p, 20, 24))[22]
        self.assertIn("eliminated", label)
        self.assertIn("dropped", label)

    def test_switch_anchor(self):
        self.packet["switch"] = [[22.4, "Melee"]]
        items = {}
        extra, skipped = hybrid.discoveries(self.p, [self.packet], [[1, 12.4, *self.row[2:]]], items, "find")
        self.assertFalse(skipped)
        self.assertEqual(items["1.find"]["cues"], [(22.4, "Knife out")])

    def test_debuff_before_knife(self):
        self.packet["events"].insert(0, [21, "4v3", "Clove B", "utility_effect", self.p, None, "Meddle decayed"])
        self.packet["support"] = [[22, "A Main", 0, ["Sova"], "Melee", "equipping"]]
        record = [dict(n=1, live=10, end=38), [], [[21, {self.p: ["A Main", 0, 0, 0]}, "Sheriff", "ready"]]]
        item = hybrid.base.catalog(self.p, [self.packet], [record], [])["1.1"]
        self.assertIn("Meddle", item["story"])
        self.assertTrue(item["review"])
