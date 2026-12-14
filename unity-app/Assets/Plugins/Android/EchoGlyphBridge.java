package com.echoglyph.xr;

import android.Manifest;
import android.app.Activity;
import android.app.Notification;
import android.app.NotificationChannel;
import android.app.NotificationManager;
import android.content.Context;
import android.content.Intent;
import android.content.SharedPreferences;
import android.content.pm.PackageManager;
import android.os.Build;
import android.os.VibrationEffect;
import android.os.Vibrator;
import org.json.JSONArray;
import org.json.JSONObject;
import java.util.UUID;

/** Single native store for live and simulated Android events. Unity polls; no UI thread JNI callbacks. */
public final class EchoGlyphBridge {
    static Context app;
    static SharedPreferences prefs;
    static volatile String state = "STOPPED", error = "", topLabel = "No audio processed yet";
    static volatile float level = 0, inferenceMs = 0, topScore = 0;
    static volatile long windows = 0, hapticUntil = 0;
    private static final String[] IDS = {"ALARM", "DOOR", "HORN", "BEEP", "WATER", "DOG", "CROWD", "PHONE", "BABY", "CLAP", "SPEECH"};
    public static synchronized void initialize(Activity activity) {
        app = activity.getApplicationContext();
        prefs = app.getSharedPreferences("echoglyph", Context.MODE_PRIVATE);
        NotificationManager nm = (NotificationManager)app.getSystemService(Context.NOTIFICATION_SERVICE);
        nm.createNotificationChannel(new NotificationChannel("listening", "Listening status", NotificationManager.IMPORTANCE_LOW));
        NotificationChannel alerts = new NotificationChannel("events", "Detected sound events", NotificationManager.IMPORTANCE_DEFAULT);
        alerts.setSound(null, null); alerts.enableVibration(false);
        nm.createNotificationChannel(alerts);
    }
    public static void startListening(Activity activity) {
        if (app == null) initialize(activity);
        if (activity.checkSelfPermission(Manifest.permission.RECORD_AUDIO) != PackageManager.PERMISSION_GRANTED) {
            state = "PERMISSION_REQUIRED"; error = "Microphone permission is required. Enable it in Android app settings."; return;
        }
        if (state.equals("STARTING") || state.equals("LISTENING") || state.equals("STOPPING")) return;
        state = "STARTING"; error = "";
        try { app.startForegroundService(new Intent(app, ListeningService.class)); }
        catch (Exception ex) { fail("Unable to start listening: " + ex.getMessage()); }
    }
    public static void stopListening() {
        if (app == null) return;
        state = "STOPPING";
        if (!app.stopService(new Intent(app, ListeningService.class))) state="STOPPED";
        level = 0;
        Vibrator v = (Vibrator)app.getSystemService(Context.VIBRATOR_SERVICE); if (v != null) v.cancel();
    }
    static void fail(String message) { state = "ERROR"; error = message; level = 0; }
    public static void setConfig(String json) { prefs.edit().putString("config", json).apply(); }
    static JSONObject config() { try { return new JSONObject(prefs.getString("config", "{}")); } catch(Exception e) { return new JSONObject(); } }
    static boolean enabled(String id) { JSONObject c=config(); JSONObject active=c.optJSONObject("active"); return active == null || active.optBoolean(id, true); }
    static float threshold(String id) {
        float base=id.equals("ALARM")?.5f:id.equals("DOOR")?.45f:id.equals("HORN")?.5f:id.equals("BEEP")?.55f:id.equals("CROWD")?.45f:id.equals("PHONE")?.5f:id.equals("BABY")?.45f:id.equals("CLAP")?.55f:id.equals("SPEECH")?.6f:.65f;
        return Math.max(.2f, Math.min(.9f, base+(float)config().optDouble("thresholdOffset",0)));
    }
    public static String getSnapshot() {
        JSONObject o = new JSONObject();
        try {
            o.put("state", state); o.put("error", error); o.put("level", level); o.put("inferenceMs", inferenceMs);
            o.put("topLabel", topLabel); o.put("topScore", topScore); o.put("windows",windows);
            Vibrator v=(Vibrator)app.getSystemService(Context.VIBRATOR_SERVICE);
            o.put("hasVibrator", v!=null && v.hasVibrator()); o.put("amplitudeControl",v!=null && v.hasAmplitudeControl());
            o.put("microphoneGranted",app.checkSelfPermission(Manifest.permission.RECORD_AUDIO)==PackageManager.PERMISSION_GRANTED);
            o.put("notificationsGranted",Build.VERSION.SDK_INT<33 || app.checkSelfPermission(Manifest.permission.POST_NOTIFICATIONS)==PackageManager.PERMISSION_GRANTED);
            o.put("customSamples",prefs.getInt("customSamples",0));
            o.put("customReady",prefs.getInt("customSamples",0)>=3&&prefs.contains("customBackground"));
            o.put("customName",prefs.getString("customName","My sound"));
            o.put("enrollment",ListeningService.enrollment);
            o.put("keywordAvailable",KeywordDetector.available);o.put("keywordStatus",KeywordDetector.status);
            o.put("sdkInt",Build.VERSION.SDK_INT);
            o.put("device",Build.MANUFACTURER+" "+Build.MODEL+" / Android "+Build.VERSION.RELEASE);
        } catch(Exception ignored) { }
        return o.toString();
    }
    public static synchronized String getHistory() { return "{\"items\":"+prefs.getString("history","[]")+"}"; }
    static synchronized void emit(String category, float score, boolean simulated) {
        try {
            JSONObject ev = new JSONObject();
            ev.put("eventId",UUID.randomUUID().toString()); ev.put("category",category); ev.put("confidence",score);
            ev.put("timestamp",System.currentTimeMillis()); ev.put("priority",category.equals("ALARM")||category.equals("HORN")||category.equals("BABY")?"HIGH":"NORMAL");
            ev.put("sourceType",simulated?"SIMULATED":category.equals("CUSTOM")?"CUSTOM":category.equals("NAME")?"KEYWORD":"GENERAL");
            ev.put("modelVersion",simulated?"none":category.equals("NAME")?"experimental-kws-v1":"yamnet-float32-v1"); ev.put("feedback","");
            JSONArray old=new JSONArray(prefs.getString("history","[]")); JSONArray events=new JSONArray(); events.put(ev);
            for(int i=0;i<Math.min(old.length(),149);i++) events.put(old.get(i));
            prefs.edit().putString("history",events.toString()).apply();
            if(config().optBoolean("haptics",true)) testHaptic(category);
            if(!simulated) {
                String label=category.equals("CUSTOM")?prefs.getString("customName","personal sound"):category.toLowerCase();
                Notification n=new Notification.Builder(app,"events").setSmallIcon(android.R.drawable.ic_dialog_info)
                    .setContentTitle("EchoGlyph · Possible "+label).setContentText("Open EchoGlyph for details. This is a model prediction.")
                    .setContentIntent(ListeningService.openAppIntent(app)).setVisibility(Notification.VISIBILITY_PRIVATE).setAutoCancel(true).build();
                ((NotificationManager)app.getSystemService(Context.NOTIFICATION_SERVICE)).notify(category.hashCode(),n);
            }
        } catch(Exception ex) { error="Event could not be saved: "+ex.getMessage(); }
    }
    public static void simulate(String category) { emit(category,.9f,true); }
    public static synchronized void feedback(String id,String value) {
        if(!value.equals("Correct")&&!value.equals("Incorrect")&&!value.equals("Not sure")) return;
        try { JSONArray list=new JSONArray(prefs.getString("history","[]"));
            for(int i=0;i<list.length();i++) if(list.getJSONObject(i).getString("eventId").equals(id)) list.getJSONObject(i).put("feedback",value);
            prefs.edit().putString("history",list.toString()).apply();
        } catch(Exception e) { error="Unable to save feedback."; }
    }
    public static synchronized void clearHistory() { prefs.edit().remove("history").apply(); }
    public static void testHaptic(String category) {
        if(app==null) return;
        Vibrator v=(Vibrator)app.getSystemService(Context.VIBRATOR_SERVICE);
        if(v==null || !v.hasVibrator()) return;
        NotificationManager nm=(NotificationManager)app.getSystemService(Context.NOTIFICATION_SERVICE);
        if(nm.getCurrentInterruptionFilter()!=NotificationManager.INTERRUPTION_FILTER_ALL) return;
        // Timing arrays: {delay, vibrate, pause, vibrate, ...}
        // Amplitude arrays: matched 1:1 with timing (0=off during pauses, 1-255 during vibrations)
        long[] pattern; int[] amplitudes;
        switch(category) {
            case "ALARM": case "HORN":
                // URGENT: 3 long strong pulses — impossible to miss
                pattern=new long[]{0,250,120,250,120,250};
                amplitudes=new int[]{0,255,0,255,0,255};
                break;
            case "BABY":
                // URGENT RAPID: 4 fast strong pulses — panic rhythm
                pattern=new long[]{0,180,60,180,60,180,60,180};
                amplitudes=new int[]{0,255,0,255,0,240,0,220};
                break;
            case "DOOR":
                // KNOCK: 3 brief taps mimicking a real knock rhythm
                pattern=new long[]{0,80,140,80,140,80};
                amplitudes=new int[]{0,200,0,180,0,160};
                break;
            case "NAME":
                // SOCIAL: 2 gentle taps — like a shoulder tap
                pattern=new long[]{0,120,200,120};
                amplitudes=new int[]{0,180,0,180};
                break;
            case "CROWD":
                // RUMBLE: continuous low buzz — feels like being in a crowd
                pattern=new long[]{0,100,40,100,40,100,40,100};
                amplitudes=new int[]{0,140,0,160,0,140,0,120};
                break;
            case "PHONE":
                // RING: triple pulse mimicking a phone ring cadence
                pattern=new long[]{0,160,80,160,80,160};
                amplitudes=new int[]{0,200,0,200,0,200};
                break;
            case "CLAP":
                // SHARP: 2 very short hard taps — mimics a hand clap
                pattern=new long[]{0,40,120,40};
                amplitudes=new int[]{0,255,0,230};
                break;
            case "SPEECH":
                // SUBTLE: single soft pulse — non-intrusive
                pattern=new long[]{0,100};
                amplitudes=new int[]{0,120};
                break;
            case "BEEP":
                // INFO: single medium pulse
                pattern=new long[]{0,130};
                amplitudes=new int[]{0,180};
                break;
            default:
                // GENERIC: single medium pulse
                pattern=new long[]{0,130};
                amplitudes=new int[]{0,160};
                break;
        }
        long duration=0; for(long t:pattern) duration+=t;
        hapticUntil=android.os.SystemClock.elapsedRealtime()+duration+1000;
        if(v.hasAmplitudeControl()) {
            v.vibrate(VibrationEffect.createWaveform(pattern,amplitudes,-1));
        } else {
            v.vibrate(VibrationEffect.createWaveform(pattern,-1));
        }
    }
    public static void beginEnrollment(String name, boolean background) {
        if(!state.equals("LISTENING")){error="Start live listening before capturing a personal sound.";return;}
        prefs.edit().putString("customName",name.trim().isEmpty()?"My sound":name.substring(0,Math.min(40,name.length()))).apply();
        ListeningService.requestEnrollment(background);
    }
    public static void deleteCustom() {
        ListeningService.cancelEnrollment();
        prefs.edit().remove("customPrototype").remove("customBackground").remove("customSamples").remove("customName").apply();
    }
}
