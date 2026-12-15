using UnityEngine;
using static UnityEngine.Mathf;

public partial class SpeakHumans : MonoBehaviour
{
    public int Actor {get;set;}
    public bool Listening {get;set;}
    public string Persona {get;set;} = "Professional";
    Transform head,neck,student,torso;
    AudioSource voice;
    readonly float[] samples=new float[256];
    readonly Arm[] exam=new Arm[2],learner=new Arm[2];
    Material suit,knit,linen,trousers,examinerShirt;
    string ExaminerTone => Actor switch { 1=>"B77954", 2=>"E6AD89", 3=>"C98F70", _=>"D99B78" };
    float ShoulderWidth => Actor switch { 1=>.191f, 2=>.159f, 3=>.181f, _=>.165f };
    const float SeatZ=2.006f;

    public void Build(Transform head, Transform left, Transform right, AudioSource voice)
    {
        if(neck) return;
        this.head=head;
        this.voice=voice;
        skin=Dye(ExaminerTone,.19f);
        hair=Dye(Actor switch { 1=>"201A1B", 2=>"221C23", 3=>"9D9A91", _=>"3A2425" },.28f);
        gold=Dye("E7BD70",.66f);
        suit=CoatFabric();
        knit=Dye("526784");
        linen=Dye("F5E7D3");
        examinerShirt=Actor switch { 1=>Dye("D8E6F2"), 2=>Dye("F5DFCA"), 3=>Dye("244342"), _=>linen };
        trousers=Dye("293445");
        examiner=Joint(transform,"Examiner",P(0,0,SeatZ));
        studioLegs=Joint(examiner,"Seated legs");
        MakeLegs(studioLegs);
        Batch(studioLegs);
        torso=Joint(examiner,"Upper body");
        MakeJacket(torso);
        neck=Joint(torso,"Head pivot",P(0,1.134f,.009f));
        MakeHead(neck);
        student=Joint(transform,"Learner");
        MakeLegs(student);
        Loft(student,"Knit sweater",knit,Section(.567f,.16f,.123f),Section(.619f,.181f,.132f),Section(.75f,.144f,.105f),
            Section(.848f,.151f,.112f,-.007f),Section(.927f,.177f,.126f,-.014f),
            Section(.982f,.196f,.104f),Section(1.023f,.181f,.082f),
            Section(1.046f,.093f,.067f),Section(1.053f,.053f,.053f));
        Loft(student,"Shirt collar",linen,Section(1.035f,.084f,.08f),Section(1.063f,.078f,.07f),
            Section(1.072f,.063f,.061f),Section(1.031f,.055f,.05f));
        Batch(student);
        // Keep arm transforms in world space for the two-link solver.
        examinerArms=Joint(transform,"Examiner arms");
        for(int i=0;i<2;i++)
        {
            int s=i*2-1;
            exam[i]=MakeArm(s,true,null);
            learner[i]=MakeArm(s,false,i==0?left:right);
        }
        RefreshPose();
    }

    void MakeLegs(Transform parent)
    {
        Loft(parent,"Trousers",trousers,Section(.427f,.07f,.065f),Section(.46f,.163f,.111f),
            Section(.548f,.18f,.121f),Section(.64f,.154f,.11f));
        foreach(int s in new[]{-1,1})
        {
            Oval(parent,"Thigh",trousers,P(s*.095f,.515f,-.222f),P(.089f,.084f,.294f),22);
            Oval(parent,"Knee",trousers,P(s*.101f,.478f,-.446f),P(.071f,.074f,.078f));
            Line(parent,"Trouser leg",trousers,.061f,P(s*.101f,.49f,-.442f),P(s*.113f,.27f,-.42f),P(s*.12f,.083f,-.4f));
            Oval(parent,"Shoe",Dye("392F31"),P(s*.12f,.061f,-.475f),P(.065f,.061f,.139f));
        }
    }

