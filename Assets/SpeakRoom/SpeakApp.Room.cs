using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Meta.XR.MRUtilityKit;
using TMPro;
using UnityEngine;
using RoomLabels=Meta.XR.MRUtilityKit.MRUKAnchor.SceneLabels;
#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine.Android;
#endif

public sealed partial class SpeakApp
{
    SpeakRoomEnvironment studio;
    MRUK roomKit;
    MRUKRoom scanned;
    OVRPassthroughLayer passthrough;
    Light roomLight;
    Color studioColor;
    CameraClearFlags studioClear;
    bool realRoom,hasPlace,moving,invalidDrag,autoSit=true;
    int scanId, highlighted=-1;
    float floorY;
    Vector3 examinerFloor,menuOrigin;
    Quaternion examinerRotation,menuRotation;
    float seatHeight;
    readonly List<SpeakSeat> seats=new();
    LineRenderer edge;
    TMP_Text placementHint;
    Vector3 examinerDragStart;
    Quaternion dragFacing;
    float dragHeight;
    bool dragVisible;
    enum ScanStep { Intro, Busy, Permission, Unavailable, NoFloor }
    ScanStep scanStep;

    void RoomOptions()
    {
        Header(L("Where will you practice?","在哪里练习？"));
        Button(L("Virtual room","虚拟房间"),-245,74,450,88,VirtualRoom,!realRoom);
        Button(L("Real room","现实房间"),245,74,450,88,()=>{
            if(realRoom && hasPlace && scanned)BeginPlacement();
            else{view=View.Scan;scanStep=ScanStep.Intro;Draw();}
        },realRoom);
        Label(surface,L("Start at the desk. No scan needed.","直接入座，无需扫描。"),-245,-27,448,98,29,ink,false,true);
        Label(surface,L("Scan your space and place the AI.","扫描周围环境，放置 AI 角色。"),245,-27,448,98,29,ink,false,true);
        if(realRoom)Button(L("Scan again","重新扫描"),0,-151,450,76,()=>Scan(true));
        Button(L("Back","返回"),0,-285,360,76,()=>{if(choosingRoom)ShowModes();else Home();});
    }

    void ScanPanel()
    {
        Header(L("Real room","现实房间"));
        string message=scanStep switch
        {
            ScanStep.Busy=>L("Follow the Quest prompts. Scan the floor, walls and furniture, then finish Space Setup.","请按 Quest 提示扫描地面、墙壁和家具，完成空间设置。"),
            ScanStep.Permission=>L("Allow spatial data in Quest app permissions, then retry.","请在 Quest 应用权限中允许访问空间数据，然后重试。"),
            ScanStep.NoFloor=>L("No floor found here. Scan the whole room and include your furniture.","未找到当前房间的地面。请重新扫描整个房间并标记家具。"),
            ScanStep.Unavailable=>L("Room setup was interrupted or passthrough is unavailable. Try again or use the virtual room.","空间设置中断或透视不可用。请重试或使用虚拟房间。"),
            _=>L("Allow spatial data. Scan the whole room, including the floor and furniture. Then point to place your examiner.","请允许访问空间数据，扫描整个房间，包括地面和家具，再用光标放置考官。")
        };
        Label(surface,message,0,39,940,162,33,ink,false,true);
        if(scanStep!=ScanStep.Busy)
        {
            Button(L("Scan room","扫描房间"),-242,-129,454,86,()=>Scan(true),true);
            Button(L("Use saved scan","使用已有扫描"),242,-129,454,86,()=>Scan(false));
        }
        Button(L("Back","返回"),-242,-278,454,78,()=>{
            ++scanId;
            if(scanStep==ScanStep.Busy)SetReal(false);
            view=View.Rooms;
            Draw();
        });
        Button(L("Virtual room","虚拟房间"),242,-278,454,78,VirtualRoom);
    }

#if UNITY_ANDROID && !UNITY_EDITOR
    static Task<bool> SceneAccess()
    {
        const string permission=OVRPermissionsRequester.ScenePermission;
        if(Permission.HasUserAuthorizedPermission(permission))return Task.FromResult(true);
        var result=new TaskCompletionSource<bool>();
        var callbacks=new PermissionCallbacks();
        callbacks.PermissionGranted+=_=>result.TrySetResult(true);
        callbacks.PermissionDenied+=_=>result.TrySetResult(false);
        Permission.RequestUserPermission(permission,callbacks);
        return result.Task;
    }
#endif
    bool PendingScan(int id)=>this && isActiveAndEnabled && scanId==id && view==View.Scan;
    void ScanError(ScanStep reason)
    {
        SetReal(false);
        scanStep=reason;
        Draw();
    }

