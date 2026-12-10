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
    private void OpenSourceCorrection()
    {
        sourceEditId=Guid.NewGuid().ToString("N");
        try { File.WriteAllText(SourceDraftPath,JsonUtility.ToJson(new SourceEdit{id=sourceEditId,source=session.DraftTranscript})); }
        catch(Exception) { notebookMessage="USB editor unavailable; use headset keyboard"; }
        meetingUI.OpenCorrection(session.DraftTranscript,text=>{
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
