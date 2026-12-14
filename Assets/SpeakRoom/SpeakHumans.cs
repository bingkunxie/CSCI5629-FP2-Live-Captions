using UnityEngine;
using static UnityEngine.Mathf;

public partial class SpeakHumans : MonoBehaviour
{
    public bool Listening {get;set;}
    Transform head,neck,student,torso;
    AudioSource voice;
    readonly float[] samples=new float[256];
    readonly Arm[] exam=new Arm[2],learner=new Arm[2];
    float reaction=-10,blinkTime,nod,gesture,smile,energy,nextLook,lookX,lookY,targetX,targetY;
    float faceTime;
    bool thinking;
    Material suit,knit,linen,trousers;

    sealed class Arm
    {
        public Transform upper,lower,hand,controller;
        public int side;
        public void Pose(Vector3 shoulder,Vector3 elbow,Vector3 wrist,Quaternion rotation)
        {
            Segment(upper,shoulder,elbow);
            Segment(lower,elbow,wrist);
            hand.SetPositionAndRotation(wrist,rotation);
        }
        static void Segment(Transform t,Vector3 from,Vector3 to)
        {
            var delta=to-from;
            t.SetPositionAndRotation(from,Quaternion.FromToRotation(Vector3.up,delta));
            t.localScale=P(1,delta.magnitude,1);
        }
    }

    public void React(string action)
    {
        string key=(action??"").ToLowerInvariant();
        reaction=Time.time;
        if(key=="welcome" || key=="explain")key="open";
        if(key=="encourage" || key=="smile")key="nod";
        thinking=key=="think";
        nod=key=="nod"?1:key=="open"?.34f:0;
        gesture=key=="open"?1:0;
        smile=key=="open"?.72f:key=="nod"?.44f:0;
    }

    public void Build(Transform head, Transform left, Transform right, AudioSource voice)
    {
        if(neck) return;
        this.head=head;
        this.voice=voice;
        skin=Dye("D99B78",.19f);
        hair=Dye("3A2425",.28f);
        gold=Dye("E7BD70",.66f);
        suit=Dye("1B4D51");
        knit=Dye("526784");
        linen=Dye("F5E7D3");
        trousers=Dye("293445");
        torso=Joint(transform,"Examiner",P(0,0,2.006f));
        MakeBody(torso,true);
        neck=Joint(torso,"Head pivot",P(0,1.134f,.009f));
        MakeHead(neck);
        student=Joint(transform,"Learner");
        MakeBody(student,false);
        for(int i=0;i<2;i++)
        {
            int s=i*2-1;
            exam[i]=MakeArm(s,true,null);
            learner[i]=MakeArm(s,false,i==0?left:right);
        }
        blinkTime=Time.time+2.6f;
        LateUpdate();
    }
    void MakeBody(Transform parent,bool examiner)
    {
        var body=Joint(parent,"Seated figure");
        var jacket=examiner?suit:knit;
        Loft(body,"Trousers",trousers,Section(.427f,.07f,.065f),Section(.46f,.163f,.111f),
            Section(.548f,.18f,.121f),Section(.64f,.154f,.11f));
        foreach(int s in new[]{-1,1})
        {
            Oval(body,"Thigh",trousers,P(s*.095f,.515f,-.222f),P(.089f,.084f,.294f),22);
            Oval(body,"Knee",trousers,P(s*.101f,.478f,-.446f),P(.071f,.074f,.078f));
            Line(body,"Trouser leg",trousers,.061f,P(s*.101f,.49f,-.442f),P(s*.113f,.27f,-.42f),P(s*.12f,.083f,-.4f));
            Oval(body,"Shoe",Dye("392F31"),P(s*.12f,.061f,-.475f),P(.065f,.061f,.139f));
        }
        Vector4[] cut={Section(.567f,.16f,.123f),Section(.619f,.181f,.132f),Section(.75f,.144f,.105f),
            Section(.848f,.151f,.112f,-.007f),Section(.927f,.177f,.126f,-.014f),
            Section(.982f,.196f,.104f),Section(1.023f,.181f,.082f),
            Section(1.046f,.093f,.067f),Section(1.053f,.053f,.053f)};
        Loft(body,"Tailoring",jacket,cut);
        if(examiner)
        {
            Loft(body,"Neck",skin,Section(.979f,.083f,.071f),Section(1.045f,.052f,.054f),
                Section(1.103f,.045f,.047f,.005f),Section(1.17f,.052f,.054f,.014f));
            Vector3 Fabric(float x,float v,float off)
            {
                var p=Spline(cut,v);
                return P(x,p.x,p.w-p.z*Sqrt(1-Min(.99f,x*x/(p.y*p.y)))-off);
            }
            Surface(body,"Silk blouse",linen,20,28,(u,v)=>Fabric((2*u-1)*(.006f+.056f*v),.381f+.518f*v,.003f));
            Surface(body,"Neckline",skin,16,12,(u,v)=>Fabric((2*u-1)*(.002f+.038f*v),.701f+.199f*v,.005f));
            for(int s=-1;s<=1;s+=2)
            {
                var lapel=Dye("2B6061");
                Surface(body,"Lapel",lapel,8,26,(u,v)=>{
                    float x=.002f+v*.053f+u*(.006f+.049f*Sin(v*2.53f));
                    return Fabric(s*x,.337f+.50f*v,.007f+.002f*Sin(PI*u));
                },s<0);
                Surface(body,"Collar",lapel,8,12,(u,v)=>
                    Fabric(s*(.045f+.029f*(1-v)+u*(.012f+.034f*(1-v))),.749f+.16f*v-.043f*u,.011f),s<0);
                Line(body,"Chain",gold,.0013f,Fabric(0,.727f,.007f),Fabric(s*.024f,.781f,.008f),
                    Fabric(s*.041f,.858f,.008f),P(s*.049f,1.054f,-.016f));
            }
            Oval(body,"Medallion",gold,Fabric(0,.724f,.009f),P(.007f,.009f,.003f));
            Oval(body,"Button",gold,Fabric(0,.343f,.008f),P(.009f,.009f,.004f));
        }
        else
        {
            Loft(body,"Shirt collar",linen,Section(1.035f,.084f,.08f),Section(1.063f,.078f,.07f),
                Section(1.072f,.063f,.061f),Section(1.031f,.055f,.05f));
        }
        Batch(body);
    }

