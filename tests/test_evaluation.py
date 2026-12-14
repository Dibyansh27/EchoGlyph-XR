import unittest
from ml.evaluate_events import evaluate

class EvaluationTests(unittest.TestCase):
    def test_duplicate_alerts_are_false_positives(self):
        report=evaluate([{"label":"DOOR","start":10,"end":11}],
                        [{"label":"DOOR","timestamp":10.5},{"label":"DOOR","timestamp":11}],3600)
        self.assertEqual(report["classes"]["DOOR"],{"tp":1,"fp":1,"fn":0,"precision":.5,"recall":1})
        self.assertEqual(report["false_alerts_per_hour"],1)
        self.assertEqual(report["median_latency_seconds"],.5)
    def test_wrong_category_is_not_a_match(self):
        result=evaluate([{"label":"DOOR","start":10,"end":11}],[{"label":"ALARM","timestamp":11}],60)
        self.assertEqual(result["classes"]["DOOR"]["fn"],1)
        self.assertEqual(result["classes"]["ALARM"]["fp"],1)
    def test_no_truth_or_alerts_has_no_fake_accuracy(self):
        self.assertIsNone(evaluate([],[],60)["p95_latency_seconds"])
    def test_invalid_duration(self):
        for duration in (0,-1,float("nan"),float("inf")):
            with self.assertRaises(ValueError):evaluate([],[],duration)
    def test_late_alert_is_not_matched(self):
        r=evaluate([{"label":"DOOR","start":1,"end":2}],[{"label":"DOOR","timestamp":8}],10,2)
        self.assertEqual(r["matched_events"],0)
    def test_pre_event_alert_is_false(self):
        self.assertEqual(evaluate([{"label":"DOOR","start":1,"end":2}],[{"label":"DOOR","timestamp":.5}],10)["matched_events"],0)

if __name__=="__main__":unittest.main()
