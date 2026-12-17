using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

// All dimensions are metres. Meshes and materials are owned by this instance.
public partial class SpeakHumans
{
    readonly List<UnityEngine.Object> owned = new();
    readonly Dictionary<string,Material> palette = new();
    T Keep<T>(T item) where T : UnityEngine.Object { owned.Add(item); return item; }
    void OnDestroy()
    {
        foreach (var item in owned)
            if (item) { if (Application.isPlaying) Destroy(item); else DestroyImmediate(item); }
    }

    static Vector3 P(float x,float y,float z) => new(x,y,z);
    static readonly Dictionary<string,Color> swatches = new();
    static Color Paint(string hex)
    {
        if (swatches.TryGetValue(hex,out var c)) return c;
        ColorUtility.TryParseHtmlString("#"+hex,out c);
        swatches[hex]=c;
        return c;
    }
    Material Dye(string hex, float gloss=.18f)
    {
        if (palette.TryGetValue(hex,out var m)) return m;
        m=Keep(new Material(Shader.Find("Universal Render Pipeline/Lit")) { name=hex });
        m.SetColor("_BaseColor",Paint(hex));
        m.SetFloat("_Smoothness",gloss);
        if (gloss>.55f) m.SetFloat("_Metallic",.55f);
        palette[hex]=m;
        return m;
    }
    Material Painted(string name,int w,int h,Func<float,float,Color> sample)
    {
        var tex=Keep(new Texture2D(w,h,TextureFormat.RGBA32,true) {name=name,wrapMode=TextureWrapMode.Clamp});
        var pixels=new Color32[w*h];
        for(int y=0;y<h;y++) for(int x=0;x<w;x++) pixels[y*w+x]=sample((x+.5f)/w,(y+.5f)/h);
        tex.SetPixels32(pixels);
        tex.Apply(true,true);
        var m=Keep(new Material(Dye("FFFFFF")) {name=name});
        m.SetTexture("_BaseMap",tex);
        return m;
    }
    static Transform Joint(Transform parent,string label,Vector3 pos=default)
    {
        var t=new GameObject(label).transform;
        t.SetParent(parent,false);
        t.localPosition=pos;
        return t;
    }

    Transform examinerArms;

    // Subdivide the underlying curves, not the triangles of an already flattened mesh.
    // The learner and tracked OpenXR hands use their existing geometry.
    bool Refine(Transform parent)=>parent.IsChildOf(examiner) ||
        (examinerArms && parent.IsChildOf(examinerArms));
    static int Dense(int segments)=>segments+(segments+3)/4;
    static int[] Triangles(int nx,int ny,bool flip)
    {
        var triangles=new int[nx*ny*6];
        int k=0;
        for(int j=0;j<ny;j++)for(int i=0;i<nx;i++)
        {
            int a=j*(nx+1)+i,b=a+nx+1;
            triangles[k++]=a; triangles[k++]=b; triangles[k++]=a+1;
            triangles[k++]=a+1; triangles[k++]=b; triangles[k++]=b+1;
        }
        if(flip)Array.Reverse(triangles);
        return triangles;
    }

    // A regular parametric grid. Moving eyelids and lips reuse their buffers.
    sealed class Grid
    {
        public int cols,rows;
        public Mesh mesh;
        public Vector3[] vertices,normals;
        public int[] indices;
        public List<(int index,Vector3 neutral,Vector2 weights)> muscles;
        public Vector2[] uv;
        public Transform root;
        public void Upload(bool texture=false)
        {
            // All live eye, brow and lip patches stay within the same head-local box.
            mesh.SetVertices(vertices,0,vertices.Length,UnityEngine.Rendering.MeshUpdateFlags.DontRecalculateBounds);
            if(texture) mesh.uv=uv;
            mesh.RecalculateNormals();
        }
    }
    Grid Surface(Transform parent,string label,Material mat,int nx,int ny,
                 Func<float,float,Vector3> point=null,bool flip=false,bool wrap=false,bool sampledPath=false)
    {
        if(point!=null && !sampledPath && Refine(parent))
        {
            nx=Dense(nx);
            ny=Dense(ny);
        }
        var t=Joint(parent,label);
        var mesh=Keep(new Mesh {name=label});
        var g=new Grid{root=t,mesh=mesh,cols=nx,rows=ny,
            vertices=new Vector3[(nx+1)*(ny+1)],uv=new Vector2[(nx+1)*(ny+1)]};
        int[] triangles=Triangles(nx,ny,flip);
        for(int j=0;j<=ny;j++) for(int i=0;i<=nx;i++)
        {
            int a=j*(nx+1)+i;
            float u=(float)i/nx,v=(float)j/ny;
            g.uv[a]=new Vector2(u,v);
            if(point!=null) g.vertices[a]=point(u,v);
        }
        if(point==null) mesh.MarkDynamic();
        mesh.vertices=g.vertices;
        mesh.uv=g.uv;
        mesh.triangles=triangles;
        if(point==null)mesh.bounds=new Bounds(Vector3.zero,new Vector3(.20f,.26f,.20f));
        mesh.RecalculateNormals();
        if(wrap)
        {
            var n=mesh.normals;
            for(int i=0;i<n.Length;i+=nx+1) n[i]=n[i+nx]=(n[i]+n[i+nx]).normalized;
            mesh.normals=n;
        }
        t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
        var renderer=t.gameObject.AddComponent<MeshRenderer>();
        renderer.sharedMaterial=mat;
        renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        return g;
    }