    Arm MakeArm(int s,bool examiner,Transform device)
    {
        var arm=new Arm{controller=device,side=s,upper=Joint(transform,"Upper sleeve"),
            lower=Joint(transform,"Forearm"),hand=Joint(transform,"Hand")};
        var cloth=examiner?suit:knit;
        Loft(arm.upper,"Sleeve",cloth,Section(-.18f,.002f,.002f),Section(-.115f,.045f,.046f),
            Section(.05f,.063f,.064f),Section(.47f,.055f,.056f),Section(.91f,.048f,.048f),
            Section(1.08f,.039f,.039f),Section(1.155f,.001f,.001f));
        Loft(arm.lower,"Sleeve",cloth,Section(-.14f,.002f,.002f),Section(-.06f,.041f,.041f),
            Section(.18f,.051f,.051f),Section(.53f,.043f,.043f),Section(.88f,.038f,.038f),
            Section(.90f,.033f,.033f),Section(.90f,0,0));
        Loft(arm.lower,"Cuff",linen,Section(.85f,.033f,.033f),Section(.93f,.036f,.036f),
            Section(.96f,.035f,.035f),Section(.96f,.022f,.022f));
        Loft(arm.lower,"Wrist",skin,Section(.91f,.027f,.027f),Section(1,.026f,.026f),Section(1.1f,.02f,.02f));
        var h=arm.hand;
        Oval(h,"Palm",skin,P(0,0,.039f),P(.041f,.022f,.062f),22);
        Oval(h,"Wrist",skin,Vector3.zero,P(.028f,.025f,.033f));
        int thumb=examiner?s:-s;
        Oval(h,"Thenar",skin,P(thumb*.023f,-.006f,.039f),P(.022f,.020f,.037f));
        float[] lengths={.073f,.080f,.074f,.058f};
        for(int f=0;f<4;f++)
        {
            float x=thumb*(.026f-.017f*f),length=lengths[f],r=.0094f-f*.0005f;
            var p=P(x,0,.069f-(f==3?.008f:0));
            Vector3 a,b,c;
            if(examiner)
            {
                a=p+P(x*.14f,-.004f,length*.46f);
                b=p+P(x*.23f,-.016f,length*.79f);
                c=p+P(x*.32f,-.020f,length);
            }
            else
            {
                a=p+P(0,-.013f,length*.4f);
                b=a+P(0,-length*.36f,-.01f);
                c=b+P(0,-.005f,-length*.22f);
            }
            Line(h,"Finger",skin,r,p,a,b,c);
            Oval(h,"Fingertip",skin,c,Vector3.one*r,10);
            if(examiner) Oval(h,"Nail",Dye("F2BDAB"),c+P(0,r*.84f,-.002f),P(.0055f,.002f,.008f),10);
        }
        var tip=examiner?P(thumb*.065f,-.019f,.089f):P(thumb*.026f,-.045f,.078f);
        Line(h,"Thumb",skin,.012f,P(thumb*.021f,-.003f,.021f),P(thumb*.044f,-.014f,.043f),
            P(thumb*.052f,-.018f,.062f),tip);
        Oval(h,"Thumb tip",skin,tip,Vector3.one*.012f,10);
        Batch(h);
        return arm;
    }
    void PoseLearner()
    {
        Vector3 eye=head?head.position:P(0,1.22f,0);
        Vector3 horizontal=Vector3.ProjectOnPlane(eye,Vector3.up);
        var forward=head?Vector3.ProjectOnPlane(head.forward,Vector3.up).normalized:Vector3.forward;
        float yaw=Clamp(Atan2(forward.x,forward.z)*Rad2Deg,-62,62)*.5f;
        var facing=Quaternion.Euler(0,yaw,0);
        var origin=horizontal*.63f-facing*P(0,0,.065f)+Vector3.up*(eye.y-1.22f)*.8f;
        student.SetPositionAndRotation(origin,facing*Quaternion.Euler(0,180,0));
        foreach(var arm in learner)
        {
            var controller=arm.controller;
            int s=arm.side;
            var shoulder=origin+facing*P(s*.179f,.99f,0);
            bool tracked=controller && controller.position.y>.1f && (controller.position-eye).sqrMagnitude<1.7f;
            var grip=tracked?controller.rotation:facing*Quaternion.Euler(18,-s*14,0);
            var center=tracked?controller.position:origin+facing*P(s*.20f,.84f,.42f);
            var rotation=grip*Quaternion.Euler(0,0,-s*69);
            var wrist=center-rotation*P(0,-.024f,.057f);
            var aim=wrist-shoulder;
            float distance=Max(.001f,aim.magnitude);
            var pole=facing*P(s*.60f,-1,-.37f);
            var bend=Vector3.ProjectOnPlane(pole,aim).normalized;
            float reach=Clamp(distance,.07f,.584f);
            float along=(.31f*.31f-.275f*.275f+reach*reach)/(2*reach);
            Vector3 elbow=shoulder+aim*(along/reach)+bend*Sqrt(Max(0,.31f*.31f-along*along));
            arm.Pose(shoulder,elbow,wrist,rotation);
        }
    }

