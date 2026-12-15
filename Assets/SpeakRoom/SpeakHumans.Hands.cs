using System;
using UnityEngine;
using UnityEngine.XR.Hands;
using static UnityEngine.Mathf;

public partial class SpeakHumans
{
    // One Meta OpenXR skinned mesh per hand. Both live tracking and authored
    // gestures drive the same transform chain, in wrist space (+Z to fingers).
    sealed class HandRig
    {
        readonly int side;
        readonly Transform[] bones=new Transform[XRHandJointID.EndMarker.ToIndex()];
        readonly Pose[] rest=new Pose[XRHandJointID.EndMarker.ToIndex()];
        public Vector3 IndexTip => bones[XRHandJointID.IndexTip.ToIndex()].position;

#if UNITY_EDITOR
        readonly SkinnedMeshRenderer previewSkin;
        readonly Mesh preview;
#endif
        public HandRig(SpeakHumans owner,GameObject model,Transform parent,int side,Material complexion)
        {
            this.side=side;
            var instance=Instantiate(model,parent,false);
            var renderer=instance.GetComponentInChildren<SkinnedMeshRenderer>();
            renderer.sharedMaterial=complexion;
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            const string prefix="XRHand_";
            foreach(var bone in instance.GetComponentsInChildren<Transform>())
            {
                string name=bone.name;
                if(!name.StartsWith(prefix,StringComparison.Ordinal) ||
                    !Enum.TryParse(name.Substring(prefix.Length),out XRHandJointID id)) continue;
                bones[id.ToIndex()]=bone;
                rest[id.ToIndex()]=new Pose(bone.localPosition,bone.localRotation);
            }
            for(int i=0;i<bones.Length;i++)
                if(!bones[i]) throw new InvalidOperationException("Missing OpenXR hand joint "+XRHandJointIDUtility.FromIndex(i));

            // Meta's FBX carries a centimetre conversion on its root even though
            // its bone offsets already use metres. Preserve only the actor scale.
            var wrist=bones[XRHandJointID.Wrist.ToIndex()];
            instance.transform.localScale*=parent.lossyScale.x/wrist.lossyScale.x;
            renderer.rootBone=wrist;
            // The FBX bounds describe a spread hand and don't include a closed fist.
            renderer.localBounds=new Bounds(P(0,-.025f,.075f),P(.27f,.24f,.31f));
#if UNITY_EDITOR
            // Batch still captures call Camera.Render repeatedly within one frame.
            // Force a fresh skinning pass for each pose in those previews only.
            if(!Application.isPlaying)
            {
                previewSkin=renderer;
                preview=owner.Keep(new Mesh { name="Hand preview" });
                var still=Joint(renderer.transform,"Hand preview");
                still.gameObject.AddComponent<MeshFilter>().sharedMesh=preview;
                var display=still.gameObject.AddComponent<MeshRenderer>();
                display.sharedMaterial=complexion;
                display.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.enabled=false;
            }
#endif
        }

        void Move(int i,Vector3 position,Quaternion rotation,float blend)
        {
            var bone=bones[i];
            if(blend>=1)
            {
                bone.SetLocalPositionAndRotation(position,rotation);
                return;
            }
            bone.SetLocalPositionAndRotation(Vector3.Lerp(bone.localPosition,position,blend),
                Quaternion.Slerp(bone.localRotation,rotation,blend));
        }

        public void Follow(XRHand tracked,Pose wrist,float blend)
        {
            // Preserve each joint's last local pose during partial occlusion. A missing
            // parent must never cause its child to jump into the wrist's coordinate space.
            if(tracked.GetJoint(XRHandJointID.Palm).TryGetPose(out var palm))
                Relative(XRHandJointID.Palm.ToIndex(),wrist,palm,blend);
            for(var finger=XRHandFingerID.Thumb;finger<=XRHandFingerID.Little;finger++)
            {
                var parent=wrist;
                for(int i=finger.GetFrontJointID().ToIndex();i<=finger.GetBackJointID().ToIndex();i++)
                {
                    if(!tracked.GetJoint(XRHandJointIDUtility.FromIndex(i)).TryGetPose(out var joint)) break;
                    if(!Relative(i,parent,joint,blend)) break;
                    parent=joint;
                }
            }
        }

        bool Relative(int i,Pose parent,Pose child,float blend)
        {
            var inverse=Quaternion.Inverse(parent.rotation);
            var local=inverse*(child.position-parent.position);
            // Drop malformed samples before a bad joint can stretch the skin.
            float nominal=rest[i].position.magnitude;
            float length=local.magnitude;
            if(!(length>nominal*.45f && length<nominal*1.75f && Quaternion.Dot(child.rotation,child.rotation)>.8f))
                return false;
            Move(i,local,inverse*child.rotation,blend);
            return true;
        }

