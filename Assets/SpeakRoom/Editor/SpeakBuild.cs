using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using TMPro;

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
