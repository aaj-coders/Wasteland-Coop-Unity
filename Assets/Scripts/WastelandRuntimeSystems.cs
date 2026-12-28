using System.Collections;
using UnityEngine;
using Unity.Netcode;

// Runtime content and mobile survival layer. Uses only built-in Unity APIs so it stays
// compatible with the project's existing Unity 6 + URP + NGO package set.
public sealed class WastelandRuntimeSystems : MonoBehaviour
{
    static WastelandRuntimeSystems instance;
    Material groundMat, roadMat, concreteMat, rustMat, leafMat, glassMat, survivorCloth, survivorGear, survivorSkin;
    float survivalTick;
    int localScrap, localFood;
    string notice = "Find supplies. Stay together.";
    float noticeUntil;
    bool worldBuilt;
    bool soloContentSpawned;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Install()
    {
        if (instance != null) return;
        var go = new GameObject("Wasteland Runtime Systems");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<WastelandRuntimeSystems>();
    }

    IEnumerator Start()
    {
        // Bootstrap creates the procedural base world in Start; wait until it exists.
        yield return new WaitForSeconds(1.4f);
        BuildEnvironmentDetail();
        while (true)
        {
            AttachPlayerSystems();
            yield return new WaitForSeconds(1f);
        }
    }

    Material MakeMaterial(Color color, float metallic, float smoothness, float scale)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        var m = new Material(shader);
        m.color = color;
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
        Texture2D albedo = MakeSurfaceTexture(Color.white, scale);
        if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", albedo);
        else if (m.HasProperty("_MainTex")) m.mainTexture = albedo;
        if (m.HasProperty("_BumpMap"))
        {
            m.SetTexture("_BumpMap", MakeNormalTexture(scale));
            m.SetFloat("_BumpScale", .55f);
            m.EnableKeyword("_NORMALMAP");
        }
        return m;
    }

    Texture2D MakeSurfaceTexture(Color tint, float scale)
    {
        const int size = 128;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
        tex.name = "Procedural PBR Surface";
        tex.wrapMode = TextureWrapMode.Repeat;
        var pixels = new Color[size * size];
        float[,] h = new float[size, size];
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float n = Mathf.PerlinNoise(x / (float)size * scale, y / (float)size * scale);
            float grit = Mathf.PerlinNoise(x * .19f, y * .19f) * .12f;
            h[x,y] = n;
            float v = Mathf.Clamp(.72f + (n - .5f) * .48f + grit, .42f, 1.16f);
            pixels[y * size + x] = new Color(tint.r * v, tint.g * v, tint.b * v, 1);
        }
        tex.SetPixels(pixels);
        tex.Apply(true, true);
        return tex;
    }

    Texture2D MakeNormalTexture(float scale)
    {
        const int size=128;
        var tex=new Texture2D(size,size,TextureFormat.RGBA32,true);
        tex.wrapMode=TextureWrapMode.Repeat;
        var pixels=new Color[size*size];
        float HeightAt(int x,int y) => Mathf.PerlinNoise((x/(float)size)*scale,(y/(float)size)*scale);
        for(int y=0;y<size;y++)
        for(int x=0;x<size;x++)
        {
            float dx=HeightAt((x+1)%size,y)-HeightAt((x+size-1)%size,y);
            float dy=HeightAt(x,(y+1)%size)-HeightAt(x,(y+size-1)%size);
            Vector3 n=new Vector3(-dx*3f,-dy*3f,1f).normalized;
            pixels[y*size+x]=new Color(n.x*.5f+.5f,n.y*.5f+.5f,n.z*.5f+.5f,1);
        }
        tex.SetPixels(pixels); tex.Apply(true,true); return tex;
    }

    void BuildEnvironmentDetail()
    {
        if (worldBuilt) return;
        worldBuilt = true;
        Random.InitState(71429);
        groundMat = MakeMaterial(new Color(.25f,.27f,.23f), 0, .16f, 5);
        roadMat = MakeMaterial(new Color(.075f,.082f,.078f), .04f, .2f, 8);
        concreteMat = MakeMaterial(new Color(.34f,.34f,.31f), .08f, .22f, 4);
        rustMat = MakeMaterial(new Color(.25f,.105f,.055f), .55f, .32f, 6);
        leafMat = MakeMaterial(new Color(.12f,.19f,.105f), 0, .18f, 3);
        glassMat = MakeMaterial(new Color(.045f,.12f,.14f), .45f, .72f, 2);
        survivorCloth = MakeMaterial(new Color(.16f,.19f,.17f), .04f, .24f, 3);
        survivorGear = MakeMaterial(new Color(.12f,.105f,.08f), .28f, .3f, 4);
        survivorSkin = MakeMaterial(new Color(.42f,.29f,.21f), 0, .22f, 2);
        Shader skyShader=Shader.Find("Skybox/Procedural");
        if(skyShader!=null)
        {
            var sky=new Material(skyShader);
            sky.SetFloat("_AtmosphereThickness",.72f);
            sky.SetColor("_SkyTint",new Color(.62f,.65f,.62f));
            sky.SetColor("_GroundColor",new Color(.22f,.21f,.18f));
            RenderSettings.skybox=sky;
        }

        var ground = GameObject.Find("Terrain");
        if (ground != null)
        {
            var renderer = ground.GetComponent<Renderer>();
            if (renderer != null) renderer.sharedMaterial = groundMat;
        }

        // Scattered, deterministic set dressing: layered rubble, wrecks, barriers,
        // street furniture and custom low-poly trees. All objects have colliders.
        for (int i = 0; i < 42; i++)
        {
            Vector3 p = new Vector3(Random.Range(-82f,82f), 0, Random.Range(-82f,82f));
            if (Mathf.Abs(p.x) < 9 || Mathf.Abs(p.x) < 8 && Mathf.Abs(p.z) < 16) continue;
            float s = Random.Range(.35f, 1.8f);
            var debris = GameObject.CreatePrimitive(PrimitiveType.Cube);
            debris.name = "Concrete rubble";
            debris.transform.position = p + Vector3.up * s * .28f;
            debris.transform.localScale = new Vector3(s * 1.8f, s * .55f, s);
            debris.transform.rotation = Quaternion.Euler(Random.Range(-18,18), Random.Range(0,180), Random.Range(-12,12));
            debris.GetComponent<Renderer>().sharedMaterial = i % 4 == 0 ? rustMat : concreteMat;
        }

        for (int i = 0; i < 5; i++)
        {
            Vector3 p = new Vector3(Random.Range(-70f,70f), 0, Random.Range(-70f,70f));
            if (Mathf.Abs(p.x) < 14) p.x = Mathf.Sign(p.x == 0 ? 1 : p.x) * 18;
            BuildWreck(p, Random.Range(0,360));
        }

        for (int i = 0; i < 18; i++)
        {
            Vector3 p = new Vector3(Random.Range(-78f,78f), 0, Random.Range(-78f,78f));
            if (Mathf.Abs(p.x) < 10) continue;
            BuildTree(p, Random.Range(.75f,1.45f));
        }

        for (int i = 0; i < 8; i++)
        {
            float z = -70 + i * 9.2f;
            var pole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pole.name = "Bent streetlight";
            pole.transform.position = new Vector3(i % 2 == 0 ? -8.4f : 8.4f, 3.1f, z);
            pole.transform.localScale = new Vector3(.12f,3.1f,.12f);
            pole.GetComponent<Renderer>().sharedMaterial = rustMat;
            var lamp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            lamp.name = "Streetlight housing";
            lamp.transform.position = pole.transform.position + new Vector3(.5f,2.9f,0);
            lamp.transform.localScale = Vector3.one * .35f;
            lamp.GetComponent<Renderer>().sharedMaterial = glassMat;
        }
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(.28f,.32f,.34f);
        RenderSettings.ambientEquatorColor = new Color(.19f,.2f,.18f);
        RenderSettings.ambientGroundColor = new Color(.08f,.075f,.065f);
    }

    void BuildWreck(Vector3 p, float yaw)
    {
        var root = new GameObject("Abandoned vehicle");
        root.transform.position = p + Vector3.up * .65f;
        root.transform.rotation = Quaternion.Euler(Random.Range(-4,4), yaw, Random.Range(-7,7));
        Part(root.transform, PrimitiveType.Cube, new Vector3(0,0,0), new Vector3(2.2f,.72f,4.1f), rustMat);
        Part(root.transform, PrimitiveType.Cube, new Vector3(0,.63f,-.25f), new Vector3(1.75f,.72f,1.85f), concreteMat);
        for (int x=-1; x<=1; x+=2)
        for (int z=-1; z<=1; z+=2)
        {
            var wheel = Part(root.transform, PrimitiveType.Cylinder, new Vector3(x*1.08f,-.28f,z*1.3f), new Vector3(.72f,.28f,.72f), roadMat);
            wheel.transform.localRotation = Quaternion.Euler(0,0,90);
        }
    }

    void BuildTree(Vector3 p, float scale)
    {
        var root = new GameObject("Dead wasteland tree");
        root.transform.position = p;
        var trunk = Part(root.transform, PrimitiveType.Cylinder, Vector3.up*1.25f*scale, new Vector3(.24f,1.35f,.24f)*scale, rustMat);
        trunk.transform.rotation = Quaternion.Euler(Random.Range(-9,9),0,Random.Range(-13,13));
        for (int b=0;b<4;b++)
        {
            var branch = Part(root.transform, PrimitiveType.Cylinder, Vector3.up*(2.1f+b*.18f)*scale + new Vector3((b%2==0?1:-1)*.48f,0,0)*scale,
                new Vector3(.11f,.82f,.11f)*scale, rustMat);
            branch.transform.rotation = Quaternion.Euler(0,0,(b%2==0?-1:1)*48);
        }
        for (int k=0;k<3;k++)
        {
            var canopy = Part(root.transform, PrimitiveType.Sphere, new Vector3(Random.Range(-.8f,.8f),2.8f+Random.Range(-.25f,.5f),Random.Range(-.7f,.7f))*scale,
                Vector3.one*Random.Range(.55f,1.05f)*scale, leafMat);
        }
    }

    void BuildSurvivorVisual(GameObject player)
    {
        if(player.transform.Find("Survivor Visual")!=null) return;
        var baseRenderer=player.GetComponent<Renderer>();
        if(baseRenderer!=null) baseRenderer.enabled=false;
        var root=new GameObject("Survivor Visual");
        root.transform.SetParent(player.transform,false);
        Part(root.transform,PrimitiveType.Capsule,new Vector3(0,.98f,0),new Vector3(.68f,.78f,.42f),survivorCloth);
        Part(root.transform,PrimitiveType.Sphere,new Vector3(0,1.82f,0),new Vector3(.43f,.48f,.43f),survivorSkin);
        Part(root.transform,PrimitiveType.Cube,new Vector3(0,1.28f,-.3f),new Vector3(.52f,.65f,.22f),survivorGear);
        for(int side=-1;side<=1;side+=2)
        {
            var arm=Part(root.transform,PrimitiveType.Capsule,new Vector3(side*.48f,1.02f,0),new Vector3(.22f,.58f,.22f),survivorCloth);
            arm.transform.localRotation=Quaternion.Euler(0,0,side*-9);
            var leg=Part(root.transform,PrimitiveType.Capsule,new Vector3(side*.19f,.28f,0),new Vector3(.25f,.56f,.25f),survivorGear);
            Part(root.transform,PrimitiveType.Cube,new Vector3(side*.19f,.07f,.08f),new Vector3(.28f,.14f,.42f),roadMat);
        }
        Part(root.transform,PrimitiveType.Cube,new Vector3(0,1.28f,-.48f),new Vector3(.52f,.56f,.2f),rustMat);
        Part(root.transform,PrimitiveType.Cube,new Vector3(0,1.9f,.01f),new Vector3(.48f,.13f,.5f),survivorGear);
        foreach (var collider in root.GetComponentsInChildren<Collider>())
            Destroy(collider);
    }

    GameObject Part(Transform parent, PrimitiveType type, Vector3 pos, Vector3 scale, Material mat)
    {
        var o = GameObject.CreatePrimitive(type);
        o.transform.SetParent(parent, false);
        o.transform.localPosition = pos;
        o.transform.localScale = scale;
        o.GetComponent<Renderer>().sharedMaterial = mat;
        return o;
    }

    void AttachPlayerSystems()
    {
        var players = FindObjectsOfType<NetworkPlayer>();
        foreach (var p in players)
        {
            BuildSurvivorVisual(p.gameObject);
            if (p.IsOwner && p.GetComponent<WastelandSurvivorRuntime>() == null)
                p.gameObject.AddComponent<WastelandSurvivorRuntime>().Configure(this, true);
        }
        // Solo mode player is not a NetworkPlayer.
        var solo = GameObject.Find("Solo Survivor");
        if (solo != null)
        {
            BuildSurvivorVisual(solo);
            if (solo.GetComponent<WastelandSurvivorRuntime>() == null)
                solo.AddComponent<WastelandSurvivorRuntime>().Configure(this, false);
            if (!soloContentSpawned) { soloContentSpawned = true; SpawnSoloContent(solo.transform); }
        }
    }

    void SpawnSoloContent(Transform player)
    {
        var enemyMat = MakeMaterial(new Color(.29f,.22f,.18f), .02f, .12f, 3);
        var supplyMat = MakeMaterial(new Color(.52f,.34f,.12f), .28f, .3f, 4);
        for (int i=0;i<7;i++)
        {
            Vector2 ring = Random.insideUnitCircle.normalized * Random.Range(18f,42f);
            var enemy = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            enemy.name = "Wanderer";
            enemy.transform.position = player.position + new Vector3(ring.x,1,ring.y);
            enemy.transform.localScale = new Vector3(.9f,1.05f,.9f);
            enemy.GetComponent<Renderer>().sharedMaterial = enemyMat;
            Destroy(enemy.GetComponent<CapsuleCollider>());
            enemy.AddComponent<CharacterController>();
            enemy.AddComponent<WastelandOfflineEnemy>();
        }
        for (int i=0;i<12;i++)
        {
            Vector2 ring = Random.insideUnitCircle * 55f;
            var pickup = GameObject.CreatePrimitive(PrimitiveType.Cube);
            pickup.name = i%3==0 ? "Ration Pack" : "Salvage";
            pickup.transform.position = new Vector3(ring.x,.55f,ring.y);
            pickup.transform.localScale = new Vector3(.7f,.55f,.7f);
            pickup.GetComponent<Renderer>().sharedMaterial = supplyMat;
            var box = pickup.GetComponent<BoxCollider>();
            box.isTrigger = true;
            var body = pickup.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
            pickup.AddComponent<WastelandSupplyPickup>().food = i%3==0;
        }
        Notify("Scavenge supplies. Avoid the wanderers.");
    }

    public void Notify(string message)
    {
        notice = message;
        noticeUntil = Time.time + 3.5f;
    }

    public int ScrapCount => localScrap;
    public int FoodCount => localFood;

    public void AddLoot(bool food)
    {
        if (food) { localFood++; Notify("Food collected  •  " + localFood); }
        else { localScrap++; Notify("Scrap collected  •  " + localScrap); }
    }

    void OnGUI()
    {
        if (Time.time < noticeUntil)
        {
            GUI.color = new Color(1,.82f,.58f,1);
            GUI.Box(new Rect(Screen.width*.25f, 18, Screen.width*.5f, 42), notice);
            GUI.color = Color.white;
        }
    }
}

