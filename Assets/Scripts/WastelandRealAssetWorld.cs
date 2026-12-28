using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using GLTFast;
using UnityEngine;
using UnityEngine.Networking;

// Loads locally bundled CC0 GLB assets. No runtime internet connection is required.
public sealed class WastelandRealAssetWorld : MonoBehaviour
{
    sealed class Placement
    {
        public Vector3 position;
        public float yaw;
        public float scale;
        public Placement(Vector3 p, float y, float s) { position=p; yaw=y; scale=s; }
    }

    static WastelandRealAssetWorld instance;
    readonly List<GltfImport> loadedModels = new List<GltfImport>();
    bool built;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Install()
    {
        if (instance != null) return;
        var go = new GameObject("Wasteland Real 3D Asset World");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<WastelandRealAssetWorld>();
    }

    IEnumerator Start()
    {
        // Let the bootstrap create its base terrain and lighting first.
        yield return new WaitForSeconds(2.2f);
        if (!built) yield return StartCoroutine(BuildWorld());
    }

    IEnumerator BuildWorld()
    {
        built = true;
        var rng = new System.Random(71429);

        // Landmark buildings and shelter spaces.
        yield return StartCoroutine(LoadModel("building-sample-house-a.glb", new List<Placement> {
            new Placement(new Vector3(-34,0,25), 22, 3.1f),
            new Placement(new Vector3(39,0,-27), 198, 2.7f)
        }));
        yield return StartCoroutine(LoadModel("building-sample-tower-a.glb", new List<Placement> {
            new Placement(new Vector3(-48,0,-31), 12, 3.2f),
            new Placement(new Vector3(48,0,34), 188, 2.8f)
        }));

        // Abandoned civilian vehicles provide recognizable street-scale landmarks.
        yield return StartCoroutine(LoadModel("van.glb", new List<Placement> {
            new Placement(new Vector3(-16,0,-22), 78, 1.65f),
            new Placement(new Vector3(29,0,18), 252, 1.55f)
        }));
        yield return StartCoroutine(LoadModel("sedan.glb", new List<Placement> {
            new Placement(new Vector3(13,0,-34), 165, 1.55f),
            new Placement(new Vector3(-42,0,4), 345, 1.45f)
        }));
        yield return StartCoroutine(LoadModel("garbage-truck.glb", new List<Placement> {
            new Placement(new Vector3(42,0,52), 205, 1.5f)
        }));

        // Mixed tree lines around the playable streets, leaving the central road open.
        var oaks = new List<Placement>();
        var pines = new List<Placement>();
        for (int i=0;i<30;i++)
        {
            float x=(float)(rng.NextDouble()*142.0-71.0);
            float z=(float)(rng.NextDouble()*142.0-71.0);
            if (Mathf.Abs(x)<13f || Mathf.Abs(z)<8f) continue;
            var p=new Placement(new Vector3(x,0,z),(float)rng.NextDouble()*360f,3.0f+(float)rng.NextDouble()*1.1f);
            if (i%3==0) pines.Add(p); else oaks.Add(p);
        }
        yield return StartCoroutine(LoadModel("tree-oak.glb", oaks));
        yield return StartCoroutine(LoadModel("tree-pinedefaulta.glb", pines));

        // Natural rock clusters and broken boundary walls.
        var rocksA=new List<Placement>(); var rocksB=new List<Placement>();
        for(int i=0;i<24;i++)
        {
            float x=(float)(rng.NextDouble()*150.0-75.0);
            float z=(float)(rng.NextDouble()*150.0-75.0);
            if(Mathf.Abs(x)<11f && Mathf.Abs(z)<18f) continue;
            var p=new Placement(new Vector3(x,0,z),(float)rng.NextDouble()*360f,.7f+(float)rng.NextDouble()*1.1f);
            if(i%2==0) rocksA.Add(p); else rocksB.Add(p);
        }
        yield return StartCoroutine(LoadModel("rock-largea.glb", rocksA));
        yield return StartCoroutine(LoadModel("rock-largec.glb", rocksB));

        yield return StartCoroutine(LoadModel("tent-detailedclosed.glb", new List<Placement> {
            new Placement(new Vector3(-19,0,39), 42, 2.8f),
            new Placement(new Vector3(24,0,-43), 218, 2.6f),
            new Placement(new Vector3(55,0,7), 95, 2.5f)
        }));
        yield return StartCoroutine(LoadModel("fence-simple.glb", MakeFenceLine(new Vector3(-25,0,33), 8, 0f)));
        yield return StartCoroutine(LoadModel("barrel.glb", new List<Placement> {
            new Placement(new Vector3(-30,0,20), 0, 1), new Placement(new Vector3(-29,0,20.8f), 24, 1),
            new Placement(new Vector3(18,0,44), 70, 1), new Placement(new Vector3(19,0,44), 12, 1),
            new Placement(new Vector3(41,0,-20), 155, 1), new Placement(new Vector3(-43,0,-36), 260, 1)
        }));
        yield return StartCoroutine(LoadModel("chest.glb", new List<Placement> {
            new Placement(new Vector3(-31,0,23), 15, 1.05f), new Placement(new Vector3(22,0,42), 190, 1),
            new Placement(new Vector3(43,0,-23), 80, 1)
        }));
        yield return StartCoroutine(LoadModel("workbench.glb", new List<Placement> {
            new Placement(new Vector3(-27,0,22), 90, 1.1f), new Placement(new Vector3(20,0,40), 270, 1)
        }));

        Debug.Log("WASTELAND: real CC0 environment models loaded. Imported model assets: " + loadedModels.Count);
    }

