using System;
using System.IO;
using System.Text;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using FP2.Captions;
using UnityEngine;

// Explicit USB handoff. A request is durable; only a matching computer receipt means saved.
public sealed partial class QuestLiveCaptions
{
    [Serializable] private sealed class ReportTransfer
    {
        public int version=1;
        public string id,meetingId,title,file,sha256,state;
    }
    private string reportStatusMeeting="",reportStatus="none";
    private float nextReportStatusPoll;
    private static string ReportHash(byte[] bytes)
    {using(var hash=SHA256.Create())return BitConverter.ToString(hash.ComputeHash(bytes)).Replace("-","").ToLowerInvariant();}
    private string ReportKey=>ReportHash(Encoding.UTF8.GetBytes(workflow.id)).Substring(0,32);
    private string ReportRequestPath=>Path.Combine(ConfigurationDirectory,"ReportRequests",ReportKey+".json");
    private string ReportReceiptPath=>Path.Combine(ConfigurationDirectory,"ReportReceipts",ReportKey+".json");
    private bool ValidReportRequest(ReportTransfer value)=>value!=null && value.version==1 && value.meetingId==workflow.id &&
        Regex.IsMatch(value.id??"","^[a-f0-9]{32}$") && Regex.IsMatch(value.sha256??"","^[a-f0-9]{64}$") &&
        Regex.IsMatch(value.file??"","^Conversation-[0-9]{8}-[0-9]{6}-[0-9]{3}\\.md$");
    private ReportTransfer ReadReportRequest()
    {
        if(!File.Exists(ReportRequestPath))return null;
        var value=JsonUtility.FromJson<ReportTransfer>(File.ReadAllText(ReportRequestPath));
        if(!ValidReportRequest(value))throw new IOException("Invalid report request");
        return value;
    }
    private string ReadReportTransferState()
    {
        try
        {
            var request=ReadReportRequest();if(request==null)return "none";
            if(!File.Exists(ReportReceiptPath))return "waiting";
            var receipt=JsonUtility.FromJson<ReportTransfer>(File.ReadAllText(ReportReceiptPath));
            if(receipt==null || receipt.version!=1 || receipt.id!=request.id || receipt.sha256!=request.sha256 || receipt.file!=request.file)return "waiting";
            return receipt.state=="saved"?"saved":receipt.state=="error"?"error":"waiting";
        }
        catch(Exception){return "unavailable";}
    }
    private string ReportTransferNotice()
    {
        if(reportStatusMeeting!=workflow.id || Time.realtimeSinceStartup>=nextReportStatusPoll)
        {reportStatusMeeting=workflow.id;nextReportStatusPoll=Time.realtimeSinceStartup+1.5f;reportStatus=ReadReportTransferState();}
        switch(reportStatus)
        {
            case "saved":return W("Saved to computer. Open Meeting companion → Reports.","已保存到电脑，可在会议助手的“会议报告”中打开。");
            case "waiting":return W("Report ready on headset. Connect USB and run Meeting companion; copying resumes automatically.","报告已在头显备好。连接 USB 并运行电脑助手后自动取回。");
            case "error":return W("Report retained. Computer save incomplete; check Meeting companion. It will retry.","报告已保留，电脑保存尚未完成。请检查电脑助手，将自动重试。");
            case "unavailable":return W("Transfer status unavailable. Saved meeting records remain intact.","暂时无法读取传输状态，原有会议记录仍保留。");
            default:return W("Save once here. The computer companion retrieves the report when connected.","点一次保存；电脑助手连接后自动取回报告。");
        }
    }
    private void RequestReportTransfer()
    {
        if(workflow==null || notebook==null || MeetingBusy)
        {workflowNotice=W("Finish the current work before saving the report.","请先完成当前内容，再保存会议报告。");DrawWorkflowView();return;}
        try
        {
            byte[] content=new UTF8Encoding(false).GetBytes(MeetingLifecycle.ExportHeader(workflow,meetingAgenda)+notebook.ToMarkdown(workflow.id));
            string digest=ReportHash(content);ReportTransfer existing=null;
            // Invalid previous requests stay on disk until the explicit save action replaces them atomically.
            try{existing=ReadReportRequest();}catch(Exception){ }
            bool reuse=existing!=null && existing.sha256==digest && File.Exists(Path.Combine(ConfigurationDirectory,"NotebookExports",existing.file)) &&
                ReportHash(File.ReadAllBytes(Path.Combine(ConfigurationDirectory,"NotebookExports",existing.file)))==digest;
            if(!reuse)
            {
                string directory=Path.Combine(ConfigurationDirectory,"NotebookExports");Directory.CreateDirectory(directory);
                var stamp=DateTime.UtcNow;string file;
                do{file="Conversation-"+stamp.ToString("yyyyMMdd-HHmmss-fff")+".md";stamp=stamp.AddMilliseconds(1);}while(File.Exists(Path.Combine(directory,file)) || File.Exists(Path.Combine(directory,file)+".tmp"));
                using(var stream=new FileStream(Path.Combine(directory,file)+".tmp",FileMode.CreateNew,FileAccess.Write))
                {stream.Write(content,0,content.Length);stream.Flush(true);}
                File.Move(Path.Combine(directory,file)+".tmp",Path.Combine(directory,file));
                var request=new ReportTransfer{id=Guid.NewGuid().ToString("N"),meetingId=workflow.id,title=MeetingName,file=file,sha256=digest};
                WritePrivateJson(ReportRequestPath,JsonUtility.ToJson(request));
            }
            toolsOpen=historyOpen=false;workflowNotice="";reportStatusMeeting="";
            if(workflow.phase!="review")workflowNotice=ReportTransferNotice();
        }
        catch(Exception){workflowNotice=W("Report could not be prepared. Saved meeting records remain intact; try again.","报告准备失败，原有会议记录仍保留，请重试。");}
        DrawWorkflowView();
    }
}