public sealed class WastelandSurvivorRuntime : MonoBehaviour
{
    WastelandRuntimeSystems systems;
    bool networked;
    float health = 100, hunger = 100, thirst = 100;
    float attackCooldown;
    int ammo = 24;
    int scrap;
    string message = "";
    float messageUntil;
    int lookFinger = -1;
    Vector2 lastLook;
    float yaw, pitch = 12;

    public void Configure(WastelandRuntimeSystems owner, bool isNetworked)
    {
        systems = owner;
        networked = isNetworked;
        yaw = transform.eulerAngles.y;
    }

    void Update()
    {
        if (systems == null) return;
        if (networked)
        {
            var net = GetComponent<NetworkPlayer>();
            if (net != null)
            {
                health = net.Health.Value;
                hunger = net.Hunger.Value;
                thirst = net.Thirst.Value;
                scrap = net.Scrap.Value;
            }
        }
        else
        {
            scrap = systems.ScrapCount;
            hunger = Mathf.Max(0, hunger - Time.deltaTime * .055f);
            thirst = Mathf.Max(0, thirst - Time.deltaTime * .085f);
            if (hunger <= 0 || thirst <= 0) health = Mathf.Max(0, health - Time.deltaTime * 1.1f);
        }
        attackCooldown -= Time.deltaTime;

        // Right-half drag rotates the local view; left-half drag provides a virtual stick.
        Vector2 move = Vector2.zero;
        for (int i=0;i<Input.touchCount;i++)
        {
            Touch t = Input.GetTouch(i);
            if (t.position.x < Screen.width*.48f)
            {
                if (t.phase == TouchPhase.Began) { moveFinger = t.fingerId; moveOrigin = t.position; }
                if (t.fingerId == moveFinger) move = Vector2.ClampMagnitude((t.position-moveOrigin)/85f,1);
                if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled) moveFinger = -1;
            }
            else
            {
                bool onRightHud = t.position.x > Screen.width - 150f &&
                    (t.position.y < 340f || t.position.y > Screen.height - 65f);
                if (onRightHud) continue;
                if (t.phase == TouchPhase.Began) { lookFinger=t.fingerId; lastLook=t.position; }
                if (t.fingerId == lookFinger && t.phase == TouchPhase.Moved)
                {
                    Vector2 delta=t.position-lastLook; lastLook=t.position;
                    WastelandBootstrap.LookInput += new Vector2(delta.x,delta.y)*.035f;
                }
                if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled) lookFinger=-1;
            }
        }
        if (moveFinger >= 0) WastelandBootstrap.MoveInput = move;
    }
    int moveFinger = -1;
    Vector2 moveOrigin;

    public void Attack()
    {
        if (attackCooldown > 0 || ammo <= 0) return;
        attackCooldown = .34f; ammo--;
        if (networked)
        {
            WastelandBootstrap.AttackPressed = true;
            Show("Shot fired");
            return;
        }
        Camera cam = Camera.main;
        if (cam == null) return;
        RaycastHit hit;
        if (Physics.Raycast(cam.transform.position, cam.transform.forward, out hit, 32f))
        {
            var enemy = hit.collider.GetComponentInParent<WastelandEnemy>();
            if (enemy != null) { enemy.SendMessage("Damage", 35, SendMessageOptions.DontRequireReceiver); Show("Hit confirmed"); }
            var offlineEnemy = hit.collider.GetComponentInParent<WastelandOfflineEnemy>();
            if (offlineEnemy != null) { offlineEnemy.Damage(35); Show("Hit confirmed"); }
        }
    }

    public void CollectScrap() { systems.AddLoot(false); Show("Scrap collected"); }

    public void CollectFood()
    {
        hunger = Mathf.Min(100,hunger+22);
        thirst = Mathf.Min(100,thirst+18);
        systems.AddLoot(true);
        Show("Rations collected");
    }

    public void TakeLocalDamage(float amount)
    {
        if (!networked) health = Mathf.Max(0, health-amount);
    }

    public void UseFood()
    {
        if (systems == null) return;
        if (networked)
        {
            var net = GetComponent<NetworkPlayer>();
            if (net != null) net.ConsumeFoodServerRpc();
        }
        else { hunger = Mathf.Min(100,hunger+32); thirst = Mathf.Min(100,thirst+8); }
        Show("Rations used");
    }
    void Show(string s) { message=s; messageUntil=Time.time+1.5f; }

    void OnGUI()
    {
        if (systems == null) return;
        GUI.skin.label.fontSize = Mathf.Clamp(Screen.width/42, 14, 22);
        GUI.skin.button.fontSize = Mathf.Clamp(Screen.width/48, 13, 20);
        GUI.color = new Color(.06f,.07f,.065f,.82f);
        GUI.Box(new Rect(12,70,190,132),"");
        GUI.color = Color.white;
        GUI.Label(new Rect(22,76,180,25),"HEALTH  "+Mathf.CeilToInt(health));
        GUI.Label(new Rect(22,101,180,25),"FOOD      "+Mathf.CeilToInt(hunger));
        GUI.Label(new Rect(22,126,180,25),"WATER   "+Mathf.CeilToInt(thirst));
        GUI.Label(new Rect(22,151,180,25),"AMMO     "+ammo);
        GUI.Label(new Rect(22,176,180,25),"SCRAP   "+scrap);
        float x=Screen.width-126, y=Screen.height-250;
        if (GUI.Button(new Rect(x,y,112,52),"FIRE")) Attack();
        if (GUI.Button(new Rect(x,y+58,112,46),"EAT")) UseFood();
        if (Time.time<messageUntil) GUI.Label(new Rect(Screen.width*.38f,Screen.height-90,240,35),message);
    }
}

