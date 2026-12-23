using System;
using UnityEngine;
using static UnityEngine.Mathf;

public partial class SpeakHumans
{
    // A line of tension runs from the fastening toward each sleeve. The
    // bias weave catches grazing light near the shoulder and tapers at seams.
    static Vector3 JacketFold(float a,float u,float v,Vector4 p)
    {
        float x=Min(u,1-u);
        float crease=v-.29f-x*.87f+.018f*Sin(38*x);
        float drape=G(x-.124f,crease,.078f,.026f)-.82f*G(x-.139f,crease-.034f,.082f,.019f);
        float seam=x-.183f+.031f*v+.009f*Sin(6*v);
        float dart=G(seam,0,.0028f,1)-.42f*G(seam-.004f,0,.0048f,1);
        float weave=Sin(2*PI*(97*u+34*v))*Cos(2*PI*(62*v-26*u));
        float tuck=.00096f*G(x-.17f,v-.69f,.046f,.13f)*Cos(82*v+17*a);
        float radius=.004f+SmoothStep(0,1,x*30)*Sin(PI*v)*
            (.0029f*drape-.00098f*dart+tuck+.000051f*weave);
        return P(Sin(a)*(p.y+radius),p.x,p.w-Cos(a)*(p.z+radius));
    }

    Material CoatFabric()
    {
        if(Actor!=3)
        {
            var shade=Paint(Actor switch {1=>"203655",2=>"74304D",_=>"1B4D51"});
            var cloth=Painted("Woven jacket",256,256,(u,v)=>{
                float fiber=Sin((u+v)*PI*110)*Cos(PI*v*126);
                float dye=PerlinNoise(19*u,15*v)-.5f;
                float weave=PerlinNoise(137*u,142*v)-.5f;
                float chalk=Actor==1?.093f*Pow(Abs(Cos(PI*u*38)),22):0;
                float form=SmoothStep(0,1,Abs(2*u-1));
                float fold=Sin(v*23+5*Cos(18*u))*Sin(u*21)*Sin(PI*v);
                float soft=.93f+.075f*Cos(4*PI*u)+.055f*Sin(PI*v);
                return shade*(soft+.059f*fiber+.138f*dye+.136f*weave+chalk+.035f*fold+.065f*form);
            });
            cloth.SetFloat("_Smoothness",Actor==2?.27f:.14f);
            return cloth;
        }

        // Alternate the direction of the twill every half-repeat. Mipmaps
        // average the threads into a warm wool colour at conversation distance.
        var dark=Paint("695241");
        var light=Paint("AC967D");
        return Painted("Herringbone tweed",512,256,(u,v)=>{
            float chevron=Abs(Repeat(u*36,1)-.5f);
            float weave=Cos(2*PI*(v*48+chevron*3));
            float fleck=PerlinNoise(u*190,v*112)-.5f;
            return Color.Lerp(dark,light,.5f+.2f*weave+.14f*chevron+.59f*fleck);
        });
    }

    // Keep the same hip and head pivots for the seated animation. The chest,
    // shoulder line and neck have separate profiles for each examiner.
    void FitCoat(Vector4[] sections)
    {
        if(Actor==2)
        {
            for(int i=1;i<=8;i++) sections[i].y-=.006f;
            sections[3].z-=.005f;
            sections[4].z+=.004f;
            return;
        }
        bool broad=Actor==1;
        sections[0]=Section(.555f,.177f,.132f);
        sections[1]=Section(.652f,.181f,.133f);
        sections[2]=Section(.754f,broad?.166f:.180f,broad?.119f:.139f,-.007f);
        sections[3]=Section(.831f,broad?.174f:.180f,broad?.124f:.133f,-.009f);
        sections[4]=Section(.904f,.188f,.126f,-.008f);
        sections[5]=Section(.953f,broad?.207f:.196f,.122f,-.006f);
        sections[6]=Section(.996f,broad?.220f:.208f,.108f);
        sections[7]=Section(1.022f,broad?.217f:.205f,.096f,.003f);
        sections[8]=Section(1.044f,broad?.176f:.162f,.079f,.005f);
        sections[9]=Section(1.059f,.104f,.068f,.006f);
        sections[10]=Section(1.070f,.062f,.058f,.006f);
        sections[11]=Section(1.092f,.052f,.051f,.003f);
        sections[12]=Section(1.117f,.049f,.050f,-.001f);
        sections[13]=Section(1.144f,.051f,.053f,.001f);
    }

