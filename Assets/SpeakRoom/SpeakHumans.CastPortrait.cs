using UnityEngine;
using static UnityEngine.Mathf;

public partial class SpeakHumans
{
    // Use the same relief field for the face, the moving features and the depth
    // cache. This keeps the lip edges and eyelid rims attached through a smile.
    float PortraitRelief(float x,float y)
    {
        float a=Abs(x);
        if(Actor==1)
            return .0037f*G(a-.015f,y+.037f,.006f,.006f)
                +.0037f*G(a-.008f,y+.033f,.007f,.008f)
                -.0038f*G(x,y+.012f,.008f,.022f)
                +.0022f*G(x,y+.065f,.032f,.021f)
                +.0021f*G(a-.031f,y-.013f,.028f,.009f)
                +.0031f*G(a-.019f,y+.090f,.022f,.014f);
        if(Actor==2)
            return -.0038f*G(x,y+.022f,.010f,.022f)
                -.0024f*G(a-.014f,y+.037f,.007f,.007f)
                +.0014f*G(x,y+.030f,.009f,.007f)
                +.0022f*G(a-.044f,y+.023f,.022f,.020f)
                -.0016f*G(a-.025f,y-.014f,.024f,.009f)
                -.0013f*G(x,y+.089f,.020f,.014f);
        return .0054f*G(x,y+.023f,.0098f,.030f)
            +.0035f*G(x,y+.040f,.009f,.006f)
            +.0028f*G(a-.014f,y+.039f,.0054f,.0063f)
            +.0018f*G(a-.028f,y-.011f,.023f,.009f)
            -.0014f*G(a-.032f,y+.011f,.023f,.004f)
            +.0015f*G(a-.036f,y+.016f-.30f*(a-.036f),.019f,.005f)
            -.0012f*G(a-.020f+.52f*(y+.044f),y+.048f,.004f,.014f)
            +.0036f*G(a-.032f,y+.076f,.024f,.026f)
            +.0052f*G(x,y+.096f,.029f,.018f);
    }

    Color PortraitColor(Color c,float x,float y,float u,float v)
    {
        if(Actor==2)
        {
            c*=new Color(230f/221,173f/161,137f/127);
            c=Color.Lerp(c,Paint("A04A46"),.18f*G(x-.047f,y+.023f,.017f,.012f));
            return Color.Lerp(c,Paint("673D38"),.28f*SmoothStep(0,1,(y-.019f)/.026f));
        }
        bool silver=Actor==3;
        c*=silver?new Color(201f/221,143f/161,112f/127):new Color(183f/221,121f/161,84f/127);
        if(silver)
        {
            float temple=x-.045f;
            float crow=G(temple-.009f,y+.003f+temple*.27f,.009f,.00095f)
                      +G(temple-.009f,y+.006f+temple*.53f,.008f,.001f);
            float furrow=y+.012f-.32f*Abs(x-.033f);
            float forehead=y-.030f-.003f*Cos(x*115);
            float wrinkle=.25f*crow+.23f*G(x-.032f,furrow,.017f,.0015f)
                +.12f*(G(x,forehead,.037f,.0012f)+G(x,forehead-.008f,.033f,.0012f));
            c=Color.Lerp(c,Paint("713830"),wrinkle+.24f*G(x-.021f+.53f*(y+.044f),y+.054f,.0023f,.014f));
            c=Color.Lerp(c,Paint("EFBD96"),.17f*G(x-.036f,furrow+.003f,.017f,.0026f));
        }
        // The cheek line curves down to the corners of the mouth. Pigment is
        // embedded in the skinned surface so it follows speech and chin motion.
        float n=PerlinNoise(u*139,v*201);
        float edge=-.074f+.061f*Pow(x/.068f,2.18f)+.0026f*Sin(x*112);
        if(silver) edge+=.0032f*G(x-.041f,0,.026f,1);
        float whiskers=SmoothStep(0,1,(edge-y+(n-.5f)*.006f+.004f)/.011f);
        float moustache=G(x-.010f,y+.051f+.26f*(x-.011f),.014f,.0055f)
            +.78f*G(x-.023f,y+.056f,.005f,.009f);
        float beard=Clamp01(whiskers+moustache+.71f*G(x,y+.073f,.009f,.005f));
        if(!silver) return Color.Lerp(c,Paint("392124"),beard*(.10f+.33f*n));
        float direction=Sign(u-.5f);
        float comb=u+direction*(.035f*Sin(y*47)+x*y*5+.003f*(n-.5f));
        comb+=direction*.30f*(y+.054f)*moustache;
        // Curl the growth towards the jaw and break up the long, straight streaks.
        comb+=.0032f*Sin(32*v+6*u)+.00091f*Sin(79*v+31*u);
        float fiber=.56f*PerlinNoise(comb*154,v*19)+.082f*Sin(1123*comb+4*n)+.25f*n
            +.125f*PerlinNoise(comb*103+4,v*59);
        Color salt=Color.Lerp(Paint("403C3B"),Paint("D2C7B7"),fiber+.10f*G(x,y+.09f,.027f,.023f));
        return Color.Lerp(c,salt,.94f*beard);
    }

