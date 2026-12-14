using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace EchoGlyph {
    public class EchoGlyphApp : MonoBehaviour {
        public AppState State { get; private set; }
        public string Page { get; private set; } = "Home";
        
        // Modern, refined color palette
        static readonly Color Ink = Hex("F8FAFC"), Muted = Hex("94A3B8"), Teal = Hex("10B981"), 
                              Orange = Hex("F59E0B"), Bg = Hex("0F172A"), Surface = Hex("1E293B"), 
                              Raised = Hex("334155"), Line = Hex("475569"), Red = Hex("EF4444");
                              
        Canvas canvas; RectTransform shell, content, toastRoot; 
        Text statusText, levelText, diagnosticText, arStatus; 
        Image meter; Font font; Sprite rounded;
        GuardianRig rig; RenderTexture guardianTexture; GameObject stage; ARGuardian ar;
        string lastEvent = ""; float nextPoll; int lastWidth, lastHeight; Text liveButton;
        
        readonly List<string> menu = new List<string> { "Home", "Activity", "Sounds", "Lab", "Settings" };
        public string Notice { get; private set; } = "";
        
        static Color Hex(string s) { ColorUtility.TryParseHtmlString("#" + s, out var c); return c; }
        
        void Awake() { 
            Application.targetFrameRate = 60; // Smoother UI experience
            State = new AppState(); 
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); 
            rounded = MakeRounded(); 
            BuildGuardian(); 
            Draw(); 
        }
        
        void Start() { 
            if (!State.preferences.onboarded) Welcome(); 
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "--smoke-test") >= 0) StartCoroutine(SmokeTest()); 
        }
        
        // High-radius pill shape for modern buttons and cards
        Sprite MakeRounded() {
            int n = 64; float r = 31f;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) {
                float dx = Mathf.Max(r - x, x - (n - 1 - r)), dy = Mathf.Max(r - y, y - (n - 1 - r));
                float d = Mathf.Sqrt(Mathf.Max(0, dx) * Mathf.Max(0, dx) + Mathf.Max(0, dy) * Mathf.Max(0, dy));
                tex.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(r - d)));
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect, new Vector4(32, 32, 32, 32));
        }
        
        void BuildGuardian() {
            stage = new GameObject("Guardian portrait stage"); 
            stage.transform.position = new Vector3(100, 0, 0); 
            var robot = new GameObject("Guardian"); robot.layer = 30; 
            robot.transform.SetParent(stage.transform, false); 
            rig = robot.AddComponent<GuardianRig>(); rig.Initialize(); 
            foreach (var t in robot.GetComponentsInChildren<Transform>()) t.gameObject.layer = 30;
            
            var co = new GameObject("Portrait camera"); 
            co.transform.SetParent(stage.transform, false); 
            co.transform.localPosition = new Vector3(0, .5f, -6); 
            var camera = co.AddComponent<Camera>(); 
            camera.orthographic = true; camera.orthographicSize = 2.2f; 
            camera.cullingMask = 1 << 30; camera.clearFlags = CameraClearFlags.SolidColor; 
            camera.backgroundColor = new Color(0, 0, 0, 0); camera.depth = -10;
            
            guardianTexture = new RenderTexture(512, 512, 16, RenderTextureFormat.ARGB32); 
            camera.targetTexture = guardianTexture;
        }
        
        public void Navigate(string page) { Page = page; Draw(); }
        
        public void Draw() {
            lastWidth = Screen.width; lastHeight = Screen.height;
            if (canvas) Destroy(canvas.gameObject); 
            statusText = null; levelText = null; meter = null; diagnosticText = null; liveButton = null; arStatus = null;
            
            var root = new GameObject("EchoGlyph UI", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster)); 
            canvas = root.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = root.GetComponent<CanvasScaler>(); 
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize; 
            scaler.scaleFactor = Mathf.Max(.4f, Screen.height / 900f);
            
            if (!FindFirstObjectByType<EventSystem>()) new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            
            shell = Panel(root.transform, Bg); Stretch(shell); 
            var safe = Screen.safeArea; 
            shell.anchorMin = new Vector2(safe.xMin / Screen.width, safe.yMin / Screen.height); 
            shell.anchorMax = new Vector2(safe.xMax / Screen.width, safe.yMax / Screen.height);
            float width = safe.width / scaler.scaleFactor; 
            bool compact = width < 680;
            
            // Modern Top Header (Clean)
            var header = Panel(shell, Bg); Anchor(header, 0, 1, 1, 1, 24, -90, -24, 0);
            var brand = Label(header, "EchoGlyph", 28, Ink); Anchor(brand.rectTransform, 0, 0, 1, 1, 0, 20, -160, 0); brand.fontStyle = FontStyle.Bold;
            var subtitle = Label(header, Page.ToUpperInvariant(), 12, Teal); Anchor(subtitle.rectTransform, 0, 0, 1, 0, 2, 0, -100, 24);
            
            var badge = Panel(header, Surface, true); Anchor(badge, 1, 0.5f, 1, 0.5f, -120, -15, 0, 15); 
            var bt = Label(badge, State.IsAndroid ? "AI ACTIVE" : "PREVIEW", 11, Teal, TextAnchor.MiddleCenter); Stretch(bt.rectTransform);

            // Native-style Bottom Navigation
            var nav = Panel(shell, Surface); Anchor(nav, 0, 0, 1, 0, 0, 0, 0, 80);
            var navBorder = Panel(nav, Line); Anchor(navBorder, 0, 1, 1, 1, 0, -1, 0, 0);
            var navRow = Row(nav, 80); Anchor(navRow, 0, 0, 1, 1, compact ? 10 : Mathf.Max(30, (width - 800) / 2), 0, compact ? -10 : -Mathf.Max(30, (width - 800) / 2), 0);
            foreach (string item in menu) {
                string target = item; 
                bool active = Page == item;
                var button = Button(navRow, item, () => Navigate(target), Color.clear, active ? Teal : Muted, 14); 
                button.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                if(active) {
                    var indicator = Panel(button, Teal);
                    Anchor(indicator, 0.2f, 1, 0.8f, 1, 0, -3, 0, 0); // Top indicator line for active tab
                }
            }

            // Main Scrollable Content Area
            var area = Panel(shell, Color.clear); 
            Anchor(area, 0, 0, 1, 1, Mathf.Max(20, (width - 800) / 2), 80, -Mathf.Max(20, (width - 800) / 2), -90);
            
            var scroll = area.gameObject.AddComponent<ScrollRect>(); 
            scroll.horizontal = false; scroll.movementType = ScrollRect.MovementType.Clamped; scroll.scrollSensitivity = 35;
            var viewport = Panel(area, Color.clear); Stretch(viewport); 
            viewport.gameObject.AddComponent<RectMask2D>(); scroll.viewport = viewport;
            
            content = Panel(viewport, Color.clear); content.anchorMin = new Vector2(0, 1); content.anchorMax = Vector2.one; 
            content.pivot = new Vector2(.5f, 1); content.offsetMin = Vector2.zero; content.offsetMax = Vector2.zero;
            var layout = content.gameObject.AddComponent<VerticalLayoutGroup>(); 
            layout.spacing = 20; layout.padding = new RectOffset(0, 0, 10, 40); 
            layout.childControlHeight = true; layout.childForceExpandHeight = false;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize; 
            scroll.content = content;
            
            // Route to modern pages
            if (Page == "Home") Home(compact); 
            else if (Page == "Activity") Activity(); 
            else if (Page == "Sounds") Sounds(); 
            else if (Page == "Lab") Lab(); 
            else Settings();
            
            rig.reducedMotion = State.preferences.reducedMotion;
            toastRoot = Panel(shell, Color.clear); Anchor(toastRoot, 0, 0, 1, 0, 24, 100, -24, 150);
            if (!string.IsNullOrEmpty(Notice)) Toast(Notice);
        }
        
        void Home(bool compact) {
            string timeGreeting = DateTime.Now.Hour < 12 ? "Good morning" : DateTime.Now.Hour < 17 ? "Good afternoon" : "Good evening";
            Heading(timeGreeting, "Ready to assist.", 32);
            
            // Guardian Hero Area
            var guardianCard = Card(content, compact ? 280 : 360);
            if (!State.preferences.professional) {
                var portrait = new GameObject("Guardian portrait", typeof(RectTransform), typeof(RawImage));
                portrait.transform.SetParent(guardianCard, false);
                portrait.GetComponent<RawImage>().texture = guardianTexture;
                portrait.GetComponent<RawImage>().raycastTarget = false;
                Anchor(portrait.GetComponent<RectTransform>(), .5f, .5f, .5f, .5f, -140, -140, 140, 140);
            } else {
                var word = Label(guardianCard, "Professional Mode Active", 22, Ink, TextAnchor.MiddleCenter);
                Anchor(word.rectTransform, 0, 0, 1, 1, 0, 0, 0, 0);
            }

            // Massive Action Card
            var actionCard = Card(content, 150);
            bool isListening = State.snapshot.state == "LISTENING" || State.snapshot.state == "STARTING";
            statusText = LabelAt(actionCard, isListening ? "Listening actively" : "Microphone paused", 22, Ink, 24, 24, -24, 30);
            levelText = LabelAt(actionCard, isListening ? "Monitoring your environment" : "Tap below to start local AI", 14, Muted, 24, 56, -24, 20);
            
            var live = Button(actionCard, isListening ? "Stop Listening" : "Start Listening", ToggleListening, isListening ? Raised : Teal, isListening ? Ink : Bg, 18);
            Anchor(live, 0, 0, 1, 0, 24, 24, -24, 80);
            liveButton = live.GetComponentInChildren<Text>();

            // AR & Quick Actions
            var actions = Row(content, 56);
            if (ar) {
                arStatus = Label(content, ar.Status, 14, Orange); Height(arStatus.rectTransform, 40);
                var place = Button(content, "Place Guardian on surface", () => { ar.Place(); arStatus.text = ar.Status; }, Teal, Bg); Height(place, 56);
                var view = Button(content, "Enter camera view", OpenAROverlay, Raised, Ink); Height(view, 56);
            } else {
                var ab = Button(actions, "View in AR", ToggleAR, Surface, Teal, 14); Flexible(ab, 1);
            }
            
            var privacyInfo = Card(content, 90);
            LabelAt(privacyInfo, "PRIVATE BY DEFAULT", 11, Teal, 20, 16, -20, 18);
            LabelAt(privacyInfo, "Audio stays on your phone. No cloud uploads.", 14, Ink, 20, 42, -20, 40);
        }
        
        void Activity() {
            Heading("Activity Feed", "Live status & history", 32);
            
            var meterCard = Card(content, 85);
            LabelAt(meterCard, State.snapshot.state == "LISTENING" ? "LIVE AMBIENT LEVEL" : "MICROPHONE OFF", 11, Teal, 20, 16, -20, 20);
            var track = Panel(meterCard, Raised, true); Anchor(track, 0, 0, 1, 0, 20, 20, -20, 30);
            meter = Panel(track, Teal, true).GetComponent<Image>();
            meter.rectTransform.anchorMin = Vector2.zero; meter.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(State.snapshot.level * 12), 1);
            meter.rectTransform.offsetMin = meter.rectTransform.offsetMax = Vector2.zero;

            Section("Recent Events", State.history.items.Count + " captured");
            
            var row = Row(content, 48);
            var refresh = Button(row, "Refresh", () => { State.Poll(); Draw(); }, Raised, Ink); Flexible(refresh, 1);
            var clear = Button(row, "Clear History", () => Confirm("Clear event history?", "All saved live and simulated events will be deleted.", () => { State.ClearHistory(); lastEvent = ""; Draw(); }), Surface, Orange); Flexible(clear, 1);

            if (State.history.items.Count == 0) {
                var empty = Card(content, 110);
                LabelAt(empty, "No sounds detected yet", 20, Ink, 24, 24, -24, 30);
                LabelAt(empty, "Start listening on the Home tab.", 14, Muted, 24, 58, -24, 30);
            } else {
                int shown = 0;
                foreach (var e in State.history.items) {
                    if (shown >= 15) break; shown++;
                    EventCard(content, e, shown <= 3);
                }
            }
            Footnote("History is stored locally and limited to 150 events.");
        }
        
        void Sounds() {
            Heading("Sound Profiles", "What to listen for", 32);
            
            Section("Active Context", "Quickly switch active sound profiles");
            var contexts = Row(content, 56);
            foreach (var name in new[] { "Home", "College", "Travel", "Night" }) {
                var n = name;
                bool active = State.preferences.context == n;
                var b = Button(contexts, n, () => { Catalog.SetContext(State.preferences, n); State.Save(); Draw(); }, active ? Teal : Surface, active ? Bg : Muted, 13);
                Flexible(b, 1);
            }

            Section("Detection Categories", "Tap to toggle specific alerts");
            foreach (var id in Catalog.Ids) {
                string captured = id; bool active = Catalog.Enabled(State.preferences, id);
                var card = Card(content, 86);
                var toggle = Button(card, active ? "ON" : "OFF", () => { Catalog.Toggle(State.preferences, captured); State.Save(); Draw(); }, active ? Teal : Raised, active ? Bg : Muted, 13);
                Anchor(toggle, 1, 0.5f, 1, 0.5f, -84, -22, -16, 22);
                
                var icon = Panel(card, active ? Hex("133C33") : Raised, true); Anchor(icon, 0, 0.5f, 0, 0.5f, 16, -23, 62, 23);
                var it = Label(icon, id.Substring(0, 2), 14, active ? Teal : Muted, TextAnchor.MiddleCenter); Stretch(it.rectTransform);
                
                LabelAt(card, Catalog.Title(id), 17, active ? Ink : Muted, 78, 20, -100, 25);
                string desc = id == "BEEP" ? "Beep/buzzer category" : id == "CROWD" ? "Crowded environments" : id == "PHONE" ? "Phone or mobile ringing" : id == "BABY" ? "High-priority alert" : id == "CLAP" ? "Someone clapping" : id == "SPEECH" ? "General speech activity" : "Visual alert & haptics";
                LabelAt(card, desc, 12, Muted, 78, 46, -100, 20);
            }
        }
        
        void Lab() {
            Heading("EchoLab", "Train & Calibrate", 32);
            
            var banner = Card(content, 90);
            LabelAt(banner, "SAFE SANDBOX", 11, Teal, 20, 16, -20, 18);
            LabelAt(banner, "Simulate events to preview text, Guardian reactions, and haptics safely without real sound.", 14, Ink, 20, 40, -20, 40);
            
            var ids = new[] { "DOOR", "ALARM", "NAME", "BEEP", "HORN", "CROWD", "PHONE", "BABY", "CLAP", "SPEECH", "CUSTOM" };
            for (int i = 0; i < ids.Length; i += 2) {
                var row = Row(content, 56);
                for (int j = i; j < Math.Min(i + 2, ids.Length); j++) {
                    string id = ids[j];
                    var b = Button(row, Catalog.Title(id), () => Trigger(id), Surface, Ink, 14); Flexible(b, 1);
                }
            }
            
            int progress = 0; foreach (bool b in State.preferences.calibrated) if (b) progress++;
            Section("Haptic Calibration", progress + " / " + State.preferences.calibrated.Length + " patterns reviewed");
            
            var cats = new[] { "ALARM", "NAME", "DOOR", "BEEP", "CROWD", "PHONE", "BABY", "CLAP" };
            var descriptions = new[] { "Warning · 3 long pulses", "Social · 2 short pulses", "Visitor · 3 brief pulses", "Information · 1 short pulse", "Crowd · continuous rumble", "Phone · ring-like triple", "Baby · urgent rapid pulses", "Clap · 2 sharp taps" };
            for (int i = 0; i < cats.Length && i < State.preferences.calibrated.Length; i++) {
                int index = i; string cat = cats[i];
                var card = Card(content, 110);
                LabelAt(card, descriptions[i], 16, Ink, 20, 16, -20, 26);
                var row = Row(card, 44); Anchor(row, 0, 0, 1, 0, 20, 16, -20, 60);
                var preview = Button(row, "Preview Haptic", () => { State.Haptic(cat); Toast(State.IsAndroid ? "Pattern requested." : "Requires Android phone."); }, Raised, Teal, 13); Flexible(preview, 1);
                var review = Button(row, State.preferences.calibrated[i] ? "Reviewed" : "Mark Reviewed", () => { State.preferences.calibrated[index] = !State.preferences.calibrated[index]; State.Save(); Draw(); }, State.preferences.calibrated[i] ? Teal : Raised, State.preferences.calibrated[i] ? Bg : Muted, 13); Flexible(review, 1);
            }
            
            Section("Personal Sound Signature", "EXPERIMENTAL");
            var input = Input(content, "e.g. My buzzer", State.preferences.personalName, v => { State.preferences.personalName = v; State.Save(); }); Height(input, 56);
            var cr = Row(content, 56);
            var cb = Button(cr, "Capture Sound", () => Capture(false), Teal, Bg, 14); Flexible(cb, 1);
            var nb = Button(cr, "Capture Background", () => Capture(true), Raised, Ink, 14); Flexible(nb, 1);
            var st = Label(content, State.IsAndroid ? "Saved examples: " + State.snapshot.customSamples + " · " + State.snapshot.enrollment : "Capture is available on Android.", 13, Orange); Height(st.rectTransform, 40);
        }
        
        void Settings() {
            Heading("Settings", "App preferences", 32);
            
            ToggleSetting("Phone Vibration", State.preferences.haptics, v => State.preferences.haptics = v, "Vibrate on sound detection.");
            ToggleSetting("Professional Mode", State.preferences.professional, v => State.preferences.professional = v, "Hide the animated Guardian avatar.");
            ToggleSetting("Reduced Motion", State.preferences.reducedMotion, v => State.preferences.reducedMotion = v, "Simplify animations and remove idle motion.");
            ToggleSetting("Personal Sound Alerts", State.preferences.customEnabled, v => State.preferences.customEnabled = v, "Enable custom sound matching.");
            
            Section("Detection Sensitivity", "Adjust carefully to balance accuracy");
            var choices = Row(content, 52);
            string[] words = { "Sensitive", "Balanced", "Selective" }; float[] offsets = { -.15f, 0, .15f };
            for (int i = 0; i < 3; i++) {
                int k = i;
                var b = Button(choices, words[i], () => { State.preferences.thresholdOffset = offsets[k]; State.Save(); Draw(); }, Mathf.Approximately(State.preferences.thresholdOffset, offsets[i]) ? Teal : Surface, Mathf.Approximately(State.preferences.thresholdOffset, offsets[i]) ? Bg : Muted, 13);
                Flexible(b, 1);
            }
            
            Section("Name Research Setup", State.snapshot.keywordStatus);
            var name = Input(content, "Target name", State.preferences.registeredName, v => { State.preferences.registeredName = v; State.Save(); }); Height(name, 56);
            var nickname = Input(content, "Nickname", State.preferences.nickname, v => { State.preferences.nickname = v; State.Save(); }); Height(nickname, 56);
            ToggleSetting("Experimental Name Alerts", State.preferences.nameEnabled, v => State.preferences.nameEnabled = v, "Requires trained model; off by default.");
            
            Section("System", "Diagnostics and data");
            diagnosticText = Label(content, Diagnostics(), 13, Muted); Height(diagnosticText.rectTransform, 180);
            
            var settings = Button(content, "Android App Permissions", OpenSystemSettings, Surface, Ink); Height(settings, 56);
            var reset = Button(content, "Delete Personal Data", () => Confirm("Delete all data?", "Removes history, settings, and custom profiles.", () => { State.Stop(); State.ClearHistory(); State.DeletePersonal(); State.preferences = new Preferences { onboarded = true }; State.Save(); lastEvent = ""; Draw(); }), Surface, Red); Height(reset, 56);
            
            Footnote("EchoGlyph XR · Capstone Group 4 · v0.2.0\nAssistive awareness prototype.");
        }
        
        string Diagnostics() { var s = State.snapshot; return "Device: " + s.device + "\nState: " + s.state + "\nMic permission: " + s.microphoneGranted + "\nVibration h/w: " + s.hasVibrator + "\nInference: " + s.inferenceMs.ToString("F1") + " ms · " + s.windows + " windows\nLatest label: " + s.topLabel + " (" + s.topScore.ToString("F2") + ")\n" + (string.IsNullOrEmpty(s.error) ? "No native errors." : s.error); }
        
        void ToggleSetting(string title, bool value, Action<bool> change, string desc) {
            var card = Card(content, 96);
            LabelAt(card, title, 18, Ink, 20, 20, -100, 25);
            LabelAt(card, desc, 13, Muted, 20, 48, -100, 40);
            var b = Button(card, value ? "ON" : "OFF", () => { change(!value); State.Save(); Draw(); }, value ? Teal : Raised, value ? Bg : Muted, 13);
            Anchor(b, 1, 0.5f, 1, 0.5f, -84, -22, -16, 22);
        }
        
        void EventCard(Transform parent, SoundEvent ev, bool recent) {
            var card = Card(parent, 190);
            var title = Catalog.Title(ev.category); if (ev.category == "CUSTOM") title = State.preferences.personalName;
            string icon = ev.category == "ALARM" ? "⚠" : ev.category == "DOOR" ? "🚪" : ev.category == "HORN" ? "📯" : ev.category == "BEEP" ? "🔔" : ev.category == "WATER" ? "💧" : ev.category == "DOG" ? "🐕" : ev.category == "CROWD" ? "👥" : ev.category == "PHONE" ? "📱" : ev.category == "BABY" ? "👶" : ev.category == "CLAP" ? "👏" : ev.category == "SPEECH" ? "💬" : ev.category == "NAME" ? "📛" : ev.category == "CUSTOM" ? "⭐" : "🔊";
            
            LabelAt(card, (ev.Simulated ? "SIMULATED EVENT" : "LIVE DETECTION") + "  ·  " + ev.Time, 11, ev.Simulated ? Orange : Teal, 20, 16, -20, 20);
            LabelAt(card, icon + " " + (recent ? Catalog.Message(ev.category) : title), 22, Ink, 20, 44, -20, 30);
            LabelAt(card, ev.Simulated ? "Interface example · no real sound" : "Model score " + ev.confidence.ToString("F2") + " · " + ev.sourceType, 13, Muted, 20, 80, -20, 24);
            
            var row = Row(card, 44); Anchor(row, 0, 0, 1, 0, 20, 20, -20, 64);
            foreach (var f in new[] { "Correct", "Incorrect", "Not sure" }) {
                var feedback = f;
                var b = Button(row, f, () => { State.Feedback(ev, feedback); Draw(); }, ev.feedback == f ? Teal : Raised, ev.feedback == f ? Bg : Muted, 13); Flexible(b, 1);
            }
        }
        
        public void Trigger(string id) { State.Simulate(id); rig.React(id); if (ar) ar.React(id); lastEvent = State.history.items[0].eventId; ShowAlert(State.history.items[0]); }
        
        void ToggleListening() {
            if (State.snapshot.state == "STOPPING") { Toast("Microphone is stopping. Please wait."); return; }
            if (State.snapshot.state == "LISTENING" || State.snapshot.state == "STARTING") { State.Stop(); return; }
            if (!State.IsAndroid) { Toast("Live detection runs on Android. Try EchoLab examples."); return; }
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!UnityEngine.Android.Permission.HasUserAuthorizedPermission(UnityEngine.Android.Permission.Microphone)) {
                var callbacks = new UnityEngine.Android.PermissionCallbacks();
                callbacks.PermissionGranted += _ => { ToggleListening(); };
                callbacks.PermissionDenied += _ => { Toast("Microphone permission denied."); };
                UnityEngine.Android.Permission.RequestUserPermission(UnityEngine.Android.Permission.Microphone, callbacks); return;
            }
            if (State.snapshot.sdkInt >= 33 && !UnityEngine.Android.Permission.HasUserAuthorizedPermission("android.permission.POST_NOTIFICATIONS"))
                UnityEngine.Android.Permission.RequestUserPermission("android.permission.POST_NOTIFICATIONS");
