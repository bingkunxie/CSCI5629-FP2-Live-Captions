using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class SpeakRoomEnvironment
{
    // All pieces share the existing opaque interior atlas. No extra lights, shadow
    // maps, renderers or colliders. Extents stay outside the floating board and hands.
    void StudioDetails()
    {
        // Hand-thrown celadon bottle, foot ring and a slim brass lip.
        Vector3 basePoint=new(-.485f,Shelf,3.419f);
        const int glaze=0x397A79;
        Turn(basePoint,glaze,40,(0,.052f,.48f),(.009f,.059f,.65f),(.025f,.061f,.78f),
            (.070f,.079f,.96f),(.108f,.078f,1.02f),(.141f,.055f,1.08f),(.158f,.029f,1),
            (.175f,.024f,.9f),(.211f,.024f,1),(.217f,.028f,1),(.219f,.022f,.87f),(.18f,.019f,.35f));
        Turn(basePoint,Brass,40,(.21f,.025f,.89f),(.216f,.0288f,1.1f));
        Turn(basePoint,0x91BEAC,40,(.043f,.069f,.93f),(.046f,.0704f,.98f));
        Turn(basePoint,0x91BEAC,40,(.051f,.072f,.97f),(.053f,.0727f,1));
        for(int j=0;j<5;j++)
        {
            Vector3 start=basePoint+Y*.188f;
            float angle=j*2.4f;
            Vector3 stem=Cos(angle)*X+Sin(angle)*Z;
            float spread=j==0?.043f:.106f+.012f*j;
            Vector3 elbow=start+Y*(.126f+.05f*Cos(3*j))+stem*spread*.28f;
            Vector3 end=start+Y*(.321f+.072f*Cos(j*1.78f))+stem*spread;
            Rod(start,elbow,.0038f,.0031f,0x5B6844,6);
            Rod(elbow,end,.0031f,.0022f,0x5B6844,6);
            for(int k=0;k<5;k++)
            {
                Vector3 root=Vector3.Lerp(elbow,end,.045f+.194f*k);
                Vector3 axis=Quaternion.AngleAxis(127*k+45*j,Y)*X;
                Blade(root,axis,.060f-.004f*k,.017f,.05f-.005f*k,
                    (k+j)%2==0?0x527956:0x77986C);
            }
            Flower(end,.036f+.006f*Sin(j*4),j);
            var branch=Vector3.Lerp(elbow,end,.54f);
            var bud=branch+Quaternion.AngleAxis(53*j,Y)*X*.043f+Y*.066f;
            Rod(branch,bud,.0019f,.0011f,0x5B6844,5);
            Flower(bud,.021f,5+j);
        }

        // Echeveria on the far corner. Its shadow is baked into the oak below.
        Vector3 pot=new(.623f,.75f,1.308f);
        Turn(pot,Clay,38,(0,.068f,.51f),(.009f,.074f,.75f),(.015f,.072f,.85f),(.022f,.062f,1));
        Turn(pot,Linen,40,(.014f,.046f,.65f),(.022f,.053f,.78f),(.076f,.068f,1),(.092f,.069f,1),
            (.096f,.067f,.96f),(.096f,.062f,.87f),(.079f,.061f,.55f));
        Turn(pot,Sea,40,(.066f,.066f,.9f),(.072f,.0677f,1));
        Rod(pot+.084f*Y,pot+.086f*Y,.062f,.062f,Edge,24);
        for(int i=0;i<28;i++)
        {
            float f=i/27f;
            Blade(pot+Y*(.087f+.034f*f),Quaternion.AngleAxis(i*137.51f,Y)*X,
                .084f-.071f*f,.021f-.010f*f,.026f+.046f*f,
                i<10?0x4D8873:i<19?0x74A68A:0x9CBF84);
        }

        // Framed wool panels on the side wall, with a shadow line and timber rail.
        for(int i=0;i<3;i++)
        {
            float z=.98f+i*.895f;
            Box(2.867f,1.52f,z,.062f,1.84f,.81f,Walnut,.73f);
            Box(2.82f,1.52f,z,.044f,1.765f,.746f,i==1?0x75938A:0x94ADA0,.78f);
            for(int j=0;j<7;j++) Box(2.795f,1.52f,z+(j-3)*.104f,.010f,1.738f,.006f,0x789488,.74f);
        }
        Box(2.832f,.525f,1.875f,.133f,.035f,2.675f,Oak);
        Box(0,2.97f,3.703f,2.747f,.06f,.19f,Walnut,.71f);
        Box(0,2.936f,3.645f,2.69f,.013f,.041f,0xFFE0AC,1.04f);
        // A short pull chain catches the lamp's warm highlight.
        Vector3 cord=new(LampX+.074f,Shelf+.339f,3.4f);
        Rod(cord-.145f*Y,cord,.0017f,.0017f,Brass,6);
        Turn(cord-.161f*Y,Brass,12,(0,.002f,.65f),(.005f,.007f,.93f),(.017f,.005f,1),(.021f,.002f,.9f));
        Turn(new(LampX,Shelf,3.452f),Brass,36,(.013f,.099f,.85f),(.018f,.098f,1.01f));
    }

    // Fold each leaf over a pale central vein. The two sides are separately lit.
    void Blade(Vector3 root,Vector3 axis,float length,float width,float height,int tint)
    {
        Vector3 lateral=Vector3.Cross(axis,Y);
        Vector3 Point(float t,float across)
        {
            float curve=Sin(PI*t);
            return root+axis*(length*t)+lateral*(width*across*curve)
                +Y*(height*t+.012f*curve+.0045f*Abs(across)*curve);
        }
        for(int j=0;j<5;j++)
        {
            float a=j*.2f,b=(j+1)*.2f;
            for(int s=-1;s<=1;s+=2)
            {
                var p=Point(a,0);var q=Point(b,0);var r=Point(b,s);var v=Point(a,s);
                Quad(p,q,r,v,tint,.62f+a*.47f,.62f+b*.47f);
                Quad(v,r,q,p,tint,.62f+a*.47f,.62f+b*.47f);
            }
        }
    }

    void Flower(Vector3 p,float radius,int seed)
    {
        var front=new Vector3(.52f*Sin(seed*3.1f),.3f+.45f*Sin(seed*4.33f),-1).normalized;
        var right=Vector3.Cross(front,Y).normalized;
        var up=Vector3.Cross(right,front);
        for(int k=0;k<5;k++)
        {
            float angle=seed+k*PI*.4f;
            var axis=right*Cos(angle)+up*Sin(angle);
            var side=up*Cos(angle)-right*Sin(angle);
            Vector3 Petal(float t,float v) => p+radius*(axis*(t-.12f*v*v)
                +side*v*.46f*Sin(2.06f*t)+front*(.28f*t*t+.105f*v*v));
            for(int r=0;r<3;r++)
            {
                float a=.12f+.30f*r,b=a+.30f;
                var l=Petal(a,-1);var m=Petal(a,0);var n=Petal(a,1);
                var x=Petal(b,-1);var y=Petal(b,0);var z=Petal(b,1);
                int tint=seed%3==0?0xFFAA83:0xFFF1CF;
                Quad(l,x,y,m,tint,.69f+.34f*a,.69f+.34f*b);
                Quad(m,y,z,n,tint,.69f+.34f*a,.69f+.34f*b);
                Quad(m,y,x,l,tint,.80f,1.02f);
                Quad(n,z,y,m,tint,.80f,1.02f);
            }
        }
        Rod(p,p+front*(radius*.27f),radius*.25f,radius*.176f,0xEB9F37,9);
    }

    // A two-colour pine silhouette. Seed by horizontal cell so no billboard
    // sprites or new texture fetches are needed to read the tree line.
    // The foreground moves against the distant shore as the viewer leans.
    void Pines()
    {
        Quad(new(-10,-.24f,-8),new(-10,-.24f,10),new(6,-.24f,10),new(6,-.24f,-8),0x91A785);
        int[] foliage={0x709C8A,0x507C70,0x70928A,0x658D76};
        for(int i=0;i<18;i++)
        {
            float a=.27f+i*.118f+.05f*Sin(i*7.44f);
            float radius=6.9f+1.3f*Sin(i*11.46f);
            Vector3 p=new(-Sin(a)*radius,-.265f,Cos(a)*radius);
            float height=1.53f+.86f*Sin(i*2.25f)+.44f*Cos(i*7.65f);
            height=Max(.86f,height);
            Rod(p,p+Y*height*.82f,.045f,.024f,0x776450,6);
            for(int tier=0;tier<5;tier++)
            {
                float r=height*(.19f-.022f*tier);
                var crown=p+Y*(height*(.16f+.134f*tier));
                Turn(crown,foliage[i%4],9,(0,.012f,.46f),(-.13f*r,r,.73f),
                    (.53f*r,.52f*r,.94f),(.302f*height,.003f,1.06f));
            }
        }
    }

    // Share vertices on the curved horizon so lighting stays continuous through the corner.
    void Panorama()
    {
        const int spans=56;
        for(int i=0;i<=spans;i++)
        {
            float u=i/(float)spans,angle=2.84f-3.23f*u;
            var p=11f*new Vector3(-Sin(angle),0,Cos(angle));
            int k=points.Count;
            points.Add(p-4*Y); uv.Add(new Vector2(u,.509f));
            points.Add(p+11*Y); uv.Add(new Vector2(u,.991f));
            if(i==0)continue;
            Face(k-2,k-1,k+1);
            Face(k-2,k+1,k);
        }
    }

    static Color Skyline(float u,float v)
    {
        const float shore=.349f;
        if(v<shore)
        {
            float ripple=PerlinNoise(37*u,v*207)+.21f*Sin(3*u+807*v);
            return Color.Lerp(RGB(0x529598),RGB(0xE6F0E9),.72f*v/shore+.39f*(ripple-.5f));
        }
        float hill=.372f+.02f*Sin(29*u)+.016f*PerlinNoise(49*u,3);
        if(v<PineEdge(u,hill,277,.015f))
            return Color.Lerp(RGB(0xADC4AC),RGB(0x528680),(v-shore)*13);
        float mid=.413f+.033f*Sin(17*u+1)+.04f*PerlinNoise(24*u,8);
        if(v<mid)return Color.Lerp(RGB(0xC5DBD1),RGB(0x719999),(v-shore)*8);
        float ridge=.467f+.063f*Sin(22*u)+.039f*Sin(47*u)+.068f*PerlinNoise(73*u,1);
        if(v<ridge)return Color.Lerp(RGB(0xEBEFEB),RGB(0x9FBED3),(v-.394f)*6);
        float cloud=PerlinNoise(11*u,33*v)+.26f*PerlinNoise(48*u,133*v);
        Color sky=Color.Lerp(RGB(0xFFF4DA),RGB(0x68B3EE),SmoothStep(0,1,(v-.42f)*2.39f));
        return Color.Lerp(sky,RGB(0xFFF9F0),.85f*SmoothStep(0,1,(cloud-.61f)*4));
    }

    static float PineEdge(float u,float ridge,float frequency,float height)
    {
        float cell=Floor(u*frequency);
        float scale=.56f+.38f*Sin(cell*32.511f)+.14f*Cos(cell*9.71f);
        float x=Abs(Repeat(u*frequency,1)-.5f);
        return ridge+height*scale*Clamp01(1-2.08f*x+.064f*Cos(x*68));
    }

    static Color Lake(float u,float v)
    {
        float x=(u-.671f)*2.27f,y=v-.67f;
        float distance=x*x+y*y;
        Color sky=Color.Lerp(RGB(0xFFD79B),RGB(0x6E99A3),SmoothStep(0,1,(v-.56f)*2.24f));
        sky=Color.Lerp(sky,RGB(0xFFBA77),.71f*Exp(-distance*5));
        float cloud=PerlinNoise(5.5f*u,25*v)+.3f*PerlinNoise(16*u,80*v);
        sky=Color.Lerp(sky,RGB(0xFFF1D2),.48f*SmoothStep(0,1,(cloud-.65f)*4));
        if(distance<.0179f) sky=RGB(0xFFF5C9);
        float ridge=.51f+.19f*Abs(Sin(6*u-.74f))+.07f*Sin(19*u+.52f)+.044f*PerlinNoise(u*84,2);
        ridge-=.20f*Exp(-x*x*4.5f);
        float mid=.47f+.066f*Sin(15*u+1.63f)+.054f*Cos(u*6.1f)+.057f*PerlinNoise(27*u,2);
        float near=.373f+.118f*Cos(6.41f*u-.41f)+.031f*Sin(21*u+.48f);
        Color c=sky;
        if(v<ridge)c=Color.Lerp(RGB(0xF7BE88),RGB(0xAB8082),Clamp01((v-.43f)*3));
        if(v<mid)c=Color.Lerp(RGB(0xE4BD98),RGB(0x637687),Clamp01((v-.35f)*5.2f));
        if(v<PineEdge(u,near,142,.031f))c=Color.Lerp(RGB(0x809391),RGB(0x245863),Clamp01((v-.34f)*6));
        if(v<.355f)
        {
            float wave=Sin(v*628+u*13+4*PerlinNoise(32*u,v*97));
            float reflect=Abs(x+.082f*wave+.035f*Sin(v*474));
            c=Color.Lerp(RGB(0x2E7379),RGB(0xEEC69B),v*2.66f+.035f*wave);
            if(reflect<.036f+.34f*v && wave>-.38f)c=RGB(0xFFE5A4);
            float land=.19f-.25f*Sin(u*4.05f-.32f)+.027f*Sin(u*28);
            if(v<PineEdge(u,land,58,.086f))c=RGB(0x235357);
            float bank=.125f-.205f*Sin(u*3.57f)+.023f*Sin(u*17+.1f);
            if(v<PineEdge(u,bank,31,.139f))c=RGB(0x153B40);
            // A single lateen sail and its short reflection.
            float q=u-.531f;
            if(v>.218f && v<.314f && q<-.001f && q>(v-.314f)*.32f)c=RGB(0xFFF0BA);
            if(v>.218f && v<.289f && q>.001f && q<(.289f-v)*.29f)c=RGB(0xF49259);
            if(v<.218f && v>.205f+10*q*q && Abs(q)<.025f)c=RGB(0x213744);
            if(v<.205f && v>.159f && Abs(q)<.018f && wave>.46f)c=RGB(0xFDC893);
        }
        if(v>.68f && u>.29f && u<.57f)
            for(int i=0;i<3;i++)
            {
                float span=.019f-.003f*i;
                float q=Abs((u-.369f-.059f*i)/span);
                float alt=.806f+.036f*Sin(2.35f*i);
                if(q<1 && Abs(v-alt-span*Sin(q*2.43f))<.0053f*(1-q*q))c=RGB(0x324B4E);
            }
        return c;
    }
}
