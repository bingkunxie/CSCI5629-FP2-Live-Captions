using UnityEngine;
using static UnityEngine.Mathf;

public partial class SpeakHumans
{
    // Cross-sections at 10 mm intervals, from chin to crown.
    static readonly Vector4[] skull={
        new(0,-6,4),new(29,-7,34),new(44,-5,66),new(54,-5,92),
        new(61,-5,118),new(65,-4,140),new(68,-3,155),new(70,-2,166),
        new(72,-1,174),new(73,0,179),new(73,0,182),new(73,0,184),
        new(74,-2,185),new(75,-3,184),new(76,-3,181),new(76,-2,177),
        new(75,0,171),new(73,3,164),new(70,8,156),new(65,15,147),
        new(57,24,136),new(45,36,123),new(28,53,107),new(0,80,80)
    };
    static Vector4 Profile(float y)=>.001f*Spline(skull,(y+.11f)/.23f);
    static float G(float x,float y,float w,float h) => Exp(-x*x/(w*w)-y*y/(h*h));
    static float FaceZ(float x,float y,Vector4 p)
    {
        float a=Abs(x),q=Min(1,a/Max(.00001f,p.x));
        float round=Sqrt(1-q*q);
        float z=p.y+(p.z-p.y)*.5f*(1-round);
        // Flatten the facial plane, model the sockets, malar bones, muzzle and nasal bridge.
        float relief=.013f*q*q
            +.005f*G(a-.041f,y+.022f,.023f,.019f)
            -.005f*G(a-.031f,y,.021f,.013f)
            +.003f*G(a-.028f,y-.016f,.025f,.009f)
            +.006f*G(x,y+.064f,.030f,.022f)
            +.004f*G(x,y+.094f,.020f,.012f)
            +.012f*G(x,y+.021f,.009f,.032f)
            +.014f*G(x,y+.034f,.010f,.010f)
            +.009f*G(a-.010f,y+.039f,.006f,.006f)
            +.002f*G(a-.004f,y+.050f,.003f,.007f);
        return z-relief*round;
    }
    static Vector3 F(float x,float y,float off=0)=>P(x,y,FaceZ(x,y,Profile(y))-off);
    static Color Complexion(float u,float v)
    {
        float x=Abs((u-.5f)*.16f),y=v*.23f-.11f;
        Color c=Paint("DDA27E");
        c=Color.Lerp(c,Paint("B77155"),.36f*Pow(x/.08f,2)+.32f*G(x,y+.11f,.075f,.013f));
        c=Color.Lerp(c,Paint("F2BD95"),.52f*G(x,y-.035f,.045f,.039f)+.4f*G(x,y+.091f,.018f,.012f));
        c=Color.Lerp(c,Paint("D7645D"),.48f*G(x-.044f,y+.026f,.021f,.013f)+.31f*G(x,y+.035f,.014f,.011f));
        c=Color.Lerp(c,Paint("8D453B"),.45f*G(x-.032f,y-.005f,.021f,.011f)+.44f*G(x,y+.043f,.016f,.004f));
        return Color.Lerp(c,Paint("FFCDAB"),.42f*G(x,y+.015f,.005f,.024f)+.32f*G(x-.046f,y+.014f,.014f,.006f));
    }
    static Color EyeColor(float u,float v)
    {
        float x=(u-.5f)*.050f,y=(v-.5f)*.025f;
        float r=Sqrt(x*x+y*y)/.00745f,a=Atan2(y,x);
        Color c=Color.Lerp(Paint("FAF5ED"),Paint("CB9689"),Clamp01((r-.95f)*.53f));
        if(r<1)
        {
            c=Color.Lerp(Paint("503129"),Paint("AF723E"),.42f-35*y+.08f*Sin(47*a)+.12f*Sin(91*a+5*r));
            c=Color.Lerp(c,Paint("21181D"),SmoothStep(0,1,(r-.78f)*6));
            if(r<.51f) c=Paint("19141A");
            if(G(x+.0024f,y-.0032f,.00145f,.00145f)>.45f || G(x-.002f,y+.002f,.0006f,.0006f)>.42f) c=Color.white;
        }
        return c;
    }
    Transform face;
    readonly Grid[] eyes=new Grid[2],lashes=new Grid[2],brows=new Grid[2];
    Grid lipsTop,lipsBottom,mouth,teeth;
    float previousLift=-1,previousOpen=-1,previousSmile=-1;
    Material skin,hair,gold;
    void MakeHead(Transform neck)
    {
        face=Joint(neck,"Eye line",P(0,.086f,-.065f));
        var rigid=Joint(face,"Portrait");
        var visage=Surface(rigid,"Face",Painted("Complexion",256,256,Complexion),112,100,(u,v)=>{
            float a=(u-.5f)*2*PI,y=v*.23f-.11f;
            var p=Profile(y);
            float x=Sin(a)*p.x;
            return P(x,y,Cos(a)>0?FaceZ(x,y,p):(p.z+p.y-(p.z-p.y)*Cos(a))*.5f);
        },false,true);
        for(int k=0;k<visage.vertices.Length;k++) visage.uv[k].x=.5f+visage.vertices[k].x/.16f;
        visage.mesh.uv=visage.uv;
        var iris=Painted("Honey iris",256,128,EyeColor);
        var liner=Dye("352023");
        for(int i=0;i<2;i++)
        {
            int s=i*2-1;
            Oval(rigid,"Ear",skin,P(s*.071f,-.016f,.073f),P(.012f,.030f,.015f));
            Oval(rigid,"Concha",Dye("B66552"),P(s*.076f,-.015f,.064f),P(.006f,.018f,.006f));
            Oval(rigid,"Earring",gold,P(s*.076f,-.040f,.060f),Vector3.one*.005f);
            Oval(rigid,"Pearl",Dye("FFF1CF",.47f),P(s*.076f,-.048f,.060f),P(.005f,.007f,.005f));
            Sweep(rigid,"Nostril",Dye("743D34"),t=>F(s*(.006f+t*.006f),-.042f+Sin(t*PI)*.0011f,.00075f),
                t=>.00115f*Sin(t*PI));
            Sweep(rigid,"Lid crease",Dye("AD6A56"),t=>F(s*(.015f+t*.033f),.003f+.0081f*Sin(PI*t)+t*.002f,.00065f),
                t=>.00055f*Sin(PI*t));
            eyes[i]=Surface(face,"Eye",iris,28,7,null,s<0);
            lashes[i]=Surface(face,"Lash",liner,28,2,null,s<0);
            brows[i]=Surface(face,"Brow",hair,22,2,null,s<0);
        }
        lipsTop=Surface(face,"Upper lip",Dye("A44345"),32,4);
        lipsBottom=Surface(face,"Lower lip",Dye("CB6562",.28f),32,4);
        mouth=Surface(face,"Mouth",Dye("4A1E28"),32,4);
        teeth=Surface(face,"Teeth",Dye("F1DCC7"),32,2);
        Hair(rigid);
        Batch(rigid);
        Expression(0,0,0,0,0,0);
    }