    void TailoredCoat(Transform body,Func<float,Vector4> cut,Func<float,float,float,Vector3> front)
    {
        bool silk=Actor==2,wool=Actor==3;
        var facing=Dye(silk?"914561":wool?"93785F":"304B6C",.24f);
        var seam=Dye(silk?"48192E":wool?"553C30":"11253F");
        float Opening(float r) => Actor switch
        {
            1=>Clamp(.0114f*(r-2.14f),0,.061f),
            2=>.015f+.005f*r-.020f*SmoothStep(0,1,(r-7.6f)/2),
            _=>Min(.074f,.023f+.0081f*r)
        };

        Scalable(body,"Tailored jacket",suit,80,58,(u,v)=>{
            float r=9.65f*v;
            var p=cut(r);
            float a=Asin(Min(.997f,Opening(r)/(p.y+.004f)));
            a=Lerp(a,2*PI-a,u);
            return JacketFold(a,u,v,p);
        },448,224);

        // Cover the opening all the way to the facing, so the layers remain
        // joined when the wearer leans toward the viewer.
        Vector3 Insert(float u,float v)
        {
            float t=2*u-1;
            float r=silk?v*(6.74f+1.79f*Pow(Abs(t),2.7f)):Lerp(wool?0:2.12f,9.72f,v);
            float x=t*Min(cut(r).y*.998f,Opening(r)+(silk?.008f:.013f));
            float fold=silk?.00115f*Cos(220*x)*Sin(PI*v):0;
            return front(x,r,.0022f+fold);
        }
        Surface(body,silk?"Pleated satin blouse":wool?"Merino pullover":"Dress shirt",
            examinerShirt,44,40,Insert);

        // The back of the collar overlaps the shoulders and rolls in at the nape.
        Surface(body,"Collar band",suit,48,12,(u,v)=>{
            float r=Lerp(8.98f,10.44f,Min(1,v*1.2f));
            var p=cut(r);
            float rim=.006f-.010f*InverseLerp(.84f,1,v);
            float a=Asin(Min(.993f,Opening(r)/(p.y+rim)));
            a=Lerp(a,PI*2-a,u);
            return P(Sin(a)*(p.y+rim),p.x,p.w-Cos(a)*(p.z+rim));
        });
        for(int s=-1;s<=1;s+=2)
        {
            if(silk)
            {
                Vector3 Shawl(float u,float v)
                {
                    float r=Lerp(.12f,10.2f-.87f*u,v);
                    float width=.012f+.027f*Sin(PI*v)+.015f*Sin(PI*v*v);
                    return front(s*(Opening(r)-.002f+u*width),r,.006f+.006f*Sin(PI*u));
                }
                Surface(body,"Shawl collar",facing,18,48,Shawl,s<0);
                LapelEdge(body,facing,Shawl);
                Sweep(body,"Satin cord",facing,t=>Shawl(.04f,t),t=>.0018f,36);
                Sweep(body,"Facing seam",seam,t=>Shawl(1,t),t=>.001f,36);
            }
            else
            {
                Vector3 Lapel(float u,float v)
                {
                    float r=Lerp(wool?.1f:2.10f,7.94f-.86f*u,v);
                    float width=.008f+(wool?.046f:.061f)*Sin(1.73f*v);
                    return front(s*(Opening(r)-.004f+u*width),r,.007f+.005f*Sin(PI*u)*v);
                }
                Surface(body,"Lapel",facing,18,38,Lapel,s<0);
                LapelEdge(body,facing,Lapel);
                Sweep(body,"Roll line",facing,t=>Lapel(0,t),t=>.0021f,28);
                Sweep(body,"Lapel shadow",seam,t=>Lapel(1,t),t=>.0012f*Sin(PI*t),28);
                Surface(body,"Notched collar",facing,14,16,(u,v)=>{
                    float r=Lerp(7.58f-.23f*u,10.25f-1.26f*u,v);
                    float x=Lerp(Opening(7.58f)-.007f+.064f*u,.049f+.039f*u,v);
                    return front(s*x,r,.010f+.006f*Sin(PI*u));
                },s<0);
            }
            Sweep(body,"Front dart",seam,t=>front(s*(.104f+.04f*t-.012f*Sin(PI*t)),
                Lerp(.4f,4.35f,t),.006f),t=>.00085f*Sin(PI*t),22);
        }

        if(silk)
        {
            Sweep(body,"Silk neckline",examinerShirt,t=>Insert(t,1),t=>.0023f,36);
            // A pierced gold leaf brooch with a small pearl at its base.
            var center=front(.106f,5.66f,.011f);
            for(int s=-1;s<=1;s+=2)
                Sweep(body,"Leaf",gold,t=>center+P(.014f*t+s*.005f*Sin(PI*t),
                    .024f*t-s*.003f*Sin(PI*t),.006f*t),t=>.0014f,16);
            Oval(body,"Pearl mount",gold,center,P(.007f,.007f,.003f));
            Oval(body,"Pearl",Dye("FFEDD3",.42f),center+P(0,0,-.002f),Vector3.one*.005f);
            return;
        }

        var button=Dye(wool?"443024":"162236",.32f);
        for(int i=0;i<2;i++)
        {
            float r=2.12f-i*.85f;
            var pos=front(wool?Opening(r)+.052f:0,r,.009f);
            Oval(body,"Horn button",button,pos,P(.009f,.009f,.003f));
            Oval(body,"Button inset",seam,pos+P(0,0,-.002f),P(.006f,.006f,.002f));
        }
        if(wool)
        {
            // Thick turned-down ribbing of the roll neck.
            Surface(body,"Rolled merino collar",examinerShirt,120,24,(u,v)=>{
                float r=Lerp(9.49f,11.38f,Min(1,1.13f*v));
                var p=cut(r);
                float a=2*PI*u;
                float d=.005f+.006f*Sin(PI*v)+.00072f*Cos(40*a)-.010f*InverseLerp(.88f,1,v);
                return P((Min(.063f,p.y)+d)*Sin(a),p.x,p.w-(p.z+d)*Cos(a));
            },false,true);
            Surface(body,"Suede welt",facing,16,4,(u,v)=>
                front(.111f+.054f*u,4.21f+.19f*u+.20f*v,.011f));
            Sweep(body,"Pocket edge",seam,t=>front(.111f+.054f*t,4.40f+.19f*t,.012f),t=>.0017f,18);
        }
        else
        {
            Surface(body,"Pocket square",examinerShirt,18,4,(u,v)=>
                front(.092f+.061f*u,4.57f+.15f*u+v*(.23f+.034f*Sin(PI*u)),.009f));
            Surface(body,"Breast pocket",facing,18,4,(u,v)=>
                front(.086f+.073f*u,4.40f+.15f*u+.22f*v,.011f));
            DressTie(body,front);
            Sweep(body,"Brushed tie bar",gold,t=>front(.044f*t-.02f,4.81f+.034f*t,.015f),
                t=>.0029f,14,8);
        }
    }

