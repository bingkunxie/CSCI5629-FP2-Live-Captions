using UnityEngine;

// Examiner-local coordinates use -Z for the direction the examiner faces.
public partial class SpeakHumans
{
    Transform examiner, studioLegs, roomLegs;
    readonly Transform[] thighs=new Transform[2], knees=new Transform[2],
        shins=new Transform[2], shoes=new Transform[2];
    bool inRoom,seatedInRoom;
    const float HipLift=.425f;
    public const float StandingHeight=1.78f;

    void MakeRoomLegs()
    {
        roomLegs=Joint(examiner,"Room legs");
        Loft(roomLegs,"Hips",trousers,Section(.427f,.10f,.09f),Section(.47f,.168f,.115f),
            Section(.54f,.18f,.121f),Section(.64f,.154f,.11f));
        for(int i=0;i<2;i++)
        {
            thighs[i]=Oval(roomLegs,"Thigh",trousers,Vector3.zero,P(.089f,.265f,.084f),22);
            knees[i]=Oval(roomLegs,"Knee",trousers,Vector3.zero,P(.07f,.074f,.074f));
            shins[i]=Loft(roomLegs,"Shin",trousers,Section(-.02f,.05f,.05f),
                Section(.06f,.055f,.052f),Section(.66f,.069f,.068f),Section(1,.063f,.061f));
            shoes[i]=Oval(roomLegs,"Shoe",Dye("392F31"),Vector3.zero,P(.065f,.061f,.139f));
        }
    }

    public void PlaceExaminer(Vector3 floor,Quaternion rotation,float seatHeight)
    {
        if(!roomLegs)MakeRoomLegs();
        bool seated=seatHeight>0;
        float lift=seated?seatHeight-.427f:HipLift;
        var position=floor+Vector3.up*lift;
        // A high seat can put the torso at exactly the standing height.
        if(inRoom && seatedInRoom==seated && examiner.position==position && examiner.rotation==rotation)return;
        inRoom=true;seatedInRoom=seated;
        student.gameObject.SetActive(false);
        studioLegs.gameObject.SetActive(false);
        roomLegs.gameObject.SetActive(true);
        examiner.SetPositionAndRotation(position,rotation);
        // Keep the feet above the scanned floor. On a high stool they can hang free.
        for(int i=0;i<2;i++)
        {
            float side=2*i-1;
            var hip=P(side*.093f,.515f,0);
            var knee=P(side*.102f,seated?.510f:.073f,seated?-.43f:-.035f);
            float ankleY=seated?Mathf.Clamp(.086f-lift,.083f,.48f):.086f-lift;
            float extension=seated?Mathf.Sqrt(Mathf.Max(0,.425f*.425f-Mathf.Pow(knee.y-ankleY,2))):0;
            var ankle=P(side*.116f,ankleY,seated?-.43f-extension:0);
            thighs[i].localPosition=(hip+knee)*.5f;
            thighs[i].localRotation=Quaternion.FromToRotation(Vector3.up,hip-knee);
            knees[i].localPosition=knee;
            shins[i].localPosition=ankle;
            shins[i].localRotation=Quaternion.FromToRotation(Vector3.up,knee-ankle);
            shins[i].localScale=P(1,(knee-ankle).magnitude,1);
            shoes[i].localPosition=ankle+P(0,-.025f,-.066f);
        }
        initialized=false;
    }

    public void ReturnToDesk()
    {
        if(!inRoom)return;
        inRoom=false;
        examiner.SetLocalPositionAndRotation(P(0,0,SeatZ),Quaternion.identity);
        student.gameObject.SetActive(true);
        studioLegs.gameObject.SetActive(true);
        roomLegs.gameObject.SetActive(false);
        initialized=false;
    }
}
