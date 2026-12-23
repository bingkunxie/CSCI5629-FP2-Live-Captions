using UnityEngine;
using static UnityEngine.Mathf;

public partial class SpeakHumans
{
    // Root and tip follow the original scalp surface. The middle lifts through
    // the silhouette. Ribbons use the cap's own UVs and batch with its material.
    void Comb(Transform parent,Material mat,System.Func<float,float,Vector3> cap,
        float start,float drift,float length,float width,float lift,float bend)
    {
        Vector2 Map(float t,float f)
        {
            float fall=Sin(PI*t);
            float w=width*(.04f+.96f*fall);
            return new Vector2(start+drift*t+fall*bend+(f-.5f)*w,.006f+length*t);
        }
        var lockMesh=Surface(parent,"Comb ridge",mat,4,22,(u,v)=>{
            var uv=Map(v,u);
            var p=cap(uv.x,uv.y);
            var n=(p-P(0,0,.081f)).normalized;
            float arch=Sin(PI*u)*Sin(PI*v);
            float ridge=Sin(PI*4*u+.92f*Sin(PI*v*2));
            return p+n*(lift*(1+.16f*ridge)*arch-.00045f);
        });
        for(int i=0;i<lockMesh.uv.Length;i++)
        {
            var t=lockMesh.uv[i];
            lockMesh.uv[i]=Map(t.y,t.x);
        }
        lockMesh.mesh.uv=lockMesh.uv;
    }

    void CurlCrown(Transform t,Material cap,System.Func<float,float,Vector3> scalp)
    {
        // Small tapered coils break up the hairline, especially in three-quarter view.
        for(int i=0;i<66;i++)
        {
            float u=.5f+(i%22-10.5f)*.021f+.006f*Sin(i*17);
            float v=Clamp(.081f+.316f*(i/22)+.078f*Sin(i*2.45f)+.032f*Cos(i*13),.029f,.94f);
            var center=scalp(u,v);
            var n=(center-P(0,0,.081f)).normalized;
            var x=Vector3.Cross(n,Vector3.up).normalized;
            var y=Vector3.Cross(n,x);
            float size=.0042f+.00157f*Sin(i*24.4f);
            Sweep(t,"Coil",cap,f=>{
                float a=PI*(f*1.65f+.41f*i);
                return center+size*(x*Cos(a)+y*Sin(a)+n*(1.14f*Sin(f*PI)-.96f));
            },f=>.00225f*Sin(PI*f),11,5);
        }
    }

    // Add folds only where the sleeve bends. Keep wrist and shoulder attachment
    // rings unchanged and leave the tracked participant's sleeves alone.
    void SleeveCreases(Transform sleeve,bool upper,int side)
    {
        var mesh=sleeve.GetComponent<MeshFilter>().sharedMesh;
        var points=mesh.vertices;
        for(int i=0;i<points.Length;i++)
        {
            var p=points[i];
            float t=upper?1-p.y:p.y;
            float a=Atan2(p.x*side,-p.z);
            float wrinkle=t+.049f*Sin(a+.36f)+.023f*Cos(a*2);
            float roll=.0031f*G(wrinkle-.16f,0,.046f,1)-.0028f*G(wrinkle-.219f,0,.033f,1)
                +.0019f*G(wrinkle-.277f,0,.032f,1)-.0011f*G(wrinkle-.35f,0,.038f,1);
            // Fine secondary folds roll across the elbow at an oblique angle.
            roll+=.00098f*Sin(54*wrinkle+.65f*Sin(4*a))*G(wrinkle-.24f,0,.136f,1);
            float edge=SmoothStep(0,1,t*12);
            points[i]+=P(p.x,0,p.z).normalized*roll*edge;
        }
        mesh.vertices=points;
        mesh.RecalculateNormals();
        var normals=mesh.normals;
        int around=Dense(32);
        for(int i=0;i<normals.Length;i+=around+1)
            normals[i]=normals[i+around]=(normals[i]+normals[i+around]).normalized;
        mesh.normals=normals;
        mesh.RecalculateBounds();
    }

    // Hand-rolled light along the fold, with shadow inside the cut edge.
    void LapelEdge(Transform body,Material mat,System.Func<float,float,Vector3> surface)
    {
        // Fine pick stitching follows the rolled edge, tapering at both ends.
        for(int i=0;i<23;i++)
        {
            float start=.062f+i*.038f;
            Sweep(body,"Lapel stitch",mat,t=>surface(.78f,start+.021f*t)
                -Vector3.forward*(.00038f+.00029f*Sin(PI*t)),t=>.00038f*Sin(PI*t),3,4);
        }
        Sweep(body,"Facing roll",mat,t=>surface(.87f,t)-Vector3.forward*.00057f,
            t=>.00084f*Sin(PI*t),32,6);
        Sweep(body,"Tailored edge",mat,t=>surface(t,.995f)-Vector3.forward*.0004f,
            t=>.00135f*Sin(PI*t),19,6);
    }
}
