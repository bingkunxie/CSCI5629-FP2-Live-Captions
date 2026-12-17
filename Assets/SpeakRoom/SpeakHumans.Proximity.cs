using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

public partial class SpeakHumans
{
    // Use the same three renderers at either distance. The normal desk view never
    // needs a second copy of the cast. Each sampler is a pure function of u and v.
    sealed class Patch
    {
        public Func<float,float,Vector3> sample;
        public MeshFilter target;
        public Grid normal,close;
        public bool skin,wrap;
        public int width,height,reduceAt;
    }
    readonly List<Patch> patches=new(3);
    CancellationTokenSource detailLifetime;
    Task<Grid> pendingDetail;
    int uploaded;
    float lastNear;
    bool closeView,detailFailed;
    public bool CloseView=>closeView;
    public int DetailReduction {get;private set;}
    float slowTime;

    Grid Scalable(Transform parent,string label,Material mat,int nx,int ny,
        Func<float,float,Vector3> point,int width,int height,bool wrap=false,bool skin=false,int reduceAt=2)
    {
        var grid=Surface(parent,label,mat,nx,ny,point,false,wrap);
        var filter=grid.root.GetComponent<MeshFilter>();
        patches.Add(new Patch{sample=point,target=filter,normal=grid,width=width,height=height,wrap=wrap,skin=skin,reduceAt=skin?0:reduceAt});
        if(!skin)
        {
            grid.vertices=null;
            grid.uv=null;
            if(Application.isPlaying)grid.mesh.UploadMeshData(true);
        }
        return grid;
    }

    // Sample the original sculpt, not a planar split of the desk mesh. The worker
    // owns only numeric arrays and never touches a Transform, Renderer or Mesh.
    static Grid SampleDetail(Func<float,float,Vector3> sample,int nx,int ny,bool skin,bool wrap,CancellationToken token)
    {
        int stride=nx+1,n=stride*(ny+1);
        var g=new Grid{cols=nx,rows=ny,vertices=new Vector3[n],uv=new Vector2[n],normals=new Vector3[n]};
        if(skin)g.muscles=new(36000);
        for(int j=0;j<=ny;j++)
        {
            token.ThrowIfCancellationRequested();
            for(int i=0;i<=nx;i++)
            {
                int k=j*stride+i;
                float u=(float)i/nx,v=(float)j/ny;
                var p=sample(u,v);
                g.vertices[k]=p;
                g.uv[k]=skin?SkinUV(p):new Vector2(u,v);
                if(skin)
                {
                    var w=Muscles(p);
                    if(w.x+w.y>.001f)g.muscles.Add((k,p,w));
                }
            }
        }
        g.indices=Triangles(nx,ny,false);
        for(int j=0;j<=ny;j++)
        {
            token.ThrowIfCancellationRequested();
            for(int i=0;i<=nx;i++)
            {
                int k=j*stride+i;
                int a=j*stride+(i==0?(wrap?nx-1:0):i-1);
                int b=j*stride+(i==nx?(wrap?1:nx):i+1);
                var du=g.vertices[b]-g.vertices[a];
                var dv=g.vertices[j==ny?k:k+stride]-g.vertices[j==0?k:k-stride];
                var cross=Vector3.Cross(dv,du);
                float len=cross.magnitude;
                g.normals[k]=len>1e-12f?cross/len:(j<ny/2?Vector3.down:Vector3.up);
            }
        }
        return g;
    }

    void PublishDetail(Patch patch,Grid g)
    {
        var mesh=Keep(new Mesh{name=patch.normal.mesh.name+" • close",indexFormat=IndexFormat.UInt32});
        if(patch.skin)mesh.MarkDynamic();
        mesh.vertices=g.vertices;
        mesh.normals=g.normals;
        mesh.uv=g.uv;
        mesh.SetIndices(g.indices,MeshTopology.Triangles,0,false);
        var bounds=patch.normal.mesh.bounds;
        bounds.Expand(.012f);
        mesh.bounds=bounds;
        g.mesh=mesh;
        g.normals=null;
        g.indices=null;
        g.uv=null;
        if(!patch.skin)
        {
            mesh.UploadMeshData(true);
            g.vertices=null;
        }
        patch.close=g;
        uploaded++;
    }

    void SelectDetail(bool close)
    {
        if(close==closeView)return;
        foreach(var p in patches)
        {
            if(!p.target)continue;
            var grid=close?p.close:p.normal;
            p.target.sharedMesh=grid.mesh;
            if(p.skin)visage=grid;
        }
        slowTime=0;
        DetailReduction=0;
        closeView=close;
        // The inactive face has not moved. Put it into this exact syllable now.
        if(visage?.mesh)MoveSkin();
    }

    // A short hitch or an app suspension should not change the model. Under
    // sustained load on the 72 Hz headset, reuse the desk jacket first, then
    // the hair. Keep the detailed animated face. Retry only on the next approach.
    void ObserveDetailFrame(float dt)
    {
        if(!closeView || DetailReduction==2 || dt<=0 || dt>.12f)return;
        slowTime=Max(0,slowTime+(dt>1.5f/72f?dt:-.25f*dt));
        if(slowTime<.48f)return;
        slowTime=0;
        DetailReduction++;
        foreach(var p in patches)
            if(p.reduceAt==DetailReduction && p.target)p.target.sharedMesh=p.normal.mesh;
    }

    void UpdateDetail()
    {
        if(!head || !face || detailFailed || patches.Count==0)return;
        float distance=(head.position-face.position).sqrMagnitude;
        if(distance>1.55f*1.55f)SelectDetail(false);
        if(distance>1.72f*1.72f)
        {
            if((uploaded>0 || pendingDetail!=null) && Time.unscaledTime-lastNear>4f)ReleaseDetail();
            return;
        }
        lastNear=Time.unscaledTime;
        if(uploaded==patches.Count)
        {
            if(closeView)ObserveDetailFrame(Time.unscaledDeltaTime);
            else if(distance<1.38f*1.38f)SelectDetail(true);
            return;
        }
        var patch=patches[uploaded];
        if(pendingDetail==null)
        {
            detailLifetime??=new CancellationTokenSource();
            var token=detailLifetime.Token;
            pendingDetail=Task.Run(()=>SampleDetail(patch.sample,patch.width,patch.height,patch.skin,patch.wrap,token),token);
        }
        else if(pendingDetail.IsCompleted)
        {
            try{PublishDetail(patch,pendingDetail.GetAwaiter().GetResult());}
            catch(Exception e)
            {
                detailFailed=true;
                Debug.LogWarning("[SpeakRoom] Keeping desk mesh. "+e.GetType().Name);
                ReleaseDetail();
            }
            pendingDetail=null;
        }
    }

    void ReleaseDetail()
    {
        detailLifetime?.Cancel();
        detailLifetime?.Dispose();
        detailLifetime=null;
        pendingDetail=null;
        SelectDetail(false);
        foreach(var patch in patches)
        {
            if(patch.close==null)continue;
            var mesh=patch.close.mesh;
            owned.Remove(mesh);
            if(mesh){if(Application.isPlaying)Destroy(mesh);else DestroyImmediate(mesh);}
            patch.close=null;
        }
        uploaded=0;
    }

#if UNITY_EDITOR
    public void PreviewDetail(bool close)
    {
        if(close)while(uploaded<patches.Count)
        {
            var p=patches[uploaded];
            PublishDetail(p,SampleDetail(p.sample,p.width,p.height,p.skin,p.wrap,CancellationToken.None));
        }
        SelectDetail(close);
    }
#endif
}
