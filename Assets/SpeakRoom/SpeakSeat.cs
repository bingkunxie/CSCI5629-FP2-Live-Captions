using UnityEngine;
using Meta.XR.MRUtilityKit;
using Label=Meta.XR.MRUtilityKit.MRUKAnchor.SceneLabels;

// A horizontal top face in world metres. MRUK volumes are anchor-local, not world AABBs.
public readonly struct SpeakSeat
{
    public readonly Vector3 center, right, forward;
    public readonly float halfWidth, halfDepth;
    public SpeakSeat(Vector3 point,Vector3 axis,float w,float d)
    {
        center=point;
        right=Vector3.ProjectOnPlane(axis,Vector3.up).normalized;
        forward=Vector3.Cross(right,Vector3.up);
        halfWidth=w*.5f;
        halfDepth=d*.5f;
    }

    public static bool Eligible(float top,float floor,float width,float depth)
    {
        float h=top-floor;
        return h>.02f && h<SpeakHumans.StandingHeight*.5f && width>=.35f && depth>=.35f;
    }

    public static bool TryRead(MRUKAnchor anchor,float floor,out SpeakSeat seat)
    {
        seat=default;
        const Label skip=Label.FLOOR|Label.CEILING|Label.WALL_FACE|Label.INVISIBLE_WALL_FACE|
            Label.INNER_WALL_FACE|Label.DOOR_FRAME|Label.WINDOW_FRAME|Label.GLOBAL_MESH|Label.WALL_ART;
        if((anchor.Label&skip)!=0)return false;
        var t=anchor.transform;
        if(anchor.VolumeBounds is Bounds box)
        {
            Vector3 x=t.TransformVector(Vector3.right*box.size.x);
            Vector3 y=t.TransformVector(Vector3.up*box.size.y);
            Vector3 z=t.TransformVector(Vector3.forward*box.size.z);
            if(Mathf.Abs(x.normalized.y)>.98f)(x,z)=(z,x);
            if(Mathf.Abs(y.normalized.y)>.98f)(y,z)=(z,y);
            if(Mathf.Abs(z.normalized.y)<.98f)return false;
            Vector3 top=t.TransformPoint(box.center)+z*(Mathf.Sign(z.y)*.5f);
            seat=new SpeakSeat(top,x,x.magnitude,y.magnitude);
        }
        else if(anchor.PlaneRect is Rect rect && t.forward.y>.98f)
            seat=new SpeakSeat(t.TransformPoint(rect.center),t.right,rect.width,rect.height);
        else return false;
        return Eligible(seat.center.y,floor,seat.halfWidth*2,seat.halfDepth*2);
    }

    public float Distance(Vector3 point)
    {
        Vector3 v=point-center;
        float x=Mathf.Max(0,Mathf.Abs(Vector3.Dot(v,right))-halfWidth);
        float z=Mathf.Max(0,Mathf.Abs(Vector3.Dot(v,forward))-halfDepth);
        return Mathf.Sqrt(x*x+z*z);
    }

    // Sit near the edge facing the learner. A long sofa retains the selected lateral position.
    public Vector3 Perch(Vector3 point,Vector3 viewer)
    {
        Vector3 v=viewer-center;
        float x=Vector3.Dot(v,right),z=Vector3.Dot(v,forward);
        float w=halfWidth-.165f,d=halfDepth-.165f;
        if(Mathf.Abs(x)-w>Mathf.Abs(z)-d)
            return center+right*(Mathf.Sign(x)*w)+forward*Mathf.Clamp(Vector3.Dot(point-center,forward),-d,d);
        return center+forward*(Mathf.Sign(z)*d)+right*Mathf.Clamp(Vector3.Dot(point-center,right),-w,w);
    }

    public void Outline(LineRenderer line)
    {
        Vector3 c=center+Vector3.up*.012f,r=right*halfWidth,f=forward*halfDepth;
        line.SetPosition(0,c-r-f);line.SetPosition(1,c+r-f);
        line.SetPosition(2,c+r+f);line.SetPosition(3,c-r+f);
    }
}
