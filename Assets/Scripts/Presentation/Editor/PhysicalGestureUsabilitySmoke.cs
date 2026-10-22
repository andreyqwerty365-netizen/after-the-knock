#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
namespace AfterTheKnock
{
    public static class PhysicalGestureUsabilitySmoke
    {
        static void Need(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        public static void Run()
        {
            GameObject root=null;
            try
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);root=new GameObject("Stable pointer gesture regression");var events=root.AddComponent<EventSystem>();var eye=new GameObject("Gesture camera").AddComponent<Camera>();eye.transform.SetParent(root.transform);eye.transform.position=new Vector3(0,0,-3);var part=GameObject.CreatePrimitive(PrimitiveType.Cube);part.transform.SetParent(root.transform);part.transform.localScale=Vector3.one*.6f;Physics.SyncTransforms();
                var ui=new GameObject("Physical gesture",typeof(RectTransform));ui.transform.SetParent(root.transform);var equipment=ui.AddComponent<PhysicalEquipmentInput>();equipment.Target=part.transform;equipment.Eye=eye;equipment.HitShape=part.GetComponent<Collider>();equipment.Mode="rotate";float turned=0;equipment.Turn=value=>turned+=value;
                var point=(Vector2)eye.WorldToScreenPoint(part.transform.position);var data=new PointerEventData(events){position=point,button=PointerEventData.InputButton.Left};equipment.OnPointerDown(data);Need(equipment.PointerActivated,"Actual model center grabs");equipment.OnBeginDrag(data);data.position+=Vector2.right*30;equipment.OnDrag(data);Need(turned>1,"Dragging RIGHT from the model center turns the part without an angular dead spot");float first=turned;data.position+=Vector2.up*40;equipment.OnDrag(data);Need(Mathf.Abs(turned-first)<.001f,"Dragging UP cannot turn part in either horizontal direction");data.position+=Vector2.right*30;equipment.OnDrag(data);Need(turned>first,"Dragging RIGHT remains RIGHT above the center");equipment.OnEndDrag(data);equipment.OnPointerUp(data);
                var dial=ui.AddComponent<ItemRotationInput>();dial.Pivot=part.transform;dial.ViewCamera=eye;float tuned=0;dial.Turn=value=>tuned+=value;data.position=point;dial.OnBeginDrag(data);data.position+=Vector2.right*35;dial.OnDrag(data);Need(tuned>1,"Radio tuning works by horizontal drag from dial center");first=tuned;data.position+=Vector2.up*40;dial.OnDrag(data);Need(Mathf.Abs(tuned-first)<.001f,"Vertical pointer movement does not invert radio tuning");dial.OnEndDrag(data);
                var fuel=ui.AddComponent<FuelPartInput>();fuel.Target=part.transform;fuel.Eye=eye;fuel.HitShape=equipment.HitShape;fuel.Mechanism=root.AddComponent<FuelInspectionMechanism>();fuel.Part="cap";fuel.Read=()=>.3f;float cap=.3f;fuel.Preview=value=>cap=value;fuel.Commit=value=>cap=value;
                data.position=point;fuel.OnPointerDown(data);Need(fuel.PointerActivated,"Fuel cap accepts actual centre press");fuel.OnPointerUp(data);Need(Mathf.Abs(cap-.3f)<.0001f,"A cap tap cannot replace circular unscrewing");
                data.position=point;fuel.OnPointerDown(data);data.position=point+Vector2.right*35;fuel.OnDrag(data);Need(Mathf.Abs(cap-.3f)<.0001f,"Radial drag from cap centre establishes angle without turning");
                for(int i=1;i<=18;i++){float angle=i*5*Mathf.Deg2Rad;data.position=point+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*35;fuel.OnDrag(data);}
                Need(Mathf.Abs(cap-.55f)<.001f,"Counter-clockwise quarter-circle unscrews cap by a quarter turn");
                for(int i=17;i>=0;i--){float angle=i*5*Mathf.Deg2Rad;data.position=point+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*35;fuel.OnDrag(data);}
                Need(Mathf.Abs(cap-.3f)<.001f,"Clockwise return tightens the cap by the same angle");
                data.position=point;fuel.OnDrag(data);data.position=point-Vector2.right*35;fuel.OnDrag(data);Need(Mathf.Abs(cap-.3f)<.001f,"Crossing cap hub does not invent a half-turn");fuel.OnPointerUp(data);
                Debug.Log("PHYSICAL_GESTURE_USABILITY_OK: equipment/radio horizontal controls retained; cap requires a circular orbit, supports both directions and ignores hub/radial strokes and taps");UnityEngine.Object.DestroyImmediate(root);root=null;EditorApplication.Exit(0);
            }
            catch(Exception error){Debug.LogException(error);EditorApplication.Exit(1);}
            finally{if(root!=null)UnityEngine.Object.DestroyImmediate(root);}
        }
    }
}
#endif
