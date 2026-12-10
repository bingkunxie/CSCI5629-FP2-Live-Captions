using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using FP2.Captions;
using UnityEngine;

public sealed partial class QuestLiveCaptions
{
    private MeetingContext workflow;
    private bool workflowOnline,workflowStorageFailed,endMeetingArmed,workflowReturnAfterEditor;
    private float nextWorkflowRefresh;
    private int settingsPage;
    private bool changePreference;
    private string PageNavigation=>W("A next  ·  X previous  ·  B select  ·  Y back","A 下一项  ·  X 上一项  ·  B 选择  ·  Y 返回");
    private string workflowNotice="",historyMeetingId;
    private string WorkflowPath=>Path.Combine(ConfigurationDirectory,pairRequired?"paired-meeting-workflow.json":"meeting-workflow.json");
    private string W(string english,string chinese)=>PairChinese?chinese:english;
    private bool MeetingBusy=>guideOpen || (meetingUI!=null && meetingUI.EditorVisible) || recording!=null || pendingRecord!=null || pendingPairAction!=null ||
        (session!=null && (session.HasRecoverableDraft || session.State==CaptionState.Listening || session.State==CaptionState.Transcribing || session.State==CaptionState.Translating));
    private string MeetingName=>string.IsNullOrWhiteSpace(workflow?.title)?W("Meeting ","会议 ")+(workflow?.id??"").Substring(0,Math.Min(6,(workflow?.id??"").Length)):workflow.title;
    private List<ConversationEntry> VisibleHistory()=>notebook==null?new List<ConversationEntry>():notebook.Entries.Where(e=>historyMeetingId==null || e.MeetingId==historyMeetingId).ToList();
    private int MeetingTurnCount=>notebook?.Entries.Count(e=>e.MeetingId==workflow?.id)??0;
    private void InitializeWorkflow()
    {
        workflow=MeetingLifecycle.New();
        if(!pairRequired)
        {
            try
            {
                if(File.Exists(WorkflowPath))
                {
                    try {workflow=JsonUtility.FromJson<MeetingContext>(File.ReadAllText(WorkflowPath));MeetingLifecycle.Validate(workflow);}
                    catch(Exception) {workflow=JsonUtility.FromJson<MeetingContext>(File.ReadAllText(WorkflowPath+".bak"));MeetingLifecycle.Validate(workflow);}
                }
                PersistWorkflow(workflow);
            }
            catch(Exception) {workflow=MeetingLifecycle.New();workflowStorageFailed=true;workflowNotice=W("Meeting state unavailable; saved notes are retained.","会议状态读取失败，原有记录已保留。");}
        }
        recordMeetingId=workflow.id;
        meetingUI.EnableWorkflow();meetingUI.WorkflowRequested+=ShowWorkflowHome;meetingUI.SurfaceChanged+=ApplyMeetingSurface;
        meetingUI.EditorClosed+=()=>{if(workflowReturnAfterEditor || workflow.phase!="live"){workflowReturnAfterEditor=false;if(toolsOpen)DrawMeetingPreferences();else ShowWorkflowHome();}};
        DrawWorkflowView();
    }
    private void ApplyMeetingSurface()
    {
        bool visible=meetingUI!=null && !meetingUI.WorkflowVisible && !meetingUI.EditorVisible;
        foreach(var label in new[]{captionText,statusText,hintText,languageLabel,modeText})if(label!=null)label.gameObject.SetActive(visible);
    }
    private void WritePrivateJson(string path,string text)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        using(var stream=new FileStream(path+".tmp",FileMode.Create,FileAccess.Write))
        {var bytes=Encoding.UTF8.GetBytes(text);stream.Write(bytes,0,bytes.Length);stream.Flush(true);}
        if(File.Exists(path))File.Replace(path+".tmp",path,path+".bak");else File.Move(path+".tmp",path);
    }
    private void PersistWorkflow(MeetingContext value)
    {
        MeetingLifecycle.Validate(value);
        WritePrivateJson(Path.Combine(ConfigurationDirectory,"MeetingSessions",value.id+".json"),JsonUtility.ToJson(value));
        if(meetingAgenda!=null)WritePrivateJson(Path.Combine(ConfigurationDirectory,"MeetingSessions",value.id+".agenda.json"),JsonUtility.ToJson(meetingAgenda));
        WritePrivateJson(WorkflowPath,JsonUtility.ToJson(value));
    }
    private void AcceptWorkflow(MeetingContext next,bool fromRelay)
    {
        MeetingLifecycle.Validate(next);
        if(fromRelay && workflowOnline && next.id==workflow.id && next.revision<workflow.revision)return;
        bool changed=workflow==null || next.id!=workflow.id || next.phase!=workflow.phase;
        try {PersistWorkflow(next);workflowStorageFailed=false;}
        catch(Exception)
        {
            workflowStorageFailed=true;workflowNotice=W("Meeting metadata could not be saved; existing notes retained.","会议信息保存失败，原有笔记已保留。");
            if(!fromRelay)return;
        }
        workflow=next;recordMeetingId=next.id;if(fromRelay)workflowOnline=true;
        if(changed)
        {
            endMeetingArmed=false;toolsOpen=historyOpen=false;
            latestCaption="";latestRemoteRecord=null;
            if(session!=null && !MeetingBusy)session.Cancel();
            meetingUI?.HideMeetingAuxiliary();
            if(next.phase!="live")DrawWorkflowView();else RefreshView();
        }
        else if(meetingUI.WorkflowVisible)DrawWorkflowView();
        UpdateWorkflowBadge();
    }
    private void RequestWorkflow(string action,string newTitle=null)
    {
        if(workflow==null)return;
        if(!pairRequired && workflowStorageFailed){DrawWorkflowView();return;}
        if(MeetingBusy)
        {workflowNotice=W("Finish/discard the draft and wait for synchronization first.","请先确认或放弃草稿，并等待同步完成。");DrawWorkflowView();return;}
        if(action=="start" && session==null)
        {
            ConfigureGateway();
            if(session==null){workflowNotice=W("Speech setup needed. Connect USB and use the device setup tool.","语音服务尚未配置。请连接 USB，用电脑配置工具完成设置。");DrawWorkflowView();return;}
        }
        if(pairRequired)
        {
            if(!pairOnline || !workflowOnline || ((action=="start" || action=="end")&&!pairReady))
            {workflowNotice=W("Connect both headsets to the updated meeting relay.","请将两台头显连接到新版会议中继。");DrawWorkflowView();return;}
            pair.Send(new PairPacket{type="availability",busy=false});
            pair.Send(new PairPacket{type="workflow_change",action=action,title=newTitle,revision=workflow.revision});
            workflowNotice=W("Updating the shared meeting…","正在更新双方会议状态…");DrawWorkflowView();return;
        }
        try
        {
            var next=MeetingLifecycle.Change(workflow,action,newTitle);
            if(action=="new")
            {
                PersistWorkflow(workflow); // Retain the completed agenda before clearing preparation.
                var empty=MeetingAgenda.Empty();empty.meetingId=next.id;agendaStore?.Save(empty);meetingAgenda=empty;meetingUI.SetAgenda(empty);
            }
            workflowNotice="";AcceptWorkflow(next,false);
        }
        catch(Exception) {workflowNotice=W("Could not change the meeting. Existing data retained.","无法更新会议，原有数据已保留。");DrawWorkflowView();}
    }
    private bool HasStrandedRecord=>pendingRecord!=null && workflowOnline &&
        (workflow.phase!="live" || (!string.IsNullOrEmpty(pendingRecord.meetingId) && pendingRecord.meetingId!=workflow.id));
    private void ArchiveStrandedRecord()
    {
        if(!HasStrandedRecord)return;
        try
        {
            // Explicit user action: preserve the exact outgoing packet before removing it from retry.
            string archive=Path.Combine(ConfigurationDirectory,"UnsentMeetingRecords",Guid.NewGuid().ToString("N")+".json");
            WritePrivateJson(archive,JsonUtility.ToJson(pendingRecord));
            if(File.Exists(PendingRecordPath))File.Delete(PendingRecordPath);
            pendingRecord=null;
            workflowNotice=W("Unsent content archived on this headset; it was not sent to the partner.","未同步内容已在本机归档，尚未发送给对方。");
        }
        catch(Exception){workflowNotice=W("Archive failed; pending content retained.","归档失败，待同步内容仍保留。");}
        DrawWorkflowView();
    }
    private void OpenMeetingTitle()
    {
        sourceEditId=Guid.NewGuid().ToString("N");
        try {File.WriteAllText(SourceDraftPath,JsonUtility.ToJson(new SourceEdit{id=sourceEditId,source=workflow.title,kind="title",maxLength=80}));}catch(Exception) { }
        meetingUI.OpenTextEditor(workflow.title,W("Meeting title / USB editor","会议名称／可用 USB 电脑编辑器"),text=>RequestWorkflow("rename",text),80,"Save");
        workflowReturnAfterEditor=true;
    }
    private void OpenWorkflowAgenda()
    {
        if(workflow.phase=="preparing") {meetingUI.OpenEditor();workflowReturnAfterEditor=true;}
        else meetingUI.ShowAgendaPanel();
    }
    private void OpenWorkflowSettings()
    {workflowNotice="";meetingUI.HideWorkflow();toolsOpen=true;historyOpen=false;clearArmed=false;toolsIndex=0;settingsPage=0;DrawTools();}
    private void OpenWorkflowHistory(bool all)
    {historyMeetingId=all?null:workflow.id;meetingUI.HideWorkflow();toolsOpen=false;historyOpen=true;historyIndex=Math.Max(0,VisibleHistory().Count-1);DrawHistory();}
    private void ReturnToCaptions()
    {endMeetingArmed=false;toolsOpen=historyOpen=false;meetingUI.HideMeetingAuxiliary();RefreshView();}
    private void ShowWorkflowHome()
    {
        if(workflow==null)return;
        if(guideOpen){CloseGuide();return;}
        experiencePage="";
        if(MeetingBusy && !HasStrandedRecord){statusText.text=L("Confirm or discard the current turn before opening tools.");return;}
        toolsOpen=historyOpen=false;endMeetingArmed=false;DrawWorkflowView();
    }
    private bool HandleWorkflowInput(string command)
    {
        if(workflow==null)return false;
        if(meetingUI.EditorVisible)
        {
            if(command=="close"){meetingUI.CloseEditor();return true;}
            return command=="next" || command=="previous";
        }
        if(meetingUI.WorkflowVisible)
        {
            if(command=="close") {if(guideOpen){CloseGuide();return true;}if(experiencePage.Length>0){experiencePage="";OpenWorkflowSettings();return true;}if(toolsOpen || historyOpen || endMeetingArmed)ShowWorkflowHome();else if(workflow.phase=="live")ReturnToCaptions();return true;}
            return meetingUI.NavigateWorkflow(command);
        }
        return false;
    }
    private void UpdateWorkflowBadge()
    {
        if(workflow==null || meetingUI==null)return;
        meetingUI.SetWorkflowStage(workflow.phase);
        string phase=workflow.phase=="preparing"?W("Prepare","会前准备"):workflow.phase=="live"?W("In meeting","会议进行中"):W("Review","会后回顾");
        meetingUI.SetMeetingBadge(phase+" · "+MeetingName);
    }
    private void WorkflowTick()
    {
        if(workflow==null || Time.realtimeSinceStartup<nextWorkflowRefresh)return;
        nextWorkflowRefresh=Time.realtimeSinceStartup+.5f;
        if(pairRequired && pairOnline)pair?.Send(new PairPacket{type="availability",busy=MeetingBusy});
        UpdateWorkflowBadge();if(meetingUI.WorkflowVisible)DrawWorkflowView();
    }
    private void DrawWorkflowView()
    {
        if(workflow==null || meetingUI==null)return;
        if(guideOpen){DrawGuide();return;}
        if(experiencePage=="comfort"){DrawComfort();return;}
        if(experiencePage=="companion"){DrawCompanionHelp();return;}
        if(toolsOpen){DrawMeetingPreferences();return;}
        if(historyOpen){DrawMeetingHistory();return;}
        UpdateWorkflowBadge();
        string phase=workflow.phase;
        string journey=phase=="preparing"?W("[1 Prepare]    2 Converse    3 Review","【1 会前准备】    2 会中交流    3 会后回顾"):
            phase=="live"?W("1 Prepare    [2 Converse]    3 Review","1 会前准备    【2 会中交流】    3 会后回顾"):W("1 Prepare    2 Converse    [3 Review]","1 会前准备    2 会中交流    【3 会后回顾】");
        int done=meetingAgenda?.items.Count(x=>x.done)??0,total=meetingAgenda?.items.Length??0;
        string connection=pairRequired?(pairOnline&&pairReady?W("Two participants connected","双方已连接"):W("Waiting for partner / relay","等待对方或会议中继")):W("Single headset","单头显模式");
        string details=connection+"  ·  "+(PairChinese?"普通话 → 英语":"English → Mandarin")+"\n";
        var labels=new List<string>();var actions=new List<Action>();
        void Add(string en,string zh,Action action){labels.Add(W(en,zh));actions.Add(action);}
        if(HasStrandedRecord)
        {
            details+=W("An unsent turn belongs to a meeting that is no longer active.\nArchive it locally to continue; it will not reach the partner.","一条待同步内容所属会议已不在进行中。\n可先归档到本机再继续；它不会发送给对方。")+"\n";
            Add("Archive unsent turn locally","将未同步内容归档到本机",ArchiveStrandedRecord);
            Add("View saved records","查看已保存记录",()=>OpenWorkflowHistory(true));
        }
        else if(endMeetingArmed)
        {
            details+=W("End this meeting for both participants?","结束本场会议并让双方进入回顾？")+"\n"+
                W("Confirmed notes stay saved. Unfinished work must be resolved first.","已确认记录会保留。请先处理未完成内容。")+"\n";
            Add("Keep meeting open","继续会议",()=>{endMeetingArmed=false;DrawWorkflowView();});Add("End and review","结束并回顾",()=>RequestWorkflow("end"));
        }
        else if(phase=="preparing")
        {
            details+=(session==null?W("Speech access: not configured","语音服务：尚未配置"):W("Speech configured · connection checked on use","语音已配置 · 使用时检查连接"))+"\n"+
                (notebookEnabled&&notebook!=null?W("Meeting records: ON","会议记录：开启"):W("Meeting records: OFF / unavailable","会议记录：关闭或不可用"))+"  ·  "+W("Agenda points: ","会议要点：")+total+"\n";
            Add("Start meeting","开始会议",()=>RequestWorkflow("start"));
            Add("Meeting settings","会议设置",OpenWorkflowSettings);Add("Previous records","历史记录",()=>OpenWorkflowHistory(true));
        }
        else if(phase=="live")
        {
            details+=W("Saved turns: ","本场已保存：")+MeetingTurnCount+W("  ·  Agenda: ","  ·  纲要进度：")+done+"/"+total+"\n"+
                W("One speaker at a time. Check each translation before saving.","每次一人发言，核对译文后保存。")+"\n";
            Add("Return to captions","返回字幕",ReturnToCaptions);Add("This meeting's records","本场会议记录",()=>OpenWorkflowHistory(false));
            Add("Meeting settings","会议设置",OpenWorkflowSettings);Add("Agenda progress","会议纲要",OpenWorkflowAgenda);
            Add("Finish meeting…","结束会议…",()=>{endMeetingArmed=true;DrawWorkflowView();});
        }
        else
        {
            int a=notebook?.Entries.Count(e=>e.MeetingId==workflow.id && e.Speaker=="A")??0;
            int b=notebook?.Entries.Count(e=>e.MeetingId==workflow.id && e.Speaker=="B")??0;
            details+=W("Saved turns: ","本场已保存：")+MeetingTurnCount+"  (A: "+a+" / B: "+b+")\n"+
                W("Agenda completed: ","纲要已完成：")+done+"/"+total+"\n";
            Add("Review and export","查看与导出记录",()=>OpenWorkflowHistory(false));
            Add("Prepare next meeting","准备下一场会议",()=>RequestWorkflow("new"));Add("Agenda overview","查看会议纲要",OpenWorkflowAgenda);
            Add("All saved records","全部历史记录",()=>OpenWorkflowHistory(true));
        }
        string notice=workflowNotice;
        if(notice.Length==0 && phase=="review")notice=W("Saved records remain available when you start another meeting.","开始下一场后，已保存记录仍可查看。");
        if(notice.Length==0 && pairRequired&&!workflowOnline)notice=W("Connect both headsets to the updated relay to continue.","请将双方头显连接到新版中继后继续。");
        if(notice.Length==0 && phase=="preparing")notice=session==null?W("Speech setup needed. Connect USB and use the device setup tool.","语音服务尚未配置。请连接 USB，用电脑配置工具完成设置。"):W("Name and agenda are optional. Start when you are ready.","名称和纲要均为可选，准备好后开始会议。");
        meetingUI.DrawWorkflow(endMeetingArmed?W("Finish this meeting?","结束本场会议？"):phase=="preparing"?W("Prepare your meeting","准备一场会议"):phase=="live"?W("Meeting workspace","会议工作台"):W("Meeting complete","会议已结束"),
            journey,details,labels.ToArray(),actions.ToArray(),PageNavigation,"home",null,notice);
    }
    private void DrawMeetingPreferences()
    {
        var labels=new List<string>();var actions=new List<Action>();
        void Add(string label,Action action){labels.Add(label);actions.Add(action);}
        string On(bool value)=>value?W("On","开启"):W("Off","关闭");
        if(settingsPage==0)
        {
            if(workflow.phase=="preparing")Add(W("Meeting title   ·   ","会议名称   ·   ")+MeetingName,OpenMeetingTitle);
            else Add(W("Meeting title   ·   fixed for this meeting","会议名称   ·   本场已确定"),()=>{workflowNotice=W("Rename when preparing the next meeting.","可在准备下一场时修改名称。");});
            Add(W("My language   ·   ","我说的语言   ·   ")+(PairChinese?"普通话":"English"),()=>{changePreference=true;ToggleDirection();changePreference=false;});
            Add(W("Agenda   ·   optional","会议纲要   ·   可选"),OpenWorkflowAgenda);
            Add(W("Save meeting records   ·   ","保存会议记录   ·   ")+On(notebookEnabled),()=>{if(notebook!=null)notebookEnabled=!notebookEnabled;});
        }
        else if(settingsPage==1)
        {
            Add(W("Read translations aloud   ·   ","朗读译文   ·   ")+On(VoiceEnabled),()=>{if(voice==null)ConfigureGateway();voice?.SetEnabled(!VoiceEnabled);});
            Add(W("Voice   ·   ","朗读声音   ·   ")+L(VoicePresets.Name(TargetLanguageCode,CurrentVoicePreset)),()=>{toolsIndex=1;ActivateMeetingPreference();});
            Add(W("Noise reduction   ·   ","降低噪声   ·   ")+On(noiseReduction),()=>noiseReduction=!noiseReduction);
            Add(W("Review before saving   ·   ","保存前核对   ·   ")+(pairRequired?W("Required for pairing","双人模式必须开启"):On(reviewEveryTurn)),()=>{if(!pairRequired)reviewEveryTurn=!reviewEveryTurn;});
        }
        else if(settingsPage==2)
        {
            Add(W("Reading comfort","阅读舒适度"),OpenComfort);
            Add(W("Speaker label   ·   ","发言者标记   ·   ")+speaker+(pairRequired?W(" (fixed)","（固定）"):""),()=>{if(!pairRequired)speaker=speaker=="A"?"B":"A";});
            Add(W("Camera gestures","摄像头手势"),()=>gestures?.ToggleCameraMode());
            Add(W("Meeting reactions","会议表情"),()=>{if(workflow.phase=="live")meetingUI.TogglePalette();else workflowNotice=W("Reactions are available during a meeting.","开始会议后可使用表情。");});
        }
        else
        {
            Add(W("Practice the basics","重新练习基本操作"),OpenGuide);
            Add(W("Computer companion","电脑会议助手"),OpenCompanionHelp);
            Add(W("Reading comfort","阅读舒适度"),OpenComfort);
            Add(W("Back to meeting","返回会议首页"),ShowWorkflowHome);
        }
        Add(W("More settings   →","下一组设置   →"),()=>{settingsPage=(settingsPage+1)%4;DrawMeetingPreferences();});
        Add(W("Back to meeting","返回会议首页"),ShowWorkflowHome);
        string section=settingsPage==0?W("Meeting","会议"):settingsPage==1?W("Speech and saving","声音与保存"):settingsPage==2?W("Display and interaction","显示与互动"):W("Help and computer tools","帮助与电脑工具");
        meetingUI.DrawWorkflow(W("Meeting settings","会议设置"),section+"   "+(settingsPage+1)+" / 4",
            string.IsNullOrEmpty(workflowNotice)?W("Select a row to change it. Titles and agenda are optional.","选择一项即可调整；名称和纲要均为可选。"):workflowNotice,
            labels.ToArray(),actions.ToArray(),PageNavigation,"list","settings-"+settingsPage);
    }
    private void ActivateMeetingPreference()
    {
        switch(toolsIndex)
        {
            case 0: if(voice==null)ConfigureGateway();voice?.SetEnabled(!VoiceEnabled);break;
            case 1: voice?.Cancel();if(TargetLanguageCode=="zh")mandarinVoice=(mandarinVoice+1)%VoicePresets.Count("zh");else englishVoice=(englishVoice+1)%VoicePresets.Count("en");ApplyVoicePreset();break;
            case 2: noiseReduction=!noiseReduction;break;
            case 3: if(!pairRequired)reviewEveryTurn=!reviewEveryTurn;break;
            case 4: if(notebook!=null)notebookEnabled=!notebookEnabled;break;
            case 5: if(!pairRequired)speaker=speaker=="A"?"B":"A";break;
            case 6: ShowWorkflowHome();break;
        }
    }
    private void DrawMeetingHistory()
    {
        var records=VisibleHistory();historyIndex=Math.Max(0,Math.Min(historyIndex,records.Count-1));
        string body=W("No saved turns yet. Confirm a translation to save it.","暂无已保存记录。核对并确认译文后会显示在这里。");
        string subtitle=W("This meeting","本场会议");if(historyMeetingId==null)subtitle=W("All saved records","全部历史记录");
        if(records.Count>0)
        {
            var e=records[historyIndex];string time=e.UtcTime??"";
            if(DateTimeOffset.TryParse(time,out var parsed))time=parsed.ToLocalTime().ToString("MM-dd HH:mm");
            subtitle+="   ·   "+(historyIndex+1)+" / "+records.Count+"   ·   "+W("Speaker ","发言者 ")+e.Speaker+"   "+time;
            body=W("Original\n","原文\n")+e.Source+W("\n\nTranslation\n","\n\n译文\n")+e.Translation;
        }
        string[] labels={W("Export records","导出记录"),W("Previous turn","上一条发言"),W("Next turn","下一条发言"),W("Read next page","阅读下一页"),W("Back to meeting","返回会议首页")};
        Action[] actions={ExportVisibleRecords,()=>{if(historyIndex>0)historyIndex--;DrawMeetingHistory();},()=>{if(historyIndex<records.Count-1)historyIndex++;DrawMeetingHistory();},()=>{meetingUI.NextContentPage();DrawMeetingHistory();},ShowWorkflowHome};
        meetingUI.DrawWorkflow(W("Meeting records","会议记录"),subtitle,body,labels,actions,PageNavigation,"home","history-"+historyMeetingId+"-"+historyIndex);
        captionText.text=body; // Preserve the existing accessible text source; hidden by the shared page.
    }
    private void ExportVisibleRecords()
    {
        if(historyMeetingId!=null){toolsOpen=historyOpen=false;ExportCurrentMeeting();return;}
        ExportNotebook();toolsOpen=historyOpen=false;
        workflowNotice=L(notebookMessage)+W(". Use the computer export tool to copy the file.","。请用电脑导出工具取回文件。");DrawWorkflowView();
    }
    private void ExportCurrentMeeting()
    {
        if(notebook==null){workflowNotice=W("Notebook unavailable; export not created.","记事本不可用，未创建导出。");DrawWorkflowView();return;}
        try
        {
            string dir=Path.Combine(ConfigurationDirectory,"NotebookExports");Directory.CreateDirectory(dir);
            string name="Conversation-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff")+".md";
            File.WriteAllText(Path.Combine(dir,name),MeetingLifecycle.ExportHeader(workflow,meetingAgenda)+notebook.ToMarkdown(workflow.id),new UTF8Encoding(false));
            toolsOpen=historyOpen=false;
            workflowNotice=W("Report saved on this headset. Open Computer companion → Reports to copy it.","报告已保存在头显。打开电脑会议助手的“取回记录”页面即可复制。");
        }
        catch(Exception){workflowNotice=W("Export failed; saved records remain intact.","导出失败，已保存记录仍保留。");}
        DrawWorkflowView();
    }
}
