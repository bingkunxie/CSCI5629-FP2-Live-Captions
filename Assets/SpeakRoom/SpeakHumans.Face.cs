using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

public partial class SpeakHumans
{
    // (half width, front, back) in mm at ten-millimetre intervals from chin to crown.
    // The two end sections are completed with round caps below.
    static readonly Vector4[] skull={
        new(0,7,7),new(30,-3,43),new(43,-3,69),new(52,-3,95),
        new(59,-4,118),new(64,-3,140),new(68,-2,154),new(70,-2,166),
        new(72,-1,174),new(73,0,179),new(72,0,182),new(71,0,184),
        new(72,-1,185),new(73,-2,184),new(74,-3,181),new(75,-2,177),
        new(75,0,171),new(73,3,164),new(70,8,156),new(65,15,147),
        new(57,24,136),new(45,36,123),new(28,53,107),new(0,80,80)
    };
    Vector4 Profile(float y)
    {
        float h=Clamp((y+.107f)*100,0,23);
        var p=Spline(skull,h/23)*.001f;
        if(h<1)
        {
            float f=Sqrt(h);
            p.x=.030f*f;
            p.y=.007f-.010f*f;
            p.z=.007f+.036f*f;
        }
        if(h>22) p=Vector4.Lerp(.001f*skull[23],.001f*skull[22],Sqrt(23-h));
        // Tuck the hidden crown inside the hair, including the recessed side part.
        float inset=SmoothStep(0,1,(y-.048f)/.035f);
        p.x*=1-.24f*inset;
        p.y=Lerp(p.y,.080f,.19f*inset);
        p.z=Lerp(p.z,.080f,.19f*inset);
        if(Actor==0) p.x*=1-.043f*G(0,y+.071f,1,.026f);
        else
        {
            float jaw=G(0,y+.076f,1,.029f);
            float cheek=G(0,y+.032f,1,.021f);
            if(Actor==1) p.x*=1.022f+.124f*jaw+.023f*cheek;
            if(Actor==2) p.x*=.98f-.052f*jaw+.027f*cheek;
            if(Actor==3) p.x*=1.024f+.167f*jaw-.038f*G(0,y-.036f,1,.024f);
        }
        return p;
    }
    static float G(float x,float y,float w,float h) => Exp(-x*x/(w*w)-y*y/(h*h));

    float FaceZ(float x,float y,Vector4 p)
    {
        float a=Abs(x),q=Min(1,a/Max(.00001f,p.x));
        float round=Sqrt(1-q*q);
        float z=p.y+(p.z-p.y)*.5f*(1-round);
        // Orbital margins, cheekbones and the soft plane around the lips.
        float relief=.012f*q*q
            +.0054f*G(a-.041f,y+.024f,.026f,.023f)
            -.0042f*G(a-.031f,y,.020f,.013f)
            +.0018f*G(a-.033f,y+.010f,.017f,.006f)
            +.0035f*G(a-.028f,y-.014f,.024f,.010f)
            +.0060f*G(x,y+.060f,.031f,.024f)
            -.0013f*G(a-.019f+.48f*(y+.044f),y+.052f,.0055f,.015f)
            +.0015f*G(a-.034f,y+.043f,.014f,.016f)
            -.0016f*G(x,y+.076f,.018f,.005f)
            +.0042f*G(x,y+.090f,.024f,.012f)
            // Lower orbital rim, upper lid crease and the break below the lower lip.
            +.00068f*G(a-.032f,y+.0087f-.13f*(a-.032f),.015f,.0024f)
            -.00073f*G(a-.031f,y-.0103f+.25f*Abs(a-.031f),.015f,.00165f)
            -.00074f*G(x,y+.074f,.011f,.0021f)
            +.00082f*G(a-.019f,y+.089f,.010f,.009f)
            // Bridge, tip, alae, columella and the two ridges of the philtrum.
            +.0103f*G(x,y+.018f,.011f,.030f)
            +.0108f*G(x,y+.033f,.010f,.0102f)
            +.0067f*G(a-.0114f,y+.0375f,.0063f,.0064f)
            -.0011f*G(a-.0165f,y+.0375f,.0026f,.0048f)
            +.0011f*G(a-.043f,y+.018f,.023f,.015f)
            -.00086f*G(a-.028f,y+.057f,.0051f,.0052f)
            +.0035f*G(x,y+.041f,.0040f,.0048f)
            +.0014f*G(a-.004f,y+.051f,.0032f,.0075f)
            -.00061f*G(x,y+.050f,.0021f,.0047f)
            -.00080f*G(a-.0088f,y+.041f,.0038f,.00167f);
        // Raised tear ducts, a recessed nasolabial line and the two small
        // pads either side of the mouth keep their relief when smiling.
        float crease=a-.018f+.50f*(y+.043f);
        relief+=.00068f*G(a-.016f,y+.002f,.0031f,.0024f)
            -.00061f*G(crease,y+.053f,.0022f,.011f)
            +.00085f*G(crease-.005f,y+.053f,.0058f,.013f)
            +.00074f*G(a-.0087f,y+.055f,.0071f,.0034f)
            -.00050f*G(a-.012f,y+.042f,.0033f,.0011f)
            +.00047f*G(a-.025f,y+.072f,.0081f,.0056f);
        if(Actor!=0) relief+=PortraitRelief(x,y);
        // Fade relief at the poles so the bottom ring closes on a single point.
        return z-relief*round*Min(1,p.x/.022f);
    }

