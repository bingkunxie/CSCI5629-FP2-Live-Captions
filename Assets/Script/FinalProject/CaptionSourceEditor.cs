using FP2.Captions;
using System;
using System.IO;
using UnityEngine;

// Explicit, temporary correction draft for the optional USB laptop editor.
public sealed partial class QuestLiveCaptions
{
    [Serializable] private sealed class SourceEdit { public string id, source; public string kind="source"; public int maxLength=8000; }
    private string sourceEditId="";
    private float nextSourceEditPoll;
    private string SourceDraftPath=>Path.Combine(ConfigurationDirectory,"caption-source-draft.json");
    private string SourceImportPath=>Path.Combine(ConfigurationDirectory,"caption-source-edit.json");
    private bool correctionChoicesOpen;
    private void OpenSourceCorrection()
    {
        if(session==null || !session.CanRevise)return;
        correctionChoicesOpen=true;toolsOpen=historyOpen=false;DrawCorrectionChoices();
    }
    private void DrawCorrectionChoices()
    {
        if(!correctionChoicesOpen)return;
        meetingUI.DrawWorkflow(W("Correct original","修改原文"),W("Original retained · Y returns without changes","原文已保留 · 按 Y 原样返回"),
            W("Say the sentence again, or edit it.\nAfter translation, confirm again before saving.","可以重新说一句，也可以编辑文字。\n重新翻译后，仍需核对并确认保存。"),
            new[]{W("Say it again","重新说一句"),W("System input","系统输入"),W("Type on computer","电脑输入"),W("VR keyboard","头显键盘"),session.State==CaptionState.Reviewing?W("Back to review","返回核对"):W("Retry translation","重试翻译")},
            new Action[]{()=>{CloseCorrectionChoices();statusText.text=W("Hold the right trigger to replace this draft. Nothing saved yet.","按住右扳机重新说一句；当前草稿尚未保存。");},()=>OpenCorrectionInput("system"),()=>OpenCorrectionInput("computer"),()=>OpenCorrectionInput("keys"),()=>{
                CloseCorrectionChoices();
                if(session!=null && session.State==CaptionState.Error && session.CanRevise)
                    RunWithPairTurn(()=>{_ = session.RetryTranslationAsync();});
            }},PageNavigation,"home","correction-choice");
    }
    private void CloseCorrectionChoices()
    {correctionChoicesOpen=false;meetingUI.HideWorkflow();RefreshView();}
    private void OpenCorrectionInput(string mode)
    {
        if(session==null || !session.CanRevise)return;
        correctionChoicesOpen=false;
        OpenCorrectionEditor();meetingUI.ConfigureCorrectionInput(mode);
    }
    private void OpenCorrectionEditor()
    {
        sourceEditId=Guid.NewGuid().ToString("N");
        try { File.WriteAllText(SourceDraftPath,JsonUtility.ToJson(new SourceEdit{id=sourceEditId,source=session.DraftTranscript})); }
        catch(Exception) { notebookMessage="USB editor unavailable; use headset keyboard"; }
        meetingUI.OpenCorrection(session.DraftTranscript,text=>{
            correctionChoicesOpen=false;meetingUI.HideWorkflow();
            if(session.UpdateDraftSource(text))RunWithPairTurn(()=>{_ = session.RetryTranslationAsync();});
        });
    }
    private void PollSourceCorrection()
    {
        if(Time.realtimeSinceStartup<nextSourceEditPoll)return;
        nextSourceEditPoll=Time.realtimeSinceStartup+.5f;
        bool editing=meetingUI!=null && meetingUI.CorrectionOpen;
        if(!editing && sourceEditId.Length>0)
        {
            sourceEditId="";
            try { if(File.Exists(SourceDraftPath))File.Delete(SourceDraftPath);if(File.Exists(SourceImportPath))File.Delete(SourceImportPath); }catch(Exception) { }
        }
        if(!editing || !File.Exists(SourceImportPath))return;
        try
        {
            var input=JsonUtility.FromJson<SourceEdit>(File.ReadAllText(SourceImportPath));File.Delete(SourceImportPath);
            if(input!=null && input.id==sourceEditId && !string.IsNullOrWhiteSpace(input.source) && input.source.Length<=8000)
                meetingUI.SetCorrectionText(input.source);
        }
        catch(Exception) { notebookMessage="Could not read correction; original draft retained"; }
    }
}
