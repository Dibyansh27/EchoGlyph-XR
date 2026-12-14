"""One-to-one event evaluation; timestamps must share a session-relative clock."""
import argparse
import csv
import json
import math
from pathlib import Path


def evaluate(truth, alerts, duration, tolerance=2.0):
    if not math.isfinite(duration) or duration<=0 or not math.isfinite(tolerance) or tolerance<0:
        raise ValueError("Invalid duration/tolerance")
    for e in truth:
        if not e["label"] or not (0<=e["start"]<=e["end"]<=duration):
            raise ValueError("Truth must have a label and finite interval inside session")
    for a in alerts:
        if not a["label"] or not (0<=a["timestamp"]<=duration):
            raise ValueError("Alerts must have a label and timestamp inside session")
    used=set(); matched=[]; false=[]
    for alert in sorted(alerts, key=lambda a:a["timestamp"]):
        candidates=[i for i,e in enumerate(truth) if i not in used and e["label"]==alert["label"]
                    and e["start"]<=alert["timestamp"]<=e["end"]+tolerance]
        if candidates:
            i=min(candidates,key=lambda j:truth[j]["start"]);used.add(i)
            matched.append((alert,alert["timestamp"]-truth[i]["start"]))
        else:
            false.append(alert)
    metrics={}
    for label in sorted({e["label"] for e in truth+alerts}):
        tp=sum(a["label"]==label for a,_ in matched)
        fp=sum(a["label"]==label for a in false)
        actual=sum(e["label"]==label for e in truth)
        metrics[label]={"tp":tp,"fp":fp,"fn":actual-tp,
                        "precision":tp/(tp+fp) if tp+fp else None,
                        "recall":tp/actual if actual else None}
    latencies=sorted(v for _,v in matched)
    def percentile(p):
        if not latencies:return None
        position=(len(latencies)-1)*p;lo=int(position);hi=min(lo+1,len(latencies)-1)
        return latencies[lo]+(latencies[hi]-latencies[lo])*(position-lo)
    return {"classes":metrics,"false_alerts_per_hour":len(false)*3600/duration,
            "matched_events":len(matched),"median_latency_seconds":percentile(.5),
            "p95_latency_seconds":percentile(.95),"duration_seconds":duration,"post_event_tolerance_seconds":tolerance}


def main():
    p=argparse.ArgumentParser(description=__doc__)
    p.add_argument("truth",type=Path);p.add_argument("alerts",type=Path)
    p.add_argument("--duration",required=True,type=float);p.add_argument("--tolerance",type=float,default=2)
    args=p.parse_args()
    with args.truth.open(newline="",encoding="utf-8-sig") as f:
        truth=[{"label":r["label"],"start":float(r["start"]),"end":float(r["end"])} for r in csv.DictReader(f)]
    with args.alerts.open(newline="",encoding="utf-8-sig") as f:
        alerts=[]
        for r in csv.DictReader(f):
            if r.get("sourceType","")=="SIMULATED":raise ValueError("Simulated events cannot be used as detector evaluation")
            alerts.append({"label":r["label"],"timestamp":float(r["timestamp"])})
    print(json.dumps(evaluate(truth,alerts,args.duration,args.tolerance),indent=2,allow_nan=False))

if __name__=="__main__":main()