    void LateUpdate() => RefreshPose();
    internal void RefreshPose()
    {
        if(!neck) return;
        float now=Time.time,dt=Time.deltaTime;
        bool talking=voice && voice.isPlaying;
        float level=0;
        if(talking)
        {
            voice.GetOutputData(samples,0);
            foreach(float value in samples) level+=value*value;
            level=Clamp01(Sqrt(level/samples.Length)*7.5f);
        }
        energy=Lerp(energy,level,1-Exp(-dt*(level>energy?34:15)));
        float elapsed=now-reaction;
        float agree=Sin(Clamp01(elapsed/.79f)*PI)*nod;
        float wave=Pow(Max(0,Sin(PI*Clamp01(elapsed/2.35f))),2)*gesture;
        float happy=smile*Clamp01(1-elapsed/4);
        float reflect=thinking?Sin(PI*Clamp01(elapsed/1.6f)):0;
        float breath=.003f*Sin(now*1.81f);
        torso.localPosition=P(0,breath,2.006f);
        var target=head?head.position:P(0,1.22f,0);
        var look=target-neck.position-Vector3.up*.086f;
        float yaw=Clamp(-Atan2(look.x,-look.z)*Rad2Deg,-27,27);
        float pitch=Clamp(Atan2(look.y,-look.z)*Rad2Deg,-18,18);
        float tilt=(Listening?3.4f:1.3f)*Sin(.94f*now)+2*wave-5*reflect;
        float bob=Listening?Max(0,Sin(2.1f*now))*.9f:energy*1.8f;
        var desired=Quaternion.Euler(.82f*pitch-7*agree-bob+.74f*Sin(1.72f*now),.78f*yaw+1.1f*Sin(1.26f*now)+6*reflect,tilt);
        neck.localRotation=Quaternion.Slerp(neck.localRotation,desired,1-Exp(-dt*9));
        foreach(var arm in exam)
        {
            int s=arm.side;
            float lift=wave*(s<0?1:.32f);
            var shoulder=P(s*.174f,.987f+breath,2.005f);
            var elbow=P(s*(.22f+.018f*lift),.774f+.028f*lift,1.808f);
            var wrist=P(s*(.159f+.034f*lift),.777f+.135f*lift,1.548f+.042f*lift);
            var rotation=Quaternion.LookRotation(P(-s*(.6f-.34f*lift),.31f*lift,-1))*Quaternion.Euler(0,0,-s*118*lift);
            arm.Pose(shoulder,elbow,wrist,rotation);
        }
        PoseLearner();
        if(now<faceTime) return;
        faceTime=now+1/50f;
        if(now>blinkTime+.16f) blinkTime=now+3.6f+1.4f*Sin(now*7);
        float blink=Sin(PI*Clamp01((now-blinkTime)/.16f));
        if(now>=nextLook)
        {
            nextLook=now+1.05f+.58f*Sin(now*2);
            targetX=.00074f*Sin(now*13);
            targetY=.00029f*Sin(now*6);
        }
        lookX=Lerp(lookX,targetX,.54f);
        lookY=Lerp(lookY,targetY,.54f);
        var eyeAim=face.InverseTransformPoint(target).normalized;
        Expression(blink,lookX+eyeAim.x*.013f-.003f*reflect,lookY+eyeAim.y*.013f+.0015f*reflect,
            .002f*energy+.0027f*wave+.0014f*happy,energy,.14f+happy*.71f+(Listening?.12f:0));
    }
}
