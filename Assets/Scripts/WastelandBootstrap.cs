using System.Collections;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;
using Unity.Netcode.Components;

public class WastelandBootstrap : MonoBehaviour
{
    public static Vector2 MoveInput;
    public static Vector2 LookInput;
    public static bool AttackPressed, ToggleView;
    NetworkManager manager;
    UnityTransport transport;
    string address = "127.0.0.1";
    string status = "Explore. Find supplies. Stay together.";
    GameObject playerPrefab, enemyPrefab, lootPrefab;
    bool started;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Boot() { new GameObject("WASTELAND_RUNTIME").AddComponent<WastelandBootstrap>(); }

    void Start()
    {
        Application.targetFrameRate = 60;
        QualitySettings.vSyncCount = 0;
        BuildWorld();
        BuildNetwork();
    }

    Material Mat(Color color, float metallic = 0f, float smooth = .25f)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (!shader) shader = Shader.Find("Standard");
        var m = new Material(shader);
        m.color = color;
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
        return m;
    }

    GameObject Cube(string name, Vector3 pos, Vector3 scale, Material mat)
    {
        var o = GameObject.CreatePrimitive(PrimitiveType.Cube);
        o.name = name; o.transform.position = pos; o.transform.localScale = scale;
        o.GetComponent<Renderer>().sharedMaterial = mat;
        return o;
    }

    void BuildWorld()
    {
        var ground = Mat(new Color(.22f,.25f,.20f), 0, .12f);
        var asphalt = Mat(new Color(.09f,.10f,.10f), .05f, .2f);
        var concrete = Mat(new Color(.36f,.36f,.33f), .08f, .24f);
        var rust = Mat(new Color(.30f,.16f,.09f), .45f, .35f);
        var glass = Mat(new Color(.08f,.18f,.19f), .65f, .8f);
        var foliage = Mat(new Color(.12f,.20f,.12f), 0, .18f);
        var sky = new GameObject("Overcast Sky Light");
        var light = sky.AddComponent<Light>(); light.type = LightType.Directional; light.intensity = 1.1f;
        light.color = new Color(1f,.88f,.72f); sky.transform.rotation = Quaternion.Euler(42,-28,0);
        RenderSettings.ambientLight = new Color(.34f,.36f,.38f);
        RenderSettings.fog = true; RenderSettings.fogColor = new Color(.38f,.41f,.40f); RenderSettings.fogDensity = .008f;
        Cube("Terrain", new Vector3(0,-.6f,0), new Vector3(180,1,180), ground);
        Cube("Broken road", new Vector3(0,-.05f,0), new Vector3(13,.12f,180), asphalt);
        for (int i=0;i<18;i++)
        {
            float z = -75 + i*9;
            Cube("Road marking", new Vector3(0,.02f,z), new Vector3(.22f,.025f,4), Mat(new Color(.65f,.59f,.42f)));
        }
        for (int i=0;i<22;i++)
        {
            float x = (i%2==0 ? -1 : 1) * Random.Range(12f,52f);
            float z = Random.Range(-75f,75f);
            float h = Random.Range(5f,15f);
            var building = Cube("Ruined concrete block", new Vector3(x,h/2f,z), new Vector3(Random.Range(7f,13f),h,Random.Range(7f,14f)), concrete);
            if (i%3==0) Cube("Exposed rusted beam", building.transform.position+new Vector3(0,h*.52f,0), new Vector3(1.2f,.45f,building.transform.localScale.z+1), rust);
            for (int w=0;w<3;w++)
                Cube("Dark window", new Vector3(x+(w-1)*2.4f,h*.55f,z-building.transform.localScale.z*.51f-.04f), new Vector3(1.5f,1.7f,.08f), glass);
        }
        for (int i=0;i<90;i++)
        {
            Vector3 p = new Vector3(Random.Range(-78f,78f),0,Random.Range(-78f,78f));
            if (Mathf.Abs(p.x)<9 || Mathf.Abs(p.z)<8) continue;
            var trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            trunk.name="Dead tree trunk"; trunk.transform.position=p+Vector3.up*1.3f;
            trunk.transform.localScale=new Vector3(.35f,1.3f,.35f); trunk.GetComponent<Renderer>().sharedMaterial=rust;
            var crown=GameObject.CreatePrimitive(PrimitiveType.Sphere);
            crown.name="Overgrown canopy"; crown.transform.position=p+Vector3.up*3.1f;
            crown.transform.localScale=Vector3.one*Random.Range(2.2f,4f); crown.GetComponent<Renderer>().sharedMaterial=foliage;
        }
        Cube("Safehouse", new Vector3(0,1.5f,16), new Vector3(9,3,7), concrete);
        Cube("Safehouse roof", new Vector3(0,3.2f,16), new Vector3(9.6f,.4f,7.6f), rust);
        RenderSettings.skybox = null;
        Camera.main?.gameObject.SetActive(false);
    }

    void BuildNetwork()
    {
        var net = new GameObject("Co-op Network Manager");
        manager = net.AddComponent<NetworkManager>();
        transport = net.AddComponent<UnityTransport>();
        manager.NetworkConfig.NetworkTransport = transport;
        playerPrefab = MakePlayerPrefab();
        enemyPrefab = MakeEnemyPrefab();
        lootPrefab = MakeLootPrefab();
        manager.NetworkConfig.PlayerPrefab = playerPrefab;
        manager.NetworkConfig.Prefabs.Add(new NetworkPrefab { Prefab = enemyPrefab });
        manager.NetworkConfig.Prefabs.Add(new NetworkPrefab { Prefab = lootPrefab });
    }

    GameObject MakePlayerPrefab()
    {
        var p = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        p.name="Wasteland Survivor"; p.GetComponent<Renderer>().sharedMaterial=Mat(new Color(.20f,.27f,.24f),.1f,.35f);
        p.transform.localScale=new Vector3(.85f,1.05f,.85f);
        Destroy(p.GetComponent<CapsuleCollider>());
        p.AddComponent<CharacterController>();
        p.AddComponent<NetworkObject>();
        p.AddComponent<OwnerNetworkTransform>();
        p.AddComponent<NetworkPlayer>();
        p.SetActive(false);
        return p;
    }

    GameObject MakeEnemyPrefab()
    {
        var e=GameObject.CreatePrimitive(PrimitiveType.Capsule);
        e.name="Wanderer"; e.GetComponent<Renderer>().sharedMaterial=Mat(new Color(.36f,.29f,.20f),0,.15f);
        e.transform.localScale=new Vector3(.9f,1.05f,.9f);
        Destroy(e.GetComponent<CapsuleCollider>());
        e.AddComponent<CharacterController>(); e.AddComponent<NetworkObject>(); e.AddComponent<NetworkTransform>(); e.AddComponent<WastelandEnemy>();
        e.SetActive(false); return e;
    }

    GameObject MakeLootPrefab()
    {
        var l=GameObject.CreatePrimitive(PrimitiveType.Cube);
        l.name="Supply crate"; l.transform.localScale=new Vector3(1.1f,.8f,1.1f);
        l.GetComponent<Renderer>().sharedMaterial=Mat(new Color(.48f,.29f,.12f),.35f,.3f);
        var col=l.GetComponent<BoxCollider>(); col.isTrigger=true;
        l.AddComponent<NetworkObject>(); l.AddComponent<NetworkTransform>(); l.AddComponent<LootCrate>();
        l.SetActive(false); return l;
    }

    public void StartHost()
    {
        if (started) return;
        transport.SetConnectionData("127.0.0.1", 7777);
        started=manager.StartHost();
        status=started ? "Host started. Share your local IP with a friend." : "Could not start host.";
        if (started) StartCoroutine(SpawnWorldObjects());
    }

    public void StartClient()
    {
        if (started) return;
        transport.SetConnectionData(address,7777);
        started=manager.StartClient();
        status=started ? "Connecting to host..." : "Could not connect.";
    }

    IEnumerator SpawnWorldObjects()
    {
        yield return new WaitForSeconds(1.5f);
        if (!manager || !manager.IsServer) yield break;
        for(int i=0;i<9;i++)
        {
            Vector3 pos=new Vector3(Random.Range(-48f,48f),1,Random.Range(-48f,48f));
            var e=Instantiate(enemyPrefab,pos,Quaternion.identity); e.SetActive(true); e.GetComponent<NetworkObject>().Spawn();
        }
        for(int i=0;i<16;i++)
        {
            Vector3 pos=new Vector3(Random.Range(-65f,65f),.45f,Random.Range(-65f,65f));
            var l=Instantiate(lootPrefab,pos,Quaternion.identity); l.SetActive(true); l.GetComponent<NetworkObject>().Spawn();
        }
        status="Survive together. Search the glowing supply crates.";
    }

    void OnGUI()
    {
        GUI.skin.label.fontSize=18; GUI.skin.button.fontSize=18; GUI.skin.textField.fontSize=18;
        if (manager && manager.IsListening)
        {
            GUI.Label(new Rect(18,12,Screen.width-36,34),status);
            if (GUI.Button(new Rect(Screen.width-150,54,132,48),"Switch View")) ToggleView=true;
            if (GUI.Button(new Rect(18,Screen.height-150,64,58),"◀")) MoveInput.x=-1;
            if (GUI.Button(new Rect(150,Screen.height-150,64,58),"▶")) MoveInput.x=1;
            if (GUI.Button(new Rect(84,Screen.height-214,64,58),"▲")) MoveInput.y=1;
            if (GUI.Button(new Rect(84,Screen.height-86,64,58),"▼")) MoveInput.y=-1;
            if (GUI.Button(new Rect(Screen.width-150,Screen.height-120,132,76),"DEFEND")) AttackPressed=true;
            if (GUI.Button(new Rect(18,54,120,46),"Leave")) { manager.Shutdown(); started=false; status="Session ended."; }
            if (Event.current.type==EventType.Repaint) MoveInput=Vector2.zero;
            return;
        }
        GUI.Box(new Rect(18,18,Mathf.Min(390,Screen.width-36),250),"WASTELAND // CO-OP SURVIVAL");
        GUI.Label(new Rect(36,58,340,28),"Host a session or join a friend.");
        GUI.Label(new Rect(36,96,110,28),"Host address");
        address=GUI.TextField(new Rect(150,94,220,34),address);
        if(GUI.Button(new Rect(36,145,155,48),"HOST GAME")) StartHost();
        if(GUI.Button(new Rect(205,145,165,48),"JOIN GAME")) StartClient();
        GUI.Label(new Rect(36,204,340,36),status);
    }
}
