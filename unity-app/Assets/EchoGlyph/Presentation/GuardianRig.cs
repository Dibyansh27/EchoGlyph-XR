using UnityEngine;

namespace EchoGlyph {
    public class GuardianRig:MonoBehaviour {
        public bool reducedMotion;
        public Quaternion facing=Quaternion.identity;
        Transform body,head,leftArm,rightArm,leftEye,rightEye,chestLight;
        string reaction="IDLE";
        float until;
        static Material Mat(Color color){var source=Resources.Load<Material>("GuardianBase");var m=source?new Material(source):new Material(Shader.Find("Unlit/Color"));m.color=color;return m;}
        Transform Part(string name,PrimitiveType shape,Vector3 position,Vector3 scale,Color color,Transform parent=null){
            var o=GameObject.CreatePrimitive(shape);o.name=name;o.transform.SetParent(parent?parent:transform,false);o.transform.localPosition=position;o.transform.localScale=scale;
            o.GetComponent<Renderer>().material=Mat(color);Destroy(o.GetComponent<Collider>());o.layer=gameObject.layer;return o.transform;
        }
        public void Initialize(){
            var teal=new Color(.34f,.88f,.80f);var blue=new Color(.17f,.38f,.46f);var face=new Color(.06f,.12f,.18f);
            body=Part("Body",PrimitiveType.Sphere,new Vector3(0,0,0),new Vector3(1.3f,1.45f,.85f),teal);
            head=Part("Head",PrimitiveType.Sphere,new Vector3(0,.85f,-.05f),new Vector3(1.65f,1.25f,1),teal);
            Part("Face",PrimitiveType.Sphere,new Vector3(0,.85f,-.48f),new Vector3(1.28f,.72f,.19f),face);
            leftEye=Part("Left eye",PrimitiveType.Capsule,new Vector3(-.30f,.91f,-.60f),new Vector3(.12f,.12f,.08f),teal);
            rightEye=Part("Right eye",PrimitiveType.Capsule,new Vector3(.30f,.91f,-.60f),new Vector3(.12f,.12f,.08f),teal);
            Part("Smile",PrimitiveType.Cube,new Vector3(0,.64f,-.61f),new Vector3(.2f,.04f,.04f),teal);
            leftArm=new GameObject("Left arm pivot").transform;leftArm.SetParent(transform,false);leftArm.localPosition=new Vector3(-.62f,.3f,0);
            rightArm=new GameObject("Right arm pivot").transform;rightArm.SetParent(transform,false);rightArm.localPosition=new Vector3(.62f,.3f,0);
            Part("Left hand",PrimitiveType.Capsule,new Vector3(-.2f,-.28f,0),new Vector3(.28f,.42f,.3f),blue,leftArm);
            Part("Right hand",PrimitiveType.Capsule,new Vector3(.2f,-.28f,0),new Vector3(.28f,.42f,.3f),blue,rightArm);
            chestLight=Part("Chest light",PrimitiveType.Sphere,new Vector3(0,.1f,-.46f),new Vector3(.27f,.27f,.08f),Color.white);
            Part("Left foot",PrimitiveType.Sphere,new Vector3(-.35f,-.8f,-.03f),new Vector3(.45f,.23f,.5f),blue);
            Part("Right foot",PrimitiveType.Sphere,new Vector3(.35f,-.8f,-.03f),new Vector3(.45f,.23f,.5f),blue);
            Part("Antenna",PrimitiveType.Capsule,new Vector3(0,1.60f,0),new Vector3(.06f,.18f,.06f),blue);
            Part("Beacon",PrimitiveType.Sphere,new Vector3(0,1.8f,0),new Vector3(.19f,.19f,.19f),new Color(1,.75f,.46f));
        }
        public void React(string id){reaction=id;until=Time.unscaledTime+4;}
        void Update(){if(!leftArm)return;float t=Time.unscaledTime;bool active=t<until;float pulse=reducedMotion?0:Mathf.Sin(t*5);
            leftArm.localRotation=Quaternion.Euler(0,0,active&&reaction=="NAME"?-135-pulse*20:active&&(reaction=="ALARM"||reaction=="BABY")?-105:active&&reaction=="DOOR"?-65-pulse*15:active&&(reaction=="CROWD"||reaction=="CLAP")?-75:active&&reaction=="PHONE"?-45:10);
            rightArm.localRotation=Quaternion.Euler(0,0,active&&(reaction=="ALARM"||reaction=="BABY")?105:active&&(reaction=="HORN"||reaction=="PHONE")?105:active&&(reaction=="BEEP"||reaction=="WATER"||reaction=="CUSTOM"||reaction=="SPEECH")?65+pulse*10:active&&(reaction=="CROWD"||reaction=="CLAP")?75:-10);
            transform.localRotation=facing*Quaternion.Euler(0,reducedMotion?0:Mathf.Sin(t*.8f)*8,0);
            float blink=reducedMotion?1:Mathf.Repeat(t,4.7f)<.15f?.2f:1;
            leftEye.localScale=new Vector3(.12f,.12f*blink,.08f);rightEye.localScale=leftEye.localScale;
            if(chestLight){Color glow=!active?Color.white:reaction=="ALARM"||reaction=="BABY"?new Color(1,.3f,.3f):reaction=="CROWD"?new Color(1,.9f,.3f):reaction=="PHONE"?new Color(.3f,.7f,1):reaction=="SPEECH"?new Color(.6f,.8f,1):new Color(.34f,.88f,.80f);chestLight.GetComponent<Renderer>().material.color=glow;}
        }
        void OnDestroy(){foreach(var r in GetComponentsInChildren<Renderer>())if(r.sharedMaterial)Destroy(r.sharedMaterial);}
    }
}