    void DressTie(Transform body,Func<float,float,float,Vector3> front)
    {
        Loft(body,"Shirt band",examinerShirt,Section(1.056f,.077f,.070f,.003f),
            Section(1.067f,.066f,.064f,.004f),Section(1.082f,.058f,.059f,.003f),
            Section(1.086f,.054f,.056f,.003f),Section(1.086f,.047f,.046f,.003f));
        for(int s=-1;s<=1;s+=2)
            Surface(body,"Spread collar",examinerShirt,12,18,(u,v)=>{
                float r=Lerp(9.08f-2.56f*u,10.77f-.64f*u,v);
                float x=Lerp(.011f+.032f*u,.013f+.034f*u,v);
                return front(s*x,r,.012f+.007f*Sin(PI*u));
            },s<0);

        var silk=Painted("Burgundy repp silk",64,256,(u,v)=>{
            float band=Repeat(v*6-u*.46f,1);
            float stripe=band<.04f?.83f:band>.10f && band<.122f?.51f:0;
            var c=Color.Lerp(Paint("852F42"),Paint("F1C994"),stripe);
            return Color.Lerp(c,Paint("401E32"),.3f*Pow(2*u-1,2));
        });
        Surface(body,"Striped silk tie",silk,16,42,(u,v)=>{
            float r=Lerp(2.36f,9.08f,v);
            float width=Min(.031f,.009f+.028f*(1-v));
            float x=(2*u-1)*Min(width,.001f+.010f*(r-2.36f));
            return front(x,r,.007f+.005f*Sin(PI*u));
        });
        Surface(body,"Windsor knot",Dye("782539",.31f),16,16,(u,v)=>{
            float x=(2*u-1)*(.010f+.009f*v);
            return front(x,Lerp(8.82f,10.34f,v),.016f+.007f*Sin(PI*u)+.003f*Sin(PI*v));
        });
    }
}
