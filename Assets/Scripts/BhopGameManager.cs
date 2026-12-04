using System.Collections.Generic;
using UnityEngine;

public class BhopGameManager : MonoBehaviour
{
    public BhopPlayerController Player { get; private set; }
    public int Coins { get; private set; }
    public int Deaths { get; private set; }
    public int Finishes { get; private set; }
    public float BestTime { get; private set; }
    public float RunTime { get; private set; }
    public bool RunActive { get; private set; } = true;
    public bool AutoJump = true;
    public bool AutoWalk;
    public float Sensitivity = 0.18f;
    public string Status = "READY";
    public string EquippedKnife = "Butterfly | Crimson";
    public string EquippedGloves = "Default Gloves";
    int inventoryCursor = -1;
    public readonly List<string> Inventory = new List<string>();
    public const int Port = 4653;
    BhopLanNetwork network;
    public string NetworkStatus => network != null ? network.NetworkStatus : "OFFLINE";
    public void HostOnline() { network?.Host(); }
    public void JoinOnline(string ip) { network?.Join(ip); }
    public void LeaveOnline() { network?.Leave(); }

    void Awake()
    {
        Application.targetFrameRate = 120;
        Screen.orientation = ScreenOrientation.LandscapeLeft;
        Random.InitState(System.Environment.TickCount);
        Load();
        BuildWorld();
        var playerObject = new GameObject("Local Player");
        playerObject.transform.position = new Vector3(0, 1.2f, 13);
        Player = playerObject.AddComponent<BhopPlayerController>();
        Player.Manager = this;
        network = gameObject.AddComponent<BhopLanNetwork>();
        network.Manager = this;
        Player.SetKnife(EquippedKnife);
        Player.SetGloves(EquippedGloves);
    }

    void Update()
    {
        if (RunActive) RunTime += Time.deltaTime;
        if (Player != null && Player.transform.position.y < -5) OnDeath();
        if (Player != null && Player.transform.position.z < -11.5f &&
            Player.transform.position.y > .7f && Mathf.Abs(Player.transform.position.x - 1.2f) < 3.2f)
            OnFinish();
    }

    void BuildWorld()
    {
        RenderSettings.ambientLight = new Color(.65f,.68f,.75f);
        var light = new GameObject("Sun").AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.15f;
        light.transform.rotation = Quaternion.Euler(50,-25,0);
        // No continuous floor: the gaps make bunny-hop timing and air control matter.
        MakePlatform("Left boundary A", new Vector3(-3.2f,2,10), new Vector3(.35f,4,8), new Color(.35f,.39f,.43f));
        MakePlatform("Right boundary A", new Vector3(3.2f,2,10), new Vector3(.35f,4,8), new Color(.35f,.39f,.43f));
        MakePlatform("Left boundary B", new Vector3(-3.2f,2,-8), new Vector3(.35f,4,18), new Color(.35f,.39f,.43f));
        MakePlatform("Right boundary B", new Vector3(3.2f,2,-8), new Vector3(.35f,4,18), new Color(.35f,.39f,.43f));
        MakePlatform("Start", new Vector3(0,0,12), new Vector3(5,.5f,4), new Color(.35f,.39f,.42f));
        MakePlatform("Platform 1", new Vector3(0,0,5), new Vector3(4,.5f,3), new Color(.42f,.45f,.48f));
        MakePlatform("Platform 2", new Vector3(2,.6f,-1), new Vector3(3.5f,.5f,3), new Color(.42f,.45f,.48f));
        MakePlatform("Platform 3", new Vector3(-1.4f,1.1f,-7), new Vector3(3.5f,.5f,3), new Color(.42f,.45f,.48f));
        MakePlatform("Finish", new Vector3(1.2f,1.5f,-13), new Vector3(5,.5f,3), new Color(.15f,.55f,.3f));
        MakePlatform("Finish marker", new Vector3(1.2f,2.7f,-13), new Vector3(4.5f,2,.15f), new Color(.1f,.8f,.35f));
        MakePlatform("Decorative side block", new Vector3(-2.4f,.45f,1.5f), new Vector3(.7f,.9f,1.2f), new Color(.18f,.2f,.24f));
        MakePlatform("Decorative side block 2", new Vector3(2.6f,1.05f,-4.4f), new Vector3(.7f,2.1f,1.2f), new Color(.18f,.2f,.24f));
    }