    async void Scan(bool capture)
    {
        int id=++scanId;
        view=View.Scan;scanStep=ScanStep.Busy;Draw();
        try
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            bool allowed=await SceneAccess();
            if(!PendingScan(id))return;
            if(!allowed){ScanError(ScanStep.Permission);return;}
            if(capture)
            {
                bool ok=await OVRScene.RequestSpaceSetup();
                if(!PendingScan(id))return;
                if(!ok){ScanError(ScanStep.Unavailable);return;}
            }
            if(!OVRManager.IsInsightPassthroughSupported()){ScanError(ScanStep.Unavailable);return;}
            if(!roomKit)
            {
                var go=new GameObject("SpeakRoom spatial data");
                go.SetActive(false);
                roomKit=go.AddComponent<MRUK>();
                roomKit.SceneSettings=new MRUK.MRUKSettings{LoadSceneOnStartup=false};
                roomKit.EnableWorldLock=false;
                go.SetActive(true);
            }
            roomKit.EnableWorldLock=true;
            var result=await roomKit.LoadSceneFromDevice(false);
            if(!PendingScan(id))return;
            if(result!=MRUK.LoadDeviceResult.Success)
            {
                ScanError(result==MRUK.LoadDeviceResult.NoScenePermission?ScanStep.Permission:ScanStep.NoFloor);
                return;
            }
            await Task.Yield();
            if(!PendingScan(id))return;
            scanned=roomKit.GetCurrentRoom();
            if(!scanned || scanned.FloorAnchors.Count==0){ScanError(ScanStep.NoFloor);return;}
            floorY=scanned.FloorAnchors[0].transform.position.y;
            seats.Clear();
            foreach(var a in scanned.Anchors)
                if(SpeakSeat.TryRead(a,floorY,out var seat))seats.Add(seat);
            hasPlace=false;
            SetReal(true);
            float limit=Now+8;
            while(PendingScan(id) && !OVRManager.IsInsightPassthroughInitialized() && Now<limit)await Task.Yield();
            if(!PendingScan(id))return;
            if(!OVRManager.IsInsightPassthroughInitialized()){ScanError(ScanStep.Unavailable);return;}
            Debug.Log("[SpeakRoom] Scan loaded. Eligible tops: "+seats.Count);
            BeginPlacement();
#else
            await Task.Yield();
            if(PendingScan(id))ScanError(ScanStep.Unavailable);
#endif
        }
        catch(Exception e)
        {
            Debug.LogWarning("[SpeakRoom] Room scan: "+e.GetType().Name);
            if(PendingScan(id))ScanError(ScanStep.Unavailable);
        }
    }

    void SetReal(bool on)
    {
        if(!on && roomKit)roomKit.EnableWorldLock=false;
        if(on==realRoom)return;
        realRoom=on;
        studio.gameObject.SetActive(!on);
        var cam=head.GetComponent<Camera>();
        if(on)
        {
            studioColor=cam.backgroundColor;studioClear=cam.clearFlags;
            cam.backgroundColor=Color.clear;cam.clearFlags=CameraClearFlags.SolidColor;
            if(!roomLight)
            {
                roomLight=new GameObject("Examiner light").AddComponent<Light>();
                roomLight.type=LightType.Directional;
                roomLight.transform.rotation=Quaternion.Euler(52,22,0);
            }
            roomLight.enabled=true;
#if UNITY_ANDROID && !UNITY_EDITOR
            OVRManager.instance.isInsightPassthroughEnabled=true;
            if(!passthrough)passthrough=gameObject.AddComponent<OVRPassthroughLayer>();
            passthrough.hidden=false;
#endif
            AlignMenu();
        }
        else
        {
            cam.backgroundColor=studioColor;cam.clearFlags=studioClear;
            if(roomLight)roomLight.enabled=false;
            if(passthrough)passthrough.hidden=true;
#if UNITY_ANDROID && !UNITY_EDITOR
            OVRManager.instance.isInsightPassthroughEnabled=false;
#endif
            hasPlace=moving=false;scanned=null;seats.Clear();
            Highlight(-1);
            humans.gameObject.SetActive(true);
            humans.ReturnToDesk();
            transform.position=new Vector3(0,1.18f,1.93f);
        }
    }
    void VirtualRoom()
    {
        ++scanId;
        SetReal(false);
        Home();
    }

    void AlignMenu()
    {
        menuOrigin=head.position;
        var axis=Vector3.ProjectOnPlane(head.forward,Vector3.up);
        if(hasPlace && view==View.Live)axis=Vector3.ProjectOnPlane(examinerFloor-menuOrigin,Vector3.up);
        menuRotation=axis.sqrMagnitude>.001f?Quaternion.LookRotation(axis):Quaternion.identity;
    }

    void BeginPlacement()
    {
        if(!assigned){ChooseExaminer();assigned=true;ShowExaminer(actor);}
        view=View.Place;invalidDrag=moving=false;waitForRelease=true;
        AlignMenu();
        if(!hasPlace)
        {
            // Preview on clear floor only. Never accept a placement without a trigger action.
            var forward=menuOrigin+menuRotation*Vector3.forward*1.9f;
            var floor=new Vector3(forward.x,floorY,forward.z);
            if(scanned.IsPositionInRoom(floor,false) && !scanned.IsPositionInSceneVolume(floor+Vector3.up*.2f))
                ApplyPlace(floor,0);
            else humans.gameObject.SetActive(false);
        }
        Draw();
    }
    void PlacePanel()
    {
        surface=CanvasAt("Place examiner",new Vector3(0,1.53f,1.06f),Vector3.zero,1110,196,.00087f);
        Block(surface,0,0,1110,196,ink);
        placementHint=Label(surface,"",0,46,1072,78,28,paper,false,true);
        Button(L("Virtual room","虚拟房间"),-359,-44,314,72,VirtualRoom);
        Button(autoSit?L("Auto-sit on","自动坐下：开"):L("Stand only","仅站立"),0,-44,314,72,()=>{
            autoSit=!autoSit;Highlight(-1);
            if(!autoSit && seatHeight>0){hasPlace=false;humans.gameObject.SetActive(false);}
            Draw();
        });
        Button(hasPlace?L("Done","完成"):L("Scan again","重新扫描"),359,-44,314,72,()=>{
            if(!hasPlace){Highlight(-1);Scan(true);return;}
            Highlight(-1);view=View.Setup;error="";AlignMenu();Draw();
        },true);
        PlacementText();
    }
    void PlacementText()
    {
        if(!placementHint)return;
        placementHint.text=invalidDrag?L("Invalid spot. Keep dragging, or release to cancel.","这里无法放置，请继续拖动或松开取消。"):
            moving && highlighted>=0?L("Release to sit. Drag back to the floor to stand.","松开即可坐下，拖回地面即可站立。"):
            moving?L("Release to stand here.","松开即可站在这里。"):
            hasPlace?L("Drag again to move, or select Done.","可再次拖动，或选择完成。"):
            autoSit && seats.Count==0?L("No low seats found. Aim at clear floor and hold the right trigger.","未找到合适的座位。请指向空地并按住右扳机。"):
            autoSit?L("Hold the right trigger. Drag to the floor or a highlighted seat.","按住右扳机，拖到地面或高亮的座位上。"):
            L("Point at clear floor and hold the right trigger to place.","指向空地，按住右扳机放置。");
    }
    void Highlight(int index)
    {
        if(highlighted==index)return;
        highlighted=index;
        if(index<0){if(edge)edge.enabled=false;return;}
        if(!edge)
        {
            edge=new GameObject("Seat edge").AddComponent<LineRenderer>();
            edge.sharedMaterial=pointerMaterial;
            edge.loop=true;edge.positionCount=4;edge.widthMultiplier=.018f;
        }
        edge.enabled=true;seats[index].Outline(edge);
    }

    void ApplyPlace(Vector3 floor,float height)
    {
        examinerFloor=floor;seatHeight=height;
        var away=Vector3.ProjectOnPlane(floor-head.position,Vector3.up);
        examinerRotation=Quaternion.LookRotation(away);
        humans.gameObject.SetActive(true);
        humans.PlaceExaminer(floor,examinerRotation,height);
        transform.position=floor+Vector3.up*(height>0?height+.78f:1.63f);
    }

    bool FindPlace(Ray ray,out float distance,out Vector3 floor,out int index)
    {
        distance=0;floor=default;index=-1;
        if(!scanned || !scanned.Raycast(ray,9,out var hit,out var anchor) || !anchor)return false;
        distance=hit.distance;
        if(autoSit)
        {
            float best=.20f;
            for(int i=0;i<seats.Count;i++)
            {
                float gap=seats[i].Distance(hit.point);
                if(gap>best || hit.point.y>seats[i].center.y+.06f)continue;
                best=gap;index=i;
            }
        }
        if(index<0 && (anchor.Label&RoomLabels.FLOOR)==0)return false;
        floor=index>=0?seats[index].Perch(hit.point,head.position):hit.point;
        floor.y=floorY;
        var flat=Vector3.ProjectOnPlane(floor-head.position,Vector3.up);
        return flat.sqrMagnitude>=.75f*.75f && scanned.IsPositionInRoom(floor,false)
            && (index>=0 || !scanned.IsPositionInSceneVolume(floor+Vector3.up*.18f));
    }

    void CancelMove()
    {
        if(moving)
        {
            if(dragVisible)
            {
                ApplyPlace(examinerDragStart,dragHeight);
                examinerRotation=dragFacing;
                humans.PlaceExaminer(examinerDragStart,dragFacing,dragHeight);
            }
            else humans.gameObject.SetActive(false);
        }
        if(moving)waitForRelease=true;
        invalidDrag=moving=false;
        Highlight(-1);
        PlacementText();
    }

    void PlacePointer(Ray ray,bool valid,bool down,ref bool over,ref float distance)
    {
        if(!scanned){ScanError(ScanStep.NoFloor);return;}
        // Keep the small toolbar reachable after the user turns to another wall.
        if(!moving && (Vector3.Angle(menuRotation*Vector3.forward,Vector3.ProjectOnPlane(head.forward,Vector3.up))>48 ||
            (menuOrigin-head.position).sqrMagnitude>.36f))
        {
            AlignMenu();Draw();
        }
        if(!valid || waitForRelease || over)
        {
            if(moving || highlighted>=0)CancelMove();
            return;
        }
        bool hit=FindPlace(ray,out float d,out var point,out int index);
        bool invalid=moving && !hit;
        bool changed=highlighted!=(hit?index:-1) || invalid!=invalidDrag;
        invalidDrag=invalid;
        Highlight(hit?index:-1);
        if(hit)
        {
            distance=d;over=true;
            if(down && (moving || !pressed))
            {
                if(!moving)
                {
                    examinerDragStart=examinerFloor;dragHeight=seatHeight;
                    dragFacing=examinerRotation;dragVisible=humans.gameObject.activeSelf;
                }
                changed|=!moving;
                moving=true;
                ApplyPlace(point,index>=0?seats[index].center.y-floorY:0);
            }
        }
        if(moving && !down)
        {
            if(!hit){CancelMove();return;}
            moving=false;
            if(!hasPlace){hasPlace=true;Draw();}
            changed=true;
        }
        if(changed)PlacementText();
    }
}