public sealed class WastelandOfflineEnemy : MonoBehaviour
{
    Transform target;
    CharacterController controller;
    float hp=80, attackClock;
    void Start() { controller=GetComponent<CharacterController>(); var p=GameObject.Find("Solo Survivor"); if(p!=null) target=p.transform; }
    void Update()
    {
        if(target==null) { var p=GameObject.Find("Solo Survivor"); if(p!=null) target=p.transform; else return; }
        Vector3 delta=target.position-transform.position; delta.y=0;
        float distance=delta.magnitude;
        if(distance>1.8f)
        {
            Vector3 dir=delta.normalized;
            controller.Move((dir*2.25f+Vector3.down*2f)*Time.deltaTime);
            if(dir.sqrMagnitude>.01f) transform.rotation=Quaternion.Slerp(transform.rotation,Quaternion.LookRotation(dir),7f*Time.deltaTime);
        }
        else
        {
            attackClock-=Time.deltaTime;
            if(attackClock<=0) { attackClock=1.25f; var player=target.GetComponent<WastelandSurvivorRuntime>(); if(player!=null) player.TakeLocalDamage(7); }
        }
    }
    public void Damage(int amount)
    {
        hp-=amount;
        if(hp<=0) { Destroy(gameObject); }
    }
}

public sealed class WastelandSupplyPickup : MonoBehaviour
{
    public bool food;
    void OnTriggerEnter(Collider other)
    {
        var player=other.GetComponent<WastelandSurvivorRuntime>();
        if(player==null) player=other.GetComponentInParent<WastelandSurvivorRuntime>();
        if(player==null) return;
        if(food) player.CollectFood();
        else player.SendMessage("CollectScrap",SendMessageOptions.DontRequireReceiver);
        Destroy(gameObject);
    }
}