    void Hair(Transform t)
    {
        var chestnut=Dye("59352D",.29f);
        Vector3 Cap(float a,float v)
        {
            float edge=.008f+.052f*Cos(a)+.012f*Cos(2*a)+.007f*Sin(a*3);
            float b=Lerp(Asin(edge/.137f),PI*.5f,v);
            return P(.085f*Sin(a)*Cos(b)-.006f*Sin(b),.137f*Sin(b),.084f-.100f*Cos(a)*Cos(b));
        }
        Surface(t,"Chignon cap",hair,64,24,(u,v)=>Cap(2*PI*u,v),false,true);
        Surface(t,"Hairline",hair,64,3,(u,v)=>{
            var edge=Cap(2*PI*u,0);
            return Vector3.Lerp(P(edge.x*.72f,edge.y+.006f,Lerp(.078f,edge.z,.64f)),edge,v);
        },false,true);
        Oval(t,"Chignon",hair,P(.003f,.042f,.180f),P(.066f,.062f,.057f),30);
        for(int i=0;i<13;i++)
        {
            float a=i*2*PI/13;
            Sweep(t,"Twist",i%3==1?chestnut:hair,q=>{
                float b=q*PI-.6f;
                return P(.003f+.062f*Cos(b)*Sin(a+q),.042f+.058f*Cos(b)*Cos(a+q),.18f+.052f*Sin(b));
            },q=>.006f*Sin(q*PI));
        }
        for(int s=-1;s<=1;s+=2)
        {
            // Asymmetric side part with overlapping swept sections.
            for(int i=0;i<9;i++)
            {
                float h=i*.046f;
                Sweep(t,"Sweep",i==2||i==6?chestnut:hair,q=>{
                    float a=Lerp(.38f,s*2.62f,q);
                    var p=Cap(a,.035f+h+.15f*Sin(q*PI));
                    p.y-=(s<0?.021f:.011f)*Sin(q*PI)*(1-h);
                    return p;
                },q=>(i==2||i==6?.0075f:.0105f)*(.32f+.68f*Sin(q*PI)),28);
            }
            Line(t,"Temple",hair,.0045f,P(s*.063f,.055f,.022f),P(s*.069f,.034f,.031f),
                P(s*.072f,.012f,.045f),P(s*.070f,-.019f,.051f));
        }
    }
    void Expression(float blink,float gazeX,float gazeY,float lift,float open,float smile)
    {
        for(int i=0;i<2;i++)
        {
            int s=i*2-1;
            for(int layer=0;layer<3;layer++)
            {
                if(layer==2 && Abs(lift-previousLift)<.00005f) continue;
                Grid g=layer==0?eyes[i]:layer==1?lashes[i]:brows[i];
                for(int j=0;j<=g.cols;j++)
                {
                    float u=(float)j/g.cols,b=Sin(PI*u),x=.014f+.034f*u;
                    float low=-.0015f+.003f*u-.0059f*b;
                    float high=Lerp(-.0015f+.003f*u+.0077f*b,low,blink);
                    for(int k=0;k<=g.rows;k++)
                    {
                        int index=j+k*(g.cols+1);
                        float v=(float)k/g.rows,y=Lerp(low,high,v),d=.00095f+.0029f*b*(.76f+.24f*Sin(PI*v));
                        if(layer==0)
                            g.uv[index]=new Vector2(.5f+(s*(x-.0306f)-gazeX)/.05f,.5f+(y-gazeY)/.025f);
                        else if(layer==1)
                        {
                            y=high+(.0006f+.00125f*b+.0005f*u)*v-.00024f;
                            d=.0011f+.0023f*b;
                        }
                        else
                        {
                            x=.013f+.043f*u;
                            y=.015f+.0074f*b+.0025f*u+lift*(1-u*.65f)+.0055f*v*Pow(Max(0,1-u),.50f);
                            d=.0009f+.0006f*Sin(PI*v);
                        }
                        g.vertices[index]=F(s*x,y,d);
                    }
                }
                g.Upload(layer==0);
            }
        }
        if(Abs(lift-previousLift)>=.00005f) previousLift=lift;
        if(Abs(open-previousOpen)<.003f && Abs(smile-previousSmile)<.005f) return;
        previousOpen=open;
        previousSmile=smile;
        for(int layer=0;layer<4;layer++)
        {
            Grid g=layer==0?mouth:layer==1?teeth:layer==2?lipsTop:lipsBottom;
            for(int j=0;j<=g.cols;j++)
            {
                float u=2f*j/g.cols-1,b=1-u*u,x=u*(.023f+.003f*smile-.003f*open);
                float line=-.062f+(.0043f+.0045f*smile)*u*u;
                float top=line+.0031f*open*b;
                float bottom=line-(.0013f+.012f*open)*b;
                for(int k=0;k<=g.rows;k++)
                {
                    float v=(float)k/g.rows,y=Lerp(bottom,top,v),d=.0011f;
                    if(layer==1) { y=top-(1-v)*Min(.0045f,open*.012f)*b; d=.0016f; }
                    if(layer==2) { y=top+v*b*(.0043f+.0022f*G(Abs(u)-.28f,0,.19f,1)); d=.002f+.001f*b*Sin(v*PI); }
                    if(layer==3) { y=bottom-(1-v)*b*.0065f; d=.002f+.0015f*b*Sin(v*PI); }
                    g.vertices[j+k*(g.cols+1)]=F(x,y,d);
                }
            }
            g.Upload();
        }
    }
}
