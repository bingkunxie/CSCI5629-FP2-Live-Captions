using UnityEngine;
using static UnityEngine.Mathf;

public partial class SpeakHumans
{
    public bool HeardSpeech { get; set; }

    enum Cue { Neutral, Welcome, Explain, Encourage, Nod, Smile, Think, Listen }
    static Cue ReadCue(string name) => name?.ToLowerInvariant() switch
    {
        "welcome" or "open" => Cue.Welcome,
        "explain" => Cue.Explain,
        "encourage" => Cue.Encourage,
        "nod" => Cue.Nod,
        "smile" => Cue.Smile,
        "think" => Cue.Think,
        "listening" or "listen" => Cue.Listen,
        _ => Cue.Neutral
    };

    Cue cue;
    bool initialized,heard;
    float reaction,energy,accentAt=-10,nextAccent,accentStrength,ackAt=-10,nextAck;
    int accentSide=-1;
    float blinkAt=2.83f,lookAt,eyeX,eyeY,saccadeX,saccadeY;
    float smile,brow,faceTime,lookAside;
    readonly float[] curl=new float[2],indexCurl=new float[2];

    internal void ResetConversationPose()
    {
        Listening=HeardSpeech=heard=initialized=false;
        rounding=energy=lookAside=eyeX=eyeY=0;
        ackAt=accentAt=-10;
        lookAt=faceTime=0;
        blinkAt=Time.time+2.83f;
        React("neutral");
        RefreshPose();
    }

    public void React(string action)
    {
        cue=ReadCue(action);
        reaction=Time.time;
        accentAt=-10;
        nextAccent=reaction+(cue==Cue.Neutral?.53f:2.32f);
    }

    // All events use the same attack, hold and release envelope.
    static float Pulse(float t,float start,float peak,float release,float end) =>
        SmoothStep(0,1,InverseLerp(start,peak,t))*SmoothStep(1,0,InverseLerp(release,end,t));
    static float Nod(float t) =>
        .18f*Pulse(t,0,.10f,.11f,.2f)-Pulse(t,.12f,.34f,.37f,.66f)+.1f*Pulse(t,.58f,.71f,.73f,.94f);

    bool castHidden;
    // Keep optical input active when the virtual participants are hidden.
    public void DisplayCast(bool visible)
    {
        if(castHidden==!visible)return;
        castHidden=!visible;
        if(castHidden)ReleaseDetail();
        foreach(var renderer in GetComponentsInChildren<Renderer>(true))
            renderer.forceRenderingOff=castHidden;
    }

    void LateUpdate()
    {
        if(castHidden)return;
        RefreshPose();
        UpdateDetail();
    }

