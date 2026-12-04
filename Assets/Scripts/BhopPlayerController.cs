using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class BhopPlayerController : MonoBehaviour
{
    public BhopGameManager Manager;
    public float Gravity = 22f, JumpSpeed = 7.2f, GroundAcceleration = 18f, AirAcceleration = 8.5f;
    public float MaxGroundSpeed = 8.5f, GroundFriction = 5f;
    public float Speed { get; private set; }
    public Camera ViewCamera { get; private set; }
    public Vector2 MoveInput;
    public bool JumpPressed;
    float verticalSpeed, yaw, pitch, coyote;
    Vector3 horizontalVelocity;
    Transform viewModel;
    Transform knifeRoot, leftHandle, rightHandle, gloveLeft, gloveRight;
    float inspectTimer, idleTimer;
    string activeKnife = "Butterfly | Crimson";
    Quaternion knifeBaseRotation = Quaternion.identity;

    void Awake()
    {
        var cc = GetComponent<CharacterController>();
        cc.height=1.8f; cc.radius=.38f; cc.center=new Vector3(0,.9f,0);
        var cam = new GameObject("First Person Camera");
        cam.transform.SetParent(transform,false); cam.transform.localPosition=new Vector3(0,1.55f,0);
        ViewCamera=cam.AddComponent<Camera>(); ViewCamera.fieldOfView=85;
        BuildViewModel();
    }
    void Update()
    {
        if (Manager == null) return;
        HandleDesktopInput();
        Move(Time.deltaTime);
        AnimateViewModel(Time.deltaTime);
    }
    void HandleDesktopInput()
    {
        if (Application.isMobilePlatform) return;
        MoveInput = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical")).normalized;
        if (Input.GetKeyDown(KeyCode.Space)) JumpPressed=true;
        if (Input.GetMouseButtonDown(0)) Cursor.lockState=CursorLockMode.Locked;
        if (Cursor.lockState==CursorLockMode.Locked)
        {
            yaw += Input.GetAxis("Mouse X") * Manager.Sensitivity * 100f * Time.deltaTime;
            pitch -= Input.GetAxis("Mouse Y") * Manager.Sensitivity * 100f * Time.deltaTime;
            pitch=Mathf.Clamp(pitch,-78,78);
            transform.rotation=Quaternion.Euler(0,yaw,0);
            ViewCamera.transform.localRotation=Quaternion.Euler(pitch,0,0);
        }
    }
    void Move(float dt)
    {
        var cc=GetComponent<CharacterController>();
        Vector2 input=MoveInput;
        if (Manager.AutoWalk) input.y=1;
        input=Vector2.ClampMagnitude(input,1);
        Vector3 wish=(transform.right*input.x+transform.forward*input.y).normalized;
        float wishSpeed=MaxGroundSpeed*input.magnitude;
        bool grounded=cc.isGrounded;
        if (grounded)
        {
            coyote=.1f;
            ApplyFriction(dt);
            if (wish.sqrMagnitude>.001f) Accelerate(wish,wishSpeed,GroundAcceleration,dt);
            if (Manager.AutoJump && (input.magnitude>.05f || horizontalVelocity.magnitude>.8f)) JumpPressed=true;
            if (JumpPressed) { verticalSpeed=JumpSpeed; JumpPressed=false; inspectTimer=.8f; }
            else if (verticalSpeed<0) verticalSpeed=-2f;
        }
        else
        {
            coyote=Mathf.Max(0,coyote-dt);
            if (wish.sqrMagnitude>.001f) Accelerate(wish,wishSpeed,AirAcceleration,dt);
            if (JumpPressed && coyote>0) { verticalSpeed=JumpSpeed; JumpPressed=false; }
            verticalSpeed-=Gravity*dt;
        }
        cc.Move((horizontalVelocity+Vector3.up*verticalSpeed)*dt);
        Speed=new Vector3(horizontalVelocity.x,0,horizontalVelocity.z).magnitude;
        if (transform.position.y < -5) Manager.OnDeath();
    }
    void Accelerate(Vector3 direction,float wishSpeed,float accel,float dt)
    {
        float current=Vector3.Dot(horizontalVelocity,direction);
        float add=wishSpeed-current;
        if (add<=0) return;
        float amount=Mathf.Min(accel*dt*wishSpeed,add);
        horizontalVelocity+=direction*amount;
    }
    void ApplyFriction(float dt)
    {
        float speed=horizontalVelocity.magnitude;
        if(speed<.05f){horizontalVelocity=Vector3.zero;return;}
        float drop=Mathf.Max(speed,5f)*GroundFriction*dt;
        horizontalVelocity*=Mathf.Max(0,speed-drop)/speed;
    }
    public void ApplyLook(Vector2 delta)
    {
        if (Manager==null) return;
        yaw += delta.x*Manager.Sensitivity*.1f;
        pitch=Mathf.Clamp(pitch-delta.y*Manager.Sensitivity*.1f,-78,78);
        transform.rotation=Quaternion.Euler(0,yaw,0);
        ViewCamera.transform.localRotation=Quaternion.Euler(pitch,0,0);
    }
    public void QueueJump(){JumpPressed=true;}
    public void Teleport(Vector3 p){transform.position=p;horizontalVelocity=Vector3.zero;verticalSpeed=0;JumpPressed=false;}
    public void SetGloves(string name)
    {
        if (gloveLeft == null || gloveRight == null) return;
        Color tint = name.Contains("Urban") ? new Color(.24f,.28f,.31f) :
            name.Contains("Crimson") ? new Color(.42f,.08f,.13f) : new Color(.16f,.1f,.12f);
        gloveLeft.GetComponent<Renderer>().material.color = tint;
        gloveRight.GetComponent<Renderer>().material.color = tint;
    }
    public void SetKnife(string name)
    {
        if (knifeRoot == null) return;
        activeKnife = name;
        bool m9 = name.Contains("M9") || name.Contains("Bayonet");
        bool kara = name.Contains("Karambit");
        bool tactical = name.Contains("Tactical");
        bool butterfly = !m9 && !tactical && !kara;
        leftHandle.gameObject.SetActive(butterfly);
        rightHandle.gameObject.SetActive(butterfly);
        knifeRoot.Find("M9").gameObject.SetActive(m9);
        knifeRoot.Find("Karambit").gameObject.SetActive(kara);
        knifeRoot.Find("Tactical").gameObject.SetActive(tactical);
        knifeRoot.Find("ButterflyBlade").gameObject.SetActive(butterfly);
        knifeBaseRotation = Quaternion.Euler(0, 0, kara ? -18 : 0);
        knifeRoot.localRotation = knifeBaseRotation;
        Color blade = name.Contains("Crimson") || name.Contains("Ruby") ? new Color(.72f,.08f,.16f) :
            name.Contains("Night") ? new Color(.12f,.16f,.22f) : new Color(.58f,.64f,.7f);
        foreach (Transform part in knifeRoot.GetComponentsInChildren<Transform>(true))
        {
            if (part.name.Contains("Blade") || part.name == "KarambitEdge" || part.name == "TacticalEdge")
            {
                var r = part.GetComponent<Renderer>();
                if (r != null) r.material.color = blade;
            }
        }
    }
    void BuildViewModel()
    {
        viewModel = new GameObject("View Model").transform;
        viewModel.SetParent(ViewCamera.transform, false);
        viewModel.localPosition = new Vector3(.42f, -.32f, -.72f);
        knifeRoot = new GameObject("Knife").transform;
        knifeRoot.SetParent(viewModel, false);

        // Butterfly: two articulated-looking handles, metal pivots, grip inlays and a split blade.
        leftHandle = BuildButterflyHandle("Handle L", knifeRoot, -.075f, new Color(.12f,.13f,.16f));
        rightHandle = BuildButterflyHandle("Handle R", knifeRoot, .075f, new Color(.12f,.13f,.16f));
        var butterflyBlade = new GameObject("ButterflyBlade").transform;
        butterflyBlade.SetParent(knifeRoot, false);
        MeshPart("Blade L", butterflyBlade, new Vector3(-.055f,.43f,0), .055f,.39f,.026f,new Color(.72f,.08f,.16f));
        MeshPart("Blade R", butterflyBlade, new Vector3(.055f,.43f,0), .055f,.39f,.026f,new Color(.72f,.08f,.16f));

        var m9 = new GameObject("M9").transform; m9.SetParent(knifeRoot,false);
        Cylinder("M9 Grip",m9,new Vector3(0,.02f,0),new Vector3(.09f,.29f,.075f),new Color(.1f,.11f,.13f));
        for(int i=0;i<4;i++) Cube("M9 Grip Groove",m9,new Vector3(0,-.08f+i*.065f,-.039f),new Vector3(.105f,.012f,.008f),new Color(.34f,.36f,.39f));
        Cube("M9 Guard",m9,new Vector3(0,.19f,0),new Vector3(.25f,.045f,.075f),new Color(.22f,.24f,.27f));
        MeshPart("Blade",m9,new Vector3(0,.53f,0),.105f,.62f,.035f,new Color(.58f,.64f,.7f));
        m9.gameObject.SetActive(false);

        var kara = new GameObject("Karambit").transform; kara.SetParent(knifeRoot,false);
        Cylinder("Karambit Ring",kara,new Vector3(0,-.13f,0),new Vector3(.18f,.13f,.065f),new Color(.13f,.14f,.16f));
        Cylinder("Karambit Grip",kara,new Vector3(0,.02f,0),new Vector3(.09f,.3f,.07f),new Color(.12f,.13f,.16f));
        MeshPart("KarambitEdge",kara,new Vector3(0,.38f,0),.13f,.48f,.035f,new Color(.72f,.08f,.16f));
        kara.gameObject.SetActive(false);

        var tactical = new GameObject("Tactical").transform; tactical.SetParent(knifeRoot,false);
        Cylinder("Tactical Grip",tactical,new Vector3(0,.02f,0),new Vector3(.095f,.3f,.075f),new Color(.09f,.1f,.12f));
        Cube("Tactical Guard",tactical,new Vector3(0,.19f,0),new Vector3(.22f,.04f,.07f),new Color(.2f,.22f,.24f));
        MeshPart("TacticalEdge",tactical,new Vector3(0,.48f,0),.09f,.52f,.03f,new Color(.58f,.64f,.7f));
        tactical.gameObject.SetActive(false);

        Cube("Sleeve L",viewModel,new Vector3(-.28f,-.22f,.03f),new Vector3(.2f,.3f,.22f),new Color(.18f,.2f,.23f));
        Cube("Sleeve R",viewModel,new Vector3(.25f,-.22f,.02f),new Vector3(.2f,.3f,.22f),new Color(.18f,.2f,.23f));
        gloveLeft=Cube("Glove L",viewModel,new Vector3(-.23f,-.04f,-.02f),new Vector3(.22f,.19f,.2f),new Color(.16f,.1f,.12f));
        gloveRight=Cube("Glove R",viewModel,new Vector3(.27f,-.05f,-.04f),new Vector3(.22f,.19f,.2f),new Color(.16f,.1f,.12f));
        SetKnife(activeKnife);
    }

    Transform BuildButterflyHandle(string label, Transform parent, float x, Color color)
    {
        var h = Cube(label,parent,new Vector3(x,0,0),new Vector3(.075f,.34f,.075f),color);
        for(int i=0;i<3;i++) Cube("Grip Inlay",h,new Vector3(0,-.08f+i*.075f,-.039f),new Vector3(.078f,.012f,.008f),new Color(.38f,.4f,.43f));
        Cylinder("Pivot",h,new Vector3(0,.16f,0),new Vector3(.095f,.045f,.09f),new Color(.66f,.68f,.71f));
        Cylinder("Pivot",h,new Vector3(0,-.16f,0),new Vector3(.085f,.035f,.08f),new Color(.48f,.5f,.54f));
        return h;
    }

    Transform MeshPart(string label, Transform parent, Vector3 pos, float width, float length, float depth, Color color)
    {
        var go = new GameObject(label); go.transform.SetParent(parent,false); go.transform.localPosition=pos;
        var mesh = new Mesh();
        float w=width*.5f, l=length*.5f, d=depth*.5f;
        Vector3[] v = { new Vector3(-w,-l,-d),new Vector3(w,-l,-d),new Vector3(0,l,-d),new Vector3(-w,-l,d),new Vector3(w,-l,d),new Vector3(0,l,d),new Vector3(0,l*.72f,-d),new Vector3(0,l*.72f,d) };
        int[] t = {0,2,1,3,4,5,0,1,4,0,4,3,1,2,5,1,5,4,2,0,3,2,3,5,2,6,5,6,7,5};
        mesh.vertices=v; mesh.triangles=t; mesh.RecalculateNormals(); go.AddComponent<MeshFilter>().sharedMesh=mesh;
        var r=go.AddComponent<MeshRenderer>(); r.material=new Material(Shader.Find("Standard")); r.material.color=color; r.material.SetFloat("_Metallic",.82f); r.material.SetFloat("_Glossiness",.78f);
        return go.transform;
    }

    Transform Cylinder(string label, Transform parent, Vector3 pos, Vector3 scale, Color color)
    {
        var g=GameObject.CreatePrimitive(PrimitiveType.Cylinder); g.name=label; g.transform.SetParent(parent,false);
        g.transform.localPosition=pos; g.transform.localScale=scale; Destroy(g.GetComponent<Collider>());
        var mat=new Material(Shader.Find("Standard")); mat.color=color; mat.SetFloat("_Metallic",.72f); mat.SetFloat("_Glossiness",.7f);
        g.GetComponent<Renderer>().material=mat; return g.transform;
    }
    Transform Cube(string n,Transform parent,Vector3 pos,Vector3 scale,Color color)
    {
        var g=GameObject.CreatePrimitive(PrimitiveType.Cube);g.name=n;g.transform.SetParent(parent,false);
        g.transform.localPosition=pos;g.transform.localScale=scale;
        Destroy(g.GetComponent<Collider>());
        var mat=new Material(Shader.Find("Standard"));mat.color=color;mat.SetFloat("_Metallic",.65f);
        g.GetComponent<Renderer>().material=mat;return g.transform;
    }
    void AnimateViewModel(float dt)
    {
        idleTimer+=dt;
        float bob=Mathf.Sin(idleTimer*Mathf.Max(1,Speed*.7f))*Mathf.Min(Speed/30f,.018f);
        viewModel.localPosition=Vector3.Lerp(viewModel.localPosition,new Vector3(.42f+bob,-.32f+Mathf.Sin(idleTimer*1.7f)*.008f,-.72f),dt*7f);
        if(inspectTimer>0){inspectTimer-=dt;knifeRoot.localRotation=knifeBaseRotation * Quaternion.Euler(Mathf.Sin(idleTimer*7)*18,0,Mathf.Sin(idleTimer*8)*25);}
        else knifeRoot.localRotation=Quaternion.Slerp(knifeRoot.localRotation,knifeBaseRotation,dt*7f);
    }
}
