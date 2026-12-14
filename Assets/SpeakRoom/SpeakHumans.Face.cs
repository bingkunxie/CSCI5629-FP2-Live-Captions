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
        float inset=SmoothStep(0,1,(y-.047f)/.031f);
        p.x*=1-.24f*inset;
        p.y=Lerp(p.y,.080f,.19f*inset);
        p.z=Lerp(p.z,.080f,.19f*inset);
        if(Actor!=0)
        {
            float jaw=G(0,y+.076f,1,.031f);
            float cheek=G(0,y+.032f,1,.021f);
            if(Actor==1) p.x*=1.025f+.146f*jaw+.026f*cheek;
            if(Actor==2) p.x*=.98f-.079f*jaw+.038f*cheek;
            if(Actor==3) p.x*=1.04f+.195f*jaw;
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
            +.0060f*G(a-.041f,y+.023f,.025f,.020f)
            -.0050f*G(a-.031f,y,.020f,.012f)
            +.0035f*G(a-.028f,y-.014f,.024f,.010f)
            +.0060f*G(x,y+.060f,.031f,.024f)
            -.0010f*G(a-.019f+.51f*(y+.044f),y+.052f,.0048f,.014f)
            -.0016f*G(x,y+.076f,.018f,.005f)
            +.0042f*G(x,y+.090f,.024f,.012f)
            // Bridge, tip, alae, columella and the two ridges of the philtrum.
            +.0108f*G(x,y+.018f,.0105f,.030f)
            +.0129f*G(x,y+.033f,.011f,.010f)
            +.0082f*G(a-.0114f,y+.0375f,.0060f,.0063f)
            +.0035f*G(x,y+.041f,.0040f,.0048f)
            +.0014f*G(a-.004f,y+.051f,.0032f,.0075f);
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
        c=Color.Lerp(c,Paint("B54E48"),.32f*G(x-.046f,y+.030f,.024f,.018f)+.23f*G(x,y+.035f,.015f,.011f));
        c=Color.Lerp(c,Paint("864035"),.42f*G(x-.031f,y-.005f,.022f,.011f)+.38f*G(x,y+.043f,.015f,.004f)
            +.13f*G(x-.031f,y+.010f,.018f,.003f)+.20f*G(x,y+.074f,.013f,.0034f)
            +.20f*G(x-.024f,y+.059f,.0046f,.0037f)
            +.11f*G(x-.019f+.51f*(y+.044f),y+.052f,.0048f,.014f));
        c=Color.Lerp(c,Paint("FFCFAC"),.30f*G(x,y+.015f,.005f,.024f)+.38f*G(x-.046f,y+.016f,.015f,.006f)
            +.32f*G(x-.034f,y-.014f,.019f,.004f)+.30f*G(x,y+.031f,.006f,.003f));
        float shadow=.046f+.010f*Sin(5*u-1.9f)-.015f*Pow(x/.075f,2);
        c=Color.Lerp(c,Paint("995941"),.25f*SmoothStep(0,1,(y-shadow)/.017f));
        float tone=.026f*(PerlinNoise(57*u,82*v)-.5f)+.017f*(PerlinNoise(12*u,17*v)-.5f);
        if(Actor!=0) c=PortraitColor(c,x,y,u,v);
        return new Color(c.r+tone,c.g+tone,c.b+tone);
    }

    Transform face;
    Grid visage,lipsTop,lipsBottom,mouth;
    readonly Grid[] eyes=new Grid[2],lids=new Grid[2],brows=new Grid[2];
    readonly List<(int index,Vector3 neutral,Vector2 weights)> movingSkin=new(2300);
    Material skin,hair,gold;
    float previousLift=-1,previousOpen=-1,previousSmile=-1,previousBlink=-1;
    float previousX,previousY,previousLidY,rounding,lastRounding;

    void MakeHead(Transform neck)
    {
        face=Joint(neck,"Eye line",P(0,.086f,-.065f));
        var rigid=Joint(face,"Portrait");
        Sculpt();
        var iris=Painted("Dark amber iris",256,128,EyeColor);
        var lidsMat=Painted("Eyelids",256,64,LidColor);
        var browMat=Painted("Brows",128,32,BrowColor);
        for(int i=0;i<2;i++)
        {
            int s=i*2-1;
            Oval(rigid,"Ear",skin,P(s*.071f,-.016f,.073f),P(.012f,.030f,.015f));
            Oval(rigid,"Concha",Dye("B66552"),P(s*.076f,-.015f,.064f),P(.006f,.018f,.006f));
            if(Actor==0)
            {
                Oval(rigid,"Earring",gold,P(s*.076f,-.040f,.060f),Vector3.one*.0045f);
                Oval(rigid,"Pearl",Dye("FFF1CF",.47f),P(s*.076f,-.048f,.060f),P(.0046f,.0063f,.0046f));
            }
            else if(Actor==2) Oval(rigid,"Gold stud",gold,P(s*.075f,-.040f,.058f),Vector3.one*.004f);
            float nose=Actor==1?1.28f:Actor==2?.87f:Actor==3?1.12f:1;
            float baseY=Actor==3?-.0437f:Actor==2?-.0402f:-.0417f;
            Sweep(rigid,"Nostril",Dye(Actor==1?"502621":"683329"),t=>OnSkin(s*nose*(.0047f+t*.0076f),baseY+.0013f*Sin(t*PI)+.0005f*t,.00076f),
                t=>.00129f*Sin(t*PI));
            eyes[i]=Surface(face,"Eye",iris,24,6,null,s<0);
            lids[i]=Surface(face,"Eyelids",lidsMat,48,7,null,s<0);
            brows[i]=Surface(face,"Brow",browMat,24,3,null,s<0);
        }
        lipsTop=Surface(face,"Upper lip",Painted("Rose",96,32,(u,v)=>LipColor(u,v,false)),32,5);
        lipsBottom=Surface(face,"Lower lip",Painted("Coral",96,32,(u,v)=>LipColor(u,v,true)),32,5,null,true);
        mouth=Surface(face,"Mouth",Painted("Smile",192,96,MouthColor),32,5);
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
        visage=Surface(face,"Face",Painted("Complexion",256,256,Complexion),100,92,(u,v)=>{
            // Concentrate the horizontal samples on the central facial features.
            float a=(u-.5f)*2*PI;
            a-=.58f*Sin(a);
            float h=2*v-1;
            float y=.008f+Sign(h)*(Abs(h)>.84f?.115f-.390625f*(1-Abs(h))*(1-Abs(h)):.125f*Abs(h));
            var p=Profile(y);
            float x=Sin(a)*p.x;
            return P(x,y,Cos(a)>0?FaceZ(x,y,p):(p.z+p.y-(p.z-p.y)*Cos(a))*.5f);
        },false,true);
        for(int k=0;k<visage.vertices.Length;k++)
        {
            var p=visage.vertices[k];
            visage.uv[k]=new Vector2(.5f+p.x/.16f,(p.y+.107f)/.23f);
            var w=Muscles(p);
            if(w.x+w.y>.001f) movingSkin.Add((k,p,w));
        }
        var mesh=visage.mesh;
        mesh.MarkDynamic();
        mesh.uv=visage.uv;
        var bounds=mesh.bounds;
        bounds.Expand(.024f);
        mesh.bounds=bounds;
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
        p.y+=.0036f*raise-.009f*drop;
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
        float r=Sqrt(x*x+y*y)/.0067f,a=Atan2(y,x);
        Color c=Color.Lerp(Paint("E8DBCE"),Paint("A76F63"),Clamp01((r-.89f)*.45f));
        if(r<1)
        {
            Color inner=Paint(Actor==3?"263E44":Actor==2?"25171C":Actor==1?"41261B":"3F2420");
            Color outer=Paint(Actor==3?"7CA1A0":Actor==2?"734332":Actor==1?"996037":"B07942");
            c=Color.Lerp(inner,outer,.43f-55*y+.08f*Sin(47*a)+.13f*Sin(91*a+5*r));
            c=Color.Lerp(c,Paint("26191A"),SmoothStep(0,1,(r-.76f)*5));
            c=Color.Lerp(c,Paint("161216"),SmoothStep(0,1,(.57f-r)*15));
        }
        c=Color.Lerp(c,Paint("48272A"),.41f*SmoothStep(0,1,(y-.001f)*230));
        c=Color.Lerp(c,Color.white,Clamp01(1.65f*G(x+.002f,y-.0021f,.00118f,.00125f)));
        return Color.Lerp(c,Paint("FFF4D3"),.85f*G(x-.0025f,y+.0021f,.00066f,.00067f));
    }

    Color LidColor(float u,float v)
    {
        bool top=u<.5f;
        float q=top?u*2:(1-u)*2;
        Color c;
        if(top)
        {
            c=Color.Lerp(Paint("D29A7E"),Paint("A85D4F"),.42f+.47f*G(v-.73f,0,.10f,1));
            c=Color.Lerp(c,Paint("F0BA93"),.32f*G(v-.45f,0,.17f,1));
            float lash=.14f+q*.20f;
            c=Color.Lerp(c,Paint("301E22"),SmoothStep(0,1,(lash-v)*22)*SmoothStep(0,1,q*5));
        }
        else
        {
            c=Color.Lerp(Paint("D9997C"),Paint("F8C3A3"),.36f*G(v-.42f,0,.18f,1));
            c=Color.Lerp(c,Paint("99584C"),.52f*SmoothStep(0,1,(.22f-v)*7));
        }
        c=Color.Lerp(c,Paint(top?"BE7D65":"D49477"),.56f*SmoothStep(0,1,(v-.75f)*4));
        if(Actor==1) c*=new Color(.81f,.70f,.61f);
        if(Actor==2) c*=new Color(1.04f,1.08f,1.075f);
        if(Actor==3) c*=new Color(.92f,.89f,.86f);
        return c;
    }

    Color BrowColor(float u,float v)
    {
        float strokes=.08f*Sin(247*u-6*v-6*u*v)+.07f*Cos(126*u-7*v);
        Color root=Paint(Actor==1?"251615":Actor==2?"281D22":Actor==3?"514843":"412625");
        Color tip=Paint(Actor==1?"874C34":Actor==2?"A96A59":Actor==3?"D4BC9E":"AE6D52");
        return Color.Lerp(root,tip,
            .11f+strokes+.55f*G(u,0,.16f,1)+.21f*Abs(2*v-1));
    }

    void Eyes(int i,float blink,float gazeX,float gazeY,float lift,float smile,bool changed)
    {
        int s=2*i-1;
        var eye=eyes[i];
        var lid=lids[i];
        for(int j=0;j<=eye.cols;j++)
        {
            float u=(float)j/eye.cols;
            float b=Pow(Max(0,Sin(PI*u)),.81f);
            float x=.016f+.0305f*u;
            float line=-.0012f+.00185f*u+.00055f*u*u;
            float center=.0309f,aperture=1;
            if(Actor==1) {x=.0162f+.033f*u;center=.0325f;line-=.0011f*u;aperture=1.06f;}
            if(Actor==2) {x=.0168f+.0302f*u;center=.0315f;line+=.0012f*u-.0005f;aperture=.92f;}
            if(Actor==3) {x=.0178f+.031f*u;center=.0331f;line+=.0005f-.0022f*u*u;aperture=.89f;}
            float low=line-aperture*b*(.0045f-.0016f*smile-.00125f*blink+.0011f*(u-.5f));
            float high=line+aperture*b*(.00455f+.18f*lift+.3f*gazeY-.0008f*smile+.0023f*(.5f-u));
            high=Lerp(high,low,blink);
            float d=.00062f+.0020f*b;
            for(int k=0;k<=eye.rows;k++)
            {
                float v=(float)k/eye.rows;
                float y=Lerp(low,high,v);
                int index=k*(eye.cols+1)+j;
                eye.uv[index]=new Vector2(.5f+(s*(x-center)-gazeX)/.048f,.5f+(y-gazeY-.0003f)/.024f);
                if(changed) eye.vertices[index]=OnSkin(s*x,y,d+.00062f*b*Sin(PI*v)*(1-blink));
            }
            if(!changed) continue;
            // One continuous ribbon folds over the cornea as the upper lid closes.
            // The first section keeps the lash line thin even at maximum blink.
            for(int k=0;k<=lid.rows;k++)
            {
                float v=(float)k/lid.rows;
                float edge=line+b*(.0114f+lift*.16f);
                float upper=high+Min(1,v*7)*.00098f*b+Max(0,(v*7-1)/6)*(edge-high-.00098f*b);
                float lower=Lerp(low,line-.0076f*b,v);
                float radius=Lerp(d+.00027f,.00042f,v)+.00052f*b*Sin(v*PI);
                float sx=s*(x+.0028f*v*(2*u-1));
                int offset=k*(lid.cols+1);
                lid.vertices[offset+j]=OnSkin(sx,upper,radius);
                lid.vertices[offset+lid.cols-j]=OnSkin(sx,lower,radius);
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
            float arch=Sin(PI*(u-.10f*Sin(u*PI)));
            float h=.0154f+.0051f*arch-.0024f*u*u+.0005f*s+.0003f*smile;
            h+=lift*(1-.56f*u)*(.94f+.15f*s);
            float width=.0057f*Pow(Max(0,1-u),.42f)*(.36f+.64f*SmoothStep(0,1,u*7));
            if(Actor==1){width*=1.43f;h+=.0008f-.0028f*arch;x*=1.055f;}
            if(Actor==2){width*=.89f;h+=.0015f-.0013f*arch+.0025f*u;}
            if(Actor==3){width*=1.28f+.10f*Sin(53*u);h+=.0019f-.0014f*arch-.0021f*u;x*=1.06f;}
            for(int k=0;k<=g.rows;k++)
            {
                float v=(float)k/g.rows;
                g.vertices[j+k*(g.cols+1)]=OnSkin(s*x,h+width*(v-.5f),.00078f+.00046f*Sin(v*PI));
            }
        }
        g.Upload();
    }

    Color LipColor(float u,float v,bool lower)
    {
        float x=Abs(u-.5f)*2;
        Color c=Color.Lerp(Paint("903F40"),Paint(lower?"D5756C":"B95951"),SmoothStep(0,1,v*3.7f));
        c=Color.Lerp(c,Paint("E5987D"),.66f*SmoothStep(0,1,(v-.72f)*3.7f));
        if(lower) c=Color.Lerp(c,Paint("F6BDA7"),.45f*G(x-.18f,v-.46f,.30f,.15f));
        if(Actor==1) c=Color.Lerp(c,Paint("8E503E"),.41f)*new Color(.88f,.94f,.86f);
        if(Actor==2) c*=new Color(.98f,.89f,.98f);
        if(Actor==3) c=Color.Lerp(c,Paint("AD6D59"),.55f);
        return Color.Lerp(c,Paint("783432"),x*x*.52f);
    }

    static Color MouthColor(float u,float v)
    {
        float x=Abs(u-.5f)*2;
        Color c=Color.Lerp(Paint("391823"),Paint("A95353"),.74f*G(x,v-.09f,.49f,.24f));
        // A curved dental arch with a softly scalloped edge and darkened corners.
        float edge=.61f+.22f*x*x+.041f*Pow(Abs(Cos(5*PI*x)),6);
        float groove=Pow(Abs(Cos(5*PI*x)),42);
        Color enamel=Color.Lerp(Paint("FBEBD9"),Paint("A36653"),.50f*SmoothStep(0,1,(v-.75f)*4)+.28f*groove+.20f*x*x);
        return Color.Lerp(c,enamel,SmoothStep(0,1,(v-edge)*40)*SmoothStep(0,1,(.84f-x)*4));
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
            foreach(var p in movingSkin) visage.vertices[p.index]=Deform(p.neutral,p.weights);
            visage.mesh.SetVertices(visage.vertices,0,visage.vertices.Length,
                UnityEngine.Rendering.MeshUpdateFlags.DontRecalculateBounds);
        }
        lastRounding=purse;
        for(int j=0;j<=mouth.cols;j++)
        {
            float u=2f*j/mouth.cols-1,b=1-u*u;
            float x=u*(.0238f+.0055f*smile-.0055f*purse+.001f*open);
            if(Actor==1) x*=1.12f;
            if(Actor==2) x*=.94f;
            if(Actor==3) x*=1.06f;
            float line=-.0625f+(.0021f+.0048f*smile-.0016f*open)*u*u*(1+.3f*b)+.00055f*smile*u;
            float top=line+(.0044f*open+.00165f*smile*smile+.00062f*G(Abs(u)-.34f,0,.22f,1))*b;
            float bottom=line-(.00058f+.0058f*open+.0034f*smile*smile)*b;
            float upperWidth=b*(.0043f+.0019f*G(Abs(u)-.27f,0,.19f,1)-.00086f*smile);
            float lowerWidth=b*(.0064f-.0014f*open-.0011f*smile);
            float fullness=Actor==1?1.29f:Actor==3?.78f:1;
            upperWidth*=fullness;
            lowerWidth*=fullness;
            float expose=SmoothStep(0,1,(open+.53f*smile-.14f)*4);
            for(int k=0;k<=mouth.rows;k++)
            {
                float v=(float)k/mouth.rows;
                int idx=j+k*(mouth.cols+1);
                mouth.vertices[idx]=OnSkin(x,Lerp(bottom,top,v),.00070f);
                mouth.uv[idx]=new Vector2((1+u)*.5f,Lerp(.10f+.30f*smile*smile*(1-open),.48f+.52f*expose,v));
                float d=.00081f+b*((.0011f+.0029f*purse)*(1-v)+.00092f*Sin(PI*v)-.00036f*v);
                lipsTop.vertices[idx]=OnSkin(x,top+v*upperWidth,d);
                lipsBottom.vertices[idx]=OnSkin(x,bottom-v*lowerWidth,d+.00045f*b*Sin(PI*v));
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
        float sheen=.38f+.17f*wave+strands+.18f*Cos(16*t-5*u);
        Color c=Color.Lerp(Paint("2F1D1D"),Paint("774635"),sheen);
        c=Color.Lerp(c,Paint("27191A"),.6f*G(u-.50f,v-.13f,.005f,.40f)+.4f*G(v,0,.08f,1));
        return Color.Lerp(c,Paint("A25938"),.11f*G(v-.39f,0,.10f,1));
    }
    static Vector3 Scalp(float u,float v)
    {
        float a=PartAngle+(u-.5f)*2*PI;
        float edge=.002f+.057f*Cos(a)+.006f*Cos(2*a)+.007f*Sin(2*a)
            -.008f*G(a+.37f,0,.50f,1);
        float b=Lerp(Asin(edge/.132f),.5f*PI,v);
        float t=Flow(u,v);
        float lift=.0014f*Sin(57*t+.72f*Sin(24*t))
            +.008f*G(a+.61f,v-.30f,.80f,.31f)
            -.0044f*G(a-PartAngle,v-.13f,.065f,.41f);
        lift*=1-SmoothStep(0,1,(v-.67f)*3);
        float side=.084f-.006f*G(Cos(a),v,.39f,.21f);
        return P((side+lift)*Sin(a)*Cos(b)-.0048f*Sin(b)*Sin(b),
                 (.132f+lift)*Sin(b),.085f-(.102f+lift)*Cos(a)*Cos(b));
    }

    void Hair(Transform t)
    {
        var chestnut=Painted("Brushed chestnut",256,384,Chestnut);
        chestnut.SetFloat("_Smoothness",.31f);
        Surface(t,"Side part",chestnut,96,48,Scalp,false,true);
        Surface(t,"Hairline",hair,96,4,(u,v)=>{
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
                float volume=(.0021f+.0054f*Sin(v*PI))*f-.0016f;
                p+=P(Sin(a),0,-Cos(a))*volume;
                p.y-=(s<0?.011f:.006f)*f*(1-v);
                return p;
            }
            Surface(t,"Swept fringe",chestnut,36,12,Lock,s<0);
            Sweep(t,"Loose strand",hair,q=>Lock(q,0)-Vector3.up*.00035f*Sin(q*PI),q=>.00125f*Sin(PI*q),32,5);
            Sweep(t,"Temple",hair,q=>P(s*(.064f+.008f*Sin(q*2.4f)),.049f-.078f*q,
                .029f+.026f*q-.006f*Sin(PI*q)),q=>.0052f*Pow(1-q,.70f),18);
            Sweep(t,"Tendril",hair,q=>P(s*(.067f+.0065f*Sin(q*3)),.035f-.065f*q,
                .029f+.021f*q+.003f*Sin(PI*q)),q=>.0016f*Sin(PI*q),18,5);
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
