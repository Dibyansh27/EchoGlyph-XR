package com.echoglyph.xr;

import android.app.*;
import android.content.*;
import android.content.pm.ServiceInfo;
import android.media.*;
import android.os.*;
import org.json.*;
import org.tensorflow.lite.Interpreter;
import java.io.*;
import java.nio.*;
import java.util.*;
import java.util.concurrent.atomic.AtomicBoolean;

/** User-started foreground service. Audio exists only in a bounded memory buffer. */
public final class ListeningService extends Service {
    private final AtomicBoolean running=new AtomicBoolean(false);
    private volatile AudioRecord recorder;
    private Thread worker;
    static volatile String enrollment="IDLE";
    private static volatile int enrollmentLeft=0;
    private static boolean backgroundEnrollment=false;
    private static float[] enrollmentSum;
    private final EventPolicy policy=new EventPolicy();
    public IBinder onBind(Intent i){return null;}
    static PendingIntent openAppIntent(Context c) {
        Intent i=c.getPackageManager().getLaunchIntentForPackage(c.getPackageName());
        return PendingIntent.getActivity(c,0,i,PendingIntent.FLAG_IMMUTABLE|PendingIntent.FLAG_UPDATE_CURRENT);
    }
    public int onStartCommand(Intent intent,int flags,int id) {
        if(intent!=null && "STOP".equals(intent.getAction())){EchoGlyphBridge.state="STOPPING";stopSelf();return START_NOT_STICKY;}
        Intent stop=new Intent(this,ListeningService.class).setAction("STOP");
        PendingIntent stopIntent=PendingIntent.getService(this,1,stop,PendingIntent.FLAG_IMMUTABLE|PendingIntent.FLAG_UPDATE_CURRENT);
        Notification n=new Notification.Builder(this,"listening").setSmallIcon(android.R.drawable.ic_btn_speak_now)
            .setContentTitle("EchoGlyph is listening").setContentText("On-device audio processing · Tap Stop to end")
            .setContentIntent(openAppIntent(this)).setOngoing(true).addAction(android.R.drawable.ic_media_pause,"Stop",stopIntent).build();
        if(Build.VERSION.SDK_INT>=29)startForeground(100,n,ServiceInfo.FOREGROUND_SERVICE_TYPE_MICROPHONE); else startForeground(100,n);
        if(running.compareAndSet(false,true)){worker=new Thread(this::listen,"EchoGlyph-Audio");worker.start();}
        return START_NOT_STICKY;
    }
    private InputStream asset(String filename) throws IOException {
        try{return getAssets().open(filename);}catch(IOException e){return getAssets().open("bin/Data/StreamingAssets/"+filename);}
    }
    private ByteBuffer modelBytes() throws IOException {
        try(InputStream in=asset("yamnet.tflite");ByteArrayOutputStream out=new ByteArrayOutputStream()){
            byte[] b=new byte[16384];int count;while((count=in.read(b))!=-1)out.write(b,0,count);
            byte[] bytes=out.toByteArray();ByteBuffer result=ByteBuffer.allocateDirect(bytes.length).order(ByteOrder.nativeOrder());result.put(bytes).rewind();return result;
        }
    }
    private List<String> labels() throws IOException {
        List<String> labels=new ArrayList<>();
        try(BufferedReader r=new BufferedReader(new InputStreamReader(asset("yamnet_class_map.csv")))){
            r.readLine();String line;while((line=r.readLine())!=null){int p=line.indexOf(',');p=line.indexOf(',',p+1);labels.add(line.substring(p+1).replace("\"","").trim());}
        }return labels;
    }
    private void listen() {
        android.os.Process.setThreadPriority(android.os.Process.THREAD_PRIORITY_AUDIO);
        Interpreter model=null;KeywordDetector keyword=null;PowerManager.WakeLock wake=null;
        try {
            wake=((PowerManager)getSystemService(POWER_SERVICE)).newWakeLock(PowerManager.PARTIAL_WAKE_LOCK,"EchoGlyph:Listening");wake.acquire();
            model=new Interpreter(modelBytes(),new Interpreter.Options().setNumThreads(2));
            keyword=new KeywordDetector(getAssets());
            int samples=model.getInputTensor(0).numElements(), outputs=model.getOutputTensor(0).numElements();
            if(samples<8000||samples>48000||outputs!=521)throw new IOException("Unexpected YAMNet tensor shape: "+samples+" / "+outputs);
            List<String> names=labels();if(names.size()!=outputs)throw new IOException("Model and labels do not match");
            ByteBuffer input=ByteBuffer.allocateDirect(samples*4).order(ByteOrder.nativeOrder());
            ByteBuffer output=ByteBuffer.allocateDirect(outputs*4).order(ByteOrder.nativeOrder());
            int min=AudioRecord.getMinBufferSize(16000,AudioFormat.CHANNEL_IN_MONO,AudioFormat.ENCODING_PCM_16BIT);
            if(min<=0)throw new IOException("16 kHz microphone format unavailable");
            recorder=new AudioRecord(MediaRecorder.AudioSource.VOICE_RECOGNITION,16000,AudioFormat.CHANNEL_IN_MONO,AudioFormat.ENCODING_PCM_16BIT,Math.max(min,64000));
            if(recorder.getState()!=AudioRecord.STATE_INITIALIZED)throw new IOException("Microphone could not initialize");
            if(!running.get())return;
            recorder.startRecording();if(!running.get())return;EchoGlyphBridge.state="LISTENING";
            float[] window=new float[samples],scores=new float[outputs];short[] chunk=new short[7680];int filled=0;long silenceSince=SystemClock.elapsedRealtime();
            float[] mapped=new float[11];
            int[] classMap=new int[outputs];
            for(int i=0;i<outputs;i++) classMap[i]=-1;
            for(int i=0;i<names.size();i++){
                String s=names.get(i);
                if(s.equals("Alarm")||s.equals("Siren")||s.equals("Smoke detector, smoke alarm")||s.equals("Fire alarm")||s.equals("Alarm clock"))classMap[i]=0;
                else if(s.equals("Knock")||s.equals("Doorbell")||s.equals("Ding-dong"))classMap[i]=1;
                else if(s.equals("Vehicle horn, car horn, honking")||s.equals("Air horn, truck horn"))classMap[i]=2;
                else if(s.equals("Beep, bleep")||s.equals("Buzzer"))classMap[i]=3;
                else if(s.equals("Water tap, faucet")||s.equals("Running water"))classMap[i]=4;
                else if(s.equals("Bark"))classMap[i]=5;
                else if(s.equals("Crowd")||s.equals("Chatter")||s.equals("Hubbub, speech noise, speech babble"))classMap[i]=6;
                else if(s.equals("Telephone bell ringing")||s.equals("Ringtone")||s.equals("Telephone"))classMap[i]=7;
                else if(s.equals("Baby cry, infant cry")||s.equals("Crying, sobbing"))classMap[i]=8;
                else if(s.equals("Clapping")||s.equals("Hands"))classMap[i]=9;
                else if(s.equals("Speech")||s.equals("Conversation"))classMap[i]=10;
            }
            String[] ids={"ALARM","DOOR","HORN","BEEP","WATER","DOG","CROWD","PHONE","BABY","CLAP","SPEECH"};
            while(running.get()){
                int count=recorder.read(chunk,0,chunk.length,AudioRecord.READ_BLOCKING);
                if(count<0)throw new IOException("Microphone interrupted ("+count+")");if(count==0)continue;
                float power=0;for(int i=0;i<count;i++){float v=chunk[i]/32768f;power+=v*v;}
                EchoGlyphBridge.level=(float)Math.sqrt(power/count);
                if(power>0) silenceSince=SystemClock.elapsedRealtime();
                if(SystemClock.elapsedRealtime()-silenceSince>10000) EchoGlyphBridge.error="No microphone signal. Check Android microphone privacy, another app, or a quiet input.";
                else if(EchoGlyphBridge.error.startsWith("No microphone"))EchoGlyphBridge.error="";
                if(filled+count<=samples){for(int i=0;i<count;i++)window[filled+i]=chunk[i]/32768f;filled+=count;}
                else {int shift=filled+count-samples;System.arraycopy(window,shift,window,0,filled-shift);for(int i=0;i<count;i++)window[filled-shift+i]=chunk[i]/32768f;filled=samples;}
                if(filled<samples)continue;
                input.rewind();for(float v:window)input.putFloat(v);input.rewind();output.rewind();
                long before=SystemClock.elapsedRealtimeNanos();model.run(input,output);
                EchoGlyphBridge.inferenceMs=(SystemClock.elapsedRealtimeNanos()-before)/1000000f;EchoGlyphBridge.windows++;
                output.rewind();int best=0;for(int i=0;i<outputs;i++){scores[i]=output.getFloat();if(scores[i]>scores[best])best=i;}
                EchoGlyphBridge.topLabel=names.get(best);EchoGlyphBridge.topScore=scores[best];
                long now=SystemClock.elapsedRealtime();
                boolean selfNoise=now<EchoGlyphBridge.hapticUntil;
                if(!selfNoise) collectEnrollment(scores);
                if(!selfNoise && enrollmentLeft==0){
                    for(int i=0;i<11;i++) mapped[i]=0f;
                    for(int i=0;i<outputs;i++){
                        int k=classMap[i];
                        if(k>=0) mapped[k]=Math.max(mapped[k],scores[i]);
                    }
                    boolean notified=false;
                    for(int i=0;i<ids.length;i++)if(!notified&&EchoGlyphBridge.enabled(ids[i])&&policy.accept(ids[i],mapped[i],EchoGlyphBridge.threshold(ids[i]),now,i==1||i==3||i==7||i==9)){EchoGlyphBridge.emit(ids[i],mapped[i],false);notified=true;}
                    if(!notified&&EchoGlyphBridge.config().optBoolean("customEnabled",false))matchCustom(scores,now);
                    float nameScore=keyword.score(input);
                    if(!notified&&now>=EchoGlyphBridge.hapticUntil&&policy.accept("NAME",nameScore,.90f,now,false))EchoGlyphBridge.emit("NAME",nameScore,false);
                }
            }
        }catch(Exception ex){if(running.get())EchoGlyphBridge.fail(ex.getClass().getSimpleName()+": "+ex.getMessage());}
        finally {
            running.set(false);if(recorder!=null){try{recorder.stop();}catch(Exception ignored){}recorder.release();recorder=null;}
            if(model!=null)model.close();if(keyword!=null)keyword.close();cancelEnrollment();EchoGlyphBridge.level=0;
            if(wake!=null&&wake.isHeld())wake.release();
            if(!EchoGlyphBridge.state.equals("ERROR"))EchoGlyphBridge.state="STOPPED";
            stopForeground(STOP_FOREGROUND_REMOVE);stopSelf();
        }
    }
    static synchronized void requestEnrollment(boolean background) {
        backgroundEnrollment=background;enrollmentSum=null;enrollmentLeft=12;enrollment=background?"Capturing background · 6 seconds":"Capturing sound · repeat it for 6 seconds";
    }
    static synchronized void cancelEnrollment(){enrollmentLeft=0;enrollmentSum=null;enrollment="IDLE";}
    private static synchronized void collectEnrollment(float[] scores) throws Exception {
        if(enrollmentLeft<=0)return;
        if(enrollmentSum==null)enrollmentSum=new float[scores.length];
        for(int i=0;i<scores.length;i++)enrollmentSum[i]+=scores[i]/12;
        enrollmentLeft--;
        if(enrollmentLeft==0){
            String key=backgroundEnrollment?"customBackground":"customPrototype";
            int previous=backgroundEnrollment?0:EchoGlyphBridge.prefs.getInt("customSamples",0);
            JSONArray prior=new JSONArray(EchoGlyphBridge.prefs.getString(key,"[]"));JSONArray data=new JSONArray();
            for(int i=0;i<scores.length;i++)data.put((prior.optDouble(i,0)*previous+enrollmentSum[i])/(previous+1));
            EchoGlyphBridge.prefs.edit().putString(key,data.toString()).putInt("customSamples",backgroundEnrollment?EchoGlyphBridge.prefs.getInt("customSamples",0):previous+1).apply();
            enrollment="Saved "+(backgroundEnrollment?"background":"sound example")+". Test with a new recording.";
        }
    }
    private void matchCustom(float[] scores,long now) throws Exception {
        String positive=EchoGlyphBridge.prefs.getString("customPrototype",null),negative=EchoGlyphBridge.prefs.getString("customBackground",null);
        if(positive==null||negative==null||EchoGlyphBridge.prefs.getInt("customSamples",0)<3)return;
        float sim=cosine(scores,new JSONArray(positive)),bg=cosine(scores,new JSONArray(negative));
        if(policy.accept("CUSTOM",sim-bg>=.12f?sim:0,.90f,now,false))EchoGlyphBridge.emit("CUSTOM",sim,false);
    }
    private float cosine(float[] values,JSONArray reference){double dot=0,a=0,b=0;for(int i=0;i<values.length;i++){double y=reference.optDouble(i,0);dot+=values[i]*y;a+=values[i]*values[i];b+=y*y;}return a*b>1e-12?(float)(dot/Math.sqrt(a*b)):0;}
    public void onDestroy(){running.set(false);cancelEnrollment();AudioRecord r=recorder;if(r!=null)try{r.stop();}catch(Exception ignored){}super.onDestroy();}
}