    List<Placement> MakeFenceLine(Vector3 start, int count, float yaw)
    {
        var result=new List<Placement>();
        for(int i=0;i<count;i++) result.Add(new Placement(start+Quaternion.Euler(0,yaw,0)*new Vector3(i*1.05f,0,0),yaw,1));
        return result;
    }

    void AddStaticMeshColliders(GameObject root)
    {
        // GLB imports are visual by default. Add one non-convex collider per static mesh
        // so buildings, rocks, trees and vehicles have real world collision.
        var filters=root.GetComponentsInChildren<MeshFilter>();
        foreach(var filter in filters)
        {
            if(filter.sharedMesh==null) continue;
            var collider=filter.GetComponent<MeshCollider>();
            if(collider==null) collider=filter.gameObject.AddComponent<MeshCollider>();
            collider.sharedMesh=filter.sharedMesh;
        }
    }

    IEnumerator LoadModel(string fileName, List<Placement> placements)
    {
        if (placements == null || placements.Count == 0) yield break;
        string path=System.IO.Path.Combine(Application.streamingAssetsPath,"WastelandModels/"+fileName);
        using (var request=UnityWebRequest.Get(path))
        {
            yield return request.SendWebRequest();
            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError("WASTELAND asset load failed: "+fileName+" | "+request.error);
                yield break;
            }
            var gltf=new GltfImport();
            Task<bool> loadTask=gltf.Load(request.downloadHandler.data,new Uri(path));
            while(!loadTask.IsCompleted) yield return null;
            if(loadTask.IsFaulted || !loadTask.Result)
            {
                Debug.LogError("WASTELAND GLB import failed: "+fileName+(loadTask.Exception!=null?" | "+loadTask.Exception.Message:""));
                gltf.Dispose();
                yield break;
            }
            loadedModels.Add(gltf);
            foreach(var placement in placements)
            {
                var root=new GameObject("Real Asset - "+System.IO.Path.GetFileNameWithoutExtension(fileName));
                root.transform.SetPositionAndRotation(placement.position,Quaternion.Euler(0,placement.yaw,0));
                root.transform.localScale=Vector3.one*placement.scale;
                Task<bool> instanceTask=gltf.InstantiateMainSceneAsync(root.transform);
                while(!instanceTask.IsCompleted) yield return null;
                if(instanceTask.IsFaulted || !instanceTask.Result)
                {
                    Debug.LogWarning("WASTELAND model instance incomplete: "+fileName);
                    Destroy(root);
                }
                else
                {
                    AddStaticMeshColliders(root);
                }
            }
        }
    }
}