    Color Complexion(float u,float v)
    {
        float x=Abs((u-.5f)*.16f),y=v*.23f-.107f;
        Color c=Paint("DDA17F");
        c=Color.Lerp(c,Paint("9A503E"),.30f*Pow(x/.08f,2)+.27f*G(x,y+.108f,.076f,.013f));
        c=Color.Lerp(c,Paint("F0BC99"),.53f*G(x,y-.034f,.045f,.038f)+.43f*G(x,y+.090f,.018f,.012f));
        c=Color.Lerp(c,Paint("B54E48"),.30f*G(x-.046f,y+.030f,.023f,.020f)+.23f*G(x,y+.035f,.015f,.011f));
        c=Color.Lerp(c,Paint("864035"),.36f*G(x-.031f,y-.005f,.022f,.011f)+.38f*G(x,y+.043f,.015f,.004f)
            +.18f*G(x-.031f,y+.010f-.32f*(x-.031f),.018f,.004f)+.20f*G(x,y+.074f,.013f,.0034f)
            +.20f*G(x-.024f,y+.059f,.0046f,.0037f)
            +.11f*G(x-.019f+.51f*(y+.044f),y+.052f,.0048f,.014f));
        c=Color.Lerp(c,Paint("FFCFAC"),.30f*G(x,y+.015f,.005f,.024f)+.25f*G(x-.046f,y+.017f,.016f,.008f)
            +.32f*G(x-.034f,y-.014f,.019f,.004f)+.30f*G(x,y+.031f,.006f,.003f));
        float shadow=.046f+.010f*Sin(5*u-1.9f)-.015f*Pow(x/.075f,2);
        c=Color.Lerp(c,Paint("995941"),.25f*SmoothStep(0,1,(y-shadow)/.017f));
        // Soft contact at the temples, nostril wings and smile dimples.
        float fold=x-.019f+.48f*(y+.044f);
        c=Color.Lerp(c,Paint("86413C"),.24f*G(x-.015f,y+.040f,.0032f,.0044f)
            +.18f*G(x-.027f,y+.058f,.0048f,.0047f)
            +.13f*G(x-.067f,y-.029f,.011f,.038f));
        c=Color.Lerp(c,Paint("FFCAA5"),.19f*G(fold-.006f,y+.050f,.005f,.013f)
            +.23f*G(x-.011f,y+.036f,.004f,.0028f));
        float tone=.018f*(PerlinNoise(57*u,82*v)-.5f)+.017f*(PerlinNoise(12*u,17*v)-.5f);
        if(Actor!=0) c=PortraitColor(c,x,y,u,v);
        float cheek=G(x-.035f,y+.024f,.026f,.015f);
        if(cheek>.045f)
        {
            // A few warm freckles at the high points of the cheeks and nose.
            float fleck=SmoothStep(0,1,(PerlinNoise(109*u+Actor,148*v)-.70f)*6);
            float tint=Actor==0?.21f:Actor==2?.085f:.061f;
            c=Color.Lerp(c,Paint("854135"),cheek*fleck*tint);
            c=Color.Lerp(c,Paint("DB6E59"),cheek*(Actor==1?.05f:.095f));
        }
        // A faint warm transition from the temple to the cheek and fine pore variation.
        float pore=PerlinNoise(274*u+Actor,326*v)-.5f;
        tone+=.013f*pore;
        c=Color.Lerp(c,Paint("F1AA83"),.085f*G(x-.051f,y+.028f,.013f,.028f));
        float underEye=G(x-.032f,y+.0077f-.22f*Abs(x-.032f),.016f,.0022f);
        float socket=G(x-.031f,y-.0068f,.019f,.0057f);
        c=Color.Lerp(c,Paint("793D37"),.12f*underEye+.18f*socket);
        c=Color.Lerp(c,Paint("FFCE9F"),.15f*G(x-.046f,y+.015f,.016f,.006f));
        if(Actor==0)c=Color.Lerp(c,Paint("693031"),.075f*G(u-.194f,v-.287f,.006f,.004f));
        // Broken colour across the cheek and a softer transition to the ear.
        float blush=G(x-.044f,y+.029f,.018f,.012f);
        c=Color.Lerp(c,Paint("AD4742"),blush*(.12f+.08f*PerlinNoise(31*u,41*v)));
        c=Color.Lerp(c,Paint("733F33"),.23f*G(x-.0114f,y+.041f,.0043f,.0021f));
        c=Color.Lerp(c,Paint("FCD5B6"),.16f*G(x-.007f,y+.053f,.0034f,.0018f));
        return new Color(c.r+tone,c.g+tone,c.b+tone);
    }

    Transform face;
    Grid visage,lipsTop,lipsBottom,mouth;
    readonly Grid[] eyes=new Grid[2],lids=new Grid[2],brows=new Grid[2];
    static Vector2 SkinUV(Vector3 p)=>new(.5f+p.x/.16f,(p.y+.107f)/.23f);
    Material skin,hair,gold;
    float previousLift=-1,previousOpen=-1,previousSmile=-1,previousBlink=-1;
    float previousX,previousY,previousLidY,rounding,lastRounding;

