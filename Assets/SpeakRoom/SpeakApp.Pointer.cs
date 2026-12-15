using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.XR;
using U=UnityEngine.XR.CommonUsages;
using Device=UnityEngine.XR.InputDevices;

public sealed partial class SpeakApp
{
    sealed class Target
    {
        public Image image;
        public Color rest;
        public Action hit;
    }
    readonly List<Target> targets=new();
    readonly List<InputAction> actions=new();
    InputAction aimPos,aimRot,click,speak,scrollRight,scrollLeft;
    LineRenderer beam;
    Transform cursor;
    bool pressed, handsOnly, waitForRelease;
    float lastOptical=-10;
    void HandMode(bool optical)
    {
        if(handsOnly==optical)return;
        handsOnly=optical;
        if(handsOnly)manual=false;
        if(view==View.Live || view==View.Ready || view==View.Setup)Draw();
    }
    readonly RectTransform[] panels=new RectTransform[2];
    readonly Color hoverColor=Hex("FFCC84");
    RectTransform surface,board;
    TMP_Text status,clock;
    Color ink=Hex("183539"),mint=Hex("A7F1CD"),paper=Hex("FCF9F0"),fog=Hex("DCEAE6"),accent=Hex("12675F");
    static Color Hex(string s){ColorUtility.TryParseHtmlString("#"+s,out var c);return c;}
    InputAction Bind(string binding)
    {
        var a=new InputAction(binding:binding);
        a.Enable();actions.Add(a);return a;
    }
    void CreateUI()
    {
        scrollRight=Bind("<XRController>{RightHand}/thumbstick");
        scrollLeft=Bind("<XRController>{LeftHand}/thumbstick");
        click=Bind("<XRController>{RightHand}/trigger");
        speak=Bind("<XRController>{LeftHand}/trigger");
        aimPos=Bind("<XRController>{RightHand}/pointerPosition");
        aimRot=Bind("<XRController>{RightHand}/pointerRotation");
        beam=new GameObject("Selection ray").AddComponent<LineRenderer>();
        beam.sharedMaterial=pointerMaterial;beam.startWidth=.002f;beam.endWidth=.003f;beam.positionCount=2;
        cursor=GameObject.CreatePrimitive(PrimitiveType.Sphere).transform;
        cursor.name="Pointer";cursor.GetComponent<Renderer>().sharedMaterial=pointerMaterial;
        cursor.GetComponent<Collider>().enabled=false;cursor.localScale=Vector3.one*.013f;
        cursor.gameObject.SetActive(false);
    }
    bool Grip(XRNode node,Transform hand)
    {
        var device=Device.GetDeviceAtXRNode(node);
        if(!device.TryGetFeatureValue(U.devicePosition,out var p)||!device.TryGetFeatureValue(U.deviceRotation,out var q))return false;
        if(device.TryGetFeatureValue(U.isTracked,out var tracked)&&!tracked)return false;
        hand.SetPositionAndRotation(tracking.TransformPoint(p),tracking.rotation*q);
        return true;
    }
    bool Controls()
    {
        left.gameObject.SetActive(Grip(XRNode.LeftHand,left));
        bool valid=Grip(XRNode.RightHand,right);
        right.gameObject.SetActive(valid);
        var origin=right.position;
        var dir=right.forward;
        var rot=aimRot.ReadValue<Quaternion>();
        var pos=aimPos.ReadValue<Vector3>();
        if(valid && pos.sqrMagnitude>.0001f && Quaternion.Dot(rot,rot)>.8f)
        {
            origin=tracking.TransformPoint(pos);dir=tracking.rotation*rot*Vector3.forward;valid=true;
        }
        bool down=click.ReadValue<float>()>(pressed?.32f:.67f);
        bool opticalLeft=humans.LeftHandTracked;
        bool hold=!opticalLeft && left.gameObject.activeSelf && speak.ReadValue<float>()>.45f;
        bool useHand=humans.RightHandTracked;
        if(useHand || opticalLeft)lastOptical=Now;
        HandMode(useHand || opticalLeft || (Now-lastOptical<.7f && !right.gameObject.activeSelf));
        if(handsOnly)hold=false;
        bool hasAim=humans.HandRay(out Ray handRay,out bool pinching);
        if(useHand)
        {
            valid=hasAim;down=valid && pinching;
            if(valid){origin=handRay.origin;dir=handRay.direction;}
        }
#if UNITY_EDITOR
        if(Mouse.current!=null)
        {
            var mouseRay=head.GetComponent<Camera>().ScreenPointToRay(Mouse.current.position.ReadValue());
            origin=mouseRay.origin;dir=mouseRay.direction;valid=true;down=Mouse.current.leftButton.isPressed;
        }
        hold|=Keyboard.current!=null && Keyboard.current.spaceKey.isPressed;
#endif
        if(waitForRelease && valid && !down)waitForRelease=false;
        if(lastHand!=useHand || !valid || waitForRelease)
        {
            if(lastHand!=useHand || !valid)waitForRelease=true;
            pressed=down;
            dragging=false;
            lastHand=useHand;
        }
        var ray=new Ray(origin,dir);
        float nearest=3;
        Target hover=null;
        bool over=false;
        panels[0]=surface;panels[1]=board;
        foreach(var panel in panels)
        {
            if(panel==null || !panel.gameObject.activeSelf)continue;
            if(new Plane(panel.forward,panel.position).Raycast(ray,out float d)&&d<nearest&&panel.rect.Contains(panel.InverseTransformPoint(ray.GetPoint(d))))
            {nearest=d;over=true;}
        }
        foreach(var t in targets)
        {
            var r=t.image.rectTransform;
            if(!r.gameObject.activeInHierarchy)continue;
            if(new Plane(r.forward,r.position).Raycast(ray,out float d)&&d<=nearest+.005f&&r.rect.Contains(r.InverseTransformPoint(ray.GetPoint(d))))
            {nearest=d;hover=t;over=true;}
        }
        if(view==View.Place)PlacePointer(ray,valid,down,ref over,ref nearest);
        else if(valid && !waitForRelease) BoardDrag(ray,down,ref over,ref nearest);
        else dragging=false;
        foreach(var t in targets)t.image.color=valid && !dragging && t==hover?hoverColor:t.rest;
        beam.enabled=valid && (over || view!=View.Live || paused || down);
        cursor.gameObject.SetActive(valid && over);
        var end=ray.GetPoint(nearest-.012f);
        beam.SetPosition(0,ray.GetPoint(.05f));beam.SetPosition(1,end);cursor.position=end;
        if(valid && !dragging && down&&!pressed && hover!=null)hover.hit();
        pressed=down;
        return hold;
    }
    RectTransform CanvasAt(string title,Vector3 position,Vector3 rotation,float width,float height,float scale)
    {
        var obj=new GameObject(title,typeof(RectTransform),typeof(Canvas));
        var r=(RectTransform)obj.transform;
        r.sizeDelta=new Vector2(width,height);
        if(realRoom)
            r.SetPositionAndRotation(menuOrigin+menuRotation*(position-Vector3.up*1.22f),menuRotation*Quaternion.Euler(rotation));
        else r.SetPositionAndRotation(position,Quaternion.Euler(rotation));
        r.localScale=Vector3.one*scale;
        var canvas=obj.GetComponent<Canvas>();canvas.renderMode=RenderMode.WorldSpace;canvas.worldCamera=head.GetComponent<Camera>();
        return r;
    }
    RectTransform Rect(Transform parent,float x,float y,float w,float h,string name)
    {
        var rect=(RectTransform)new GameObject(name,typeof(RectTransform)).transform;
        rect.SetParent(parent,false);rect.sizeDelta=new Vector2(w,h);rect.anchoredPosition=new Vector2(x,y);return rect;
    }
    Image Block(Transform parent,float x,float y,float w,float h,Color color)
    {
        var im=Rect(parent,x,y,w,h,"Surface").gameObject.AddComponent<Image>();
        im.color=color;im.raycastTarget=false;return im;
    }
    TMP_Text Label(Transform parent,string value,float x,float y,float w,float h,float size,Color color,bool bold=false,bool center=false)
    {
        var t=Rect(parent,x,y,w,h,"Text").gameObject.AddComponent<TextMeshProUGUI>();
        t.font=font;t.text=value;t.richText=false;t.color=color;t.fontSize=size;
        t.fontStyle=bold?FontStyles.Bold:FontStyles.Normal;
        t.alignment=center?TextAlignmentOptions.Center:TextAlignmentOptions.MidlineLeft;
        t.enableAutoSizing=true;t.fontSizeMin=size*.76f;t.fontSizeMax=size;t.raycastTarget=false;
        t.overflowMode=TextOverflowModes.Ellipsis;return t;
    }
    Target Button(string text,float x,float y,float w,float h,Action hit,bool primary=false,float size=29)
    {
        var im=Block(surface,x,y,w,h,primary?mint:fog);
        Label(im.transform,text,0,1,w-14,h-6,size,ink,true,true);
        var target=new Target{image=im,rest=im.color,hit=hit};
        targets.Add(target);
        return target;
    }
    void Clear(ref RectTransform r)
    {
        if(r==null)return;
        r.gameObject.SetActive(false);
        if(Application.isPlaying)Destroy(r.gameObject);else DestroyImmediate(r.gameObject);
        r=null;
    }
}
