using System;
using System.IO;
using UnityEngine;
using FP2.Captions;

// Local preferences and a microphone-free first-use practice; never writes meeting notes.
public sealed partial class QuestLiveCaptions
{
    [Serializable] private sealed class ExperiencePreferences
    {
        public int version=1,textSize=0,distance=1,height=1;
        public bool highContrast=true,guideCompleted=false;
    }
    private ExperiencePreferences experience=new ExperiencePreferences();
    private Vector3 originalPanelScale;
    private bool experienceInitialized,guideOpen,guideHolding;
    private int guideStep;
    private string experiencePage="",experienceNotice="";
    private string ExperiencePath=>Path.Combine(ConfigurationDirectory,"ui-preferences.json");
    private void InitializeExperience()
    {
        if(!experienceInitialized)originalPanelScale=panel.localScale;experienceInitialized=true;
        try
        {
            if(File.Exists(ExperiencePath))experience=JsonUtility.FromJson<ExperiencePreferences>(File.ReadAllText(ExperiencePath));
            if(experience==null || experience.version!=1)throw new IOException();
            experience.textSize=Mathf.Clamp(experience.textSize,0,2);experience.distance=Mathf.Clamp(experience.distance,0,2);experience.height=Mathf.Clamp(experience.height,0,2);
        }
        catch(Exception){experience=new ExperiencePreferences();experienceNotice=W("Display preferences reset; meeting records unchanged.","显示设置已恢复默认，会议记录未改动。");}
        ApplyComfort();
        if(!experience.guideCompleted)OpenGuide();
    }
    private void SaveExperience()
    {
        try{WritePrivateJson(ExperiencePath,JsonUtility.ToJson(experience));experienceNotice="";}
        catch(Exception){experienceNotice=W("Applied for this session; preferences could not be saved.","本次已应用，但设置暂时无法保存。");}
    }
    private void ApplyComfort()
    {
        float distance=new[]{1.2f,1.5f,1.8f}[experience.distance];
        if(experienceInitialized){panel.localPosition=new Vector3(0,new[]{-.20f,-.35f,-.50f}[experience.height],distance);panel.localScale=originalPanelScale*(distance/1.5f);}
        float scale=new[]{1f,1.12f,1.25f}[experience.textSize];
        ApplyCaptionTypography();
        meetingUI?.SetComfort(scale,experience.highContrast);
        var background=panel.GetComponent<UnityEngine.UI.Image>();if(background!=null)background.color=experience.highContrast?new Color(.025f,.065f,.075f,1):new Color(.025f,.065f,.075f,.92f);
        captionText.ForceMeshUpdate();page=Mathf.Clamp(page,1,Math.Max(1,captionText.textInfo.pageCount));captionText.pageToDisplay=page;
    }
    private void OpenComfort()
    {experiencePage="comfort";toolsOpen=historyOpen=false;DrawComfort();}
    private void ChangeComfort(Action change)
    {change();ApplyComfort();SaveExperience();DrawComfort();}
    private void DrawComfort()
    {
        string[] labels={W("Text size   ·   ","文字大小   ·   ")+new[]{W("Standard","标准"),W("Large","大"),W("Extra large","特大")}[experience.textSize],
            W("Distance   ·   ","显示距离   ·   ")+new[]{"1.2 m","1.5 m","1.8 m"}[experience.distance],
            W("Height   ·   ","显示高度   ·   ")+new[]{W("Higher","较高"),W("Middle","居中"),W("Lower","较低")}[experience.height],
            W("Background   ·   ","背景   ·   ")+(experience.highContrast?W("Opaque","不透明"):W("Soft transparency","轻微透明")),
            W("Reset display preferences","恢复默认显示"),W("Back to settings","返回设置")};
        Action[] actions={()=>ChangeComfort(()=>experience.textSize=(experience.textSize+1)%3),()=>ChangeComfort(()=>experience.distance=(experience.distance+1)%3),
            ()=>ChangeComfort(()=>experience.height=(experience.height+1)%3),()=>ChangeComfort(()=>experience.highContrast=!experience.highContrast),
            ()=>ChangeComfort(()=>{experience.textSize=0;experience.distance=1;experience.height=1;experience.highContrast=true;}),()=>{experiencePage="";OpenWorkflowSettings();}};
        meetingUI.DrawWorkflow(W("Reading comfort","阅读舒适度"),W("Adjust without changing meeting content","调整显示，不改变会议内容"),
            experienceNotice.Length>0?experienceNotice:W("Sample: comfortable bilingual reading · 双语阅读示例","双语阅读示例 · Comfortable bilingual reading"),labels,actions,PageNavigation,"list","comfort");
    }
    private void OpenCompanionHelp()
    {experiencePage="companion";toolsOpen=historyOpen=false;DrawCompanionHelp();}
    private void DrawCompanionHelp()
    {
        meetingUI.DrawWorkflow(W("Computer companion","电脑会议助手"),W("USB connection · one local page","USB 连接 · 一个本机页面"),
            W("1  Connect Quest by USB and allow debugging.\n2  On the computer, open START-MEETING-COMPANION.cmd.\n3  Check connection or edit text. Report requests are saved automatically.","1  用 USB 连接 Quest，并允许调试。\n2  电脑打开 START-MEETING-COMPANION.cmd。\n3  检查连接或编辑中文，报告保存请求会自动处理。"),
            new[]{W("Back to settings","返回设置")},new Action[]{()=>{experiencePage="";OpenWorkflowSettings();}},PageNavigation,"home","companion");
    }
    private void OpenGuide()
    {
        if(recording!=null || (session!=null && (session.HasRecoverableDraft || session.State==CaptionState.Listening || session.State==CaptionState.Transcribing || session.State==CaptionState.Translating)))return;
        guideOpen=true;guideHolding=false;guideStep=0;experiencePage="";toolsOpen=historyOpen=false;DrawGuide();
    }
    private void CloseGuide()
    {
        guideOpen=guideHolding=false;experience.guideCompleted=true;SaveExperience();ShowWorkflowHome();
    }
    private bool GuideBeginRecording()
    {
        if(!guideOpen)return false;
        // Pointer buttons still work on intro/review. The practice recording page consumes the trigger.
        if(guideStep!=1)return false;
        guideHolding=true;DrawGuide();return true;
    }
    private bool GuideStopRecording()
    {
        if(!guideOpen)return false;
        if(guideStep==1 && guideHolding){guideHolding=false;guideStep=2;DrawGuide();}
        return true;
    }
    private void DrawGuide()
    {
        string title,body;string[] labels;Action[] actions;
        if(guideStep==0)
        {
            title=W("Welcome · a short practice","欢迎 · 一分钟上手");
            body=W("Try record → review → save with sample text.\nNo microphone, network request or meeting record is used.\nYou can skip this and reopen it in Settings → Help.","用示例文字练习：录音 → 核对 → 保存。\n练习不启用麦克风、不请求网络，也不写入会议记录。\n可以跳过，之后从设置中的帮助重新打开。");
            labels=new[]{W("Start practice","开始练习"),W("Skip for now","跳过练习")};actions=new Action[]{()=>{guideStep=1;DrawGuide();},CloseGuide};
        }
        else if(guideStep==1)
        {
            title=W("1 · Hold, then release","1 · 按住，再松开");body=guideHolding?W("Trigger held. Release it to see a sample translation.\nThis practice does not record your voice.","已按住扳机。松开后查看示例译文。\n本练习不会录制你的声音。"):W("Hold the RIGHT trigger, then release it.\nIn a real meeting, release starts recognition and translation.","按住右扳机，再松开。\n正式会议中，松开会开始识别和翻译。");
            labels=new[]{W("Skip practice","跳过练习")};actions=new Action[]{CloseGuide};
        }
        else if(guideStep==2)
        {
            title=W("2 · Check before saving","2 · 核对后再保存");body=W("Original: We will finish the review on Friday.\nTranslation: 我们周五完成评估。\nIn meetings, B confirms; X corrects the original.","原文：我们周五完成评估。\n译文：We will finish the review on Friday.\n正式会议中，B 确认；X 修改原文。");
            labels=new[]{W("B · Confirm sample","B · 确认示例"),W("Skip practice","跳过练习")};actions=new Action[]{()=>{guideStep=3;DrawGuide();},CloseGuide};
        }
        else
        {
            title=W("Practice complete · check speech next","练习完成 · 下一步检查语音");body=W("No sample was saved. Real microphone and speech access are not checked yet.\nChoose Check and start on the preparation page.\nY or right grip returns to meeting home.","示例未保存，真实麦克风和语音服务尚未检查。\n请在会前准备页选择“检查并开始”。\nY 或右握把返回会议首页。");
            if(workflow.phase!="preparing" || readinessPassed)
            {
                title=W("Practice complete","练习完成");
                body=W("No sample was saved. Return to your meeting when ready.","示例未保存。可直接返回当前会议。");
            }
            labels=new[]{W(workflow.phase=="preparing"?"Go to meeting preparation":"Return to meeting home","进入会议首页"),W("Adjust reading comfort","调整阅读舒适度")};actions=new Action[]{CloseGuide,()=>{guideOpen=false;experience.guideCompleted=true;SaveExperience();OpenComfort();}};
        }
        meetingUI.DrawWorkflow(title,W("Practice only · ","仅为练习 · ")+(guideStep+1)+" / 4",body,labels,actions,PageNavigation,"home","guide-"+guideStep);
    }
}