    void MakeHead(Transform neck)
    {
        face=Joint(neck,"Eye line",P(0,.086f,-.065f));
        var rigid=Joint(face,"Portrait");
        Sculpt();
        var iris=Painted("Cornea and iris",320,160,EyeColor);
        iris.SetFloat("_Smoothness",.37f);
        var lidsMat=Painted("Eyelids",256,64,LidColor);
        var browMat=Painted("Brows",192,32,BrowColor);
        for(int i=0;i<2;i++)
        {
            int s=i*2-1;
            Oval(rigid,"Ear",skin,P(s*.071f,-.016f,.073f),P(.012f,.030f,.015f));
            Oval(rigid,"Concha",Dye(Actor==1?"844534":Actor==3?"A85E4B":"B66552"),
                P(s*.076f,-.015f,.064f),P(.0054f,.0168f,.006f));
            Sweep(rigid,"Helix",skin,t=>{
                float a=-.48f+3.26f*t;
                return P(s*(.071f+.0091f*Sin(a)),-.015f+.025f*Cos(a),.061f-.0024f*Sin(a));
            },t=>.00274f*Sin(PI*Pow(t,.79f)),16,6);
            Sweep(rigid,"Antihelix",skin,t=>P(s*(.074f+.0032f*Sin(t*PI)),-.002f-.028f*t,.0577f),
                t=>.00163f*Sin(t*PI),10,5);
            Oval(rigid,"Tragus",skin,P(s*.073f,-.020f,.058f),P(.0027f,.0045f,.0022f),10);
            if(Actor==0)
            {
                Oval(rigid,"Earring",gold,P(s*.076f,-.040f,.060f),Vector3.one*.0045f);
                Oval(rigid,"Pearl",Dye("FFF1CF",.47f),P(s*.076f,-.048f,.060f),P(.0046f,.0063f,.0046f));
            }
            else if(Actor==2) Oval(rigid,"Gold stud",gold,P(s*.075f,-.040f,.058f),Vector3.one*.004f);
            float nose=Actor==1?1.28f:Actor==2?.87f:Actor==3?1.12f:1;
            float baseY=Actor==3?-.0437f:Actor==2?-.0402f:-.0417f;
            Sweep(rigid,"Nostril",Dye(Actor==1?"502621":"683329"),t=>OnSkin(s*nose*(.0047f+t*.0076f),baseY+.00094f*Sin(t*PI)+.00072f*t,.00145f),
                t=>.00152f*Pow(Max(0,Sin(t*PI)),.74f));
            eyes[i]=Surface(face,"Eye",iris,40,10,null,s<0);
            lids[i]=Surface(face,"Eyelids",lidsMat,80,11,null,s<0);
            brows[i]=Surface(face,"Brow",browMat,48,7,null,s<0);
        }
        lipsTop=Surface(face,"Upper lip",Painted("Rose",160,48,(u,v)=>LipColor(u,v,false)),52,10);
        lipsBottom=Surface(face,"Lower lip",Painted("Coral",160,48,(u,v)=>LipColor(u,v,true)),52,10,null,true);
        mouth=Surface(face,"Mouth",Painted("Smile",256,96,MouthColor),52,10);
        if(Actor==0) Hair(rigid);
        else PortraitHair(rigid);
        Batch(rigid);
        Expression(0,0,0,0,0,0);
    }

    // All animated detail samples the same local depth field as the face. Bake it once
    // to keep the Gaussian surface evaluation out of the per-frame animation loop.
    readonly float[,] depth=new float[121,121];
    void Sculpt()
    {
        for(int j=0;j<=120;j++)
        {
            float y=(j-85)*.001f;
            Vector4 p=Profile(y);
            for(int i=0;i<=120;i++) depth[i,j]=FaceZ((i-60)*.001f,y,p);
        }
        visage=Scalable(face,"Face",Painted("Complexion",384,384,Complexion),158,139,(u,v)=>{
            // Concentrate the horizontal samples on the central facial features.
            float a=(u-.5f)*2*PI;
            a-=.58f*Sin(a);
            float h=2*v-1;
            float y=.008f+Sign(h)*(Abs(h)>.84f?.115f-.390625f*(1-Abs(h))*(1-Abs(h)):.125f*Abs(h));
            var p=Profile(y);
            float x=Sin(a)*p.x;
            return P(x,y,Cos(a)>0?FaceZ(x,y,p):(p.z+p.y-(p.z-p.y)*Cos(a))*.5f);
        },384,256,true,true);
        visage.muscles=new(15000);
        for(int k=0;k<visage.vertices.Length;k++)
        {
            var p=visage.vertices[k];
            visage.uv[k]=SkinUV(p);
            var w=Muscles(p);
            if(w.x+w.y>.001f) visage.muscles.Add((k,p,w));
        }
        var mesh=visage.mesh;
        mesh.MarkDynamic();
        mesh.uv=visage.uv;
        var bounds=mesh.bounds;
        bounds.Expand(.024f);
        mesh.bounds=bounds;
    }

    void MoveSkin()
    {
        foreach(var p in visage.muscles)visage.vertices[p.index]=Deform(p.neutral,p.weights);
        visage.mesh.SetVertices(visage.vertices,0,visage.vertices.Length,
            UnityEngine.Rendering.MeshUpdateFlags.DontRecalculateBounds);
    }

