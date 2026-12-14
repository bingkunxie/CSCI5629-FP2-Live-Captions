using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using System;
using System.Reflection;
using System.Collections;
using System.Linq;
using UnityEngine.InputSystem;

public class SpeakRoomFlowTests
{
    const BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
    Component app;
    Type type;
    object Get(string name)=>type.GetField(name,Flags).GetValue(app);
    void Set(string name,object value)=>type.GetField(name,Flags).SetValue(app,value);
    void Call(string name,params object[] args)=>type.GetMethod(name,Flags).Invoke(app,args);
    [SetUp] public void Open()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/SpeakRoom.unity");
        type=Type.GetType("SpeakApp, Assembly-CSharp",true);
        app=(Component)UnityEngine.Object.FindAnyObjectByType(type);
        Assert.IsNotNull(app);
        foreach(string field in new[]{"tracking","head","font","litMaterial","pointerMaterial"})
            Assert.IsTrue((UnityEngine.Object)Get(field),field);
        Call("Draw");
    }
    [TearDown] public void Close()=>EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
    void Click(string text)
    {
        foreach(var target in ((IEnumerable)Get("targets")).Cast<object>().ToArray())
        {
            var image=(Component)target.GetType().GetField("image").GetValue(target);
            var label=image.GetComponentsInChildren<MonoBehaviour>().First(x=>x.GetType().Name=="TextMeshProUGUI");
            if((string)label.GetType().GetProperty("text").GetValue(label)!=text)continue;
            ((Action)target.GetType().GetField("hit").GetValue(target))();
            return;
        }
        Assert.Fail("Missing selectable control "+text);
    }
    [Test] public void LanguageDoesNotSwitchPracticeOrResetSelections()
    {
        Assert.IsFalse((bool)Get("zh"));
        Click("English");Click("Mandarin");Click("HSKK");Click("TOCFL");Click("中文");
        Assert.IsTrue((bool)Get("mandarin"));Assert.IsTrue((bool)Get("zh"));
        Click("English");
        Assert.That(Get("exam"),Is.EqualTo(1));
        Assert.IsTrue((bool)Get("mandarin"));
    }
    [Test] public void MockCanRevealThenHideTheBoardWithoutChangingLanguage()
    {
        Click("Practice");Click("Mock exam");
        Assert.That(Get("captions"),Is.EqualTo(2));
        Set("view",Enum.Parse(Get("view").GetType(),"Live"));
        Set("hidden",true);Call("Draw");
        Click("Show board");Assert.IsTrue((UnityEngine.Object)Get("board"));
        Click("中文");Assert.IsTrue((UnityEngine.Object)Get("board"));
        Click("隐藏字幕");Assert.IsNull(Get("board"));
        Assert.IsFalse((bool)Get("mandarin"));
    }
    [Test] public void FinishingWaitsForInFlightTranscription()
    {
        Set("view",Enum.Parse(Get("view").GetType(),"Live"));
        Set("turn",Enum.Parse(Get("turn").GetType(),"Transcribing"));
        Set("pendingWav",new byte[100]);Call("Finish");
        Assert.IsTrue((bool)Get("finishing"));Assert.IsNotNull(Get("pendingWav"));
        Assert.AreEqual("Live",Get("view").ToString());
    }
    [Test] public void RetryDoesNotDuplicateAnswerInCoachingHistory()
    {
        var service=Type.GetType("SpeakInterview, Assembly-CSharp",true);
        var brain=Activator.CreateInstance(service,false,"IELTS","Intermediate","Professional",false,false);
        var remember=service.GetMethod("Remember");
        remember.Invoke(brain,new object[]{"My hometown is by the sea."});
        remember.Invoke(brain,new object[]{"My hometown is by the sea."});
        Assert.AreEqual(1,service.GetField("answers",Flags).GetValue(brain));
    }

    [TestCase("OculusTouchControllerProfile+OculusTouchController")]
    [TestCase("MetaQuestTouchPlusControllerProfile+QuestTouchPlusController")]
    public void TriggerAndPointingHandsAreIndependent(string layoutClass)
    {
        var fixture=new InputTestFixture(); fixture.Setup();
        try
        {
            var layout=Type.GetType("UnityEngine.XR.OpenXR.Features.Interactions."+layoutClass+", Unity.XR.OpenXR",true);
            InputSystem.RegisterLayout(Type.GetType("UnityEngine.XR.OpenXR.Input.HapticControl, Unity.XR.OpenXR",true),"Haptic");
            InputSystem.RegisterLayout(layout.GetProperty("devicePose").PropertyType,"Pose");
            InputSystem.RegisterLayout(layout);
            var right=InputSystem.AddDevice(layout.Name);
            var left=InputSystem.AddDevice(layout.Name);
            InputSystem.SetDeviceUsage(right,"RightHand");InputSystem.SetDeviceUsage(left,"LeftHand");
            Call("CreateUI");
            foreach(string name in new[]{"click","aimRot","aimPos","speak"})
            {
                var action=(InputAction)Get(name);
                Assert.That(action.controls.Count,Is.EqualTo(1),name);
                Assert.That(action.controls[0].device,Is.SameAs(name=="speak"?left:right));
            }
        }
        finally
        {
            foreach(InputAction a in (IEnumerable)Get("actions"))a.Dispose();
            fixture.TearDown();
        }
    }
}
