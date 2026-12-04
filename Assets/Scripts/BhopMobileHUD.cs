using UnityEngine;

public class BhopMobileHUD : MonoBehaviour
{
    BhopGameManager gm;
    Rect joystick, jump, caseButton, knifeButton, inventoryButton, resetButton, autoJump, autoWalk, sensDown, sensUp;
    int joystickFinger=-1, lookFinger=-1;
    Vector2 joy, lastLook;
    GUIStyle label, button, small;
    string serverIp = "";
    void Start(){gm=GetComponent<BhopGameManager>();}
    void Update()
    {
        if(gm==null||gm.Player==null)return;
        float w=Screen.width,h=Screen.height;
        joystick=new Rect(28,h-190,160,160); jump=new Rect(w-210,h-220,175,175);
        caseButton=new Rect(w-390,h-58,82,42);knifeButton=new Rect(w-300,h-58,82,42);inventoryButton=new Rect(w-210,h-58,82,42);resetButton=new Rect(w-120,h-58,82,42);
        autoJump=new Rect(w-305,h-105,140,38);autoWalk=new Rect(w-160,h-105,145,38);
        sensDown=new Rect(w-220,h-150,42,34);sensUp=new Rect(w-170,h-150,42,34);
        if(Application.isMobilePlatform) gm.Player.MoveInput=joy;
        if(Input.touchCount>0)
        foreach(Touch t in Input.touches)
        {
            Vector2 guiPoint = new Vector2(t.position.x, h - t.position.y);
            if(t.phase==TouchPhase.Began)
            {
                if(joystick.Contains(guiPoint)){joystickFinger=t.fingerId;UpdateJoy(guiPoint,h);}
                else if(jump.Contains(guiPoint))gm.Player.QueueJump();
                else {lookFinger=t.fingerId;lastLook=t.position;}
            }
            else if(t.fingerId==joystickFinger && (t.phase==TouchPhase.Moved||t.phase==TouchPhase.Stationary))UpdateJoy(guiPoint,h);
            else if(t.fingerId==lookFinger && t.phase==TouchPhase.Moved)
            {gm.Player.ApplyLook(t.position-lastLook);lastLook=t.position;}
            if(t.phase==TouchPhase.Ended||t.phase==TouchPhase.Canceled)
            {if(t.fingerId==joystickFinger){joystickFinger=-1;joy=Vector2.zero;}if(t.fingerId==lookFinger)lookFinger=-1;}
        }
    }
    void UpdateJoy(Vector2 p,float h){Vector2 center=new Vector2(108,h-110);joy=Vector2.ClampMagnitude(new Vector2(p.x-center.x,center.y-p.y)/58f,1);}
    void OnGUI()
    {
        if(gm==null||gm.Player==null)return;
        if(label==null){label=new GUIStyle(GUI.skin.label){fontSize=20,normal={textColor=Color.white}};button=new GUIStyle(GUI.skin.button){fontSize=16};small=new GUIStyle(label){fontSize=14};}
        float w=Screen.width,h=Screen.height;
        GUI.Label(new Rect(w*.5f-70,24,160,40),gm.RunTime.ToString("F3"),label);
        GUI.Label(new Rect(w*.5f-20,65,100,40),"COINS "+gm.Coins.ToString(),small);
        GUI.Label(new Rect(w*.5f-90,88,220,25),"BEST "+(gm.BestTime>0?gm.BestTime.ToString("F3")+"s":"--"),small);
        GUI.Label(new Rect(20,20,300,30),"SPEED  "+gm.Player.Speed.ToString("F1"),label);
        GUI.Label(new Rect(20,55,Mathf.Min(w-40,700),30),gm.Status,small);
        GUI.Label(new Rect(w-300,20,280,25), "DIRECT IP / UDP "+BhopGameManager.Port,small);
        GUI.Label(new Rect(w-300,44,300,22), gm.NetworkStatus, small);
        serverIp = GUI.TextField(new Rect(w-300,70,125,28), serverIp);
        if(GUI.Button(new Rect(w-170,70,75,28),"HOST")) gm.HostOnline();
        if(GUI.Button(new Rect(w-90,70,75,28),"JOIN")) gm.JoinOnline(serverIp);
        if(GUI.Button(new Rect(w-90,102,75,26),"LEAVE")) gm.LeaveOnline();
        GUI.Label(joystick,"◯",label);
        GUI.Label(new Rect(jump.x+55,jump.y+55,100,55),"JUMP",label);
        if(GUI.Button(caseButton,"CASE"))gm.OpenCase();
        if(GUI.Button(knifeButton,"KNIFE"))gm.ChangeKnife();
        if(GUI.Button(inventoryButton,"ITEM"))gm.EquipNextInventoryItem();
        if(GUI.Button(resetButton,"RESET"))gm.Restart();
        if(GUI.Button(autoJump,"AUTO BHOP "+(gm.AutoJump?"ON":"OFF")))gm.ToggleAutoJump();
        if(GUI.Button(autoWalk,"AUTO WALK "+(gm.AutoWalk?"ON":"OFF")))gm.ToggleAutoWalk();
        GUI.Label(new Rect(w-300,h-150,85,30),"SENS "+gm.Sensitivity.ToString("F2"),small);
        if(GUI.Button(sensDown,"−"))gm.ChangeSensitivity(-.02f);
        if(GUI.Button(sensUp,"+"))gm.ChangeSensitivity(.02f);
        GUI.Label(new Rect(w-310,130,300,25),gm.EquippedKnife,small);
        GUI.Label(new Rect(w-310,152,300,25),"GLOVES: "+gm.EquippedGloves+"  /  ITEMS: "+gm.Inventory.Count,small);
        GUI.Label(new Rect(20,82,260,24),"FINISH "+gm.Finishes+"   FALLS "+gm.Deaths,small);
        GUI.Label(new Rect(20,h-35,360,25),"WASD / swipe look / touch joystick",small);
    }
}
