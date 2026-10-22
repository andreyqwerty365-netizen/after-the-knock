using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
namespace AfterTheKnock
{
    public sealed class ObjectContour : MonoBehaviour
    {
        Material material;float width=.017f;bool hovered;
        readonly HashSet<object> guidance=new HashSet<object>();
        readonly List<MeshRenderer> outlines=new List<MeshRenderer>();
        public static ObjectContour Install(Transform root,float width=.017f)
        {
            var old=root.GetComponent<ObjectContour>();if(old!=null)return old;
            var outline=root.gameObject.AddComponent<ObjectContour>();outline.width=width;outline.material=new Material(Resources.Load<Shader>("Shaders/InteractableOutline"));
            foreach(var source in root.GetComponentsInChildren<MeshRenderer>())
            {
                var mesh=source.GetComponent<MeshFilter>();if(!source.enabled||mesh==null||mesh.sharedMesh==null||source.name.StartsWith("Object contour"))continue;
                var o=new GameObject("Object contour: "+source.name);o.transform.SetParent(source.transform,false);o.layer=source.gameObject.layer;o.AddComponent<MeshFilter>().sharedMesh=mesh.sharedMesh;
                var r=o.AddComponent<MeshRenderer>();r.sharedMaterial=outline.material;r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;r.receiveShadows=false;
                outline.outlines.Add(r);
            }
            outline.SetHover(false);return outline;
        }
        public void SetHover(bool value){hovered=value;Apply();}
        public void SetGuidance(object owner,bool value){if(value)guidance.Add(owner);else guidance.Remove(owner);Apply();}
        void Apply(){foreach(var renderer in outlines)if(renderer!=null)renderer.enabled=hovered||guidance.Count>0;if(material!=null){material.SetColor("_Color",new Color(1,.79f,.42f,.85f));material.SetFloat("_Width",width);}}
        void OnDestroy(){if(material!=null)RoomStage.Dispose(material);}
    }
    public sealed class RoomObjectTarget : MonoBehaviour
    {
        public string Label;public Bounds Bounds;public Action Activate;public Action Hovered;public ObjectContour Contour;public bool HoverEnabled=true;
        public readonly List<ObjectContour> Parts=new List<ObjectContour>();
        public void SetHover(bool value){bool visible=value&&HoverEnabled;Contour?.SetHover(visible);foreach(var part in Parts)part?.SetHover(visible);if(value)Hovered?.Invoke();}
        public void Click(){Activate?.Invoke();}
    }
    public sealed class RoomObjectPart : MonoBehaviour {public RoomObjectTarget Target;}
    public sealed class RoomObjectInput : MonoBehaviour,IPointerClickHandler,IPointerMoveHandler,IPointerExitHandler
    {
        public RoomStage Stage;public Func<bool> Allowed;RoomObjectTarget hovered;
        public RoomObjectTarget Pick(Vector2 screenPoint,Camera eventCamera=null)
        {
            if(Stage==null||(Allowed!=null&&!Allowed()))return null;
            if(!Stage.PointerRay(screenPoint,eventCamera,out var ray)||!Stage.RaycastVisible(ray,out var hit))return null;
            var part=hit.collider.GetComponentInParent<RoomObjectPart>();var target=part!=null?part.Target:hit.collider.GetComponentInParent<RoomObjectTarget>();return target!=null&&target.Activate!=null?target:null;
        }
        public void OnPointerClick(PointerEventData data){if(data.button==PointerEventData.InputButton.Left){var target=Pick(data.position,data.pressEventCamera);ClearHover();target?.Click();}}
        public void OnPointerMove(PointerEventData data){var target=Pick(data.position,data.enterEventCamera);if(target==hovered)return;ClearHover();hovered=target;hovered?.SetHover(true);}
        public void OnPointerExit(PointerEventData data){ClearHover();}
        void ClearHover(){hovered?.SetHover(false);hovered=null;}
        void Update(){if(hovered!=null&&Allowed!=null&&!Allowed())ClearHover();}
        void OnDisable(){if(TesterPresentationPause.IsPaused(this))return;ClearHover();}
    }
}
