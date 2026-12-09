using System;
using System.IO;
using System.Reflection;
using FP2.Captions;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Actual runtime views rendered in Editor with synthetic meeting data; never a device-test claim.
public static class MeetingWorkflowPreview
{
    private const BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
    public static void Render()
    {
        try
        {
            string output=Environment.GetEnvironmentVariable("FP2_PREVIEW_DIR");
            if(string.IsNullOrEmpty(output))throw new InvalidOperationException("Set FP2_PREVIEW_DIR to an explicit artifact directory.");
            Directory.CreateDirectory(output);
            EditorSceneManager.OpenScene("Assets/Scenes/FP2LiveCaptions.unity");
            var host=UnityEngine.Object.FindAnyObjectByType<QuestLiveCaptions>();var type=host.GetType();
            object Get(string n)=>type.GetField(n,Flags).GetValue(host);
            void Set(string n,object v)=>type.GetField(n,Flags).SetValue(host,v);
            void Call(string n,params object[] args)=>type.GetMethod(n,Flags).Invoke(host,args);
            Call("InitializeTools");Call("InitializeMeeting");Call("InitializeWorkflow");
            var panel=(RectTransform)Get("panel");
            var camera=new GameObject("Workflow preview camera").AddComponent<Camera>();camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.012f,.025f,.035f);camera.cullingMask=1<<30;camera.orthographic=true;
            var target=new RenderTexture(1440,1080,24);camera.targetTexture=target;
            var canvas=new GameObject("Workflow preview canvas",typeof(RectTransform)).AddComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=1;
            panel.SetParent(canvas.transform,false);panel.localRotation=Quaternion.identity;panel.localScale=Vector3.one;panel.anchorMin=panel.anchorMax=new Vector2(.5f,.5f);panel.pivot=new Vector2(.5f,1);panel.anchoredPosition=new Vector2(0,300);
            foreach(var child in canvas.GetComponentsInChildren<Transform>(true))child.gameObject.layer=30;
            var flow=(MeetingContext)Get("workflow");flow.title="跨语言项目讨论 / Project discussion";
            void Capture(string name)
            {
                var hierarchy=new System.Text.StringBuilder();
                foreach(var tr in canvas.GetComponentsInChildren<Transform>(true))
                    if(tr.name=="Meeting home" || tr.name=="Meeting workflow")hierarchy.Append(tr.name+" active="+tr.gameObject.activeInHierarchy+" position="+tr.position+" layer="+tr.gameObject.layer+"\n");
                File.WriteAllText(Path.Combine(output,name+"-hierarchy.txt"),hierarchy.ToString());
                Canvas.ForceUpdateCanvases();foreach(var text in canvas.GetComponentsInChildren<TMP_Text>())text.ForceMeshUpdate();Canvas.ForceUpdateCanvases();camera.Render();
                var old=RenderTexture.active;RenderTexture.active=target;var image=new Texture2D(target.width,target.height,TextureFormat.RGB24,false);
                image.ReadPixels(new Rect(0,0,target.width,target.height),0,0);image.Apply();File.WriteAllBytes(Path.Combine(output,name+".png"),image.EncodeToPNG());
                RenderTexture.active=old;UnityEngine.Object.DestroyImmediate(image);
            }
            Call("ShowDirection");Call("DrawWorkflowView");Capture("01-prepare-zh");
            Set("direction",TranslationDirection.EnglishToMandarin);Call("ShowDirection");Call("DrawWorkflowView");Capture("02-prepare-en");
            Set("direction",TranslationDirection.MandarinToEnglish);Call("ShowDirection");flow.phase="live";Call("ReturnToCaptions");
            ((TMP_Text)Get("captionText")).text="我们周五完成评估。\n\nWe will finish the review on Friday.";
            ((TMP_Text)Get("statusText")).text="译文已确认 · 已保存";Call("UpdateWorkflowBadge");Call("UpdateHint");Capture("03-live-captions");
            var book=(ConversationNotebook)Get("notebook");book.Add(new ConversationEntry{Id="preview-a",MeetingId=flow.id,Speaker="A",Source="周五完成评估",Translation="Complete evaluation Friday",Reviewed=true});
            book.Add(new ConversationEntry{Id="preview-b",MeetingId=flow.id,Speaker="B",Source="I will organize the feedback.",Translation="我会整理反馈。",Reviewed=true});
            flow.phase="review";Call("DrawWorkflowView");Capture("04-review-zh");
            Debug.Log("[FP2 Workflow] Four Editor previews rendered with synthetic data.");EditorApplication.Exit(0);
        }
        catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
    }
}
