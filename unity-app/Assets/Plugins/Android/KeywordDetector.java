package com.echoglyph.xr;

import android.content.res.AssetManager;
import java.io.*;
import java.nio.*;
import java.security.MessageDigest;
import org.json.*;
import org.tensorflow.lite.Interpreter;

/** Optional research model. A name typed into Settings is never treated as a trained model. */
final class KeywordDetector implements AutoCloseable {
    private Interpreter model;
    private JSONObject metadata;
    private final ByteBuffer output=ByteBuffer.allocateDirect(16).order(ByteOrder.nativeOrder());
    static volatile String status="No keyword model bundled";
    static volatile boolean available=false;
    private byte[] read(AssetManager assets,String name)throws IOException {
        InputStream raw;try{raw=assets.open(name);}catch(IOException e){raw=assets.open("bin/Data/StreamingAssets/"+name);}
        try(InputStream in=raw;ByteArrayOutputStream out=new ByteArrayOutputStream()){
            byte[] buffer=new byte[8192];int n;while((n=in.read(buffer))!=-1)out.write(buffer,0,n);return out.toByteArray();
        }
    }
    KeywordDetector(AssetManager assets){
        try{
            byte[] json;try{json=read(assets,"keyword.json");}catch(IOException absent){return;}
            metadata=new JSONObject(new String(json,java.nio.charset.StandardCharsets.UTF_8));
            byte[] bytes=read(assets,"keyword.tflite");StringBuilder hash=new StringBuilder();
            for(byte b:MessageDigest.getInstance("SHA-256").digest(bytes))hash.append(String.format("%02x",b&255));
            if(!hash.toString().equals(metadata.getString("sha256"))||metadata.getInt("sampleRate")!=16000||metadata.getInt("samples")!=15600)throw new IOException("Keyword model contract/hash mismatch");
            JSONArray labels=metadata.getJSONArray("labels");String[] expected={"NAME","NICKNAME","UNKNOWN","BACKGROUND"};
            if(labels.length()!=4)throw new IOException("Expected four keyword labels");
            for(int i=0;i<4;i++)if(!expected[i].equals(labels.getString(i)))throw new IOException("Keyword label order mismatch");
            ByteBuffer data=ByteBuffer.allocateDirect(bytes.length).order(ByteOrder.nativeOrder());data.put(bytes).rewind();
            model=new Interpreter(data,new Interpreter.Options().setNumThreads(1));
            if(model.getInputTensor(0).numElements()!=15600||model.getOutputTensor(0).numElements()!=4)throw new IOException("Invalid keyword model shape");
            available=true;status="Research model loaded; enable only after evaluation";
        }catch(Exception ex){close();status="Keyword model disabled: "+ex.getMessage();}
    }
    float score(ByteBuffer waveform){
        try{return predict(waveform);}catch(Exception ex){close();status="Keyword model stopped: "+ex.getMessage();return 0;}
    }
    private float predict(ByteBuffer waveform){
        if(model==null)return 0;
        JSONObject config=EchoGlyphBridge.config();
        if(!config.optBoolean("nameEnabled",false)){status="Research model available; alerts disabled";return 0;}
        if(!metadata.optString("name").equalsIgnoreCase(config.optString("registeredName").trim()) || !metadata.optString("nickname").equalsIgnoreCase(config.optString("nickname").trim())){
            status="Target words differ from the trained model; name alerts disabled";return 0;
        }
        waveform.rewind();output.rewind();model.run(waveform,output);output.rewind();
        float name=output.getFloat(),nickname=output.getFloat(),unknown=output.getFloat(),background=output.getFloat();
        status="Experimental keyword detector active";
        float target=Math.max(name,nickname);return target>Math.max(unknown,background)+.15f?target:0;
    }
    public void close(){if(model!=null){model.close();model=null;status="Keyword model unloaded; start listening to load it";}available=false;}
}