    static Vector2 Muscles(Vector3 p)
    {
        float front=Clamp01(1-p.z/.100f);
        float jaw=SmoothStep(0,1,(-p.y-.053f)/.023f);
        float cheek=G(Abs(p.x)-.040f,p.y+.032f,.021f,.018f);
        return new Vector2(jaw,cheek)*front;
    }

    Vector3 Deform(Vector3 p,Vector2 w)
    {
        float drop=previousOpen*w.x,raise=previousSmile*w.y;
        p.x+=.0016f*raise*Sign(p.x);
        p.y+=.0042f*raise-.010f*drop;
        p.z+=.0026f*drop-.0018f*raise;
        return p;
    }

    Vector3 OnSkin(float x,float y,float offset)
    {
        float u=Clamp(x*1000+60,0,120),v=Clamp(y*1000+85,0,120);
        int i=Min((int)u,119),j=Min((int)v,119);
        float z=Lerp(Lerp(depth[i,j],depth[i+1,j],u-i),Lerp(depth[i,j+1],depth[i+1,j+1],u-i),v-j);
        var p=P(x,y,z);
        if(previousOpen>=0) p=Deform(p,Muscles(p));
        p.z-=offset;
        return p;
    }

    Color EyeColor(float u,float v)
    {
        float x=(u-.5f)*.048f,y=(v-.5f)*.024f;
        float r=Sqrt(x*x+y*y)/(Actor==3?.00656f:.00683f);
        // A cool limbal shadow fades to warm pink only at the canthi.
        Color c=Color.Lerp(Paint("F1E7DD"),Paint("9D8384"),.27f*G(r-1,0,.20f,1)+.067f*r*r);
        c=Color.Lerp(c,Paint("B87971"),.65f*SmoothStep(0,1,(Abs(x)-.0096f)/.0064f));
        // The centre of the globe catches cool daylight. The sclera darkens
        // above the iris and turns warmer towards the corner of the eye.
        float corner=SmoothStep(0,1,(Abs(x)-.0062f)*110);
        float shade=SmoothStep(0,1,(y+.0011f)*180);
        c=Color.Lerp(c,Paint("76616B"),.18f*corner+.25f*shade);
        c=Color.Lerp(c,Paint("E9ADA0"),corner*.17f*G(y+.0019f,0,.0012f,1));
        if(r<1)
        {
            float a=Atan2(y,x);
            Color inner=Paint(Actor==3?"21414B":Actor==2?"311C1E":Actor==1?"45251D":"492521");
            Color outer=Paint(Actor==3?"84A9A6":Actor==2?"96603E":Actor==1?"B17740":"BF8643");
            float ridge=.61f+.021f*Sin(23*a)+.017f*Cos(51*a);
            float fiber=.13f*Sin(43*a+3*r)+.12f*Cos(72*a-4*r)+.08f*Sin(19*a);
            fiber+=.14f*G(r-.58f,0,.095f,1)*(.7f+Sin(a*38));
            fiber+=.091f*Sin(91*a+7*r+2*Cos(17*a))+.16f*G(r-ridge,0,.028f,1);
            c=Color.Lerp(inner,outer,.48f-67*y+fiber-.21f*G(r-.58f,0,.069f,1));
            float rays=.55f+.29f*Cos(a*53+11*r)+.16f*Sin(93*a-19*r);
            c=Color.Lerp(c,outer,.40f*rays*G(r-.69f,0,.12f,1));
            // Broken radial crypts, a warm collarette and a cooler limbal ring.
            float collarette=.555f+.020f*Sin(a*13)+.018f*Cos(a*26);
            float crypt=.5f+.5f*Sin(33*a+14*r+1.8f*Sin(9*a));
            c=Color.Lerp(c,Paint("331F22"),.46f*crypt*G(r-.71f,0,.104f,1));
            c=Color.Lerp(c,Paint(Actor==3?"ADC7BE":"EDAD5C"),.29f*(1-crypt)*G(r-collarette,0,.051f,1));
            c=Color.Lerp(c,Paint("231A20"),SmoothStep(0,1,(r-.79f)*5));
            c=Color.Lerp(c,Paint("16131D"),SmoothStep(0,1,(.54f-r)*22));
        }
        c=Color.Lerp(c,Paint("422A32"),.47f*SmoothStep(0,1,(y-.00071f)*232));
        // A broad cool window reflection, one warm catchlight and a wet lower rim.
        c=Color.Lerp(c,Paint("B7DCE3"),.18f*G(x+.0017f,y-.0023f,.0047f,.0017f));
        // A broad, broken reflection of the studio window follows the cornea.
        float pane=G(x+.001f,y-.0031f,.0043f,.00096f);
        c=Color.Lerp(c,Paint("C2E6F4"),.18f*pane*(1-.78f*G(x+.0002f,0,.00036f,1)));
        float glint=G(x+.0024f,y-.0020f,.00103f,.00109f);
        float small=G(x+.00397f,y-.00151f,.00045f,.00041f);
        c=Color.Lerp(c,Color.white,Clamp01(1.87f*glint+.88f*small));
        c=Color.Lerp(c,Paint("FFE4B9"),.72f*G(x-.0034f,y+.0025f,.00081f,.00074f));
        return Color.Lerp(c,Paint("DBA461"),.21f*G(r-.75f,y+.0044f,.15f,.0016f));
    }