        public void Shape(float curl,float index,float thumb,float blend)
        {
            void Set(XRHandJointID id,Quaternion rotation)
            {
                int i=id.ToIndex();
                Move(i,rest[i].position,rotation,blend);
            }
            void Reset(XRHandJointID id) => Set(id,rest[id.ToIndex()].rotation);

            Reset(XRHandJointID.Palm);
            Set(XRHandJointID.ThumbMetacarpal,Quaternion.Euler(-7+40*thumb,side*(-32+21*thumb),side*(67+26*thumb)));
            Set(XRHandJointID.ThumbProximal,Quaternion.Euler(7+17*thumb,0,0));
            Set(XRHandJointID.ThumbDistal,Quaternion.Euler(5+30*thumb,0,0));
            Reset(XRHandJointID.ThumbTip);
            for(int f=0;f<4;f++)
            {
                var finger=(XRHandFingerID)(f+1);
                var root=finger.GetFrontJointID();
                float amount=f==0?index:Clamp01(curl*(.94f+.04f*f));
                float spread=side*(f*3.7f-5)*(1-.78f*amount);
                var direction=Quaternion.Euler(1+amount*68,spread,side*(3-2*f));
                Reset(root);
                Set(root+1,Quaternion.Inverse(rest[root.ToIndex()].rotation)*direction);
                Set(root+2,Quaternion.Euler(4+amount*96,0,0));
                Set(root+3,Quaternion.Euler(1+amount*56,0,0));
                Reset(finger.GetBackJointID());
            }
#if UNITY_EDITOR
            if(previewSkin) previewSkin.BakeMesh(preview,true);
#endif
        }
    }

    sealed class Arm
    {
        public Transform upper,lower,hand,controller;
        public HandRig fingers;
        public int side;
        public HandSource source;
        public float lastTracked,transition;
        public Vector3 pole;
        public void Pose(Vector3 shoulder,Vector3 elbow,Vector3 wrist,Quaternion rotation)
        {
            Segment(upper,shoulder,elbow);
            Segment(lower,elbow,wrist);
            hand.SetPositionAndRotation(wrist,rotation);
        }

        public void Flex(float curl,float index=-1) =>
            fingers.Shape(curl,index<0?curl*.84f:index,curl*.67f,1);

        static void Segment(Transform t,Vector3 from,Vector3 to)
        {
            var delta=to-from;
            t.SetPositionAndRotation(from,Quaternion.FromToRotation(Vector3.up,delta));
            t.localScale=P(1,delta.magnitude,1);
        }
    }

    Arm MakeArm(int s,bool examiner,Transform device)
    {
        var root=examiner?examinerArms:transform;
        var arm=new Arm{controller=device,side=s,upper=Joint(root,"Upper sleeve"),
            lower=Joint(root,"Forearm"),hand=Joint(root,"Hand")};
        var cloth=examiner?suit:knit;
        var complexion=examiner?skin:Dye("D99B78",.19f);
        var upper=Loft(arm.upper,"Sleeve",cloth,Section(-.17f,.002f,.002f),Section(-.106f,.042f,.042f),
            Section(.03f,.055f,.055f),Section(.39f,.054f,.054f),Section(.88f,.047f,.047f),
            Section(1.062f,.039f,.039f),Section(1.14f,.001f,.001f));
        var lower=Loft(arm.lower,"Sleeve",cloth,Section(-.14f,.002f,.002f),Section(-.06f,.041f,.041f),
            Section(.17f,.048f,.048f),Section(.49f,.043f,.043f),Section(.85f,.037f,.037f),
            Section(.895f,.037f,.037f),Section(.914f,.034f,.034f),Section(.917f,.027f,.027f));
        Loft(arm.lower,"Cuff",examiner?examinerShirt:linen,Section(.857f,.032f,.032f),Section(.921f,.034f,.034f),
            Section(.966f,.034f,.034f),Section(.977f,.032f,.032f),Section(.977f,.019f,.019f));
        Loft(arm.lower,"Wrist",complexion,Section(.931f,.025f,.025f),Section(.98f,.024f,.024f),
            Section(1.012f,.022f,.022f),Section(1.05f,.001f,.001f));
        if(examiner)
        {
            SleeveCreases(upper,true,s);
            SleeveCreases(lower,false,s);
            // Small stitched cuff buttons on the outer sleeve follow the wrist.
            var trim=Dye(Actor switch { 1=>"101D32", 2=>"C69B69", 3=>"563C2A", _=>"143738" },.35f);
            for(int k=0;k<3;k++)
            {
                var local=P(s*.035f,.71f+.065f*k,-.014f);
                var stud=Oval(arm.lower,"Sleeve button",trim,local,P(.0025f,.017f,.0049f),12);
                stud.localRotation=Quaternion.Euler(0,s*19,0);
            }
        }
        // The examiner faces the learner, so positive world X is their left.
        int side=examiner?-s:s;
        if(examiner)
        {
            float breadth=Actor switch { 1=>1.15f, 2=>.96f, 3=>1.10f, _=>1 };
            upper.localScale=P(breadth,1,breadth);
            lower.localScale=P(Lerp(1,breadth,.48f),1,Lerp(1,breadth,.48f));
            arm.hand.localScale=Vector3.one*(Actor switch { 1=>1f, 2=>.91f, 3=>.98f, _=>.92f });
        }
        Batch(arm.lower);
        arm.fingers=new HandRig(this,side<0?LeftHandModel:RightHandModel,arm.hand,side,complexion);
        arm.Flex(0);
        return arm;
    }
}
