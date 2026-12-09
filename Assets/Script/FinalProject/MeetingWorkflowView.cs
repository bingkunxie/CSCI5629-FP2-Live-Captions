using System;
using UnityEngine;
using TMPro;

// Reuses the existing pointer/keyboard infrastructure for a single meeting home.
public sealed partial class MeetingOverlay
{
    private RectTransform workflowPanel;
    private TMP_Text workflowHeading,workflowJourney,workflowDetails,workflowHint,meetingBadge;
    private readonly System.Collections.Generic.List<Choice> workflowChoices=new System.Collections.Generic.List<Choice>();
    private int workflowSelected;
    private bool workflowEnabled;
    private string workflowStage="live";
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
        meetingBadge.alignment=TextAlignmentOptions.MidlineLeft;
        workflowPanel=Panel("Meeting workflow",anchor,new Vector2(0,4),new Vector2(1000,680),new Color(.025f,.075f,.09f,1f));
        workflowHeading=Text(workflowPanel,"Workflow title","",new Vector2(0,-24),new Vector2(900,55),34);
        workflowHeading.alignment=TextAlignmentOptions.MidlineLeft;
        workflowJourney=Text(workflowPanel,"Workflow stages","",new Vector2(0,-88),new Vector2(900,38),21);
        workflowJourney.alignment=TextAlignmentOptions.MidlineLeft;workflowJourney.color=new Color(.55f,.85f,.78f);
        workflowDetails=Text(workflowPanel,"Workflow details","",new Vector2(0,-143),new Vector2(900,230),25);
        workflowDetails.alignment=TextAlignmentOptions.TopLeft;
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
    public void DrawWorkflow(string heading,string stages,string details,string[] labels,Action[] actions,string navigation)
    {
        if(!workflowEnabled)EnableWorkflow();
        bool alreadyOpen=WorkflowVisible;
        workflowActions=actions;workflowSelected=alreadyOpen?Math.Min(workflowSelected,Math.Max(0,actions.Length-1)):0;
        workflowHeading.text=heading;workflowJourney.text=stages;workflowDetails.text=details;workflowHint.text=navigation;
        for(int i=0;i<workflowChoices.Count;i++)
        {var c=workflowChoices[i];c.rect.gameObject.SetActive(i<labels.Length);if(i<labels.Length)c.label.text=labels[i];}
        palette.gameObject.SetActive(false);agendaBoard.gameObject.SetActive(false);
        workflowPanel.gameObject.SetActive(true);workflowPanel.SetAsLastSibling();SurfaceChanged?.Invoke();
    }
    public void HideWorkflow(){if(workflowPanel!=null)workflowPanel.gameObject.SetActive(false);SurfaceChanged?.Invoke();}
    public bool NavigateWorkflow(string command)
    {
        if(!WorkflowVisible)return false;
        if(workflowActions.Length==0)return true;
        if(command=="apply")InvokeWorkflow(workflowSelected);
        else workflowSelected=(workflowSelected+(command=="next"?1:workflowActions.Length-1))%workflowActions.Length;
        return true;
    }
    private void InvokeWorkflow(int index){if(index>=0&&index<workflowActions.Length)workflowActions[index]?.Invoke();}
    private bool WorkflowFocused(Choice choice)=>WorkflowVisible && workflowChoices.Count>workflowSelected && choice==workflowChoices[workflowSelected];
    public void ShowAgendaPanel(){HideWorkflow();agendaBoard.gameObject.SetActive(true);}
    public void HideMeetingAuxiliary(){HideWorkflow();palette.gameObject.SetActive(false);agendaBoard.gameObject.SetActive(false);}
}