    Color LidColor(float u,float v)
    {
        bool top=u<.5f;
        float q=top?u*2:(1-u)*2;
        Color c;
        if(top)
        {
            c=Color.Lerp(Paint("D29A7E"),Paint("A85D4F"),.32f+.35f*G(v-.73f,0,.09f,1));
            c=Color.Lerp(c,Paint("F0BA93"),.32f*G(v-.45f,0,.17f,1));
            c=Color.Lerp(c,Paint("662D24"),.30f*G(v-.61f-.057f*Cos(PI*q),0,.046f,1));
            float lash=(Actor==1 || Actor==3?.092f:.132f)+q*.192f;
            float fan=Sin(72*q+4*v+1.4f*Sin(q*13));
            lash+=.113f*Pow(q,2)*Pow(Abs(fan),8);
            c=Color.Lerp(c,Paint("542727"),.23f*G(v-.48f-.085f*Sin(q*PI),q-.53f,.043f,.35f));
            c=Color.Lerp(c,Paint("301E22"),SmoothStep(0,1,(lash-v)*22)*SmoothStep(0,1,q*5));
        }
        else
        {
            c=Color.Lerp(Paint("E0A387"),Paint("F5BA9A"),.23f*G(v-.37f,0,.17f,1));
            c=Color.Lerp(c,Paint("99584C"),.63f*SmoothStep(0,1,(.24f-v)*7));
            c=Color.Lerp(c,Paint("FFD8C0"),.49f*G(v-.216f,q-.53f,.084f,.32f));
        }
        c=Color.Lerp(c,Paint(top?"C5846C":"D89D7E"),.56f*SmoothStep(0,1,(v-.75f)*4));
        if(Actor==1) c*=new Color(.81f,.70f,.61f);
        if(Actor==2) c*=new Color(1.04f,1.08f,1.075f);
        if(Actor==3) c*=new Color(.92f,.89f,.86f);
        return c;
    }

    Color BrowColor(float u,float v)
    {
        float flow=u-v*(.010f+.060f*u)+.006f*v*v;
        float strokes=.14f*Sin(274*flow)+.082f*Cos(163*flow)+.14f*PerlinNoise(87*flow,2*v);
        float fade=.53f*G(u,0,.117f,1)+.47f*Pow(Abs(2*v-1),3)+.25f*u*u*u;
        Color root=Paint(Actor==1?"251615":Actor==2?"281D22":Actor==3?"433A36":"392220");
        Color tip=Paint(Actor==1?"874C34":Actor==2?"A96A59":Actor==3?"CEAE94":"B4785B");
        return Color.Lerp(root,tip,
            .045f+strokes+fade);
    }

    void Eyes(int i,float blink,float gazeX,float gazeY,float lift,float smile,bool changed)
    {
        int s=2*i-1;
        var eye=eyes[i];
        var lid=lids[i];
        for(int j=0;j<=eye.cols;j++)
        {
            float u=(float)j/eye.cols;
            float b=Pow(Max(0,Sin(PI*u)),.69f);
            float x=.016f+.0305f*u;
            float line=-.00128f+.00138f*u+.00042f*u*u;
            float center=.0311f,aperture=1;
            if(Actor==1) {x=.0162f+.033f*u;center=.0325f;line-=.0011f*u;aperture=1.01f;}
            if(Actor==2) {x=.0168f+.0302f*u;center=.0315f;line+=.0012f*u-.0005f;aperture=.92f;}
            if(Actor==3) {x=.0178f+.031f*u;center=.0331f;line+=.0005f-.0022f*u*u;aperture=.89f;}
            aperture*=Actor==0 || Actor==2?1.092f:1.042f;
            // A smiling cheek lifts the outer corner slightly more than the inner one.
            line+=.00087f*smile*SmoothStep(0,1,(u-.24f)*1.3f);
            float low=line-aperture*b*(.00432f-.00102f*smile-.00105f*blink+.00172f*(u-.5f));
            float high=line+aperture*b*(.00526f+.17f*lift+.36f*gazeY-.00046f*smile+.0035f*(.5f-u));
            high=Lerp(high,low,blink);
            // Match the lids to the curved globe. Converge slightly for the
            // seated distance and leave the saccade shared by both eyes.
            float d=.00062f+.00347f*b;
            float irisX=s*(center-.00037f)+gazeX;
            float irisY=gazeY+.00047f+line*.32f;
            for(int k=0;k<=eye.rows;k++)
            {
                float v=(float)k/eye.rows;
                float y=Lerp(low,high,v);
                int index=k*(eye.cols+1)+j;
                eye.uv[index]=new Vector2(.5f+(s*x-irisX)/.048f,.5f+(y-irisY)/.024f);
                if(changed) eye.vertices[index]=OnSkin(s*x,y,d+.00091f*b*Sin(PI*v)*(1-blink));
            }
            if(!changed) continue;
            // One continuous ribbon folds over the cornea as the upper lid closes.
            // The first section keeps the lash line thin even at maximum blink.
            for(int k=0;k<=lid.rows;k++)
            {
                float v=(float)k/lid.rows;
                float edge=line+b*(.0123f+lift*.16f);
                float lash=Min(1,v*lid.rows);
                float upper=high+lash*.00113f*b+Max(0,(v*lid.rows-1)/(lid.rows-1))*(edge-high-.00113f*b);
                float wing=SmoothStep(0,1,(u-.61f)*2.56f)*Sin(PI*Min(1,v*2.5f));
                float lower=Lerp(low,line-.00792f*b,v);
                float radius=Lerp(d+.00016f,.00032f,v)+.00021f*b*Sin(v*PI);
                float rim=Lerp(d+.00016f,.00028f,v+.35f*v*(1-v));
                float sx=s*(x+.0028f*v*(2*u-1));
                int offset=k*(lid.cols+1);
                lid.vertices[offset+j]=OnSkin(sx+s*.0018f*wing,upper+.00137f*wing,radius+.0006f*wing);
                lid.vertices[offset+lid.cols-j]=OnSkin(sx,lower,rim);
            }
        }
        if(changed)
        {
            eye.Upload(true);
            lid.Upload();
        }
        else eye.mesh.uv=eye.uv;
    }