#endif
            State.Start();
        }
        
        void Capture(bool background) {
            if (!State.IsAndroid) { Toast("Personal sound capture requires Android."); return; }
            if (State.snapshot.state != "LISTENING") { Toast("Start live listening on Home first."); return; }
            Confirm(background ? "Capture background?" : "Capture sound?", "Only a score signature is stored. " + (background ? "Stay quiet for 6 seconds." : "Repeat the sound for 6 seconds."), () => { State.Enroll(background); Toast("Capture started."); });
        }
        
        void ToggleAR() {
            if (ar) { Destroy(ar.gameObject); ar = null; Draw(); return; }
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!UnityEngine.Android.Permission.HasUserAuthorizedPermission(UnityEngine.Android.Permission.Camera)) {
                var cb = new UnityEngine.Android.PermissionCallbacks();
                cb.PermissionGranted += _ => StartAR();
                cb.PermissionDenied += _ => Toast("Camera permission denied. Standard mode still works.");
                UnityEngine.Android.Permission.RequestUserPermission(UnityEngine.Android.Permission.Camera, cb); return;
            }
#endif
            StartAR();
        }
        
        void StartAR() { ar = new GameObject("AR controller").AddComponent<ARGuardian>(); ar.ReducedMotion = State.preferences.reducedMotion; ar.Open(); Draw(); if (State.IsAndroid) OpenAROverlay(); }
        
        void OpenAROverlay() {
            if (!ar) return;
            var overlay = Panel(canvas.transform, Color.clear); Stretch(overlay);
            var bgImage = shell.GetComponent<Image>(); shell.gameObject.SetActive(false);
            var text = Label(overlay, ar.Status, 18, Ink, TextAnchor.MiddleCenter); Anchor(text.rectTransform, 0, 1, 1, 1, 24, -140, -24, -40);
            arStatus = text;
            var b = Button(overlay, "Place Guardian", () => { ar.Place(); text.text = ar.Status; }, Teal, Bg); Anchor(b, 0, 0, 1, 0, 40, 120, -40, 180);
            var close = Button(overlay, "Close Camera", () => { Destroy(ar.gameObject); ar = null; Draw(); }, Surface, Ink); Anchor(close, 0, 0, 1, 0, 40, 40, -40, 100);
        }
        
        void OpenSystemSettings() {
#if UNITY_ANDROID && !UNITY_EDITOR
            using(var player=new AndroidJavaClass("com.unity3d.player.UnityPlayer")) using(var act=player.GetStatic<AndroidJavaObject>("currentActivity")) using(var intent=new AndroidJavaObject("android.content.Intent","android.settings.APPLICATION_DETAILS_SETTINGS")) using(var uri=new AndroidJavaClass("android.net.Uri")) {
                intent.Call<AndroidJavaObject>("setData", uri.CallStatic<AndroidJavaObject>("parse", "package:" + Application.identifier));
                act.Call("startActivity", intent);
            }
#else
            Toast("Android permissions available on phone build.");
#endif
        }
        
        void Update() {
            if (Screen.width != lastWidth || Screen.height != lastHeight) Draw();
            if (Time.unscaledTime < nextPoll) return;
            nextPoll = Time.unscaledTime + .35f; State.Poll(); var s = State.snapshot;
            
            if (statusText) statusText.text = s.state == "LISTENING" ? "Listening actively" : s.state == "STARTING" ? "Starting microphone..." : s.state == "ERROR" ? "Listening needs attention" : "Microphone paused";
            if (levelText) levelText.text = !string.IsNullOrEmpty(s.error) ? s.error : s.state == "LISTENING" ? "Local AI active · " + s.windows + " windows" : State.IsAndroid ? "Tap below to start local AI" : "Live AI requires Android.";
            if (liveButton) liveButton.text = s.state == "LISTENING" || s.state == "STARTING" ? "Stop Listening" : "Start Listening";
            if (meter) meter.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(s.level * 12), 1);
            if (diagnosticText) diagnosticText.text = Diagnostics(); if (arStatus && ar) arStatus.text = ar.Status;
            
            if (State.history.items.Count > 0 && State.history.items[0].eventId != lastEvent) {
                var ev = State.history.items[0]; lastEvent = ev.eventId;
                if (ev.timestamp > DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() - 5000) { rig.React(ev.category); if (ar) ar.React(ev.category); ShowAlert(ev); }
            }
        }
        
        void Welcome() { Modal("Welcome to EchoGlyph", "Visual & haptic sound awareness.\n\nLive audio is processed securely on your phone and immediately discarded. No cloud tracking.\n\nNote: Predictions can be wrong. This prototype is not a certified emergency system.", new[] { "Get Started" }, new Action[] { () => { State.preferences.onboarded = true; State.Save(); } }); }
        
        public void ShowAlert(SoundEvent ev) { Modal(ev.Simulated ? "Simulated: " + Catalog.Title(ev.category) : "Sound Noticed", Catalog.Message(ev.category) + "\n\n" + (ev.Simulated ? "This is a sandbox test." : "AI Score: " + ev.confidence.ToString("F2")), new[] { "Dismiss", "View Activity" }, new Action[] { () => { }, () => Navigate("Activity") }, !State.preferences.professional); }
        
        void Confirm(string title, string body, Action action) { Modal(title, body, new[] { "Cancel", "Confirm" }, new Action[] { () => { }, action }); }
        
        void Modal(string title, string body, string[] labels, Action[] actions, bool withAvatar = false) {
            var existing = canvas.transform.Find("Modal"); if (existing) Destroy(existing.gameObject);
            var shade = Panel(canvas.transform, new Color(0, 0, 0, .85f)); shade.name = "Modal"; Stretch(shade);
            var box = Panel(shade, Surface, true); float scale = canvas.GetComponent<CanvasScaler>().scaleFactor;
            float w = Mathf.Min(500, Screen.safeArea.width / scale - 48), h = withAvatar ? 560 : 400;
            Anchor(box, .5f, .5f, .5f, .5f, -w / 2, -h / 2, w / 2, h / 2);
            LabelAt(box, title, 26, Ink, 32, 32, -32, 60);
            
            if (withAvatar) {
                var portrait = new GameObject("Alert Guardian", typeof(RectTransform), typeof(RawImage));
                portrait.transform.SetParent(box, false); portrait.GetComponent<RawImage>().texture = guardianTexture; portrait.GetComponent<RawImage>().raycastTarget = false;
                Anchor(portrait.GetComponent<RectTransform>(), .5f, 1, .5f, 1, -110, -290, 110, -70);
            }
            LabelAt(box, body, 16, Muted, 32, withAvatar ? 310 : 100, -32, withAvatar ? 140 : 200);
            
            var row = Row(box, 56); Anchor(row, 0, 0, 1, 0, 32, 32, -32, 88);
            for (int i = 0; i < labels.Length; i++) {
                int k = i;
                var b = Button(row, labels[i], () => { Destroy(shade.gameObject); actions[k](); }, i == labels.Length - 1 ? Teal : Raised, i == labels.Length - 1 ? Bg : Ink, 15); Flexible(b, 1);
            }
        }
        
        public void Toast(string message) {
            Notice = message; if (!toastRoot) return; foreach (Transform c in toastRoot) Destroy(c.gameObject);
            var p = Panel(toastRoot, Raised, true); Stretch(p);
            var t = Label(p, message, 14, Ink, TextAnchor.MiddleCenter); Anchor(t.rectTransform, 0, 0, 1, 1, 16, 6, -16, -6);
            CancelInvoke(nameof(ClearToast)); Invoke(nameof(ClearToast), 5);
        }
        
        void ClearToast() { Notice = ""; if (toastRoot) foreach (Transform c in toastRoot) Destroy(c.gameObject); }
        
        void Heading(string first, string second, int size) {
            var t = Label(content, first + "\n<color=#10B981>" + second + "</color>", size, Ink);
            t.fontStyle = FontStyle.Bold; Height(t.rectTransform, size * 2.8f);
        }
        
        void Section(string title, string subtitle) {
            var p = Panel(content, Color.clear); Height(p, 66);
            LabelAt(p, title, 20, Ink, 0, 0, 0, 30); LabelAt(p, subtitle, 13, Muted, 0, 34, 0, 24);
        }
        
        void Footnote(string text) { var t = Label(content, text, 13, Muted); var le = t.gameObject.AddComponent<LayoutElement>(); le.minHeight = 44; le.preferredHeight = 60; }
        
        RectTransform Panel(Transform parent, Color color, bool round = false) {
            var o = new GameObject("Panel", typeof(RectTransform), typeof(Image)); o.transform.SetParent(parent, false);
            var image = o.GetComponent<Image>(); image.color = color;
            if (round) { image.sprite = rounded; image.type = Image.Type.Sliced; }
            return o.GetComponent<RectTransform>();
        }
        
        RectTransform Card(Transform parent, float h) { var p = Panel(parent, Surface, true); Height(p, h); return p; }
        
        static void Height(RectTransform r, float height) { var e = r.GetComponent<LayoutElement>() ?? r.gameObject.AddComponent<LayoutElement>(); e.minHeight = height; e.preferredHeight = height; }
        static void Flexible(RectTransform r, float weight) { var e = r.GetComponent<LayoutElement>() ?? r.gameObject.AddComponent<LayoutElement>(); e.flexibleWidth = weight; e.minWidth = 0; }
        static void Stack(RectTransform r, float spacing) { var l = r.gameObject.AddComponent<VerticalLayoutGroup>(); l.spacing = spacing; l.childControlHeight = true; l.childForceExpandHeight = false; }
        RectTransform Row(Transform parent, float h) { var p = Panel(parent, Color.clear); Height(p, h); var l = p.gameObject.AddComponent<HorizontalLayoutGroup>(); l.spacing = 16; l.childControlWidth = true; l.childForceExpandWidth = false; l.childControlHeight = true; l.childForceExpandHeight = true; return p; }
        
        Text Label(Transform parent, string text, int size, Color color, TextAnchor alignment = TextAnchor.UpperLeft) {
            var o = new GameObject("Text", typeof(RectTransform), typeof(Text)); o.transform.SetParent(parent, false);
            var t = o.GetComponent<Text>(); t.font = font; t.text = text; t.fontSize = size; t.color = color; t.alignment = alignment; t.supportRichText = true; t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Truncate; t.raycastTarget = false; return t;
        }
        
        Text LabelAt(Transform parent, string text, int size, Color color, float left, float top, float right, float height) { var t = Label(parent, text, size, color); Place(t.rectTransform, left, top, right, height); return t; }
        
        static void Place(RectTransform r, float left, float top, float right, float height) { Anchor(r, 0, 1, 1, 1, left, -top - height, right, -top); }
        public static void Anchor(RectTransform r, float x1, float y1, float x2, float y2, float left, float bottom, float right, float top) { r.anchorMin = new Vector2(x1, y1); r.anchorMax = new Vector2(x2, y2); r.offsetMin = new Vector2(left, bottom); r.offsetMax = new Vector2(right, top); }
        static void Stretch(RectTransform r) { Anchor(r, 0, 0, 1, 1, 0, 0, 0, 0); }
        
        RectTransform Button(Transform parent, string title, Action action, Color background, Color foreground, int size = 15) {
            var p = Panel(parent, background, true); p.name = title; var button = p.gameObject.AddComponent<Button>(); button.targetGraphic = p.GetComponent<Image>();
            var c = button.colors; c.highlightedColor = new Color(.85f, .95f, .95f); c.pressedColor = new Color(.7f, .85f, .85f); button.colors = c;
            button.onClick.AddListener(() => action());
            var t = Label(p, title, size, foreground, TextAnchor.MiddleCenter); t.fontStyle = FontStyle.Bold; Anchor(t.rectTransform, 0, 0, 1, 1, 12, 4, -12, -4); return p;
        }
        
        RectTransform Input(Transform parent, string placeholder, string value, Action<string> change) {
            var p = Panel(parent, Raised, true); var field = p.gameObject.AddComponent<InputField>();
            var text = Label(p, value, 16, Ink, TextAnchor.MiddleLeft); Anchor(text.rectTransform, 0, 0, 1, 1, 20, 6, -20, -6);
            var hint = Label(p, placeholder, 16, Muted, TextAnchor.MiddleLeft); Anchor(hint.rectTransform, 0, 0, 1, 1, 20, 6, -20, -6);
            field.textComponent = text; field.placeholder = hint; field.characterLimit = 40; field.text = value; field.onEndEdit.AddListener(v => change(v)); return p;
        }
        
        IEnumerator SmokeTest() {
            while (!UnityEngine.Rendering.SplashScreen.isFinished) yield return null; yield return new WaitForSeconds(2);
            State.preferences.onboarded = true; State.Save(); yield return null;
            var modal = canvas.transform.Find("Modal"); if (modal) Destroy(modal.gameObject);
            string dir = Path.Combine(Path.GetDirectoryName(Application.dataPath), "screenshots"); Directory.CreateDirectory(dir);
            Navigate("Home"); yield return new WaitForSeconds(1); ScreenCapture.CaptureScreenshot(Path.Combine(dir, "01-home.png")); yield return new WaitForSeconds(.5f);
            Trigger("DOOR"); yield return new WaitForSeconds(.4f); ScreenCapture.CaptureScreenshot(Path.Combine(dir, "02-alert.png")); yield return new WaitForSeconds(.5f);
            State.Feedback(State.history.items[0], "Correct"); Navigate("Activity"); yield return new WaitForSeconds(.4f); ScreenCapture.CaptureScreenshot(Path.Combine(dir, "03-activity.png")); yield return new WaitForSeconds(.5f);
            Navigate("Lab"); yield return new WaitForSeconds(.4f); ScreenCapture.CaptureScreenshot(Path.Combine(dir, "04-lab.png")); yield return new WaitForSeconds(.5f);
            if (State.history.items[0].feedback != "Correct") throw new Exception("Feedback persistence failed");
            State.ClearHistory(); if (State.history.items.Count != 0) throw new Exception("History deletion failed");
            Navigate("Settings"); yield return new WaitForSeconds(.4f); ScreenCapture.CaptureScreenshot(Path.Combine(dir, "05-settings.png")); yield return new WaitForSeconds(.5f);
            Debug.Log("ECHOGLYPH SMOKE PASS: navigation, simulation, feedback, deletion, screenshots"); Application.Quit(0);
        }
        
        void OnDestroy() { if (stage) Destroy(stage); if (guardianTexture) { guardianTexture.Release(); Destroy(guardianTexture); } if (ar) Destroy(ar.gameObject); }
    }
}