    void PortraitHair(Transform parent)
    {
        if(Actor==1) TexturedCrop(parent);
        else
        {
            Spectacles(parent);
            if(Actor==2) Bob(parent);
            else SilverPart(parent);
        }
    }

    void Spectacles(Transform parent)
    {
        bool round=Actor==2;
        var rim=Dye(round?"573133":"313C43",.44f);
        var metal=round?gold:Dye("BEBAB0",.66f);
        float width=round?.0242f:.0256f,height=round?.0194f:.0166f;
        float center=round?.033f:.034f;
        float power=round?.96f:.69f;
        float Bend(float x)=>-.019f+.013f*Pow(x/.061f,2);
        float Warp(float q)=>Sign(q)*Pow(Abs(q),power);
        for(int i=0;i<2;i++)
        {
            int s=2*i-1;
            Vector3 Frame(float q)
            {
                float a=q*2*PI;
                float y=Warp(Sin(a)),x=Warp(Cos(a));
                float px=center+width*x*(1+.057f*y);
                float py=-.0031f+y*height+(round?.00235f:.00091f)*x;
                return P(s*px,py,Bend(px)-.097f*py);
            }
            Sweep(parent,"Eyeglass rim",rim,Frame,t=>(round?.00115f:.00139f)+.00033f*Sin(t*PI*2),56,8);
            Sweep(parent,"Browline",rim,t=>Frame(.035f+.425f*t)+P(0,.00052f,-.00035f),
                t=>.00149f*Pow(Max(0,Sin(PI*t)),.33f),24);
            // A bevel catches the light on the lower inside edge of the frame.
            Sweep(parent,"Rim inlay",metal,t=>Frame(.547f+.395f*t)+P(0,.00064f,-.00060f),
                t=>(round?.00052f:.00036f)*Pow(Max(0,Sin(PI*t)),.38f),24,5);
            var corner=Frame(.031f);
            var hinge=P(s*.068f,.004f,.0002f);
            Line(parent,"Hinge",rim,.00185f,corner,hinge);
            var socket=Vector3.Lerp(corner,hinge,.21f);
            Oval(parent,"Endpiece",rim,socket,P(.0041f,.0024f,.00178f),12);
            Oval(parent,"Rivet",metal,socket+P(0,0,-.00163f),P(.00137f,.00071f,.00058f),10);
            var lug=socket+P(s*.00095f,-.00131f,-.00135f);
            Line(parent,"Hinge pin",metal,.00049f,lug,lug+P(s*.00202f,.00129f,.00019f));
            // Two hinge barrels and a recessed screw on the outside of the frame.
            foreach(int end in new[]{-1,1})
                Oval(parent,"Barrel",metal,hinge+P(s*.00065f,end*.00118f,0),P(.00154f,.00105f,.00151f),10);
            Oval(parent,"Hinge screw",rim,hinge+P(s*.00179f,0,0),P(.00068f,.00071f,.00073f),8);
            Line(parent,"Temple arm",round?metal:rim,.00159f,hinge,P(s*.075f,.006f,.033f),
                P(s*.078f,.012f,.066f),P(s*.075f,-.004f,.092f));
            var pad=Frame(.517f);
            Line(parent,"Pad mount",metal,.00066f,pad,P(s*.0095f,-.009f,-.005f));
            Oval(parent,"Nose pad",metal,P(s*.0095f,-.009f,-.005f),P(.00135f,.0037f,.0021f),12);
        }
        Sweep(parent,"Bridge",round?metal:rim,t=>{
            float f=2*t-1;
            return P(f*(center-width+.0013f),.0046f-.0048f*f*f,-.0198f+.0011f*f*f);
        },t=>round?.00104f:.00153f);
    }

