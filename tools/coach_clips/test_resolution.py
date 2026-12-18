import unittest

from resolution import check_stage, decisions, fingerprint, splits, supported_card, automatic_review


class ResolutionTests(unittest.TestCase):
    def setUp(self):
        self.key = "R1E3"
        self.item = dict(anchor=self.key, focus_action="death", time=10, opponent="Omen B", site="Site")
        self.case = dict(item=self.item, gear=[[8, "Vandal", "ready"], [9.5, "Melee", "equipping"]],
                         incoming=[[9.7, 10, "contact", ""]], shots=[[9, 0, True, "", []]], effects=[])
        self.review = dict(cases=[self.case], source="one")
        self.fix = [[self.key, "fix", "readiness", "switch"]]
        self.skip = [[self.key, "skip", "coverage", "uncertain"]]

    def test_invalid_votes(self):
        for bad in [[], self.fix * 2, [["bad", *self.fix[0][1:]]], [[self.key, "fix", "other", ""]],
                    [[self.key, "fix", "made-up", "reason"]]]:
            with self.assertRaises(ValueError):
                decisions(bad, [self.case])

    def test_no_escalation_on_two_abstentions(self):
        self.assertEqual(splits(self.review, [self.skip, [[self.key, "skip", "other", "unknown"]]]), [])
        self.assertEqual(splits(self.review, [self.fix, self.skip]), [self.case])
        self.assertEqual(splits(self.review, [self.fix, self.fix]), [])

    def test_wrong_stage(self):
        for source, keys in [("two", [self.key]), ("one", [])]:
            with self.assertRaises(ValueError):
                check_stage(self.review, [self.fix, self.fix], source, keys)
        self.assertNotEqual(fingerprint(self.fix), fingerprint(self.skip))

    def test_no_judgment_without_evidence(self):
        self.assertTrue(supported_card(self.case, "Fade A", "readiness"))
        for update in [dict(shots=[]), dict(effects=["nearsighted"]), dict(incoming=[]),
                       dict(item=dict(self.item, attempts=[["defuse_attempt"]]))]:
            self.assertIsNone(supported_card(dict(self.case, **update), "Fade A", "readiness"))
        self.assertIsNone(supported_card(self.case, "Fade A", "readiness", True))
        self.assertIsNone(supported_card(self.case, "Fade A", "mechanics"))

    def test_split_can_only_generate_neutral_context(self):
        self.case.update(outgoing=[[9.8, 10, "off_screen", ""]],
                         shots=[[9.75, 0, True, "player_damage", ["Omen B"]]])
        self.assertIsNone(supported_card(self.case, "Fade A", "disengage", True))
        self.case["other_enemies"] = {"Fade B": {"outgoing": [[9.9, 10, "contact"]]}}
        card = supported_card(self.case, "Fade A", "disengage", True)
        self.assertEqual(card[-2:], ("", ""))

    def test_reject_same_reviewer(self):
        with self.assertRaises(ValueError):
            automatic_review(None, None, None, [print, print])

class ConfidenceTests(unittest.TestCase):
    def setUp(self):
        self.fix = ("fix", "readiness")
        self.unsure = ("abstain", "other")
        self.case = dict(
            item=dict(anchor="R3E9", focus_action="death", time=10, opponent="Omen B",
                      site="Site", before="3v2", events=[]),
            gear=[[8, "Vandal", "ready"], [9.5, "Melee", "equipping"]],
            incoming=[[9.7, 10, "contact", ""]], shots=[[9, 0, True, "", []]], effects=[],
            competing=[[t, [], [], []] for t in (8, 8.8, 9.4, 9.8)],
            other_enemies={"Sova B": {direction: [[8, 10, "blocked"]]
                                      for direction in ("incoming", "outgoing")}},
        )

    def test_requires_informed_abstention_and_stable_support(self):
        from resolution import confidence
        for pair in ([self.fix, self.unsure], [self.unsure, self.fix]):
            self.assertEqual(confidence(pair, pair), "qualified")
            self.assertEqual(confidence(pair, None), "unresolved")
            self.assertEqual(confidence(pair, list(reversed(pair))), "unresolved")
        for v in ("skip", "object", "plus"):
            pair = [self.fix, (v, "other")]
            self.assertEqual(confidence(pair, pair), "unresolved")
        self.assertEqual(confidence([self.fix, self.fix], None), "agreement")
        self.assertEqual(confidence([self.unsure, self.unsure], None), "withheld")

    def test_qualified_requires_complete_replay_support(self):
        from resolution import qualified_card
        c = self.case
        card = qualified_card(c, "Sage A", "readiness")
        self.assertTrue(card[-2] and card[-1])
        for update in [dict(other_enemies={}), dict(competing=[]), dict(effects=["blind"]),
                       dict(item=dict(c["item"], attempts=[["plant_attempt"]])), dict(shots=[])]:
            self.assertIsNone(qualified_card(dict(c, **update), "Sage A", "readiness"))
        for spans in ([[8, 10, "contact"]], [[8, 9, "blocked"], [9.6, 10, "blocked"]], None):
            c["other_enemies"]["Sova B"]["incoming"] = spans
            self.assertIsNone(qualified_card(c, "Sage A", "readiness"))

    def test_weapon_draw_needs_prior_block_and_both_lines(self):
        self.case.update(gear=[[8, "Melee", "ready"], [9.6, "Ghost", "equipping"]],
                         incoming=[[8, 9.18, "blocked", ""], [9.2, 10, "contact", ""]],
                         outgoing=[[9.2, 10, "contact", ""]], shots=[])
        self.case["item"]["attempts"] = [["plant_attempt", "Sova B", 9.5, 13.5, "full plant"]]
        self.assertTrue(supported_card(self.case, "Sage A", "readiness"))
        self.assertIsNone(supported_card(dict(self.case, outgoing=[]), "Sage A", "readiness"))
        self.case["item"]["attempts"][0][2] = 8.5
        self.assertIsNone(supported_card(self.case, "Sage A", "readiness"))