    Transform Oval(Transform parent,string label,Material mat,Vector3 center,Vector3 radius,int n=16)
    {
        var t=Surface(parent,label,mat,n,n/2,(u,v)=>{
            float a=2*PI*u,b=PI*(v-.5f);
            return Vector3.Scale(radius,P(Sin(a)*Cos(b),Sin(b),-Cos(a)*Cos(b)));
        },false,true).root;
        t.localPosition=center;
        return t;
    }
    // Loft sections describe height, half-width, depth radius and centre Z.
    static Vector4 Section(float y,float w,float d,float z=0) => new(y,w,d,z);
    static Vector4 Spline(Vector4[] nodes,float t)
    {
        t=Clamp01(t)*(nodes.Length-1);
        int i=Min((int)t,nodes.Length-2);
        t-=i;
        var a=nodes[Max(i-1,0)];var b=nodes[i];var c=nodes[i+1];var d=nodes[Min(i+2,nodes.Length-1)];
        return b+.5f*t*((c-a)+t*((2*a-5*b+4*c-d)+t*(3*b-a-3*c+d)));
    }
    Transform Loft(Transform parent,string label,Material mat,params Vector4[] nodes)
    {
        return Surface(parent,label,mat,32,(nodes.Length-1)*3,(u,v)=>{
            var p=Spline(nodes,v);
            return P(Sin(2*PI*u)*p.y,p.x,p.w-Cos(2*PI*u)*p.z);
        },false,true).root;
    }
    Transform Line(Transform parent,string name,Material mat,float thickness,params Vector3[] points)
    {
        var nodes=Array.ConvertAll(points,p=>new Vector4(p.x,p.y,p.z,0));
        return Sweep(parent,name,mat,t=>(Vector3)Spline(nodes,t),t=>thickness,Max(4,(nodes.Length-1)*3));
    }
    Transform Sweep(Transform parent,string name,Material mat,Func<float,Vector3> path,Func<float,float> radius,
                    int steps=14,int sides=8)
    {
        if(Refine(parent))
        {
            steps=Dense(steps);
            sides=Dense(sides);
        }
        var basis=new Quaternion[steps+1];
        var centers=new Vector3[steps+1];
        var axis=Vector3.up;
        var rotation=Quaternion.identity;
        for(int i=0;i<=steps;i++)
        {
            float t=(float)i/steps;
            centers[i]=path(t);
            var next=(path(Min(1,t+.001f))-path(Max(0,t-.001f))).normalized;
            rotation=Quaternion.FromToRotation(axis,next)*rotation;
            basis[i]=rotation;
            axis=next;
        }
        return Surface(parent,name,mat,sides,steps,(u,v)=>{
            int j=RoundToInt(v*steps);
            return centers[j]+basis[j]*P(Sin(u*2*PI),0,-Cos(u*2*PI))*radius(v);
        },false,true,true).root;
    }

    // Combine rigid parts within each articulated group to limit standalone renderers on Quest.
    void Batch(Transform root)
    {
        var groups=new Dictionary<Material,List<CombineInstance>>();
        var objects=new List<GameObject>();
        var matrix=root.worldToLocalMatrix;
        foreach(var f in root.GetComponentsInChildren<MeshFilter>())
        {
            if(patches.Exists(p=>p.target==f))continue;
            var mat=f.GetComponent<MeshRenderer>().sharedMaterial;
            if(!groups.TryGetValue(mat,out var parts)) groups[mat]=parts=new List<CombineInstance>();
            parts.Add(new CombineInstance{mesh=f.sharedMesh,transform=matrix*f.transform.localToWorldMatrix});
            objects.Add(f.gameObject);
        }
        foreach(var pair in groups)
        {
            var mesh=Keep(new Mesh {name=root.name+" "+pair.Key.name});
            int vertexCount=0;
            foreach(var source in pair.Value)vertexCount+=source.mesh.vertexCount;
            if(vertexCount>65535)mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.CombineMeshes(pair.Value.ToArray());
            // Rigid parts never change after batching. Retain CPU data only for editor checks.
            if(Application.isPlaying)mesh.UploadMeshData(true);
            var t=Joint(root,mesh.name);
            t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=t.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=pair.Key;
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            foreach(var part in pair.Value)
            {
                owned.Remove(part.mesh);
                if(Application.isPlaying) Destroy(part.mesh); else DestroyImmediate(part.mesh);
            }
        }
        foreach(var item in objects)
        {
            if (!item) continue;
            item.SetActive(false);
            if(Application.isPlaying) Destroy(item); else DestroyImmediate(item);
        }
    }
}