    internal void RefreshPose()
    {
        if(!neck) return;
        float now=Time.time,dt=Time.deltaTime;
        bool speaking=voice && voice.isPlaying;
        float level=0;
        if(speaking)
        {
            voice.GetOutputData(samples,0);
            foreach(float sample in samples) level+=sample*sample;
            level=Clamp01(Sqrt(level/samples.Length)*7.5f);
        }
        energy=Lerp(energy,level,1-Exp(-dt*(level>energy?34:15)));

        // Wait for a stressed syllable before the next alternating hand beat.
        if(speaking && now>=nextAccent && energy>.24f)
        {
            accentAt=now;
            accentSide=-accentSide;
            accentStrength=.46f+.54f*energy;
            nextAccent=now+2.85f+.77f*Sin(now*4.33f);
        }
        bool active=Listening && HeardSpeech;
        if(active && !heard) nextAck=now+1.02f;
        heard=active;
        if(active && now>=nextAck)
        {
            ackAt=now;
            nextAck=now+(Persona=="Strict"?7.4f:5.1f)+1.4f*Sin(now*2.8f);
        }
        // Break eye contact briefly between thoughts. The eyes lead and the
        // head settles after them. Use the existing cue clock, never the microphone.
        if(now>blinkAt+.19f) blinkAt=now+3.41f+.97f*Sin(now*6.14f)+.44f*Cos(now*2.5f+Actor);
        float shift=Pulse(Repeat(now+Actor*1.71f,9.3f),6.8f,6.94f,7.21f,7.56f);
        float away=shift*(active?.14f:speaking?.51f:1);
        lookAside=Lerp(lookAside,away,1-Exp(-dt*6));
        if(now>=lookAt)
        {
            lookAt=now+1.16f+.48f*Sin(now*2.16f);
            saccadeX=.00069f*Sin(now*13.9f)+.00019f*Cos(now*7.6f);
            saccadeY=.00047f*Sin(now*5.2f);
        }
        eyeX=Lerp(eyeX,saccadeX,1-Exp(-dt*39));
        eyeY=Lerp(eyeY,saccadeY,1-Exp(-dt*39));
        var beat=accentStrength*Pulse(now-accentAt,0,.29f,.37f,.96f);
        Animate(cue,now,now-reaction,dt,Listening,active?Nod(now-ackAt):0,
            speaking?beat*accentSide:0,energy,eyeX+away*.0021f,eyeY-away*.0015f,
            Pulse(now-blinkAt,0,.062f,.076f,.19f),!initialized);
        initialized=true;
    }

    // Absolute sampling for the studio camera. No audio, frame clock or warm-up is required.
    public void PreviewPose(string pose,float seconds,float mouth)
    {
        if(!neck) return;
        var action=ReadCue(pose);
        float t=Max(0,seconds);
        float beat=mouth>0?Pulse(Repeat(t,5.8f),2.28f,2.56f,2.67f,3.21f)*.82f:0;
        Animate(action,t,t,0,action==Cue.Listen,action==Cue.Listen?Nod(t-1.02f):0,
            beat,Clamp01(mouth),0,0,0,true);
    }