    void Brow(int i,float lift,float smile)
    {
        var g=brows[i];
        int s=2*i-1;
        for(int j=0;j<=g.cols;j++)
        {
            float u=(float)j/g.cols;
            float x=.0137f+.0425f*u;
            float arch=Sin(PI*(u-.132f*Sin(u*PI)));
            float h=.0148f+.0054f*arch-.0021f*u*u+.00038f*s+.00035f*smile;
            h+=s*.0011f*smile*arch+.00049f*Sin(7*u+s)*smile;
            h+=lift*(1-.56f*u)*(.94f+.15f*s);
            float width=.00597f*Pow(Max(0,1-u),.52f)*(.18f+.82f*Pow(SmoothStep(0,1,u*5.3f),.48f));
            width*=1+.039f*Sin(43*u+s)+.039f*Sin(77*u);
            if(Actor==1){width*=1.43f;h+=.0008f-.0028f*arch;x*=1.055f;}
            if(Actor==2){width*=.89f;h+=.0021f-.0013f*arch+.0025f*u;}
            if(Actor==3){width*=1.28f+.10f*Sin(53*u);h+=.0026f-.0014f*arch-.0021f*u;x*=1.06f;}
            for(int k=0;k<=g.rows;k++)
            {
                float v=(float)k/g.rows;
                g.vertices[j+k*(g.cols+1)]=OnSkin(s*(x+.00086f*(v-.5f)),h+width*(v-.5f),.00063f+.00027f*Sin(v*PI));
            }
        }
        g.Upload();
    }

    Color LipColor(float u,float v,bool lower)
    {
        float x=Abs(u-.5f)*2;
        Color tint=Actor switch
        {
            1=>Paint(lower?"B76D59":"914F43"),
            2=>Paint(lower?"D77A75":"BD5A59"),
            3=>Paint(lower?"BE7966":"A55E51"),
            _=>Paint(lower?"D77D6E":"BB6154")
        };
        float texture=.025f*Sin(197*u+3*v)+.012f*Sin(327*u-4*v);
        texture+=.019f*Sin(143*u+.81f*Sin(8*v)+.77f*Sin(36*u))*Sin(PI*v);
        var c=Color.Lerp(Paint(Actor==1?"643734":"883F3D"),tint,.14f+.84f*SmoothStep(0,1,v*3.1f)+texture);
        c=Color.Lerp(c,Paint(ExaminerTone),.72f*SmoothStep(0,1,(v-.66f)*3.1f));
        if(lower) c=Color.Lerp(c,Paint("FFD4B9"),.32f*G(x-.19f,v-.46f,.32f,.139f));
        return Color.Lerp(c,Paint("783B37"),.28f*x*x);
    }

    static Color MouthColor(float u,float v)
    {
        float x=Abs(u-.5f)*2;
        Color c=Color.Lerp(Paint("451F24"),Paint("AD5752"),.68f*G(x,v-.09f,.49f,.24f));
        // A curved dental arch with a softly scalloped edge and darkened corners.
        float split=Abs(Cos(PI*x*(3.68f+.81f*x)));
        float edge=.58f+.17f*x*x+.032f*Pow(split,6);
        float groove=Pow(split,36);
        Color enamel=Color.Lerp(Paint("FFF3E3"),Paint("9C675B"),.48f*SmoothStep(0,1,(v-.80f)*5)
            +.215f*groove+.47f*x*x+.055f*G(v-.74f,0,.054f,1)*split);
        return Color.Lerp(c,enamel,SmoothStep(0,1,(v-edge)*32)*SmoothStep(0,1,(.94f-x)*4));
    }

