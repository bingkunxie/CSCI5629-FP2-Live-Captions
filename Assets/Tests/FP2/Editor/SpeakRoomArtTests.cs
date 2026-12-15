using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;

public sealed class SpeakRoomArtTests
{
    Component app;
    [SetUp] public void Open()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/SpeakRoom.unity");
        app=(Component)UnityEngine.Object.FindAnyObjectByType(Type.GetType("SpeakApp, Assembly-CSharp",true));
    }
    [TearDown] public void Close()=>EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
    object Field(string name)=>app.GetType().GetField(name).GetValue(app);

    static long Count(Transform root)
    {
        long triangles=0;
        foreach(var f in root.GetComponentsInChildren<MeshFilter>())
        {
            var m=f.sharedMesh;
            Assert.IsTrue(float.IsFinite(m.bounds.size.sqrMagnitude),m.name);
            for(int part=0;part<m.subMeshCount;part++)triangles+=m.GetIndexCount(part)/3;
        }
        return triangles;
    }

    [Test] public void StudioKeepsFiveStaticBatchesAndTheHandContactSurface()
    {
        var type=Type.GetType("SpeakRoomEnvironment, Assembly-CSharp",true);
        var room=new GameObject("Studio test").AddComponent(type);
        var build=type.GetMethod("Build");
        build.Invoke(room,new[]{Field("oakShader")});
        build.Invoke(room,new[]{Field("oakShader")});
        Assert.AreEqual(5,room.GetComponentsInChildren<MeshRenderer>().Length);
        Assert.AreEqual(1,room.GetComponentsInChildren<Light>().Length);
        Assert.IsNotNull(type.GetProperty("DeskSurface").GetValue(room));
        Assert.That(Count(room.transform),Is.InRange(28000L,50000L));
        var top=room.transform.Find("White oak").GetComponent<MeshFilter>().sharedMesh;
        Assert.That(top.bounds.center.y,Is.EqualTo(.75f).Within(.0001f));
        Assert.IsEmpty(room.GetComponentsInChildren<Collider>());
    }

    [TestCase(0)]
    [TestCase(1)]
    [TestCase(2)]
    [TestCase(3)]
    public void PortraitMovesWithSpeechAndReusesItsMeshes(int actor)
    {
        var type=Type.GetType("SpeakHumans, Assembly-CSharp",true);
        var cast=new GameObject("Portrait test").AddComponent(type);
        type.GetProperty("Actor").SetValue(cast,actor);
        type.GetProperty("LeftHandModel").SetValue(cast,Field("leftHandModel"));
        type.GetProperty("RightHandModel").SetValue(cast,Field("rightHandModel"));
        type.GetMethod("Build").Invoke(cast,new[]{Field("head"),null,null,null});
        var examiner=cast.transform.Find("Examiner");
        var portrait=examiner.Find("Upper body/Head pivot");
        var face=portrait.Find("Eye line/Face").GetComponent<MeshFilter>().sharedMesh;
        Assert.That(Count(examiner),Is.LessThan(135000L));
        Assert.That(face.vertexCount,Is.InRange(12000,18500));
        var fixedMeshes=portrait.GetComponentsInChildren<MeshFilter>().Select(f=>f.sharedMesh).ToArray();
        Assert.LessOrEqual(fixedMeshes.Length,18);
        var pose=type.GetMethod("PreviewPose");
        void Sample(string name,float time,float mouth)=>pose.Invoke(cast,new object[]{name,time,mouth});
        Sample("listen",1.5f,0);
        var neutral=face.vertices;
        Sample("explain",.8f,.78f);
        var speaking=face.vertices;
        Assert.IsTrue(speaking.All(p=>float.IsFinite(p.sqrMagnitude)));
        Assert.IsTrue(speaking.Zip(neutral,(a,b)=>a.y-b.y).Min()<-.003f);
        Sample("welcome",.8f,.15f);
        Sample("think",1.25f,0);
        Sample("smile",.97f,.24f);
        type.GetMethod("PlaceExaminer").Invoke(cast,new object[]{new Vector3(0,0,2),Quaternion.identity,0f});
        Sample("listen",1.6f,0);
        type.GetMethod("PlaceExaminer").Invoke(cast,new object[]{new Vector3(0,0,2),Quaternion.identity,.45f});
        Sample("encourage",1.1f,.53f);
        type.GetMethod("ReturnToDesk").Invoke(cast,null);
        CollectionAssert.AreEqual(fixedMeshes,portrait.GetComponentsInChildren<MeshFilter>().Select(f=>f.sharedMesh).ToArray());
        foreach(var mesh in fixedMeshes)
            Assert.IsTrue(mesh.vertices.All(p=>float.IsFinite(p.sqrMagnitude)),mesh.name);
    }
}
