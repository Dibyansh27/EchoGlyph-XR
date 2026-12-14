using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using Unity.XR.CoreUtils;
using UnityEngine.XR.Management;
using System.Collections.Generic;

namespace EchoGlyph {
    public class ARGuardian:MonoBehaviour {
        public string Status="Checking AR support...";
        GameObject sessionObject,originObject,guardian;
        ARRaycastManager raycasts;
        public bool IsPlaced=>guardian;
        public bool ReducedMotion;
        public void Open(){StartCoroutine(StartAR());}
        System.Collections.IEnumerator StartAR(){
            if(Application.platform!=RuntimePlatform.Android){Status="AR needs a supported Android phone. The desktop Guardian is available on Home.";yield break;}
            var manager=XRGeneralSettings.Instance?.Manager;
            if(manager==null){Status="AR provider is unavailable. Use the standard Guardian.";yield break;}
            if(!manager.isInitializationComplete)yield return manager.InitializeLoader();
            if(manager.activeLoader==null){Status="AR could not initialize on this phone. Use the standard Guardian.";yield break;}
            manager.StartSubsystems();
            yield return ARSession.CheckAvailability();
            if(ARSession.state==ARSessionState.Unsupported){Status="This phone does not support AR. Use the standard Guardian.";yield break;}
            if(ARSession.state==ARSessionState.NeedsInstall){Status="Installing Google Play Services for AR...";yield return ARSession.Install();}
            sessionObject=new GameObject("AR Session",typeof(ARSession));
            originObject=new GameObject("XR Origin");var origin=originObject.AddComponent<XROrigin>();
            var offset=new GameObject("Camera offset");offset.transform.SetParent(originObject.transform,false);
            var camObject=new GameObject("AR Camera");camObject.transform.SetParent(offset.transform,false);camObject.tag="MainCamera";
            var cam=camObject.AddComponent<Camera>();cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=Color.black;cam.nearClipPlane=.05f;cam.farClipPlane=30;cam.depth=0;cam.cullingMask=~(1<<30);
            camObject.AddComponent<ARCameraManager>();camObject.AddComponent<ARCameraBackground>();
            camObject.AddComponent<ARCameraPose>(); origin.Camera=cam;origin.CameraFloorOffsetObject=offset;
            originObject.AddComponent<ARPlaneManager>();raycasts=originObject.AddComponent<ARRaycastManager>();
            Status="Move the phone slowly over a well-lit desk. Tap Place Guardian when ready.";
        }
        public void Place(){
            if(!raycasts){Status="AR is not ready on this device.";return;}
            var hits=new List<ARRaycastHit>();if(!raycasts.Raycast(new Vector2(Screen.width/2f,Screen.height/2f),hits,TrackableType.PlaneWithinPolygon)){Status="No surface found yet. Move slowly and try again.";return;}
            if(!guardian){guardian=new GameObject("Placed Guardian");var rig=guardian.AddComponent<GuardianRig>();rig.Initialize();rig.reducedMotion=ReducedMotion;}
            guardian.transform.position=hits[0].pose.position+Vector3.up*.12f;guardian.transform.localScale=Vector3.one*.12f;
            var cam=originObject.GetComponentInChildren<Camera>();var direction=cam.transform.position-guardian.transform.position;direction.y=0;if(direction.sqrMagnitude>.001f)guardian.GetComponent<GuardianRig>().facing=Quaternion.LookRotation(-direction.normalized,Vector3.up);
            Status="Guardian placed. Live alerts continue through text and vibration.";
        }
        public void React(string id){if(guardian)guardian.GetComponent<GuardianRig>().React(id);}
        void OnDestroy(){if(sessionObject)Destroy(sessionObject);if(originObject)Destroy(originObject);if(guardian)Destroy(guardian);var manager=XRGeneralSettings.Instance?.Manager;if(manager!=null&&manager.isInitializationComplete)manager.StopSubsystems();}
    }
    public class ARCameraPose:MonoBehaviour {
        void Update(){var d=UnityEngine.XR.InputDevices.GetDeviceAtXRNode(UnityEngine.XR.XRNode.CenterEye);
            if(d.TryGetFeatureValue(UnityEngine.XR.CommonUsages.centerEyePosition,out var p))transform.localPosition=p;
            if(d.TryGetFeatureValue(UnityEngine.XR.CommonUsages.centerEyeRotation,out var q))transform.localRotation=q;
        }
    }
}