    void MakeJacket(Transform body)
    {
        // The neck, blouse, coat and lapels share one profile. The coat opens at
        // the button and wraps behind the neck, leaving an uninterrupted neckline.
        Vector4[] sections={
            Section(.555f,.169f,.128f), Section(.652f,.175f,.130f), Section(.754f,.149f,.107f),
            Section(.831f,.150f,.107f,-.005f), Section(.904f,.165f,.119f,-.011f),
            Section(.953f,.173f,.116f,-.009f), Section(.996f,.188f,.103f,-.001f),
            Section(1.022f,.191f,.087f,.002f), Section(1.041f,.150f,.073f,.004f),
            Section(1.056f,.092f,.063f,.006f), Section(1.067f,.054f,.054f,.006f),
            Section(1.092f,.044f,.047f,.002f), Section(1.117f,.042f,.046f,-.002f),
            Section(1.144f,.046f,.050f,.001f), Section(1.172f,.053f,.055f,.006f)
        };
        if(Actor is >=1 and <=3) FitCoat(sections);
        Vector4 Cut(float row)=>Spline(sections,row/(sections.Length-1));
        Vector3 Front(float x,float row,float depth)
        {
            var p=Cut(row);
            return P(x,p.x,p.w-p.z*Sqrt(Max(0,1-x*x/(p.y*p.y)))-depth);
        }
        // Mild shading beneath the jaw also reads on devices without real-time shadows.
        var baseTone=Paint(ExaminerTone);
        var shade=Paint(Actor switch { 1=>"723E2C", 2=>"B56F55", 3=>"844F3A", _=>"98543E" });
        var complexion=Painted("Neck",8,64,(u,v)=>Color.Lerp(baseTone,shade,SmoothStep(0,.68f,(v-.58f)*3.1f)));
        Surface(body,"Neck and clavicle",complexion,40,36,(u,v)=>{
            var p=Cut(Lerp(4.9f,14,v));
            return P(Sin(2*PI*u)*p.y,p.x,p.w-Cos(2*PI*u)*p.z);
        },false,true);

        if(Actor is >=1 and <=3)
        {
            TailoredCoat(body,Cut,Front);
            Batch(body);
            return;
        }

        float Opening(float row)=>Max(0,.0095f*(row-1.95f));
        Surface(body,"Open blazer",suit,80,58,(u,v)=>{
            float row=9.6f*v;
            var p=Cut(row);
            float edge=Asin(Min(.999f,Opening(row)/p.y));
            float a=Lerp(edge,2*PI-edge,u);
            return P(Sin(a)*(p.y+.004f),p.x,p.w-Cos(a)*(p.z+.004f));
        });
        Vector3 Blouse(float u,float v)
        {
            float x=(2*u-1)*(.012f+.058f*v);
            float row=Lerp(2.1f,5.95f+2.52f*Pow(Abs(2*u-1),2.8f),v);
            float drape=.0018f*Cos(128*x+v)*Sin(PI*v);
            return Front(x,row,.0025f+drape);
        }
        Surface(body,"Scoop neck blouse",linen,30,32,Blouse);
        Sweep(body,"Binding",linen,u=>Blouse(u,1),u=>.0018f,32);
        var lapel=Dye("347271",.25f);
        var seam=Dye("123C41");
        Surface(body,"Collar stand",suit,40,12,(u,v)=>{
            // Fold the top back towards the neck, closing the rim when seen from above.
            var p=Cut(8.85f+1.56f*Min(1,v*1.2f));
            float rim=.005f-.009f*InverseLerp(10/12f,1,v);
            float edge=Asin(Min(.98f,.045f/(p.y+rim)));
            float a=Lerp(edge,2*PI-edge,u);
            return P((p.y+rim)*Sin(a),p.x,p.w-(p.z+rim)*Cos(a));
        });
        for(int s=-1;s<=1;s+=2)
        {
            Vector3 Revere(float u,float v)
            {
                float row=Lerp(2.02f,7.84f-.92f*u,v);
                float width=.006f+.055f*Sin(v*1.87f);
                return Front(s*(Opening(row)-.004f+u*width),row,.007f+.005f*Sin(PI*u)*v);
            }
            Surface(body,"Notched lapel",lapel,18,38,Revere,s<0);
            LapelEdge(body,lapel,Revere);
            Sweep(body,"Rolled edge",lapel,t=>Revere(0,t),t=>.0017f,26);
            Sweep(body,"Lapel shadow",seam,t=>Revere(1,t)+P(s*.0007f,0,.001f),t=>.0014f*Sin(PI*t),26);
            Surface(body,"Folded collar",lapel,10,18,(u,v)=>{
                float row=Lerp(7.47f-.40f*u,10.38f-1.24f*u,v);
                float x=Lerp(.047f+.061f*u,.046f+.027f*u,v);
                return Front(s*x,row,.011f+.004f*Sin(PI*u));
            },s<0);
            Sweep(body,"Princess seam",seam,t=>Front(s*(.091f+.036f*t-.018f*Sin(PI*t)),Lerp(.4f,5.2f,t),.006f),
                t=>.0009f*Sin(PI*t),18);
            Sweep(body,"Chain",gold,t=>Front(s*.054f*t,5.44f+3.92f*Pow(t,1.36f),.006f),t=>.001f,26);
        }
        Oval(body,"Pendant",gold,Front(0,5.40f,.008f),P(.0075f,.0095f,.003f),24);
        Oval(body,"Pearl",Dye("FFF1CF",.47f),Front(0,5.40f,.010f),P(.0045f,.006f,.002f));
        Surface(body,"Welt pocket",lapel,12,3,(u,v)=>Front(.078f+.066f*u,4.36f+.18f*u+.15f*v,.009f));
        Sweep(body,"Overlap",seam,t=>Front(.008f*(1-t),.1f+t*1.99f,.005f),t=>.0009f,12);
        for(int i=0;i<2;i++)
        {
            var p=Front(0,2.1f-i*.83f,.009f);
            Oval(body,"Button rim",gold,p,P(.009f,.009f,.003f));
            Oval(body,"Covered button",suit,p+P(0,0,-.002f),P(.007f,.007f,.003f));
        }
        Batch(body);
    }
}