    void Hairline(Transform parent,System.Func<float,float,Vector3> cap)
    {
        // Reuse the same boundary samples as the cap so the two edges meet.
        int columns=Actor==1?156:144;
        Surface(parent,"Hairline",hair,columns,6,(u,v)=>{
            var edge=cap(u,0);
            var root=P(edge.x*.78f,edge.y+.009f,Lerp(.081f,edge.z,.71f));
            var p=Vector3.Lerp(root,edge,v);
            p.y-=.0033f*Sin(PI*v);
            return p;
        },false,true);
    }

    void TexturedCrop(Transform parent)
    {
        // Rotate the sampling plane around the head. Adjacent rows share tufts
        // at the seam and the offsets disappear naturally at the crown.
        float Tufts(float a,float b)
        {
            float x=Sin(a)*Cos(b),z=Cos(a)*Cos(b),y=Sin(b);
            float coarse=PerlinNoise(8*x+3*y+16,7*z+5*y+15);
            float tight=PerlinNoise(19*x+13*y+30,21*z-14*y+40);
            return .69f*coarse+.31f*tight;
        }
        Vector3 Cap(float u,float v)
        {
            float a=(u-.5f)*2*PI;
            float temple=G(Abs(a)-1.02f,0,.225f,1);
            float edge=.001f+.056f*Cos(a)-.004f*Cos(2*a)+.010f*temple
                        -.015f*G(Abs(a)-1.37f,0,.145f,1);
            edge+=.0047f*(Tufts(a,edge/.14f)-.5f);
            float b=Lerp(Asin(edge/.125f),PI*.5f,v);
            float curls=Tufts(a,b)-.5f;
            float taper=SmoothStep(0,1,v*3.8f);
            float grain=PerlinNoise(36*Sin(a)*Cos(b)+21*Sin(b)+60,35*Cos(a)*Cos(b)+39*Sin(b)+70);
            float lift=.00088f*taper*Sin(87*a*Cos(b)+4*grain)*Cos(61*b+4*curls)*Cos(b)+(.0045f+.0107f*taper)*curls+.0071f*taper+.0029f*(grain-.5f);
            lift+=taper*Cos(b)*(.00079f*Sin(143*a+6*grain)*Sin(88*b-7*grain)+.00036f*Cos(191*a-103*b));
            return P((.081f+lift+.008f*Sin(b))*Sin(a)*Cos(b),(.125f+lift)*Sin(b),
                     .084f-(.106f+lift)*Cos(a)*Cos(b));
        }
        var crop=Painted("Soft black curls",384,192,(u,v)=>{
            float a=(u-.5f)*2*PI;
            float b=Lerp((.001f+.056f*Cos(a))/.125f,PI*.5f,v);
            float coarse=Tufts(a,b);
            float small=PerlinNoise(u*146,v*72);
            float fibers=Sin(800*u+17*Sin(102*v)+11*coarse);
            Color c=Color.Lerp(Paint("100D11"),Paint("5D4033"),-.22f+.66f*coarse+.46f*small+.125f*fibers);
            float fade=.28f+.26f*G(Abs(a)-1.18f,0,.53f,1);
            return Color.Lerp(c,Paint("774A39"),fade*G(v,0,.058f,1));
        });
        crop.SetFloat("_Smoothness",.19f);
        Scalable(parent,"Tapered curls",crop,156,78,Cap,640,296,true);
        Hairline(parent,Cap);
        CurlCrown(parent,crop,Cap);
        for(int s=-1;s<=1;s+=2)
            Sweep(parent,"Sideburn",crop,t=>P(s*(.067f+.0089f*Sin(2.07f*t)),.042f-.057f*t,.039f+.013f*t),
                t=>.0054f*Sin(PI*Pow(t,.88f)));
    }