    void Animate(Cue action,float now,float t,float dt,bool listening,float ack,float beat,float mouth,
        float glanceX,float glanceY,float blink,bool snap)
    {
        bool warm=Persona=="Supportive",formal=Persona=="Strict";
        float amplitude=warm?1.1f:formal?.68f:1;
        float welcome=action==Cue.Welcome?Pulse(t,0,.57f,1.10f,1.89f):0;
        float explain=action==Cue.Explain?Pulse(t,.05f,.54f,.94f,1.64f):0;
        float invite=action==Cue.Encourage?Pulse(t,.22f,.75f,1.15f,1.95f):0;
        float reflect=action==Cue.Think?Pulse(t,0,.65f,1.82f,2.78f):0;
        float touch=action==Cue.Think?Pulse(t,.40f,.89f,1.42f,1.91f):0;
        float happy=action==Cue.Smile?Pulse(t,0,.46f,1.34f,3.31f):0;
        float nod=action switch
        {
            Cue.Nod => Nod(t)+.45f*Nod(t-.49f),
            Cue.Encourage => .73f*Nod(t)+.46f*Nod(t-.67f),
            Cue.Welcome => .39f*Nod(t-.36f),
            Cue.Smile => .32f*Nod(t-.08f),
            _ => 0
        };
        float attention=listening?1:0;
        float rhythm=now*(1+.032f*Actor)+.91f*Actor;
        float breath=Sin(1.49f*rhythm+.18f*Sin(.83f*rhythm));
        float focus=attention*Pulse(Repeat(rhythm,5.8f),.1f,.84f,2.2f,4.2f);
        float emphasis=Max(Abs(beat),Max(0,-ack));
        float lean=(.8f+attention*2.5f+focus*1.38f+reflect*2.9f+invite*3.4f+welcome*1.9f+happy)*amplitude;
        float turn=2.2f*explain-3.2f*invite+4.7f*reflect-2.4f*beat;
        float sway=Sin(rhythm*.71f)*.63f+.84f*attention-.82f*explain+.37f*beat;
        // Rotate around the hips. The chest and both shoulder sockets move together.
        var spine=Quaternion.Euler(-lean+breath*.26f,turn,sway);
        torso.localRotation=snap?spine:Quaternion.Slerp(torso.localRotation,spine,1-Exp(-dt*6.7f));
        var pivot=P(0,.612f,0);
        torso.localPosition=pivot-torso.localRotation*pivot+Vector3.up*(.00225f*breath);

        var target=head?head.position:P(0,1.22f,0);
        var look=examiner.InverseTransformDirection(target-neck.position-Vector3.up*.086f);
        float yaw=Clamp(-Atan2(look.x,-look.z)*Rad2Deg,-27,27);
        float pitch=Clamp(Atan2(look.y,-look.z)*Rad2Deg,-18,18);
        float tilt=(attention*1.55f+focus*2.45f+welcome*2.6f+invite*4.6f-happy*4.2f-reflect*5.1f)*amplitude;
        float glance=snap?0:lookAside;
        float dip=(8.1f*nod+5.6f*ack-1.7f*Abs(beat)-.75f*reflect)*amplitude;
        var goal=examiner.rotation*Quaternion.Euler(.8f*pitch+dip+.52f*breath-.85f*mouth-2.4f*glance,
            .77f*yaw+.87f*Sin(1.16f*rhythm)-9.4f*reflect+turn*.43f-3.6f*glance,tilt+1.07f*Sin(.93f*rhythm));
        neck.rotation=snap?goal:Quaternion.Slerp(neck.rotation,goal,1-Exp(-dt*13.5f));

        // A new response can interrupt the thinking pose before its release.
        float armBlend=snap?1:1-Exp(-dt*Lerp(6.2f,13,InverseLerp(0,.32f,t)));
        for(int i=0;i<2;i++)
        {
            int s=exam[i].side;
            float open=welcome*(s<0?1:.79f);
            float present=s<0?explain:0;
            float offer=s>0?invite:0;
            float accent=Max(0,s*beat);
            if(action==Cue.Explain && s>0) accent+=.78f*Pulse(t,.78f,1.16f,1.47f,2.14f);
            PlaceArm(i,amplitude*open,amplitude*present,amplitude*offer,amplitude*accent,
                s<0?reflect:0,s<0?touch:0,armBlend);
        }
        PoseLearner();
        if(!inRoom)ContactShadows();

        float expression=Max(happy,.74f*welcome+.77f*invite+.25f*Abs(nod));
        float warmth=(warm?.32f:formal?.025f:.15f)+amplitude*(.12f*attention+.73f*expression-.15f*reflect);
        float lift=(formal?-.0007f:0)+.0016f*mouth+.0021f*welcome+.0017f*invite+.0014f*happy
            +.0012f*Abs(beat)-.0011f*reflect+.00063f*attention;
        warmth+=.105f*focus+.13f*emphasis+.035f*breath;
        lift+=.00044f*Sin(1.87f*rhythm)+.0011f*emphasis+.00061f*focus;
        smile=Lerp(smile,Clamp01(warmth),snap?1:1-Exp(-dt*7));
        brow=Lerp(brow,Clamp(lift,-.0015f,.004f),snap?1:1-Exp(-dt*12));
        if(!snap && now<faceTime) return;
        if(!snap) faceTime=now+1/50f;
        var eyeAim=face.InverseTransformPoint(target).normalized;
        float gazeX=glanceX+eyeAim.x*.013f+.0038f*reflect;
        float gazeY=glanceY+eyeAim.y*.013f+.0023f*reflect;
        Expression(blink,Clamp(gazeX,-.004f,.004f),Clamp(gazeY,-.004f,.004f),brow,mouth,smile);
    }

