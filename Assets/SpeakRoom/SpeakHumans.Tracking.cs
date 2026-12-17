using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;
using UnityEngine.XR.Hands;
using UnityEngine.XR.Hands.OpenXR;
using static UnityEngine.Mathf;

public partial class SpeakHumans
{
    public GameObject LeftHandModel { get; set; }
    public GameObject RightHandModel { get; set; }
    public bool RightHandTracked => OpticalHand(1,out _,out _);
    public bool LeftHandTracked => OpticalHand(-1,out _,out _);

    readonly List<XRHandSubsystem> handSystems=new();
    XRHandSubsystem hands;
    float nextHandSearch;
    bool pinchReady,pinchHeld;
    Quaternion seatedFacing;

    void OnDisable()
    {
        ReleaseDetail();
        if(hands!=null) hands.updatedHands-=BeforeDisplay;
        hands=null;
        nextHandSearch=0;
        pinchReady=pinchHeld=false;
    }

    void OnApplicationFocus(bool focused)
    {
        if(!focused) pinchReady=pinchHeld=false;
    }

    // The XR provider predicts a second pose for display time. Correct only
    // the wrists and sleeves here. Finger articulation runs once in LateUpdate.
    void BeforeDisplay(XRHandSubsystem system,XRHandSubsystem.UpdateSuccessFlags flags,XRHandSubsystem.UpdateType type)
    {
        if(type!=XRHandSubsystem.UpdateType.BeforeRender || !student || !system.running) return;
        foreach(var arm in learner)
        {
            if(arm.source!=HandSource.Optical || arm.transition>0) continue;
            var mask=arm.side<0?XRHandSubsystem.UpdateSuccessFlags.LeftHandJoints:XRHandSubsystem.UpdateSuccessFlags.RightHandJoints;
            if((flags&mask)==0 || !OpticalHand(arm.side,out _,out var wrist)) continue;
            arm.hand.SetPositionAndRotation(head.parent.TransformPoint(wrist.position),head.parent.rotation*wrist.rotation);
            PlaceLearnerSleeve(arm);
        }
    }

    bool OpticalHand(int side,out XRHand hand,out Pose wrist)
    {
        hand=default;
        wrist=default;
        if(!Application.isPlaying || !isActiveAndEnabled || !head || !head.parent) return false;
        if(hands==null || !hands.running)
        {
            if(Time.unscaledTime<nextHandSearch) return false;
            nextHandSearch=Time.unscaledTime+.5f;
            if(hands!=null) hands.updatedHands-=BeforeDisplay;
            hands=null;
            SubsystemManager.GetSubsystems(handSystems);
            foreach(var system in handSystems)
                if(system.running){hands=system;break;}
            if(hands==null) return false;
            hands.updatedHands+=BeforeDisplay;
        }
        hand=side<0?hands.leftHand:hands.rightHand;
        if(!hand.isTracked || !hand.GetJoint(XRHandJointID.Wrist).TryGetPose(out wrist)) return false;
        if(!((wrist.position-head.localPosition).sqrMagnitude<2.56f && Quaternion.Dot(wrist.rotation,wrist.rotation)>.8f)) return false;
        // Some OpenXR runtimes derive a skeleton from Touch sensors.
        return !hands.TryGetExtendedData(hand.handedness,out HandTrackingDataSource source)
            || source==HandTrackingDataSource.Unobstructed;
    }

    public bool HandRay(out Ray ray,out bool pinching)
    {
        ray=default;
        pinching=false;
        var aim=MetaAimHand.right;
        if(aim!=null && aim.added && aim.isTracked.isPressed && RightHandTracked)
        {
            var flags=(MetaAimFlags)aim.aimFlags.ReadValue();
            const MetaAimFlags mask=MetaAimFlags.Valid|MetaAimFlags.SystemGesture|MetaAimFlags.MenuPressed;
            if((flags&mask)==MetaAimFlags.Valid)
            {
                var origin=head.parent;
                var position=origin.TransformPoint(aim.devicePosition.ReadValue());
                var rotation=origin.rotation*aim.deviceRotation.ReadValue();
                ray=new Ray(position,rotation*Vector3.forward);
                float amount=aim.pinchStrengthIndex.ReadValue();
                if(amount<.54f) pinchReady=true;
                pinching=pinchHeld=pinchReady && amount>=(pinchHeld?.54f:MetaAimHand.pressThreshold);
                return true;
            }
        }
        pinchReady=pinchHeld=false;
        return false;
    }

    enum HandSource { None,Rest,Controller,Optical }

