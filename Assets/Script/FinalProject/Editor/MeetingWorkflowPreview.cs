using System;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.Collections.Generic;
using FP2.Captions;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Actual runtime views rendered in Editor with synthetic meeting data; never a device-test claim.
public static class MeetingWorkflowPreview
{
    private sealed class PreviewGateway:ICaptionGateway
    {
        public bool HoldSpeech, HoldTranslation;
        private readonly TaskCompletionSource<string> pending=new TaskCompletionSource<string>();
        public bool Fail;
        public string Source="我们周五完成评估。",Translation="We will finish the review on Friday.";
        public Task<string> TranscribeAsync(byte[] audio,CancellationToken token)=>HoldSpeech?pending.Task:Task.FromResult(Source);
        public Task<string> TranslateAsync(string source,CancellationToken token)=>HoldTranslation?pending.Task:Fail?Task.FromException<string>(new CaptionServiceException(CaptionFailure.Network)):Task.FromResult(Translation);
    }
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
                Call("UpdateWorkflowBadge"); // Preview has no Update loop; refresh the language-dependent badge explicitly.
                // Frame the screen-space capture after comfort changes the real VR transform.
                panel.localScale=Vector3.one;panel.localRotation=Quaternion.identity;panel.anchoredPosition=new Vector2(0,300);
                if(name=="23-agenda-progress-zh"){panel.localScale=Vector3.one*.75f;panel.anchoredPosition=new Vector2(-200,200);}
                if(name=="24-reactions-zh" || name.StartsWith("question-")){panel.localScale=Vector3.one*.8f;panel.anchoredPosition=new Vector2(0,180);}
                var hierarchy=new System.Text.StringBuilder();
                foreach(var tr in canvas.GetComponentsInChildren<Transform>(true))
                    if(tr.name=="Meeting home" || tr.name=="Meeting workflow")hierarchy.Append(tr.name+" active="+tr.gameObject.activeInHierarchy+" position="+tr.position+" layer="+tr.gameObject.layer+"\n");
                File.WriteAllText(Path.Combine(output,name+"-hierarchy.txt"),hierarchy.ToString());
                Canvas.ForceUpdateCanvases();
                for(int pass=0;pass<2;pass++){foreach(var text in canvas.GetComponentsInChildren<TMP_Text>())text.ForceMeshUpdate(true,true);Canvas.ForceUpdateCanvases();camera.Render();}
                var fit=new System.Text.StringBuilder();
                foreach(var label in canvas.GetComponentsInChildren<TMP_Text>())
                    if(label.isTextOverflowing)fit.AppendLine(label.name+" | "+label.overflowMode+" | pages="+label.textInfo.pageCount);
                File.WriteAllText(Path.Combine(output,name+"-text-fit.txt"),fit.ToString());
                var old=RenderTexture.active;RenderTexture.active=target;var image=new Texture2D(target.width,target.height,TextureFormat.RGB24,false);
                image.ReadPixels(new Rect(0,0,target.width,target.height),0,0);image.Apply();File.WriteAllBytes(Path.Combine(output,name+".png"),image.EncodeToPNG());
                RenderTexture.active=old;UnityEngine.Object.DestroyImmediate(image);
            }
            if(Environment.GetEnvironmentVariable("FP2_REACTION_PREVIEW")=="1")
            {
                Set("session",new CaptionSession(new PreviewGateway()));Call("ShowDirection");Call("RequestWorkflow","start",null);Call("ReturnToCaptions");
                var overlay=(MeetingOverlay)Get("meetingUI");overlay.TogglePalette();Capture("question-palette");
                overlay.ShowReaction("A","question",false);Capture("question-sent");
                Debug.Log("[FP2 Question] Palette and local reaction preview rendered.");EditorApplication.Exit(0);return;
            }
            Call("InitializeExperience");Call("ShowDirection");Capture("12-guide-welcome-zh");
            Call("ToggleVoice");Capture("13-guide-record-zh");Call("GuideBeginRecording");Capture("14-guide-hold-zh");
            Call("GuideStopRecording");Capture("15-guide-review-zh");Call("ToggleVoice");Capture("16-guide-complete-zh");Call("ToggleVoice");
            Call("OpenComfort");Capture("17-comfort-zh");Call("ShowWorkflowHome");
            Call("OpenCompanionHelp");Capture("18-companion-help-zh");Call("ShowWorkflowHome");
            Call("OpenMeetingTitle");Capture("19-title-editor-zh");((MeetingOverlay)Get("meetingUI")).CloseEditor();
            Call("OpenWorkflowAgenda");Capture("20-agenda-editor-zh");((MeetingOverlay)Get("meetingUI")).CloseEditor();
            var gateway=new PreviewGateway();var session=new CaptionSession(gateway);Set("session",session);
            Call("ShowDirection");Call("DrawWorkflowView");Capture("01-prepare-zh");
            Set("direction",TranslationDirection.EnglishToMandarin);Call("ShowDirection");Call("DrawWorkflowView");Capture("02-prepare-en");
            Set("direction",TranslationDirection.MandarinToEnglish);Call("ShowDirection");Call("DrawWorkflowView");
            Call("OpenWorkflowHistory",true);Capture("60-empty-history-zh");Call("ShowWorkflowHome");
            Call("OpenReadiness");Capture("45-readiness-zh");
            Call("CreateReadinessSession",gateway);Set("readinessArmed",true);Call("DrawReadiness");Capture("46-readiness-speak-zh");Set("readinessArmed",false);
            var trial=(CaptionSession)Get("readinessSession");trial.BeginCapture();trial.SubmitAsync(new byte[]{1},true).GetAwaiter().GetResult();Call("DrawReadiness");Capture("47-readiness-review-zh");
            var english=new PreviewGateway{Source="We will finish the review on Friday.",Translation="我们周五完成评估。"};
            Set("direction",TranslationDirection.EnglishToMandarin);Call("CreateReadinessSession",english);
            trial=(CaptionSession)Get("readinessSession");trial.BeginCapture();trial.SubmitAsync(new byte[]{1},true).GetAwaiter().GetResult();
            Set("direction",TranslationDirection.EnglishToMandarin);Call("ShowDirection");Call("DrawReadiness");Capture("56-readiness-review-en");
            Set("direction",TranslationDirection.MandarinToEnglish);Call("ShowDirection");Call("CreateReadinessSession",gateway);trial=(CaptionSession)Get("readinessSession");trial.BeginCapture();trial.SubmitAsync(new byte[]{1},true).GetAwaiter().GetResult();
            var trialPrefs=Get("experience");trialPrefs.GetType().GetField("textSize").SetValue(trialPrefs,2);Call("ApplyComfort");Call("DrawReadiness");Capture("57-readiness-large-zh");trialPrefs.GetType().GetField("textSize").SetValue(trialPrefs,0);Call("ApplyComfort");
            Call("ConfirmReadiness");Capture("48-readiness-passed-zh");
            Set("direction",TranslationDirection.EnglishToMandarin);Call("ShowDirection");Call("DrawReadiness");Capture("49-readiness-passed-en");
            Set("direction",TranslationDirection.MandarinToEnglish);Call("ShowDirection");Call("CreateReadinessSession",gateway);gateway.Fail=true;
            trial=(CaptionSession)Get("readinessSession");trial.BeginCapture();trial.SubmitAsync(new byte[]{1},true).GetAwaiter().GetResult();Call("DrawReadiness");Capture("50-readiness-error-zh");gateway.Fail=false;Call("CloseReadiness");
            Call("OpenWorkflowSettings");Capture("03-settings-zh");
            Set("settingsPage",0);Call("DrawMeetingPreferences");Capture("36-meeting-options-zh");
            Set("settingsPage",1);Call("DrawMeetingPreferences");Capture("04-speech-settings-zh");
            Set("settingsPage",2);Call("DrawMeetingPreferences");Capture("05-display-settings-zh");
            Set("settingsPage",3);Call("DrawMeetingPreferences");Capture("21-help-settings-zh");
            Call("ShowWorkflowHome");Call("RequestWorkflow","start",null);
            Call("ReturnToCaptions");Capture("61-ready-zh");
            void Pending(bool recognizing)
            {
                using var demo=new CaptionSession(new PreviewGateway{HoldSpeech=recognizing,HoldTranslation=!recognizing});
                Set("session",demo);demo.BeginCapture();Call("RefreshView");
                if(recognizing)Capture("62-listening-zh");
                _=demo.SubmitAsync(new byte[]{1},true);Call("RefreshView");
                Capture(recognizing?"63-recognizing-zh":"64-translating-zh");
                if(!recognizing){Call("ToggleHeight");Capture("65-early-correction-zh");Call("CloseCorrectionChoices");}
                demo.Cancel();Set("session",session);Call("RefreshView");
            }
            Pending(true);Pending(false);
            Call("OpenWorkflowSettings");Set("settingsPage",0);Call("DrawMeetingPreferences");Capture("66-live-options-zh");
            Set("notebookEnabled",false);Call("ShowWorkflowHome");Capture("67-recording-off-zh");
            Call("OpenWorkflowHistory",false);Capture("68-off-empty-zh");Call("ShowWorkflowHome");Call("ReturnToCaptions");
            session.BeginCapture();session.SubmitAsync(new byte[]{1},true).GetAwaiter().GetResult();Call("RefreshView");Capture("69-off-review-zh");session.Cancel();
            Set("notebookEnabled",true);Call("RefreshView");
            Call("ShowWorkflowHome");Capture("22-live-home-zh");
            ((MeetingOverlay)Get("meetingUI")).ShowAgendaPanel();Capture("23-agenda-progress-zh");Call("ReturnToCaptions");
            ((MeetingOverlay)Get("meetingUI")).TogglePalette();Capture("24-reactions-zh");Call("ReturnToCaptions");
            session.BeginCapture();session.SubmitAsync(new byte[]{1},true).GetAwaiter().GetResult();Call("RefreshView");Capture("06-review-draft-zh");
            session.AcceptDraft();Call("RefreshView");Capture("07-live-captions-zh");
            var book=(ConversationNotebook)Get("notebook");book.Add(new ConversationEntry{Id="preview-b",MeetingId=flow.id,Speaker="B",UtcTime="2026-12-10T15:00:00Z",Source="I will organize the feedback.",Translation="我会整理反馈。",Reviewed=true});
            Call("OpenWorkflowHistory",false);Capture("08-records-zh");
            Call("ShowWorkflowHome");Capture("70-live-count-zh");Set("pairRequired",true);Set("endMeetingArmed",true);Call("DrawWorkflowView");Capture("71-pair-end-zh");Set("pairRequired",false);
            Call("ShowWorkflowHome");Set("endMeetingArmed",true);Call("DrawWorkflowView");Capture("25-end-confirm-zh");Call("RequestWorkflow","end",null);Capture("09-meeting-complete-zh");
            Call("ExportCurrentMeeting");Capture("10-export-status-zh");
            var transferType=type.GetNestedType("ReportTransfer",BindingFlags.NonPublic);
            var transfer=JsonUtility.FromJson(File.ReadAllText((string)type.GetProperty("ReportRequestPath",Flags).GetValue(host)),transferType);
            string receiptPath=(string)type.GetProperty("ReportReceiptPath",Flags).GetValue(host);
            transferType.GetField("state").SetValue(transfer,"saved");Call("WritePrivateJson",receiptPath,JsonUtility.ToJson(transfer));Set("reportStatusMeeting","");Call("DrawWorkflowView");Capture("37-report-saved-zh");
            transferType.GetField("state").SetValue(transfer,"error");Call("WritePrivateJson",receiptPath,JsonUtility.ToJson(transfer));Set("reportStatusMeeting","");Call("DrawWorkflowView");Capture("38-report-retry-zh");

            Call("RequestWorkflow","new",null);Call("OpenWorkflowHistory",true);Capture("72-history-zh");Call("ExportVisibleRecords");Capture("73-history-export-zh");Set("workflowNotice","");
            Call("RequestWorkflow","start",null);gateway.Fail=true;
            session.BeginCapture();session.SubmitAsync(new byte[]{1},true).GetAwaiter().GetResult();Call("RefreshView");Capture("11-retry-zh");
            session.Cancel();Call("OpenWorkflowHistory",false);Capture("26-empty-records-zh");
            Call("ShowWorkflowHome");Call("ReturnToCaptions");session.BeginCapture();gateway.Fail=false;session.SubmitAsync(new byte[]{1},true).GetAwaiter().GetResult();Call("OpenSourceCorrection");Capture("27-source-editor-zh");
            Call("OpenCorrectionInput","system");Capture("51-correction-system-zh");((MeetingOverlay)Get("meetingUI")).CloseEditor();
            Call("OpenCorrectionInput","computer");Capture("52-correction-computer-zh");Set("direction",TranslationDirection.EnglishToMandarin);Call("ShowDirection");Capture("58-correction-computer-en");Set("direction",TranslationDirection.MandarinToEnglish);Call("ShowDirection");((MeetingOverlay)Get("meetingUI")).CloseEditor();
            Call("OpenCorrectionInput","keys");Capture("53-correction-keys-zh");((MeetingOverlay)Get("meetingUI")).CloseEditor();
            Set("direction",TranslationDirection.EnglishToMandarin);Call("ShowDirection");Call("DrawCorrectionChoices");Capture("54-correction-en");
            Set("direction",TranslationDirection.MandarinToEnglish);Call("ShowDirection");trialPrefs.GetType().GetField("textSize").SetValue(trialPrefs,2);Call("ApplyComfort");Call("DrawCorrectionChoices");Capture("59-correction-large-zh");trialPrefs.GetType().GetField("textSize").SetValue(trialPrefs,0);Call("ApplyComfort");Call("CloseCorrectionChoices");session.Cancel();
            Call("OpenComfort");var prefs=Get("experience");prefs.GetType().GetField("textSize").SetValue(prefs,2);Call("ApplyComfort");Call("DrawComfort");Capture("28-comfort-large-zh");prefs.GetType().GetField("textSize").SetValue(prefs,0);Call("ApplyComfort");
            Set("direction",TranslationDirection.EnglishToMandarin);Call("ShowDirection");Call("DrawComfort");Capture("29-comfort-en");
            Call("OpenGuide");Capture("30-guide-en");Call("ToggleVoice");Call("GuideBeginRecording");Call("GuideStopRecording");Capture("74-guide-review-en");Call("ToggleVoice");Capture("75-guide-live-end-en");Call("CloseGuide");Call("OpenWorkflowSettings");Capture("31-settings-en");
            Set("direction",TranslationDirection.MandarinToEnglish);Call("ShowDirection");Call("UpdateWorkflowBadge");Call("ReturnToCaptions");gateway.Fail=false;
            gateway.Source=string.Join(" ",System.Linq.Enumerable.Repeat("本次讨论确定先完成可用性评估，再整理会议记录。我们会保留原文，核对译文，并清楚标出需要继续讨论的事项。",8));
            gateway.Translation=string.Join(" ",System.Linq.Enumerable.Repeat("We will finish the usability review before organizing the meeting records. Keep the original text and check the translation before saving.",8));
            session.BeginCapture();session.SubmitAsync(new byte[]{1},true).GetAwaiter().GetResult();Call("RefreshView");Capture("39-long-review-zh");
            session.AcceptDraft();Call("RefreshView");prefs.GetType().GetField("textSize").SetValue(prefs,2);Call("ApplyComfort");Call("OpenWorkflowHistory",false);Capture("40-large-records-zh");Call("NextPage");Capture("55-records-next-page-zh");Call("ToggleHeight");
            prefs.GetType().GetField("textSize").SetValue(prefs,0);Call("ApplyComfort");Set("direction",TranslationDirection.EnglishToMandarin);Call("ShowDirection");Call("ReturnToCaptions");
            gateway.Source="We will review the feedback on Friday and share the confirmed meeting notes.";gateway.Translation="我们会在周五讨论反馈，并分享已核对的会议记录。";
            session.BeginCapture();session.SubmitAsync(new byte[]{1},true).GetAwaiter().GetResult();Call("RefreshView");Capture("41-review-en");
            session.AcceptDraft();Call("RefreshView");Capture("42-live-en");Call("OpenWorkflowHistory",false);Capture("43-records-en");
            prefs.GetType().GetField("textSize").SetValue(prefs,2);Call("ApplyComfort");Call("OpenWorkflowHistory",false);Capture("44-large-records-en");
            Debug.Log("[FP2 Workflow] All application pages rendered with synthetic data.");EditorApplication.Exit(0);
        }
        catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
    }
}