    // Tapered sections inherit both the colour and fibre direction of the cap.
    // The ends turn under at the hairline. All sections batch with the crown.
    void FringeLock(Transform parent,Material mat,System.Func<float,float,Vector3> cap,
        float start,float drift,float width,float fall,float reach)
    {
        Vector2 Map(float u,float v)
        {
            float axis=start+drift*(Sin(v*1.84f)-.10f*Sin(v*PI*2));
            float spread=width*(.68f+.32f*Sin(v*PI));
            if(Actor==2)spread*=.70f+.30f*SmoothStep(0,1,v*6);
            return new Vector2(axis+spread*(u-.5f),v*reach);
        }
        var strand=Surface(parent,"Fringe lock",mat,7,20,(u,v)=>{
            var uv=Map(u,v);
            var p=cap(uv.x,uv.y);
            float arch=Sin(PI*u);
            p.z-=.00035f*arch*Cos(14*u+v*3)*Sin(PI*v);
            float tip=Actor==2?.048f*Sin(8*u+184*start)+.21f*(u-.5f):0;
            p.y-=fall*(.32f+.68f*arch+tip)*(1-v)*(1-v);
            p.z+=.00054f-.00087f*arch-.00118f*Sin(PI*v)*arch+.00177f*v*v;
            return p;
        });
        for(int i=0;i<strand.uv.Length;i++) strand.uv[i]=Map(strand.uv[i].x,strand.uv[i].y);
        strand.mesh.uv=strand.uv;
    }

