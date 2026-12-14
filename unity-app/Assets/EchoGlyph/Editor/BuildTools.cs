using System;
using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEditor.XR.ARCore;
using UnityEngine.XR.Management;

namespace EchoGlyph.Editor {
    public static class BuildTools {
        static string Root=>Path.GetFullPath(Path.Combine(Application.dataPath,"../.."));
        [MenuItem("EchoGlyph/Prepare project")]
        public static void Prepare(){
            Directory.CreateDirectory("Assets/Scenes");Directory.CreateDirectory("Assets/Resources");Directory.CreateDirectory("Assets/XR");
            PlayerSettings.companyName="EchoGlyph Group 4";PlayerSettings.productName="EchoGlyph XR";PlayerSettings.bundleVersion="0.1.0";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android,"com.echoglyph.xr");
            PlayerSettings.defaultInterfaceOrientation=UIOrientation.Portrait;PlayerSettings.defaultScreenWidth=1280;PlayerSettings.defaultScreenHeight=900;
            PlayerSettings.fullScreenMode=FullScreenMode.Windowed;PlayerSettings.resizableWindow=true;PlayerSettings.runInBackground=true;
            PlayerSettings.SplashScreen.show=false;
            PlayerSettings.Android.minSdkVersion=AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.targetSdkVersion=AndroidSdkVersions.AndroidApiLevel35;
            PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;PlayerSettings.Android.bundleVersionCode=1;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android,ScriptingImplementation.IL2CPP);
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Android,ManagedStrippingLevel.Minimal);
            var settings=new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
            var input=settings.FindProperty("activeInputHandler");if(input!=null)input.intValue=0;settings.ApplyModifiedPropertiesWithoutUndo();
            if(!AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/GuardianBase.mat"))AssetDatabase.CreateAsset(new Material(Shader.Find("Unlit/Color")),"Assets/Resources/GuardianBase.mat");
            var xr=AssetDatabase.LoadAssetAtPath<XRGeneralSettingsPerBuildTarget>("Assets/XR/XRGeneralSettings.asset");
            if(!xr){xr=ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();AssetDatabase.CreateAsset(xr,"Assets/XR/XRGeneralSettings.asset");}
            EditorBuildSettings.AddConfigObject(XRGeneralSettings.k_SettingsKey,xr,true);
            if(!xr.HasSettingsForBuildTarget(BuildTargetGroup.Android))xr.CreateDefaultSettingsForBuildTarget(BuildTargetGroup.Android);
            if(!xr.HasManagerSettingsForBuildTarget(BuildTargetGroup.Android))xr.CreateDefaultManagerSettingsForBuildTarget(BuildTargetGroup.Android);
            var general=xr.SettingsForBuildTarget(BuildTargetGroup.Android);general.InitManagerOnStart=false;
            if(!XRPackageMetadataStore.AssignLoader(general.Manager,"UnityEngine.XR.ARCore.ARCoreLoader",BuildTargetGroup.Android))throw new Exception("Cannot configure ARCore loader");
            EditorUtility.SetDirty(xr);EditorUtility.SetDirty(general);EditorUtility.SetDirty(general.Manager);
            var arcore=AssetDatabase.LoadAssetAtPath<ARCoreSettings>("Assets/XR/ARCoreSettings.asset");
            if(!arcore){arcore=ScriptableObject.CreateInstance<ARCoreSettings>();AssetDatabase.CreateAsset(arcore,"Assets/XR/ARCoreSettings.asset");}
            arcore.requirement=ARCoreSettings.Requirement.Optional;arcore.depth=ARCoreSettings.Requirement.Optional;ARCoreSettings.currentSettings=arcore;EditorUtility.SetDirty(arcore);
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var backdrop=new GameObject("Background camera",typeof(Camera)).GetComponent<Camera>();backdrop.clearFlags=CameraClearFlags.SolidColor;backdrop.backgroundColor=new Color(.047f,.078f,.129f);backdrop.cullingMask=0;backdrop.depth=-1;
            new GameObject("EchoGlyph Application",typeof(EchoGlyphApp));
            EditorSceneManager.SaveScene(scene,"Assets/Scenes/Main.unity");
            EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene("Assets/Scenes/Main.unity",true)};
            AssetDatabase.SaveAssets();
        }
        [MenuItem("EchoGlyph/Build Windows preview")]
        public static void Windows(){Prepare();Build(BuildTarget.StandaloneWindows64,Path.Combine(Root,"Builds/Windows/EchoGlyph XR.exe"));}
        [MenuItem("EchoGlyph/Build Android APK")]
        public static void Android(){Prepare();EditorUserBuildSettings.buildAppBundle=false;Build(BuildTarget.Android,Path.Combine(Root,"Builds/Android/EchoGlyph-XR.apk"));}
        static void Build(BuildTarget target,string output){Directory.CreateDirectory(Path.GetDirectoryName(output));var r=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{"Assets/Scenes/Main.unity"},locationPathName=output,target=target,options=BuildOptions.None});if(r.summary.result!=BuildResult.Succeeded)throw new Exception("Build failed: "+r.summary.result);Debug.Log("ECHOGLYPH BUILD PASS: "+output);}
    }
}
