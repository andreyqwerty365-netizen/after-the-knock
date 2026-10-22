using UnityEngine;

namespace AfterTheKnock
{
    public sealed class ShelterPoint : MonoBehaviour
    {
        public string Id;
        public Transform VisualRoot;
        public void AttachVisual(Transform visual)
        {
            VisualRoot=visual;
            var owner=visual.GetComponent<ShelterPoint>();if(owner==null)owner=visual.gameObject.AddComponent<ShelterPoint>();owner.Id=Id;
            foreach(var mesh in visual.GetComponentsInChildren<MeshFilter>())
            {
                var renderer=mesh.GetComponent<Renderer>();
                if(renderer==null||!renderer.enabled||mesh.sharedMesh==null)continue;
                var shape=mesh.GetComponent<MeshCollider>();if(shape==null)shape=mesh.gameObject.AddComponent<MeshCollider>();
                shape.sharedMesh=mesh.sharedMesh;shape.enabled=true;shape.isTrigger=false;
            }
            if(visual!=transform)foreach(var shape in GetComponents<Collider>())shape.enabled=false;
        }
    }
}
