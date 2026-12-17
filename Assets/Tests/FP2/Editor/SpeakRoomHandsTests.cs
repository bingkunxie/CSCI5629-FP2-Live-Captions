using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;

// The existing editor test assembly references neither Assembly-CSharp nor XR Hands.
// Use their loaded types to test the actual model bindings and XR provider samples.
public class SpeakRoomHandsTests
{
    const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
    static Type XR(string name)=>Type.GetType("UnityEngine.XR.Hands."+name+", Unity.XR.Hands",true);
    static object Field(object obj,string name)=>obj.GetType().GetField(name).GetValue(obj);

    [TearDown]
    public void Close()=>EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);

    [Test]
    public void SceneBindsOneSkinnedModelPerHandAndKeepsWristsOnTarget()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/SpeakRoom.unity");
        var app=UnityEngine.Object.FindAnyObjectByType(Type.GetType("SpeakApp, Assembly-CSharp",true));
        var type=Type.GetType("SpeakHumans, Assembly-CSharp",true);
        var actors=new GameObject("Hand test").AddComponent(type);
        type.GetProperty("LeftHandModel").SetValue(actors,Field(app,"leftHandModel"));
        type.GetProperty("RightHandModel").SetValue(actors,Field(app,"rightHandModel"));
        type.GetMethod("Build").Invoke(actors,new[]{Field(app,"head"),null,null,null});
        var models=actors.GetComponentsInChildren<SkinnedMeshRenderer>();
        Assert.AreEqual(4,models.Length);
        Assert.AreEqual(2,models.Select(m=>m.sharedMesh).Distinct().Count());
        var ray=new object[]{default(Ray),true};
        Assert.IsFalse((bool)type.GetMethod("HandRay").Invoke(actors,ray));
        Assert.IsFalse((bool)ray[1]);

        foreach(var arm in (Array)type.GetField("learner",Private).GetValue(actors))
        {
            int side=(int)Field(arm,"side");
            var wrist=(Transform)Field(arm,"hand");
            var forearm=(Transform)Field(arm,"lower");
            var shoulder=new Vector3(side*.17f,.984f,-.072f);
            foreach(var goal in new[]{wrist.position,shoulder+new Vector3(side*.21f,.19f,.69f)})
            {
                wrist.position=goal;
                type.GetMethod("SolveArm",BindingFlags.Static|BindingFlags.NonPublic)
                    .Invoke(null,new object[]{arm,shoulder,Quaternion.identity});
                Assert.Less(Vector3.Distance(goal,forearm.TransformPoint(Vector3.up)),.0001f);
                Assert.Less(Vector3.Distance(goal,wrist.position),.0001f);
            }
            CheckFingerTracking(arm,wrist,side);
        }
    }

    // Capture a closed pose into an XRHand, then play it onto an open hand with
    // one missing proximal joint. Only the occluded chain should stay open.
    static void CheckFingerTracking(object arm,Transform wrist,int side)
    {
        var joints=wrist.GetComponentsInChildren<Transform>().Where(t=>t.name.StartsWith("XRHand_"))
            .ToDictionary(t=>t.name.Substring("XRHand_".Length));
        Assert.AreEqual(26,joints.Count);
        Assert.Less(Vector3.Distance(joints["Wrist"].position,wrist.position),.0001f);
        Assert.That(Vector3.Distance(wrist.position,joints["MiddleTip"].position),Is.InRange(.14f,.21f));
        Assert.Less(side*wrist.InverseTransformPoint(joints["ThumbTip"].position).x,0);
        void Flex(float amount)=>arm.GetType().GetMethod("Flex").Invoke(arm,new object[]{amount,-1f});
        var provider=XR("ProviderImplementation.XRHandProviderUtility");
        var create=provider.GetMethod("CreateHand");
        var handedness=Enum.Parse(XR("Handedness"),side<0?"Left":"Right");
        var hand=create.Invoke(null,new[]{handedness,Enum.Parse(create.GetParameters()[1].ParameterType,"Temp")});
        try
        {
            var array=XR("Processing.XRHandProcessingUtility").GetMethod("GetRawJointArray").Invoke(null,new[]{hand});
            var createJoint=provider.GetMethods().Single(m=>m.Name=="CreateJoint" && m.GetParameters().Length==7);
            var valid=Enum.Parse(XR("XRHandJointTrackingState"),"Pose");
            Flex(.86f);
            var bentIndex=joints["IndexTip"].position;
            foreach(var pair in joints)
            {
                if(pair.Key=="RingProximal") continue;
                var id=Enum.Parse(XR("XRHandJointID"),pair.Key);
                var pose=new Pose(pair.Value.position,pair.Value.rotation);
                var joint=createJoint.Invoke(null,new[]{handedness,valid,id,pose,0f,Vector3.zero,Vector3.zero});
                array.GetType().GetProperty("Item").SetValue(array,joint,new object[]{(int)id-1});
            }
            Flex(0);
            var openRing=joints["RingTip"].position;
            Assert.Greater(Vector3.Distance(joints["IndexTip"].position,bentIndex),.04f);
            var fingers=Field(arm,"fingers");
            fingers.GetType().GetMethod("Follow").Invoke(fingers,new[]{hand,new Pose(wrist.position,wrist.rotation),1f});
            Assert.Less(Vector3.Distance(joints["IndexTip"].position,bentIndex),.0003f);
            Assert.Less(Vector3.Distance(joints["RingTip"].position,openRing),.0003f);
        }
        finally { provider.GetMethod("DisposeHand").Invoke(null,new[]{hand}); }
    }
}
