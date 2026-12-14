using UnityEngine;
using static UnityEngine.Mathf;

public partial class SpeakHumans
{
    // Desk-local ambient shadows soften with height. No full-scene shadow pass on mobile.
    public Material DeskSurface { get; set; }
    readonly int[] palms={Shader.PropertyToID("_Palm0"),Shader.PropertyToID("_Palm1"),
        Shader.PropertyToID("_Palm2"),Shader.PropertyToID("_Palm3")};
    readonly int[] axes={Shader.PropertyToID("_Axis0"),Shader.PropertyToID("_Axis1"),
        Shader.PropertyToID("_Axis2"),Shader.PropertyToID("_Axis3")};

    void ContactShadows()
    {
        if(!DeskSurface)return;
        for(int i=0;i<4;i++)
        {
            var arm=i<2?exam[i]:learner[i-2];
            Vector3 wrist=arm.hand.position;
            Vector3 fingers=arm.fingers.IndexTip;
            Vector3 contact=Vector3.Lerp(wrist,fingers,.48f);
            float h=Max(0,contact.y-.767f);
            var axis=new Vector2(fingers.x-wrist.x,fingers.z-wrist.z);
            float reach=axis.magnitude;
            axis=reach<.01f?Vector2.up:axis/reach;
            float opacity=.5f*Exp(-11*h)*InverseLerp(.66f,.744f,contact.y);
            DeskSurface.SetVector(palms[i],new Vector4(contact.x+.009f+h*.25f,contact.z+.007f+h*.21f,opacity,0));
            DeskSurface.SetVector(axes[i],new Vector4(axis.x,axis.y,1/(.063f+reach*.61f+.45f*h),1/(.075f+h*.42f)));
        }
    }
}
