import unittest

from highlight_selection import score, select


def example(n, points, topic=None, **kwargs):
    return dict(clip={"rounds": [{"n": n}]}, topic=topic, strengthScore=points, **kwargs)


class HighlightTests(unittest.TestCase):
    def test_prioritizes_evidence_and_distinct_topics(self):
        cards = [example(1, 1, "utility"), example(2, 4, "timing"), example(3, 6, "utility"),
                 example(4, 3, "rotate"), example(5, 3, "space")]
        r = select(dict(lessons=[], highlights=cards))
        self.assertEqual(r["highlights"], [cards[2], cards[1], cards[3]])
        self.assertEqual(select(r)["highlights"], r["highlights"])

    def test_no_padding_and_no_loss_of_discussions_or_corrections(self):
        fix = example(1, 0, tip="Keep")
        discussion = example(2, 0, discussion=True)
        cards = [example(n, 1) for n in range(1, 6)]
        r = select(dict(lessons=[fix, discussion, cards[2]], highlights=cards))
        self.assertEqual(r["lessons"], [fix, discussion])
        self.assertEqual(r["highlights"], cards[2:4])
        self.assertEqual(select(dict(lessons=[]))["highlights"], [])

    def test_count_distinct_enemies_and_only_in_window(self):
        packet = dict(events=[[10, "", "Vyse A", "utility_effect", "Fade B"]] * 2,
                      support=[[11, "", 5, ["Vyse", "Sova"]]], spike=[[14]], objectives=[])
        self.assertEqual(score(packet, "Vyse A", 9, 12, False), 3)
        self.assertEqual(score(packet, "Vyse A", 12, 13, False), 0)