    void Bob(Transform parent)
    {
        // Longitudinal streaks and the highlights above the temples follow the
        // curve of each section from its tip to the part.
        var ink=Painted("Ink black silk",512,128,(u,v)=>{
            float f=u+.008f*Sin(4*PI*u+4*v)+.006f*Cos(8*v+u*13);
            float threads=.07f*Sin(1682*f)+.053f*Cos(913*f)+.075f*Sin(297*f+.56f*Sin(113*f));
            float gloss=G(v-.48f-.066f*Sin(11*u),0,.106f,1);
            float tone=.148f+.089f*Sin(90*f)+threads+.257f*gloss+.16f*PerlinNoise(f*176,6*v);
            return Color.Lerp(Paint("100E16"),Paint("59414A"),tone);
        });
        ink.SetFloat("_Smoothness",.34f);
        // Open lower shell from one cheek around the nape to the other cheek.
        // At the shoulder the ends tuck under and turn slightly toward the face.
        Vector3 Curtain(float u,float v)
        {
            float a=Lerp(.876f,2*PI-.876f,u);
            float tip=-.158f+.012f*Cos(a)+.005f*Sin(14*a)+.003f*Cos(32*a);
            float y=Lerp(tip,.043f,v);
            float swing=Sin(PI*v);
            float wave=.0015f*Sin(24*a+3*v+.4f*Sin(a*8));
            float width=.0893f+.012f*swing+.0055f*Sin(2*PI*v)+wave;
            float length=.113f+.009f*swing+wave;
            float angle=a-.152f*Sin(a)*(1-v)+.085f*Sin(a)*swing;
            var p=P(width*Sin(angle),y,.081f-length*Cos(angle)-.008f*(1-v));
            if(v<=.82f) return p;
            // Turn in just behind the crown, including the wave at its edge.
            float join=.5f+(a>PI?a-2*PI:a)/(2*PI);
            var seam=Crown(join,.009f);
            seam.x*=.998f;
            seam.z=Lerp(.081f,seam.z,.998f);
            float blend=SmoothStep(0,1,(v-.82f)/.18f);
            p.x=Lerp(p.x,seam.x,blend);
            p.z=Lerp(p.z,seam.z,blend);
            p.y+=(seam.y-.043f)*blend;
            return p;
        }
        Surface(parent,"Bob",ink,112,38,Curtain);
        Surface(parent,"Underlayer",hair,80,20,(u,v)=>{
            var p=Curtain(u,v);
            return P(.82f*p.x,p.y+.004f,.081f+(p.z-.081f)*.8f);
        },true);
        Surface(parent,"Turned ends",hair,112,6,(u,v)=>{
            var p=Curtain(u,0);
            var q=P(.82f*p.x,p.y+.004f,.081f+(p.z-.081f)*.8f);
            return Vector3.Lerp(q,p,v)-Vector3.up*.003f*Sin(PI*v);
        });
        // Dome with the short fringe cut above the brows. Profile at the rear
        // follows the upper edge of the curtain for a continuous silhouette.
        Vector3 Crown(float u,float v)
        {
            float a=(u-.5f)*PI*2;
            float side=SmoothStep(0,1,(Abs(a)-.68f)/.23f);
            float hem=.032f+.0041f*Cos(4*a-.67f)+.0014f*Sin(21*a)+.00067f*Cos(42*a);
            float y0=Lerp(hem,.043f,side);
            float b=Lerp(Asin(y0/.143f),.5f*PI,v);
            float ripple=(.0015f*Sin(32*a+5*v)+.0012f*Sin(17*a-2*v))*Cos(b);
            float sweep=a+.092f*Sin(3*v+2*a)+.037f*v;
            float strand=.00046f*Sin(61*sweep+2*v)+.00014f*Cos(182*sweep);
            float lift=.002f*Sin(PI*v)+ripple+strand*Cos(b);
            return P((.094f+lift)*Sin(a)*Cos(b)-.008f*Pow(Sin(b),3),(.143f+lift)*Sin(b),
                .081f-(.121f+lift)*Cos(a)*Cos(b)+.008f*(1-side)*(1-v));
        }
        Scalable(parent,"Fringe and crown",ink,144,46,Crown,640,296,true);
        Hairline(parent,Crown);
        for(int j=0;j<17;j++)
        {
            float drift=.036f*Cos(j*.37f);
            Comb(parent,ink,Crown,.32f+.0225f*j,drift,.54f+.24f*Sin(j),.021f,.00235f,.008f*Sin(j*17));
        }
        for(int s=-1;s<=1;s+=2)
        {
            float margin=s>0?0:1;
            Surface(parent,"Face framing lock",ink,12,38,(u,v)=>{
                var p=Curtain(margin+s*.040f*u,v);
                float tuck=1-SmoothStep(0,1,(v-.83f)/.17f);
                float bulge=.0032f*Sin(PI*u)*tuck;
                p.x+=s*(bulge-.006f*(1-u)*tuck);
                p.z-=.0044f*(1-u)*tuck+bulge;
                p.y+=.014f*(1-u)*(1-v);
                return p;
            },s<0);
            Surface(parent,"Fold",hair,6,28,(u,v)=>{
                var p=Curtain(margin,v);
                var q=P(.82f*p.x,p.y+.004f,.081f+(p.z-.081f)*.8f);
                return Vector3.Lerp(q,p,u)-P(0,0,.004f*Sin(PI*u));
            },s<0);
            for(int j=0;j<5;j++)
            {
                float k=j;
                Sweep(parent,"Wisp",hair,t=>{
                    var p=Curtain(margin+s*.0045f*k,t);
                    p.x-=s*(.008f+.0035f*k)*Sin(PI*t);
                    p.z-=(.007f+.001f*k)*Sin(PI*t);
                    p.y+=.009f*(k+1)*(1-t);
                    return p;
                },t=>(.00147f-.00028f*k)*Sin(PI*t),26,6);
            }
        }
        for(int i=0;i<13;i++)
        {
            float u=.385f+.019f*i;
            FringeLock(parent,ink,Crown,u,.012f*Cos(17*u)-.008f,
                .026f+.005f*Sin(i*7),.00304f+.00163f*Sin(i*3.7f),.43f);
            FringeLock(parent,ink,Crown,u+.0059f,-.013f+.005f*Sin(i*2.37f),
                .0064f,.0039f+.00155f*Cos(i*9.7f),.23f);
        }
    }