    void MakePlatform(string label, Vector3 position, Vector3 size, Color color)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = label; go.transform.position = position; go.transform.localScale = size;
        var mat = new Material(Shader.Find("Standard")); mat.color = color;
        go.GetComponent<Renderer>().material = mat;
    }

    public void Restart()
    {
        if (Player == null) return;
        Player.Teleport(new Vector3(0,1.2f,13));
        RunTime = 0; RunActive = true; Status = "RUN RESTARTED";
    }
    public void OnDeath()
    {
        if (Player == null || !RunActive) return;
        Deaths++; Coins += 5; Status = "DEATH +5 COINS"; Restart(); Save();
    }
    public void OnFinish()
    {
        if (!RunActive) return;
        RunActive = false; Finishes++;
        int reward = 100 + Mathf.Max(0,60-(int)RunTime);
        if (BestTime <= 0 || RunTime < BestTime) BestTime = RunTime;
        Coins += reward; Status = "FINISH +" + reward + " COINS"; Save();
    }
    public void OpenCase()
    {
        if (Coins < 250) { Status = "NEED 250 COINS"; return; }
        Coins -= 250;
        float roll = Random.value;
        string item = roll > .96f ? "Butterfly | Crimson Fade" :
            roll > .88f ? "Karambit | Ruby" : roll > .72f ? "Butterfly | Night" :
            roll > .48f ? "Tactical Knife" : "Urban Gloves";
        Inventory.Add(item); Status = "CASE DROP: " + item.ToUpperInvariant(); Save();
    }
    public void EquipNextInventoryItem()
    {
        if (Inventory.Count == 0) { Status = "INVENTORY EMPTY — OPEN A CASE"; return; }
        inventoryCursor = (inventoryCursor + 1) % Inventory.Count;
        string item = Inventory[inventoryCursor];
        if (item.Contains("Gloves"))
        {
            EquippedGloves = item;
            Player.SetGloves(item);
            Status = "EQUIPPED GLOVES: " + item;
        }
        else
        {
            EquippedKnife = item;
            Player.SetKnife(item);
            Status = "EQUIPPED: " + item;
        }
        Save();
    }
    public void ChangeKnife()
    {
        var choices = new List<string> { "Butterfly | Crimson", "Karambit | Ruby", "M9 Bayonet | Black", "Tactical | Black" };
        foreach (string item in Inventory)
            if ((item.Contains("Butterfly") || item.Contains("Karambit") || item.Contains("Bayonet") || item.Contains("Tactical")) && !choices.Contains(item))
                choices.Add(item);
        int i = choices.IndexOf(EquippedKnife);
        EquippedKnife = choices[(i + 1 + choices.Count) % choices.Count];
        Player.SetKnife(EquippedKnife); Status = "EQUIPPED: " + EquippedKnife; Save();
    }
    public void ChangeSensitivity(float delta)
    {
        Sensitivity = Mathf.Clamp(Sensitivity + delta,.05f,.6f); Save();
    }
    public void ToggleAutoJump() { AutoJump = !AutoJump; Save(); }
    public void ToggleAutoWalk() { AutoWalk = !AutoWalk; Save(); }

    [System.Serializable] class SaveData
    {
        public int coins, deaths, finishes;
        public float sensitivity, bestTime;
        public bool autoJump, autoWalk;
        public string equipped, gloves;
        public List<string> inventory = new List<string>();
    }
    void Save()
    {
        var d = new SaveData { coins=Coins, deaths=Deaths, finishes=Finishes, sensitivity=Sensitivity, bestTime=BestTime,
            autoJump=AutoJump, autoWalk=AutoWalk, equipped=EquippedKnife, gloves=EquippedGloves, inventory=Inventory };
        PlayerPrefs.SetString("bhop_save", JsonUtility.ToJson(d)); PlayerPrefs.Save();
    }
    void Load()
    {
        if (!PlayerPrefs.HasKey("bhop_save")) return;
        var d = JsonUtility.FromJson<SaveData>(PlayerPrefs.GetString("bhop_save"));
        if (d == null) return;
        Coins=d.coins; Deaths=d.deaths; Finishes=d.finishes; Sensitivity=d.sensitivity; BestTime=d.bestTime;
        AutoJump=d.autoJump; AutoWalk=d.autoWalk; EquippedKnife=d.equipped ?? EquippedKnife;
        if (d.inventory != null) Inventory.AddRange(d.inventory);
    }
}