    void Articulate(float open,float smile)
    {
        // A coarse second cue from the voice signal. More high-frequency energy
        // spreads the lips, while sustained low vowels round and project them.
        float target=0;
        if(voice && voice.isPlaying && open>.02f)
        {
            float power=0,difference=0;
            for(int i=1;i<samples.Length;i++)
            {
                float d=samples[i]-samples[i-1];
                difference+=d*d;
                power+=samples[i]*samples[i];
            }
            if(power>.00001f) target=1-SmoothStep(0,1,(Sqrt(difference/power)-.05f)*7);
        }
        rounding=Lerp(rounding,target,.42f);
        float purse=rounding*Min(1,open*2);
        if(Abs(open-previousOpen)<.004f && Abs(smile-previousSmile)<.005f && Abs(purse-lastRounding)<.015f) return;
        if(Abs(open-previousOpen)>=.004f || Abs(smile-previousSmile)>=.005f)
        {
            previousOpen=open;
            previousSmile=smile;
            // This broad deformation retains the neutral normals and padded bounds.
            MoveSkin();
        }
        lastRounding=purse;
        for(int j=0;j<=mouth.cols;j++)
        {
            float u=2f*j/mouth.cols-1,b=1-u*u;
            float x=u*(.0232f+.0045f*smile-.0053f*purse+.0007f*open);
            if(Actor==1) x*=1.105f;
            if(Actor==2) x*=.94f;
            if(Actor==3) x*=1.045f;
            float curve=Actor==3?.83f:Actor==1?.90f:1;
            float line=-.0622f+(.00085f+.0038f*smile-.00135f*open)*curve*u*u
                +.00062f*smile*u*(Actor==2?-1:1)-.00039f*G(u,0,.20f,1);
            // Separate the rounded corners of the opening from the vermilion
            // border. Both still converge on the same pair of moving points.
            float gap=Pow(b,.80f)*SmoothStep(0,1,b*5.2f);
            float top=line+(.0042f*open+.0014f*smile*smile+.00032f*G(Abs(u)-.34f,0,.23f,1))*gap;
            float bottom=line-(.00027f+.0069f*open+.00165f*smile*smile)*gap;
            float outline=Pow(b,.79f);
            float upperWidth=outline*(.00465f+.0013f*G(Abs(u)-.26f,0,.17f,1)-.00061f*smile);
            float lowerWidth=outline*(.00685f-.0013f*open-.0012f*smile)*(1-.28f*u*u);
            float fullness=Actor==1?1.27f:Actor==3?.81f:1;
            upperWidth*=fullness;
            lowerWidth*=fullness;
            // Avoid sampling the enamel from lower mip levels through closed lips.
            float expose=SmoothStep(0,1,(open+.49f*smile-.115f)*3.5f);
            for(int k=0;k<=mouth.rows;k++)
            {
                float v=(float)k/mouth.rows;
                int idx=j+k*(mouth.cols+1);
                // Tuck the mouth just behind both lip rims, including when viewed
                // from below. The overlap stays inside the corner at every vowel.
                float overlap=.00052f*b;
                mouth.vertices[idx]=OnSkin(x,Lerp(bottom-overlap,top+overlap,v),.00070f);
                mouth.uv[idx]=new Vector2((1+u)*.5f,Lerp(.068f+.15f*smile*smile*(1-open),.345f+.655f*expose,v));
                float furrow=b*Sin(PI*v)*(.000077f*Cos(68*u+.59f*Sin(6*v))+.000043f*Sin(43*u));
                float d=.00061f+furrow+b*((.00102f+.0028f*purse)*(1-v)+.00104f*Sin(PI*v)-.00033f*v);
                float seal=.000115f*b*(1-v)*(1-expose);
                lipsTop.vertices[idx]=OnSkin(x,top+v*upperWidth-seal,d);
                lipsBottom.vertices[idx]=OnSkin(x,bottom-v*lowerWidth+seal,d+.00031f*b*Sin(PI*v));
            }
        }
        mouth.Upload(true);
        lipsTop.Upload();
        lipsBottom.Upload();
    }

    void Expression(float blink,float gazeX,float gazeY,float lift,float open,float smile)
    {
        blink=SmoothStep(0,1,blink);
        open=Clamp01(open);
        smile=Clamp01(smile);
        bool browsChanged=Abs(lift-previousLift)>.00009f || Abs(smile-previousSmile)>.005f;
        bool lidsChanged=browsChanged || Abs(blink-previousBlink)>.002f || Abs(gazeY-previousLidY)>.00018f;
        bool eyesChanged=lidsChanged || Abs(gazeX-previousX)>.00004f || Abs(gazeY-previousY)>.00004f;
        Articulate(open,smile);
        for(int i=0;i<2;i++)
        {
            if(eyesChanged) Eyes(i,blink,gazeX,gazeY,lift,smile,lidsChanged);
            if(browsChanged) Brow(i,lift,smile);
        }
        if(browsChanged) previousLift=lift;
        if(lidsChanged)
        {
            previousBlink=blink;
            previousLidY=gazeY;
        }
        if(eyesChanged)
        {
            previousX=gazeX;
            previousY=gazeY;
        }
    }