    void SilverPart(Transform parent)
    {
        float Stream(float u,float v)
        {
            float a=(u-.5f)*2*PI;
            return u+.082f*Sin(2.9f*v)*Cos(a*.78f)+.034f*Sin(a*2+v*4);
        }
        var silver=Painted("Salt and pepper",512,128,(u,v)=>{
            float f=Stream(u,v);
            float fibers=.13f*Sin(1344*f)+.105f*Sin(854*f+3*v)+.066f*Cos(527*f);
            float wave=.075f*Sin(163*f+.42f*Cos(19*f));
            float t=.27f+fibers+wave+.24f*v+.22f*PerlinNoise(144*f,5*v);
            t+=.23f*G(Abs(u-.5f)-.23f,v-.15f,.069f,.19f);
            t-=.26f*G(f-.613f,v-.13f,.011f,.39f);
            return Color.Lerp(Paint("433E3E"),Paint("EBE5DA"),t);
        });
        silver.SetFloat("_Smoothness",.27f);
        Vector3 Cap(float u,float v)
        {
            float a=(u-.5f)*2*PI;
            float recede=G(Abs(a)-.68f,0,.38f,1);
            float edge=.002f+.064f*Cos(a)+.011f*recede-.011f*G(Abs(a)-1.35f,0,.135f,1)
                -.004f*G(a+.19f,0,.31f,1)+.0012f*Sin(14*a);
            float b=Lerp(Asin(edge/.136f),PI*.5f,v);
            float f=Stream(u,v);
            float sweep=.009f*G(a+.35f,v-.36f,.91f,.46f);
            float lift=(sweep+.00105f*Sin(163*f+.42f*Cos(19*f))
                        -.0047f*G(f-.613f,v-.15f,.009f,.41f))*Cos(b);
            lift+=Cos(b)*(.00027f*Sin(641*f+4*v)+.00016f*Cos(1024*f+7*v));
            float trim=.0039f*G(Abs(a)-1.03f,v,.37f,.14f);
            lift*=.16f+.84f*SmoothStep(0,1,v*18);
            return P((.085f+lift-trim)*Sin(a)*Cos(b)-.007f*Pow(Sin(b),3),
                    (.136f+lift)*Sin(b),.085f-(.109f+lift-trim)*Cos(a)*Cos(b));
        }
        Scalable(parent,"Silver side part",silver,144,58,Cap,640,296,true);
        for(int j=0;j<22;j++)
            Comb(parent,silver,Cap,.31f+.019f*j,-.051f,.71f+.12f*Sin(j),.021f,.0028f,-.027f);
        Hairline(parent,Cap);
        for(int s=-1;s<=1;s+=2)
        {
            // Break up the hairline above the temples with tapered, rooted wisps.
            for(int j=0;j<8;j++)
            {
                float strand=j;
                float start=.50f+s*(.103f+.0085f*strand+.0022f*Sin(21*strand));
                Sweep(parent,"Temple taper",silver,t=>{
                    float bow=Sin(PI*t);
                    float sweep=t*(.016f+.004f*Cos(21*strand));
                    var p=Cap(start+s*sweep,.142f*(1-t));
                    p.z+=.00092f-.00171f*bow;
                    p.y-=(.0038f+.0016f*Cos(strand*4))*t*t;
                    p.x+=s*.00042f*bow;
                    return p;
                },t=>(.00084f+.00028f*Cos(3*strand))*Sin(PI*t),13,4);
            }
            Sweep(parent,"Grey temple",silver,t=>P(s*(.063f+.0132f*Sin(2.13f*t)),.051f-.075f*t,.036f+.019f*t),
                t=>.0069f*Sin(PI*Pow(t,.86f)),18);
            for(int i=0;i<7;i++)
            {
                float u=.50f+s*(.024f*i+.013f);
                FringeLock(parent,silver,Cap,u,-.059f-.024f*Cos(11*u),
                    .033f,.00137f+.00078f*Cos(137*u),.64f);
            }
        }
    }
}