    void PlaceArm(int i,float open,float present,float offer,float accent,float reflect,float touch,float blend)
    {
        var arm=exam[i];
        int s=arm.side;
        // Palms rest on the 75 cm worktop. Rotate the thumb up before turning
        // palm-up to offer the floor. The other hand can stay planted on the desk.
        float lift=Clamp01(open+present+offer+accent+reflect);
        var wrist=P(s*((s<0?.155f:.167f)+.066f*open-.018f*present+.015f*offer+.022f*accent-.041f*reflect),
            .778f+.144f*open+.144f*present+.113f*offer+.105f*accent+.181f*reflect,
            (s<0?1.535f:1.561f)+.019f*open+.058f*present-.020f*offer+.054f*accent+.218f*reflect);
        var direction=P(-s*(.58f-.34f*open-.12f*present-.27f*offer+.12f*reflect),
            .23f*open+.29f*present+.20f*offer+.28f*accent+.99f*reflect,-1+1.65f*reflect);
        float roll=Min(156,139*open+149*present+133*offer+74*accent+44*reflect);
        var rotation=Quaternion.LookRotation(direction)*Quaternion.Euler(0,0,s*roll);

        // The fitted hand meshes have different fingertip depths. Lift the palm
        // and cuff together at rest, fading the correction as the gesture rises.
        if(!inRoom)
        {
            float clearance=Actor switch {1=>.0136f,3=>.0121f,_=>.0083f};
            wrist.y+=clearance*(1-SmoothStep(0,1,lift));
        }
        if(inRoom)
        {
            var local=wrist-Vector3.forward*SeatZ;
            var rest=P(s*.217f,.57f,-.15f);
            wrist=examiner.TransformPoint(Vector3.Lerp(rest,local,lift));
            rotation=examiner.rotation*Quaternion.Slerp(Quaternion.LookRotation(P(-s*.12f,-1,-.22f)),rotation,lift);
        }
        // Leave the index extended when the remaining fingers fold under the chin.
        float flex=.025f+.06f*open+.095f*present+.056f*offer+.25f*accent+.56f*reflect;
        float index=flex*.84f-.37f*reflect;
        if(blend>=1 || Abs(curl[i]-flex)>.0005f || Abs(indexCurl[i]-index)>.0005f)
        {
            curl[i]=blend>=1?flex:Lerp(curl[i],flex,blend);
            indexCurl[i]=blend>=1?index:Lerp(indexCurl[i],index,blend);
            arm.Flex(curl[i],indexCurl[i]);
        }
        if(touch>0)
        {
            // Use the actual joint offset to place the fingertip as the head turns.
            var tip=Quaternion.Inverse(arm.hand.rotation)*(arm.fingers.IndexTip-arm.hand.position);
            // Target the outside of the finger pad in front of the jaw, not
            // the tip joint inside the skin. Leave space for jaw motion.
            var chin=face.TransformPoint(P(-.009f,-.108f,Actor==1 || Actor==3?-.016f:-.008f));
            wrist=Vector3.Lerp(wrist,chin-rotation*tip,touch);
        }
        if(blend<1)
        {
            wrist=Vector3.Lerp(arm.hand.position,wrist,blend);
            rotation=Quaternion.Slerp(arm.hand.rotation,rotation,blend);
        }
        // Two-link inverse kinematics maintains sleeve lengths during a lean.
        const float upper=.296f,lower=.263f;
        var shoulder=torso.TransformPoint(P(s*ShoulderWidth,.984f,-.001f-.006f*lift));
        var axis=wrist-shoulder;
        float reach=Clamp(axis.magnitude,upper-lower+.001f,upper+lower-.001f);
        axis.Normalize();
        float along=(upper*upper-lower*lower+reach*reach)/(2*reach);
        var outward=Vector3.ProjectOnPlane(examiner.rotation*P(s*.49f,-1,.14f),axis).normalized;
        var elbow=shoulder+axis*along+outward*Sqrt(Max(0,upper*upper-along*along));
        arm.Pose(shoulder,elbow,shoulder+axis*reach,rotation);
    }
}
