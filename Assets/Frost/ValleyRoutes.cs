using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// Static valley geometry is collected once, after all scene colliders are loaded.
public sealed class ValleyRoutes : System.IDisposable
{
    readonly NavMeshData data;
    NavMeshDataInstance instance;
    readonly NavMeshPath path = new NavMeshPath();
    readonly List<(MeshCollider collider, int first, int end)> water = new();

    // Keep the collider for picking, but omit the entire river, including ice, from navigation.
    Mesh WalkableSurface(MeshCollider terrain)
    {
        var source=terrain.sharedMesh;
        if(!source || !terrain.TryGetComponent<MeshRenderer>(out var renderer)) return source;
        var materials=renderer.sharedMaterials;
        Mesh dry=null;
        for(int i=0;i<source.subMeshCount && i<materials.Length;i++)
        {
            if(!materials[i]) continue;
            string name=materials[i].name;
            if(name is not ("Stream" or "Foam" or "Ford" or "River" or "Floe" or "Shallows" or "Ice")) continue;
            int first=(int)source.GetIndexStart(i)/3;
            water.Add((terrain,first,first+(int)source.GetIndexCount(i)/3));
            if(!dry) dry=Object.Instantiate(source);
            dry.SetTriangles(System.Array.Empty<int>(),i,false);
        }
        return dry ? dry : source;
    }

    public bool IsWater(RaycastHit hit)
    {
        foreach(var part in water)
            if(hit.collider==part.collider && hit.triangleIndex>=part.first && hit.triangleIndex<part.end)
                return true;
        return false;
    }

    public ValleyRoutes(CharacterController player)
    {
        var bounds = new Bounds(Vector3.zero,new Vector3(121,30,121));
        var sources = new List<NavMeshBuildSource>();
        var temporary = new List<Mesh>();
        NavMeshBuilder.CollectSources(bounds,Physics.DefaultRaycastLayers,
            NavMeshCollectGeometry.PhysicsColliders,0,new List<NavMeshBuildMarkup>(),sources);
        for (int i=sources.Count-1;i>=0;i--)
        {
            var s=sources[i];
            var c=s.component as Collider;
            if(!c || c.isTrigger || c.transform.IsChildOf(player.transform))
            {
                sources.RemoveAt(i);
                continue;
            }
            if(c is MeshCollider mesh && !mesh.convex)
            {
                var surface=WalkableSurface(mesh);
                if(surface!=mesh.sharedMesh)
                {
                    temporary.Add(surface);
                    s.sourceObject=surface;
                    sources[i]=s;
                }
            }
            else if(c.name!="Deck")
            {
                s.area=1;
                sources[i]=s;
            }
        }
        var settings=NavMesh.GetSettingsByID(0);
        settings.agentRadius=player.radius+.10f;
        settings.agentHeight=player.height;
        settings.agentClimb=player.stepOffset;
        settings.agentSlope=player.slopeLimit;
        settings.overrideVoxelSize=true;
        settings.voxelSize=.11f;
        try
        {
            data=NavMeshBuilder.BuildNavMeshData(settings,sources,bounds,Vector3.zero,Quaternion.identity);
        }
        finally
        {
            foreach(var mesh in temporary) Object.Destroy(mesh);
        }
        if(data) instance=NavMesh.AddNavMeshData(data);
    }

    public Vector3[] Route(Vector3 start,Vector3 end)
    {
        if(!instance.valid || Mathf.Abs(end.x)>60 || Mathf.Abs(end.z)>60) return null;
        if(!NavMesh.SamplePosition(start,out var from,1,1) ||
           !NavMesh.SamplePosition(end,out var to,1.3f,1)) return null;
        if(!NavMesh.CalculatePath(from.position,to.position,1,path) ||
           path.status!=NavMeshPathStatus.PathComplete) return null;
        return path.corners;
    }

    public void Dispose()
    {
        if(instance.valid) instance.Remove();
        if(data) Object.Destroy(data);
    }
}
