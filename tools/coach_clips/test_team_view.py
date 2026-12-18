import unittest

from packets import candidates
from quality import verified_skill
from team_view import summarize, sustained_gap, team_view


class TeamViewTests(unittest.TestCase):
    def sample(self, turn=False, help=False, missing=False, expire=False):
        def pose(x, yaw, t):
            return {"position": [x, 0, 0], "eye": [x, 0, 150], "yaw": yaw, "sample": t}

        def query(method, **args):
            t = args["t"]
            if method == "sight":
                return {"potential_contact": help and args["player"] == "C A"}
            return {
                "players": {
                    "A A": pose(0, 359, t),
                    "B A": pose(200, 180 if turn and t > 11.5 else 3, t),
                    "C A": pose(2500, 0, t),
                    "D B": pose(-400 if t < 9 else -700, 0, t),
                },
                "geometry": not missing,
                "nearest_callouts": {"D B": "Lane"},
                "obstacles": [] if expire and t >= 9 else [
                    {"center": [-400, 0, 150], "radius": 200, "ability": "Smoke"}
                ],
            }

        return team_view(query, 1, 12, "A A", "D B")

    def test_wrap_and_route(self):
        v = self.sample()
        s = summarize(v)
        self.assertEqual(s["enemy_smoke_exit"], [[9, "Smoke", "Lane"]])
        self.assertEqual(set(s["group"]), {"A A", "B A"})
        self.assertTrue(sustained_gap(v, s, 12))
        self.assertNotIn("enemy_smoke_exit", summarize(self.sample(expire=True)))

    def test_counterevidence(self):
        for v in (self.sample(turn=True), self.sample(help=True), self.sample(missing=True)):
            self.assertFalse(sustained_gap(v, summarize(v), 12))
        v = self.sample()
        del v["samples"][-2]
        self.assertFalse(sustained_gap(v, summarize(v), 12))

    def test_publication(self):
        item = dict(team_view=summarize(self.sample()), focus_action="death", time=12,
                    evidence={"sustained_gap": True}, events=[], ally="B A", separation_deg=[10, 0])
        yes = ("fix", "coverage")
        spacing = ("fix", "spacing")
        self.assertEqual(verified_skill(item, "A A", yes, yes), "coverage")
        self.assertIsNone(verified_skill(item, "A A", yes, spacing))
        self.assertIsNone(verified_skill(item, "A A", spacing, spacing))
        self.assertIsNone(verified_skill(dict(item, attempts=[["defuse_attempt"]]), "A A", yes, yes))
        self.assertIsNone(verified_skill(dict(item, evidence={}), "A A", yes, yes))

    def test_review_deaths_even_when_behind(self):
        rows = [dict(actor="D B", target="A A", before=x, type="kill") for x in ("1v3", "2v2", "3v2")]
        self.assertEqual(list(candidates(rows, "A A")), rows)