    void PoseLearner()
    {
        var eye=head?head.position:P(0,1.22f,0);
        var forward=head?head.forward:Vector3.forward;
        // Looking straight down shouldn't spin the torso and the seated legs.
        float yaw=Atan2(forward.x,forward.z)*Rad2Deg;
        float horizontal=Sqrt(forward.x*forward.x+forward.z*forward.z);
        if(!inRoom)yaw=Clamp(yaw,-65,65)*.42f*InverseLerp(.03f,.47f,horizontal);
        seatedFacing=Quaternion.Euler(0,yaw,0);
        var origin=P(eye.x*.73f,(eye.y-1.22f)*.8f,eye.z*.73f)-seatedFacing*P(0,0,.072f);
        if(inRoom)origin=eye-Vector3.up*1.22f-seatedFacing*P(0,0,.072f);
        student.SetPositionAndRotation(origin,seatedFacing*Quaternion.Euler(0,180,0));
        foreach(var arm in learner)
        {
            UpdateHand(arm,eye);
            PlaceLearnerSleeve(arm);
        }
    }

    void PlaceLearnerSleeve(Arm arm)
    {
        var shoulder=student.position+seatedFacing*P(arm.side*.17f,.984f,0);
        SolveArm(arm,shoulder,seatedFacing);
    }

    void UpdateHand(Arm arm,Vector3 eye)
    {
        int side=arm.side;
        float now=Time.unscaledTime,dt=Time.unscaledDeltaTime;
        var grip=arm.controller;
        var source=HandSource.Rest;
        var position=P(side*.215f,.781f,.416f);
        var rotation=Quaternion.Euler(0,-side*19,0);
        if(OpticalHand(side,out var hand,out var wrist))
        {
            source=HandSource.Optical;
            position=head.parent.TransformPoint(wrist.position);
            rotation=head.parent.rotation*wrist.rotation;
        }
        else if(Application.isPlaying && grip && grip.gameObject.activeInHierarchy &&
            (grip.position-eye).sqrMagnitude<2.25f)
        {
            source=HandSource.Controller;
            rotation=grip.rotation*Quaternion.Euler(0,0,-side*72);
            position=grip.position-rotation*P(0,-.032f,.074f);
        }

        // Bridge momentary occlusion, then ease back to the desk. Each hand
        // transitions independently so one lost hand never freezes the other.
        if(source!=HandSource.Rest) arm.lastTracked=now;
        else if(arm.source!=HandSource.None && now-arm.lastTracked<.14f) return;
        bool first=arm.source==HandSource.None;
        if(source!=arm.source)
        {
            arm.transition=first?0:1;
            arm.source=source;
        }
        float speed=source==HandSource.Rest?9:23;
        float blend=Application.isPlaying && !first?1-Exp(-dt*Lerp(105,speed,arm.transition)):1;
        arm.transition=Max(0,arm.transition-dt*6);
        arm.hand.SetPositionAndRotation(Vector3.Lerp(arm.hand.position,position,blend),
            Quaternion.Slerp(arm.hand.rotation,rotation,blend));
        if(source==HandSource.Optical) arm.fingers.Follow(hand,wrist,blend);
        else if(source==HandSource.Controller)
        {
            var device=InputDevices.GetDeviceAtXRNode(side<0?XRNode.LeftHand:XRNode.RightHand);
            device.TryGetFeatureValue(CommonUsages.trigger,out float trigger);
            device.TryGetFeatureValue(CommonUsages.grip,out float squeeze);
            arm.fingers.Shape(.73f+.17f*squeeze,.39f+.43f*trigger,.68f,first?1:Min(blend,1-Exp(-29*dt)));
        }
        else arm.fingers.Shape(.04f,.025f,0,blend);
    }

    static void SolveArm(Arm arm,Vector3 shoulder,Quaternion facing)
    {
        var wrist=arm.hand.position;
        var axis=wrist-shoulder;
        float distance=axis.magnitude;
        axis=distance>.001f?axis/distance:facing*Vector3.forward;
        const float upper=.304f,fore=.272f;
        // Let the clavicle reach a little. Beyond normal reach, share the
        // residual between both sleeves while keeping the wrist on target.
        float lift=Clamp(distance-(upper+fore-.05f),0,.055f);
        shoulder+=axis*lift;
        distance-=lift;
        float d=Clamp(distance,.064f,upper+fore-.001f);
        float along=.5f*(d+(upper*upper-fore*fore)/d);
        float bend=Sqrt(Max(0,upper*upper-along*along));
        var pole=Vector3.ProjectOnPlane(facing*P(arm.side*.62f,-1,-.57f),axis);
        if(pole.sqrMagnitude<.05f) pole=Vector3.ProjectOnPlane(facing*P(arm.side,0,0),axis);
        float blend=arm.pole==Vector3.zero || !Application.isPlaying?1:1-Exp(-Time.unscaledDeltaTime*23);
        arm.pole=Vector3.Slerp(arm.pole,pole.normalized,blend);
        var elbow=shoulder+axis*(along+(distance-d)*.53f)+Vector3.ProjectOnPlane(arm.pole,axis).normalized*bend;
        arm.Pose(shoulder,elbow,wrist,arm.hand.rotation);
    }
}
