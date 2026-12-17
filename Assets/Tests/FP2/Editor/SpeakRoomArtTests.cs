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
        // The baseline includes seated legs, both sleeves and the two baked
        // OpenXR hands. Never count the learner or inactive cast members.
        long baseline=new long[]{240124,257248,279400,259792}[actor];
        long headBaseline=new long[]{149756,158384,187484,156032}[actor];
        var arms=cast.transform.Find("Examiner arms");
        long desk=Count(examiner)+Count(arms);
        Assert.That(desk,Is.InRange(baseline*3/4,baseline*9/10));
        Assert.That(Count(portrait),Is.InRange(headBaseline*4/5,headBaseline));
        Assert.That(face.vertexCount,Is.InRange(32000,40000));
        var fixedMeshes=portrait.GetComponentsInChildren<MeshFilter>().Select(f=>f.sharedMesh).ToArray();
        Assert.LessOrEqual(fixedMeshes.Length,18);
        var pose=type.GetMethod("PreviewPose");
        void Sample(string name,float time,float mouth)=>pose.Invoke(cast,new object[]{name,time,mouth});
        Sample("listen",1.5f,0);
        AssertDesktopClear(arms);
        var neutral=face.vertices;
        Sample("explain",.8f,.78f);
        var speaking=face.vertices;
        Assert.IsTrue(speaking.All(p=>float.IsFinite(p.sqrMagnitude)));
        Assert.IsTrue(speaking.Zip(neutral,(a,b)=>a.y-b.y).Min()<-.003f);
        var detail=type.GetMethod("PreviewDetail");
        void Zoom(bool value)=>detail.Invoke(cast,new object[]{value});
        Zoom(true);
        Assert.That(Count(examiner)+Count(arms),Is.InRange(3*baseline,950000L));
        Assert.That(Count(portrait),Is.InRange(3*headBaseline,670000L));
        Assert.AreEqual(fixedMeshes.Length,portrait.GetComponentsInChildren<MeshFilter>().Length);
        var closeFace=portrait.Find("Eye line/Face").GetComponent<MeshFilter>().sharedMesh;
        Assert.That(closeFace.vertexCount,Is.GreaterThan(95000));
        Assert.IsTrue(closeFace.vertices.All(p=>float.IsFinite(p.sqrMagnitude)));
        var speakingClose=closeFace.vertices;
        Sample("listen",1.5f,0);
        Assert.That(closeFace.vertices.Zip(speakingClose,(a,b)=>a.y-b.y).Max(),Is.GreaterThan(.003f));
        Zoom(false);
        Assert.AreEqual(desk,Count(examiner)+Count(arms));
        Assert.AreSame(face,portrait.Find("Eye line/Face").GetComponent<MeshFilter>().sharedMesh);
        Zoom(true);
        Assert.AreSame(closeFace,portrait.Find("Eye line/Face").GetComponent<MeshFilter>().sharedMesh);
        type.GetMethod("DisplayCast").Invoke(cast,new object[]{false});
        Assert.IsTrue(!closeFace);
        Assert.AreEqual(false,type.GetProperty("CloseView").GetValue(cast));
        type.GetMethod("DisplayCast").Invoke(cast,new object[]{true});
        Sample("welcome",.8f,.15f);
        Sample("think",1.25f,0);
        AssertChinClear(arms,portrait.Find("Eye line"));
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

    static void AssertDesktopClear(Transform arms)
    {
        foreach(var mesh in arms.GetComponentsInChildren<MeshFilter>())
        {
            if(mesh.name=="Hand preview")continue;
            var world=mesh.transform.localToWorldMatrix;
            foreach(var p in mesh.sharedMesh.vertices)
            {
                var w=world.MultiplyPoint3x4(p);
                if(w.z>=.42f && w.z<=1.54f && Mathf.Abs(w.x)<.68f)
                    Assert.GreaterOrEqual(w.y,.75f,mesh.name);
            }
        }
        foreach(var p in HandPoints(arms))
            if(p.z>=.42f && p.z<=1.54f && Mathf.Abs(p.x)<.68f)
                Assert.GreaterOrEqual(p.y,.75f,"Fingertip under the worktop");
    }

    static System.Collections.Generic.IEnumerable<Vector3> HandPoints(Transform arms)
    {
        var skins=arms.GetComponentsInChildren<SkinnedMeshRenderer>(true);
        Assert.AreEqual(2,skins.Length);
        var mesh=new Mesh();
        try
        {
            foreach(var skin in skins)
            {
                skin.BakeMesh(mesh);
                foreach(var point in mesh.vertices)yield return skin.transform.TransformPoint(point);
            }
        }
        finally{UnityEngine.Object.DestroyImmediate(mesh);}
    }

    static void AssertChinClear(Transform arms,Transform face)
    {
        // In the central chin strip the face is between -8 mm and +7 mm.
        foreach(var point in HandPoints(arms))
        {
            var p=face.InverseTransformPoint(point);
            if(Mathf.Abs(p.x)<.014f && p.y>=-.105f && p.y<=-.084f)
                Assert.Less(p.z,.001f,"Fingertip inside chin");
        }
    }

    [UnityEngine.TestTools.UnityTest]
    public System.Collections.IEnumerator DistanceStreamingSurvivesCancellationAndPreservesTheFaceUnderLoad()
    {
        var type=Type.GetType("SpeakHumans, Assembly-CSharp",true);
        var cast=new GameObject("Streaming test").AddComponent(type);
        type.GetProperty("LeftHandModel").SetValue(cast,Field("leftHandModel"));
        type.GetProperty("RightHandModel").SetValue(cast,Field("rightHandModel"));
        var viewer=(Transform)Field("head");
        type.GetMethod("Build").Invoke(cast,new object[]{viewer,null,null,null});
        const BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic;
        var tick=type.GetMethod("UpdateDetail",flags);
        var observe=type.GetMethod("ObserveDetailFrame",flags);
        var display=type.GetMethod("DisplayCast");
        var face=cast.transform.Find("Examiner/Upper body/Head pivot/Eye line/Face").GetComponent<MeshFilter>();
        var deskFace=face.sharedMesh;
        void Move(float distance)
        {
            viewer.position=face.transform.parent.position-Vector3.forward*distance;
            tick.Invoke(cast,null);
        }
        void Frames(int n,float dt)
        {
            for(int i=0;i<n;i++)observe.Invoke(cast,new object[]{dt});
        }
        Move(1.60f);
        Assert.AreSame(deskFace,face.sharedMesh);
        display.Invoke(cast,new object[]{false});
        display.Invoke(cast,new object[]{true});
        var watch=System.Diagnostics.Stopwatch.StartNew();
        do
        {
            yield return null;
            Move(1.26f);
        }while(face.sharedMesh==deskFace && watch.Elapsed.TotalSeconds<12);
        var fullFace=face.sharedMesh;
        Assert.AreNotSame(deskFace,fullFace);
        long full=Count(cast.transform);
        Move(1.45f);
        Frames(1,.4f);Frames(1,.035f);Frames(72,1f/72);
        Assert.AreEqual(full,Count(cast.transform));
        Frames(19,1f/36);
        long coat=Count(cast.transform);
        Assert.Less(coat,full);
        Assert.AreEqual(fullFace,face.sharedMesh);
        Frames(19,1f/36);
        Assert.Less(Count(cast.transform),coat);
        Assert.AreEqual(fullFace,face.sharedMesh);
        Move(1.61f);
        Assert.AreSame(deskFace,face.sharedMesh);
        Move(1.22f);
        Assert.AreEqual(full,Count(cast.transform));
        Assert.AreSame(fullFace,face.sharedMesh);
        display.Invoke(cast,new object[]{false});
        Assert.IsTrue(!fullFace);
    }

    [Test] public void SwitchingUsesThePreparedCastAndOnlyOneExaminerIsActive()
    {
        var type=app.GetType();
        const BindingFlags flags=BindingFlags.NonPublic|BindingFlags.Instance;
        type.GetMethod("WarmCast",flags).Invoke(app,null);
        var pool=(Array)type.GetField("preparedCast",flags).GetValue(app);
        Assert.AreEqual(4,pool.Length);
        var initial=pool.Clone() as Array;
        foreach(int index in new[]{0,1,2,3,0})
        {
            type.GetMethod("ShowExaminer",flags).Invoke(app,new object[]{index});
            Assert.AreSame(initial.GetValue(index),type.GetField("humans",flags).GetValue(app));
            Assert.AreEqual(1,pool.Cast<Component>().Count(c=>c.gameObject.activeSelf));
        }
    }
}
