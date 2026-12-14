package com.echoglyph.xr;

import java.util.HashMap;
import java.util.Map;

/** Pure Java policy: independently testable without Android or Unity. Scores are not probabilities. */
public final class EventPolicy {
    private final Map<String, Long> last = new HashMap<>();
    private final Map<String, Integer> hits = new HashMap<>();
    private final Map<String, Float> smoothed = new HashMap<>();
    private final Map<String, Long> seen = new HashMap<>();
    public synchronized boolean accept(String category, float score, float threshold, long now, boolean impulse) {
        if (!Float.isFinite(score) || score < 0 || score > 1 || !Float.isFinite(threshold) || threshold<0 || threshold>1){hits.put(category,0);return false;}
        if(now-seen.getOrDefault(category,now)>1200){hits.put(category,0);smoothed.remove(category);}
        seen.put(category,now);
        float previous = smoothed.containsKey(category) ? smoothed.get(category) : score;
        float average = previous * .35f + score * .65f;
        smoothed.put(category, average);
        int count = score >= threshold ? hits.getOrDefault(category, 0) + 1 : 0;
        hits.put(category, count);
        boolean enough = impulse ? score >= Math.min(.95f, threshold + .10f) || count >= 2 : count >= 2 && average >= threshold;
        if (!enough || now - last.getOrDefault(category, -100000L) < 7000) return false;
        last.put(category, now);
        hits.put(category, 0);
        return true;
    }
    public synchronized void reset() { last.clear(); hits.clear(); smoothed.clear(); seen.clear(); }
}
