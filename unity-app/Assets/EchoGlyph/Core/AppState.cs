using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace EchoGlyph {
    [Serializable] public class SoundEvent {
        public string eventId,category,priority,sourceType,modelVersion,feedback;
        public float confidence;
        public long timestamp;
        public bool Simulated => sourceType=="SIMULATED";
        public string Time => DateTimeOffset.FromUnixTimeMilliseconds(timestamp).ToLocalTime().ToString("HH:mm");
    }
    [Serializable] public class EventList {public List<SoundEvent> items=new List<SoundEvent>();}
    [Serializable] public class ActiveSounds {public bool ALARM=true,DOOR=true,HORN=true,BEEP=true,WATER=false,DOG=false,CROWD=true,PHONE=true,BABY=true,CLAP=false,SPEECH=false;}
    [Serializable] public class Preferences {
        public bool haptics=true,reducedMotion=false,professional=false,customEnabled=false,onboarded=false,nameEnabled=false;
        public string context="Home",personalName="My sound",registeredName="",nickname="";
        public float thresholdOffset=0;
        public ActiveSounds active=new ActiveSounds();
        public bool[] calibrated=new bool[8];
    }
    [Serializable] public class NativeSnapshot {
        public string state="STOPPED",error="",topLabel="No audio processed yet",device="Desktop preview",enrollment="IDLE",customName="My sound";
        public float level,inferenceMs,topScore;
        public long windows;
        public int customSamples,sdkInt;
        public bool hasVibrator,amplitudeControl,microphoneGranted,notificationsGranted,customReady;
        public bool keywordAvailable;
        public string keywordStatus="No keyword model bundled";
    }
    public static class Catalog {
        public static readonly string[] Ids={"ALARM","DOOR","HORN","BEEP","WATER","DOG","CROWD","PHONE","BABY","CLAP","SPEECH"};
        public static string Title(string id) {switch(id){case "ALARM":return "Alarm or siren";case "DOOR":return "Knock or doorbell";case "HORN":return "Vehicle horn";case "BEEP":return "Electronic beep";case "WATER":return "Running water";case "DOG":return "Dog bark";case "CROWD":return "Crowded place";case "PHONE":return "Phone ringing";case "BABY":return "Baby crying";case "CLAP":return "Clapping";case "SPEECH":return "Speech detected";case "NAME":return "Name call";case "CUSTOM":return "Personal sound";default:return "Sound event";}}
        public static string Message(string id){return id=="NAME"?"Your name may have been called":id=="CROWD"?"You may be entering a crowded area":id=="PHONE"?"A phone appears to be ringing":id=="BABY"?"A baby may be crying nearby":id=="CLAP"?"Someone may be clapping for attention":id=="SPEECH"?"Speech has been detected nearby":"Possible "+Title(id).ToLowerInvariant()+" detected";}
        public static bool Enabled(Preferences p,string id){switch(id){case "ALARM":return p.active.ALARM;case "DOOR":return p.active.DOOR;case "HORN":return p.active.HORN;case "BEEP":return p.active.BEEP;case "WATER":return p.active.WATER;case "DOG":return p.active.DOG;case "CROWD":return p.active.CROWD;case "PHONE":return p.active.PHONE;case "BABY":return p.active.BABY;case "CLAP":return p.active.CLAP;case "SPEECH":return p.active.SPEECH;default:return false;}}
        public static void Toggle(Preferences p,string id){switch(id){case "ALARM":p.active.ALARM=!p.active.ALARM;break;case "DOOR":p.active.DOOR=!p.active.DOOR;break;case "HORN":p.active.HORN=!p.active.HORN;break;case "BEEP":p.active.BEEP=!p.active.BEEP;break;case "WATER":p.active.WATER=!p.active.WATER;break;case "DOG":p.active.DOG=!p.active.DOG;break;case "CROWD":p.active.CROWD=!p.active.CROWD;break;case "PHONE":p.active.PHONE=!p.active.PHONE;break;case "BABY":p.active.BABY=!p.active.BABY;break;case "CLAP":p.active.CLAP=!p.active.CLAP;break;case "SPEECH":p.active.SPEECH=!p.active.SPEECH;break;}}
        public static void SetContext(Preferences p,string context){p.context=context;p.active=new ActiveSounds();if(context=="College"){p.active.BEEP=false;p.active.CROWD=false;}if(context=="Travel"){p.active.DOOR=false;p.active.BEEP=false;p.active.CROWD=true;}if(context=="Night"){p.active.HORN=false;p.active.BEEP=false;p.active.BABY=true;p.active.CROWD=false;p.active.SPEECH=false;}}
    }
    public sealed class AppState {
        public Preferences preferences;
        public EventList history=new EventList();
        public NativeSnapshot snapshot=new NativeSnapshot();
        readonly string file,historyFile;
        public bool IsAndroid => Application.platform==RuntimePlatform.Android;
#if UNITY_ANDROID && !UNITY_EDITOR
        AndroidJavaClass bridge;
        AndroidJavaObject activity;
#endif
        public AppState(){
            file=Path.Combine(Application.persistentDataPath,"preferences.json");historyFile=Path.Combine(Application.persistentDataPath,"demo-history.json");
            preferences=Read<Preferences>(file)??new Preferences();history=Read<EventList>(historyFile)??new EventList();
            if(preferences.calibrated==null||preferences.calibrated.Length!=8)preferences.calibrated=new bool[8];
            if(preferences.active==null)preferences.active=new ActiveSounds();
#if UNITY_ANDROID && !UNITY_EDITOR
            bridge=new AndroidJavaClass("com.echoglyph.xr.EchoGlyphBridge");
            using(var player=new AndroidJavaClass("com.unity3d.player.UnityPlayer"))activity=player.GetStatic<AndroidJavaObject>("currentActivity");
            bridge.CallStatic("initialize",activity);
#endif
            Save();Poll();
        }
        static T Read<T>(string p) where T:class {try{return File.Exists(p)?JsonUtility.FromJson<T>(File.ReadAllText(p)):null;}catch{return null;}}
        static void Write(string path,string json){var tmp=path+".tmp";File.WriteAllText(tmp,json);File.Copy(tmp,path,true);File.Delete(tmp);}
        public void Save(){Write(file,JsonUtility.ToJson(preferences,true));
#if UNITY_ANDROID && !UNITY_EDITOR
            bridge.CallStatic("setConfig",JsonUtility.ToJson(preferences));
#endif
        }
        public void Poll(){
#if UNITY_ANDROID && !UNITY_EDITOR
            snapshot=JsonUtility.FromJson<NativeSnapshot>(bridge.CallStatic<string>("getSnapshot"));
            history=JsonUtility.FromJson<EventList>(bridge.CallStatic<string>("getHistory"));
#endif
        }
        public void Start(){
#if UNITY_ANDROID && !UNITY_EDITOR
            bridge.CallStatic("startListening",activity);
#endif
        }
        public void Stop(){
#if UNITY_ANDROID && !UNITY_EDITOR
            bridge.CallStatic("stopListening");
#endif
        }
        public void Simulate(string id){
#if UNITY_ANDROID && !UNITY_EDITOR
            bridge.CallStatic("simulate",id);Poll();
#else
            history.items.Insert(0,new SoundEvent{eventId=Guid.NewGuid().ToString(),category=id,confidence=.9f,timestamp=DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),priority=id=="ALARM"||id=="HORN"?"HIGH":"NORMAL",sourceType="SIMULATED",modelVersion="none",feedback=""});
            if(history.items.Count>150)history.items.RemoveRange(150,history.items.Count-150);Write(historyFile,JsonUtility.ToJson(history));
#endif
        }
        public void Feedback(SoundEvent ev,string feedback){
#if UNITY_ANDROID && !UNITY_EDITOR
            bridge.CallStatic("feedback",ev.eventId,feedback);Poll();
#else
            ev.feedback=feedback;Write(historyFile,JsonUtility.ToJson(history));
#endif
        }
        public void ClearHistory(){
#if UNITY_ANDROID && !UNITY_EDITOR
            bridge.CallStatic("clearHistory");Poll();
#else
            history.items.Clear();Write(historyFile,JsonUtility.ToJson(history));
#endif
        }
        public void Haptic(string id){
#if UNITY_ANDROID && !UNITY_EDITOR
            bridge.CallStatic("testHaptic",id);
#endif
        }
        public void Enroll(bool background){
#if UNITY_ANDROID && !UNITY_EDITOR
            bridge.CallStatic("beginEnrollment",preferences.personalName,background);
#endif
        }
        public void DeletePersonal(){
#if UNITY_ANDROID && !UNITY_EDITOR
            bridge.CallStatic("deleteCustom");Poll();
#endif
            preferences.customEnabled=false;preferences.personalName="My sound";Save();
        }
    }
}
