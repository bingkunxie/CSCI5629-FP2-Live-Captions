using System;
using NUnit.Framework;
using UnityEngine;
using UnityEditor.SceneManagement;

public class SpeakRoomPlacementTests
{
    static Type Seat=>Type.GetType("SpeakSeat, Assembly-CSharp",true);

    [TestCase(.45f,.50f,.50f,true)]
    [TestCase(.889f,.40f,.40f,true)]
    [TestCase(.89f,.50f,.50f,false)]
    [TestCase(1.2f,.80f,.80f,false)]
    [TestCase(.45f,.10f,.50f,false)]
    [TestCase(.0f,.50f,.50f,false)]
    public void OnlyLowWideTopsCanSeatExaminer(float h,float w,float d,bool expected)
    {
        Assert.AreEqual(expected,Seat.GetMethod("Eligible").Invoke(null,new object[]{h,0f,w,d}));
    }

    [Test] public void RotatedSofaUsesItsFootprintAndFrontEdge()
    {
        var axis=Quaternion.Euler(0,43,0)*Vector3.right;
        var front=Vector3.Cross(axis,Vector3.up);
        var center=new Vector3(2,.96f,3);
        var sofa=Activator.CreateInstance(Seat,center,axis,2f,.7f);
        var point=center+axis*.7f+front*.50f;
        float gap=(float)Seat.GetMethod("Distance").Invoke(sofa,new object[]{point-Vector3.up*.46f});
        Assert.That(gap,Is.EqualTo(.15f).Within(.001f));
        var perch=(Vector3)Seat.GetMethod("Perch").Invoke(sofa,new object[]{point,center+front*2});
        Assert.That(Vector3.Dot(perch-center,axis),Is.EqualTo(.7f).Within(.001f));
        Assert.That(Vector3.Dot(perch-center,front),Is.EqualTo(.185f).Within(.001f));
        Assert.That(perch.y,Is.EqualTo(center.y).Within(.001f));
    }

    [Test] public void HighlightTracesRotatedSeatTopAboveTheSurface()
    {
        var axis=Quaternion.Euler(0,30,0)*Vector3.right;
        var center=new Vector3(1,.45f,2);
        var seat=Activator.CreateInstance(Seat,center,axis,.8f,.6f);
        var line=new GameObject("Seat outline").AddComponent<LineRenderer>();
        try
        {
            line.positionCount=4;
            Seat.GetMethod("Outline").Invoke(seat,new object[]{line});
            for(int i=0;i<4;i++)
            {
                var offset=line.GetPosition(i)-center;
                Assert.That(offset.y,Is.EqualTo(.012f).Within(.001f));
                Assert.That(Mathf.Abs(Vector3.Dot(offset,axis)),Is.EqualTo(.4f).Within(.001f));
                Assert.That(Mathf.Abs(Vector3.Dot(offset,Vector3.Cross(axis,Vector3.up))),Is.EqualTo(.3f).Within(.001f));
            }
        }
        finally{UnityEngine.Object.DestroyImmediate(line.gameObject);}
    }

    [Test] public void ExaminerStandsSitsAndReturnsToDeskWithoutMovingLearner()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/SpeakRoom.unity");
        var app=UnityEngine.Object.FindAnyObjectByType(Type.GetType("SpeakApp, Assembly-CSharp",true));
        var type=Type.GetType("SpeakHumans, Assembly-CSharp",true);
        var cast=new GameObject("Test participants").AddComponent(type);
        try
        {
            foreach(string side in new[]{"Left","Right"})
                type.GetProperty(side+"HandModel").SetValue(cast,app.GetType().GetField(side.ToLower()+"HandModel").GetValue(app));
            type.GetMethod("Build").Invoke(cast,new[]{app.GetType().GetField("head").GetValue(app),null,null,null});
            var body=cast.transform.Find("Examiner");
            var learner=cast.transform.Find("Learner");
            var before=learner.position;
            var floor=new Vector3(1,.18f,3);
            var face=Quaternion.Euler(0,70,0);
            void Place(float h)=>type.GetMethod("PlaceExaminer").Invoke(cast,new object[]{floor,face,h});
            Place(0);
            Assert.AreEqual(floor+Vector3.up*.425f,body.position);
            Assert.Less(Quaternion.Angle(face,body.rotation),.01f);
            Assert.IsFalse(learner.gameObject.activeSelf);
            // This seat happens to put the torso exactly at its standing height.
            var knee=body.Find("Room legs/Knee");
            var standing=knee.localPosition;
            Place(.852f);
            Assert.Less(knee.localPosition.z,standing.z-.3f,"The legs must bend even when the torso stays put");
            Place(0);
            Assert.AreEqual(standing,knee.localPosition);
            Place(.48f);
            Assert.That(body.position.y+.427f,Is.EqualTo(.66f).Within(.001f));
            Assert.IsTrue(body.Find("Room legs").gameObject.activeSelf);
            Assert.AreEqual(before,learner.position);
            type.GetMethod("ReturnToDesk").Invoke(cast,null);
            Assert.AreEqual(new Vector3(0,0,2.006f),body.position);
            Assert.IsTrue(learner.gameObject.activeSelf);
            Assert.IsFalse(body.Find("Room legs").gameObject.activeSelf);
        }
        finally{UnityEngine.Object.DestroyImmediate(cast.gameObject);}
    }
}
