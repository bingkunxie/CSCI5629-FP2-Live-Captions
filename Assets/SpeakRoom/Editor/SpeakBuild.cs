using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using TMPro;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.Hands.OpenXR;
using System.Linq;

// The Meta XR editor bridge injects its workstation address and token at
// callback order 1, even when disabled. Keep them out of SpeakRoom players.
// The SDK's postprocess callback restores its original editor settings.
internal sealed class SpeakRoomBuildPrivacy : IPreprocessBuildWithReport
{
    public int callbackOrder=>100;

    public void OnPreprocessBuild(BuildReport report)
    {
        if(report.summary.platform!=BuildTarget.Android ||
           PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android)!="edu.umn.csci5629.speakroom")return;
        var settings=AssetDatabase.LoadMainAssetAtPath("Assets/Resources/DevAgentSettings.asset");
        if(!settings)return;
        using var data=new SerializedObject(settings);
        var enabled=data.FindProperty("enabled");
        var token=data.FindProperty("accessToken");
        var address=data.FindProperty("serverAddress");
        if(enabled==null || token==null || address==null)
            throw new BuildFailedException("Review the Meta XR DevAgent settings before packaging SpeakRoom.");
        if(enabled.boolValue)
            throw new BuildFailedException("Disable Meta XR DevAgent before packaging SpeakRoom.");
        token.stringValue=string.Empty;
        address.stringValue="127.0.0.1";
        data.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.SaveAssetIfDirty(settings);
        Debug.Log("[SpeakRoom] Excluded editor bridge connection settings.");
    }
}

public static class SpeakBuild
{
    const string PathName="Assets/Scenes/SpeakRoom.unity";
    static Material Keep(string name,string shader,Color color)
    {
        string file="Assets/SpeakRoom/"+name+".mat";
        var mat=AssetDatabase.LoadAssetAtPath<Material>(file);
        if(!mat){mat=new Material(Shader.Find(shader));mat.color=color;AssetDatabase.CreateAsset(mat,file);}
        return mat;
    }

    static void ConfigureHands(SpeakApp app)
    {
        app.oakShader=AssetDatabase.LoadAssetAtPath<Shader>("Assets/SpeakRoom/Oak.shader");
        if(!app.oakShader || ShaderUtil.ShaderHasError(app.oakShader))throw new InvalidOperationException("Invalid desk shader");
        const string models="Packages/com.meta.xr.sdk.core/Meshes/HandTracking/";
        app.leftHandModel=AssetDatabase.LoadAssetAtPath<GameObject>(models+"OpenXRLeftHand.fbx");
        app.rightHandModel=AssetDatabase.LoadAssetAtPath<GameObject>(models+"OpenXRRightHand.fbx");
        if(!app.leftHandModel || !app.rightHandModel)throw new InvalidOperationException("Missing hand skeletons.");
        EditorUtility.SetDirty(app);
        var settings=OpenXRSettings.GetSettingsForBuildTargetGroup(BuildTargetGroup.Android);
        var hands=settings.GetFeature<HandTracking>();
        var aim=settings.GetFeature<MetaHandTrackingAim>();
        var optical=settings.GetFeatures().Single(f=>f && f.GetType().Name=="HandTrackingDataSourceFeature");
        hands.enabled=aim.enabled=optical.enabled=true;
        var data=new SerializedObject(optical);
        foreach(var side in new[]{"m_LeftHandPreference","m_RightHandPreference"})
        {
            var preference=data.FindProperty(side);
            preference.enumValueIndex=Array.IndexOf(preference.enumNames,"TrackedHand");
            if(preference.enumValueIndex<0)throw new InvalidOperationException("Missing optical data source.");
        }
        data.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(settings);EditorUtility.SetDirty(hands);EditorUtility.SetDirty(aim);EditorUtility.SetDirty(optical);
        var config=OVRProjectConfig.CachedProjectConfig;
        config.handTrackingSupport=OVRProjectConfig.HandTrackingSupport.ControllersAndHands;
        config.handTrackingFrequency=OVRProjectConfig.HandTrackingFrequency.HIGH;
        EditorUtility.SetDirty(config);
        AssetDatabase.SaveAssets();
    }

    public static void Upgrade()
    {
        try
        {
            var scene=EditorSceneManager.OpenScene(PathName);
            ConfigureHands(UnityEngine.Object.FindAnyObjectByType<SpeakApp>());
            if(!EditorSceneManager.SaveScene(scene))throw new IOException("Could not save hand references");
            EditorApplication.Exit(0);
        }
        catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
    }

    [MenuItem("Tools/SpeakRoom/Create new interview scene")]
    public static void Scene()
    {
        if(File.Exists(PathName)){EditorSceneManager.OpenScene(PathName);return;}
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Packages/com.meta.xr.sdk.core/Prefabs/OVRCameraRig.prefab");
        if(!prefab)throw new InvalidOperationException("Missing Meta camera rig");
        var rig=(GameObject)PrefabUtility.InstantiatePrefab(prefab);
        PrefabUtility.UnpackPrefabInstance(rig,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);
        rig.transform.position=new Vector3(0,1.22f,0);
        var app=new GameObject("SpeakRoom VR").AddComponent<SpeakApp>();
        app.tracking=rig.transform.Find("TrackingSpace");
        app.head=app.tracking.Find("CenterEyeAnchor");
        app.font=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Fonts/NotoSansSC/NotoSansCJKsc-SDF.asset");
        app.litMaterial=Keep("Studio","Universal Render Pipeline/Lit",Color.white);
        app.pointerMaterial=Keep("Pointer","Universal Render Pipeline/Unlit",new Color(1,.45f,.08f));
        foreach(var cam in rig.GetComponentsInChildren<Camera>(true))
        {
            cam.nearClipPlane=.035f;cam.farClipPlane=60;
            cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=Color.gray;
        }
        ConfigureHands(app);
        if(!app.font||!app.head)throw new InvalidOperationException("Missing references");
        if(!EditorSceneManager.SaveScene(scene,PathName))throw new IOException("Unable to save scene");
        AssetDatabase.SaveAssets();
    }
    public static void Build()
    {
        var android=NamedBuildTarget.Android;
        string id=PlayerSettings.GetApplicationIdentifier(android),name=PlayerSettings.productName;
        var http=PlayerSettings.insecureHttpOption;
        int code=1;
        try
        {
            Scene();
            Directory.CreateDirectory("build/SpeakRoom");
            PlayerSettings.SetApplicationIdentifier(android,"edu.umn.csci5629.speakroom");
            PlayerSettings.productName="SpeakRoom VR";
            PlayerSettings.insecureHttpOption=InsecureHttpOption.DevelopmentOnly;
            FP2Setup.UsbDevelopmentBuild=true;
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{PathName},locationPathName="build/SpeakRoom/SpeakRoom.apk",target=BuildTarget.Android,options=BuildOptions.Development});
            if(report.summary.result==BuildResult.Succeeded)code=0;
        }
        catch(Exception e){Debug.LogException(e);}
        finally
        {
            FP2Setup.UsbDevelopmentBuild=false;
            PlayerSettings.SetApplicationIdentifier(android,id);PlayerSettings.productName=name;
            PlayerSettings.insecureHttpOption=http;AssetDatabase.SaveAssets();
        }
        EditorApplication.Exit(code);
    }
    public static void Preview()
    {
        try
        {
            Scene();
            var app=UnityEngine.Object.FindAnyObjectByType<SpeakApp>();
            app.PreviewStudio();
            EditorApplication.Exit(0);
        }
        catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
    }
}
