using System;
using UnityEngine;
using TMPro;

// Reuses the existing pointer/keyboard infrastructure for a single meeting home.
public sealed partial class MeetingOverlay
{
    private RectTransform workflowPanel;
    private TMP_Text workflowHeading,workflowJourney,workflowDetails,workflowHint,meetingBadge,workflowStatus;
    private readonly System.Collections.Generic.List<Choice> workflowChoices=new System.Collections.Generic.List<Choice>();
    private int workflowSelected;
    private bool workflowEnabled;
    private string workflowStage="live", pageIdentity="";
    private bool listLayout,readingLayout;
    private float comfortTextScale=1;
    public void SetComfort(float scale,bool opaque){comfortTextScale=Mathf.Clamp(scale,1,1.25f);if(workflowPanel!=null)workflowPanel.GetComponent<UnityEngine.UI.Image>().color=new Color(.025f,.075f,.09f,opaque?1:.92f);}
    public int ContentPages { get { workflowDetails.ForceMeshUpdate(); return Math.Max(1,workflowDetails.textInfo.pageCount); } }
    public int ContentPage=>workflowDetails.pageToDisplay;
    public void SetContentPage(int value){workflowDetails.pageToDisplay=Mathf.Clamp(value,1,ContentPages);}
    public void NextContentPage(){workflowDetails.pageToDisplay=workflowDetails.pageToDisplay%ContentPages+1;}
    public bool WorkflowVisible=>workflowPanel!=null && workflowPanel.gameObject.activeSelf;
    public bool EditorVisible=>editor!=null && editor.gameObject.activeSelf;
    public event Action WorkflowRequested;
    public event Action SurfaceChanged;
    public event Action EditorClosed;
    public void EnableWorkflow()
    {
        if(workflowEnabled)return;workflowEnabled=true;
        // Replace unrelated floating shortcuts with one meeting entry point.
        foreach(var c in choices)
            if(c.rect.name=="Meeting tools toggle" || c.rect.name=="Reactions toggle")c.rect.gameObject.SetActive(false);
        var entry=Button(anchor,"Meeting home","",new Vector2(335,72),new Vector2(300,52),()=>WorkflowRequested?.Invoke());
        entry.label.text=L("Meeting home");entry.labelKey="Meeting home";
        meetingBadge=Text(anchor,"Meeting stage","",new Vector2(-150,68),new Vector2(620,48),22);
        meetingBadge.alignment=TextAlignmentOptions.MidlineLeft;meetingBadge.overflowMode=TextOverflowModes.Ellipsis;meetingBadge.textWrappingMode=TextWrappingModes.NoWrap;
        workflowPanel=Panel("Meeting workflow",anchor,new Vector2(0,4),new Vector2(1000,680),new Color(.025f,.075f,.09f,1f));
        workflowHeading=Text(workflowPanel,"Workflow title","",new Vector2(0,-24),new Vector2(900,55),34);
        workflowHeading.alignment=TextAlignmentOptions.MidlineLeft;
        workflowJourney=Text(workflowPanel,"Workflow stages","",new Vector2(0,-88),new Vector2(900,38),21);
        workflowJourney.alignment=TextAlignmentOptions.MidlineLeft;workflowJourney.color=new Color(.55f,.85f,.78f);
        workflowDetails=Text(workflowPanel,"Workflow details","",new Vector2(0,-143),new Vector2(900,230),25);
        workflowDetails.alignment=TextAlignmentOptions.TopLeft;workflowDetails.lineSpacing=10;workflowDetails.overflowMode=TextOverflowModes.Page;
        workflowStatus=Text(workflowPanel,"Workflow status","",new Vector2(0,-297),new Vector2(900,76),23);
        workflowStatus.alignment=TextAlignmentOptions.TopLeft;workflowStatus.color=new Color(.66f,.85f,.80f);
        workflowStatus.overflowMode=TextOverflowModes.Ellipsis;
        for(int i=0;i<6;i++)
        {
            int index=i;
            var c=Button(workflowPanel,"Workflow action "+i,"",new Vector2(i%2==0?-228:228,-391-i/2*74),new Vector2(438,60),()=>InvokeWorkflow(index));
            workflowChoices.Add(c);
        }
        workflowHint=Text(workflowPanel,"Workflow navigation","",new Vector2(0,-624),new Vector2(900,36),20);
        workflowPanel.gameObject.SetActive(false);
    }
    private Action[] workflowActions=Array.Empty<Action>();
    public void SetWorkflowStage(string phase)
    {
        workflowStage=phase;
        foreach(var c in choices)
        {
            if(c.rect.name=="Edit agenda")c.rect.gameObject.SetActive(phase!="review");
            if(c.rect.name=="Reactions")c.rect.gameObject.SetActive(phase=="live");
        }
    }
    public void SetMeetingBadge(string text){if(meetingBadge!=null)meetingBadge.text=text;}
    public void DrawWorkflow(string heading,string stages,string details,string[] labels,Action[] actions,string navigation,string layout="home",string identity=null,string notice="")
    {
        if(!workflowEnabled)EnableWorkflow();
        bool alreadyOpen=WorkflowVisible && pageIdentity==(identity??heading);
        pageIdentity=identity??heading;listLayout=layout=="list";readingLayout=layout=="reading";if(!alreadyOpen)workflowDetails.pageToDisplay=1;
        workflowActions=actions;workflowSelected=alreadyOpen?Math.Min(workflowSelected,Math.Max(0,actions.Length-1)):0;
        workflowHeading.text=heading;workflowJourney.text=stages;workflowDetails.text=details;workflowHint.text=navigation;
        workflowDetails.rectTransform.sizeDelta=new Vector2(900,readingLayout?340:listLayout?70:notice.Length>0?143:225);
        workflowDetails.richText=readingLayout;workflowDetails.lineSpacing=readingLayout?5:10;
        workflowStatus.text=notice;workflowStatus.gameObject.SetActive(!listLayout && notice.Length>0);
        workflowDetails.fontSize=(readingLayout?30:listLayout?23:27)*comfortTextScale;workflowHeading.fontSize=readingLayout?30:34;
        workflowJourney.fontSize=readingLayout?19:21;
        workflowHeading.overflowMode=TextOverflowModes.Ellipsis;
        workflowJourney.overflowMode=TextOverflowModes.Ellipsis;
        workflowHint.fontSize=20;
        for(int i=0;i<workflowChoices.Count;i++)
        {
            var c=workflowChoices[i];c.rect.gameObject.SetActive(i<labels.Length);
            Vector2 size=readingLayout?new Vector2(288,48):listLayout?new Vector2(900,54):i==0?new Vector2(900,68):new Vector2(438,58);
            c.rect.sizeDelta=size;c.rect.anchoredPosition=readingLayout?new Vector2((i%3-1)*306,-510-i/3*57):listLayout?new Vector2(0,-224-i*62):i==0?new Vector2(0,-389):new Vector2((i-1)%2==0?-231:231,-475-(i-1)/2*72);
            c.label.rectTransform.sizeDelta=size-new Vector2(36,8);c.label.fontSize=(readingLayout?21:listLayout?23:25)*Mathf.Min(comfortTextScale,1.12f);
            c.label.alignment=listLayout?TextAlignmentOptions.MidlineLeft:TextAlignmentOptions.Center;
            c.label.overflowMode=TextOverflowModes.Ellipsis;
            if(i<labels.Length)c.label.text=labels[i];
        }
        palette.gameObject.SetActive(false);agendaBoard.gameObject.SetActive(false);
        workflowPanel.gameObject.SetActive(true);workflowPanel.SetAsLastSibling();
        // Page totals must use the final active layout, including comfort-size changes.
        Canvas.ForceUpdateCanvases();workflowDetails.ForceMeshUpdate(true,true);
        if(readingLayout && ContentPages>1)workflowHint.text+=chinese?"  ·  正文 "+workflowDetails.pageToDisplay+"/"+ContentPages:"  ·  Text "+workflowDetails.pageToDisplay+"/"+ContentPages;
        UpdatePointer();SurfaceChanged?.Invoke();
    }
    public void HideWorkflow(){if(workflowPanel!=null)workflowPanel.gameObject.SetActive(false);SurfaceChanged?.Invoke();}
    public bool NavigateWorkflow(string command)
    {
        if(!WorkflowVisible)return false;
        if(workflowActions.Length==0)return true;
        if(command=="apply")InvokeWorkflow(workflowSelected);
        else workflowSelected=(workflowSelected+(command=="next"?1:workflowActions.Length-1))%workflowActions.Length;
        UpdatePointer();
        return true;
    }
    private void InvokeWorkflow(int index){if(index>=0&&index<workflowActions.Length)workflowActions[index]?.Invoke();}
    private bool WorkflowPrimary(Choice choice)=>WorkflowVisible && !listLayout && !readingLayout && workflowChoices.Count>0 && choice==workflowChoices[0];
    private bool WorkflowFocused(Choice choice)=>WorkflowVisible && workflowChoices.Count>workflowSelected && choice==workflowChoices[workflowSelected];
    public void ShowAgendaPanel(){HideWorkflow();agendaBoard.gameObject.SetActive(true);}
    public void HideMeetingAuxiliary(){HideWorkflow();palette.gameObject.SetActive(false);agendaBoard.gameObject.SetActive(false);}
}