    const float PartAngle=.36f;
    static float Flow(float u,float v)
    {
        float a=(u-.5f)*2*PI;
        return v+.044f*Sin(3*a-5*v)*(1-v)+.024f*Sin(a+7*v);
    }
    static Color Chestnut(float u,float v)
    {
        float t=Flow(u,v);
        float wave=Sin(57*t+.72f*Sin(24*t));
        float strands=.075f*Sin(468*t+8*u)+.055f*Sin(817*t+17*u)+.043f*Sin(279*t-31*u);
        float sheen=.34f+.13f*wave+strands+.16f*Cos(16*t-5*u)+.20f*PerlinNoise(6*u,143*t);
        Color c=Color.Lerp(Paint("301D1F"),Paint("804B37"),sheen);
        c=Color.Lerp(c,Paint("27191A"),.6f*G(u-.50f,v-.13f,.005f,.40f)+.4f*G(v,0,.08f,1));
        return Color.Lerp(c,Paint("B76540"),.14f*G(v-.37f+.08f*Cos(11*u),0,.097f,1));
    }
    static Vector3 Scalp(float u,float v)
    {
        float a=PartAngle+(u-.5f)*2*PI;
        float edge=.002f+.057f*Cos(a)+.006f*Cos(2*a)+.007f*Sin(2*a)
            -.010f*G(a+.37f,0,.52f,1)-.002f*G(a-.12f,0,.16f,1);
        float b=Lerp(Asin(edge/.129f),.5f*PI,v);
        float t=Flow(u,v);
        float lift=.00114f*Sin(57*t+.72f*Sin(24*t))
            +.00032f*Sin(191*t+2*Sin(7*a))+.00012f*Cos(465*t+3*a)
            +.0094f*G(a+.61f,v-.30f,.80f,.31f)
            -.0044f*G(a-PartAngle,v-.13f,.065f,.41f);
        lift*=1-SmoothStep(0,1,(v-.67f)*3);
        float side=.084f-.005f*G(Cos(a),v,.39f,.21f);
        return P((side+lift)*Sin(a)*Cos(b)-.0048f*Sin(b)*Sin(b),
                 (.129f+lift)*Sin(b),.085f-(.102f+lift)*Cos(a)*Cos(b));
    }

    void Hair(Transform t)
    {
        var chestnut=Painted("Brushed chestnut",384,512,Chestnut);
        chestnut.SetFloat("_Smoothness",.31f);
        Scalable(t,"Side part",chestnut,128,60,Scalp,640,296,true);
        Surface(t,"Hairline",hair,128,5,(u,v)=>{
            var edge=Scalp(u,0);
            var root=P(edge.x*.72f,edge.y+.008f,Lerp(.078f,edge.z,.67f));
            var p=Vector3.Lerp(root,edge,v);
            p.y-=.003f*Sin(v*PI);
            return p;
        },false,true);
        // A loose front lock sweeps off the part and tucks back above the ear.
        // Use wide, tapered sections with individual fine wisps at the silhouette.
        for(int s=-1;s<=1;s+=2)
        {
            Vector3 Lock(float q,float v)
            {
                float f=Sin(q*PI);
                float u=.5f+s*q*(s<0?.35f:.25f);
                var p=Scalp(u,.01f+q*q*.11f+v*.19f*f);
                float a=PartAngle+(u-.5f)*2*PI;
                float comb=.00028f*Sin(41*v+4*q+.68f*Sin(11*q))*Sin(PI*v);
                float volume=(.0027f+comb+.0061f*Sin(v*PI)+.00047f*Sin(22*v+q*4))*f-.0016f;
                p+=P(Sin(a),0,-Cos(a))*volume;
                p.y-=(s<0?.014f:.006f)*f*(1-v);
                return p;
            }
            var fringe=Surface(t,"Swept fringe",chestnut,56,24,Lock,s<0);
            for(int i=0;i<fringe.uv.Length;i++)
            {
                var uv=fringe.uv[i];
                fringe.uv[i]=new Vector2(.50f+s*uv.x*.32f,.17f+uv.y*.24f+.12f*uv.x);
            }
            fringe.mesh.uv=fringe.uv;
            Sweep(t,"Loose strand",hair,q=>Lock(q,0)-Vector3.up*.00035f*Sin(q*PI),q=>.00116f*Sin(PI*q),32,5);
            for(int j=0;j<3;j++)
            {
                float k=j;
                Sweep(t,"Soft temple lock",chestnut,q=>{
                    float arc=Sin(q*PI);
                    return P(s*(.061f+.012f*q-.0047f*arc+.0014f*k+.0026f*Sin(6*q+k*.47f)),
                        .043f-(.077f+.006f*k)*q,.027f+.025f*q-.021f*arc+.0045f*k);
                },q=>(.0024f-.0008f*k)*Pow(1-q,.66f),25,6);
            }
            Sweep(t,"Temple",hair,q=>P(s*(.064f+.008f*Sin(q*2.4f)),.044f-.071f*q,
                .032f+.023f*q-.006f*Sin(PI*q)),q=>.0052f*Pow(1-q,.70f),18);
            Sweep(t,"Tendril",hair,q=>P(s*(.066f+.0063f*Sin(q*3)),.033f-.064f*q,
                .026f+.021f*q+.002f*Sin(PI*q)),q=>.0016f*Sin(PI*q),18,5);
        }
        Oval(t,"Chignon",chestnut,P(.003f,.023f,.181f),P(.062f,.059f,.061f),28);
        for(int i=0;i<9;i++)
        {
            float a=i*2*PI/9;
            Sweep(t,"Twist",hair,q=>{
                float b=q*PI-.6f;
                return P(.003f+.060f*Cos(b)*Sin(a+q),.023f+.057f*Cos(b)*Cos(a+q),.18f+.060f*Sin(b));
            },q=>.004f*Sin(q*PI));
        }
    }
}
