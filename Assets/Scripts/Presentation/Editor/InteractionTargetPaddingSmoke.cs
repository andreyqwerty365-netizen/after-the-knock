#if UNITY_EDITOR
using System;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace AfterTheKnock
{
    public static class InteractionTargetPaddingSmoke
    {
        static void Need(bool value,string message){if(!value)throw new InvalidOperationException(message);}
        static Vector2 Nearby(Camera eye,Transform target,Collider shape,Collider[] own,Collider[] surfaces)
        {
            var bounds=PhysicalPointerHit.ScreenBounds(eye,target,shape,own);
            foreach(var point in new[]{new Vector2(bounds.xMax+8,bounds.center.y),new Vector2(bounds.xMin-8,bounds.center.y),new Vector2(bounds.center.x,bounds.yMax+8),new Vector2(bounds.center.x,bounds.yMin-8)})
                if(PhysicalPointerHit.Accept(eye,target,shape,surfaces,point,44,own))return point;
            throw new InvalidOperationException("Fixture must expose a visible control with eight pixels of reachable padding: "+target.name);
        }
        static void Block(Component mechanism,Camera eye,Transform target,GameObject root)
        {
            var block=GameObject.CreatePrimitive(PrimitiveType.Cube);block.name="Opaque foreground padding blocker";block.transform.SetParent(root.transform);
            block.transform.position=target.position-eye.transform.forward*.12f;block.transform.rotation=eye.transform.rotation;block.transform.localScale=new Vector3(.8f,.8f,.025f);
            var property=mechanism.GetType().GetProperty("Surfaces");var surfaces=(Collider[])property.GetValue(mechanism,null);
            property.GetSetMethod(true).Invoke(mechanism,new object[]{surfaces.Concat(new[]{block.GetComponent<Collider>()}).ToArray()});Physics.SyncTransforms();
        }
        static Vector2 StagePadding(Transform target,Func<Vector3,Vector2> screen)
        {
            var b=target.GetComponent<Collider>().bounds;Vector2 min=Vector2.one*float.MaxValue,max=Vector2.one*float.MinValue;
            for(int i=0;i<8;i++){var p=screen(b.center+Vector3.Scale(b.extents,new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1)));min=Vector2.Min(min,p);max=Vector2.Max(max,p);}
            return new Vector2(max.x+8,(min.y+max.y)*.5f);
        }
        static void StageBlock(Component stage,Camera eye,Transform target,GameObject root)
        {
            var block=GameObject.CreatePrimitive(PrimitiveType.Cube);block.transform.SetParent(root.transform);block.transform.position=target.position-eye.transform.forward*.08f;block.transform.rotation=eye.transform.rotation;block.transform.localScale=new Vector3(.8f,.8f,.02f);
            ((List<Collider>)stage.GetType().GetField("surfaces",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(stage)).Add(block.GetComponent<Collider>());Physics.SyncTransforms();
        }
        static void HatchDiagnostics(StoryHatchStage stage,RawImage picture,Vector2 point)
        {
            var eye=stage.Eye;var target=stage.Handle;var shape=target.GetComponent<Collider>();var surfaces=(List<Collider>)typeof(StoryHatchStage).GetField("surfaces",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(stage);
            var mapping=typeof(StoryHatchStage).GetMethod("MappedPoint",BindingFlags.Instance|BindingFlags.NonPublic);Func<Vector2,Vector2> map=p=>(Vector2)mapping.Invoke(stage,new object[]{p});
            Vector2 mapped=map(point);
            float sx=Vector2.Distance(mapped,map(point+Vector2.right)),sy=Vector2.Distance(mapped,map(point+Vector2.up));
            Debug.Log("HATCH_PADDING_DIAGNOSTIC: screen="+Screen.width+"x"+Screen.height+" rect="+picture.rectTransform.rect+" at="+point+" center="+stage.ScreenPoint("handle")+" centerHit="+stage.Hit("handle",stage.ScreenPoint("handle"))+" mapped="+mapped+" scale="+sx+","+sy+" bounds="+PhysicalPointerHit.ScreenBounds(eye,target,shape)+" shared="+PhysicalPointerHit.Accept(eye,target,shape,surfaces,mapped,44*Mathf.Min(sx,sy)));
            foreach(var sample in new[]{point,stage.ScreenPoint("handle"),point+Vector2.left*12,point+Vector2.left*20})
            {
                var ray=stage.PointerRay(sample);Debug.Log("HATCH_PADDING_RAY: at="+sample+" hits="+string.Join(" | ",surfaces.Where(c=>c!=null&&c.enabled).Select(c=>{return c.Raycast(ray,out var hit,5)?c.name+":"+hit.distance.ToString("0.0000"):"";}).Where(s=>s.Length>0).ToArray()));
            }
        }
        static void CheckStages(GameObject root,Transform canvas,EventSystem events)
        {
            foreach(float width in new[]{.56f,.40f})
            {
                var picture=new GameObject("Mapped stage",typeof(RectTransform),typeof(RawImage)).GetComponent<RawImage>();picture.transform.SetParent(canvas,false);picture.rectTransform.sizeDelta=new Vector2(Screen.width*width,Screen.height*.86f);Canvas.ForceUpdateCanvases();
                var pump=picture.gameObject.AddComponent<StoryPumpStage>();pump.Configure(picture,()=>new Dictionary<string,object>{{"lever",0d},{"valve",0d}});
                var point=StagePadding(pump.Lever,pump.ScreenPoint);var input=picture.gameObject.AddComponent<StoryPumpInput>();input.Stage=pump;input.Part="lever";
                input.OnPointerDown(new PointerEventData(events){position=point,button=PointerEventData.InputButton.Left});Need(input.PointerActivated,"Mapped pump FIRST press accepts eight screen pixels beside lever, width "+width);input.Finish();
                Need(!pump.Hit("valve",pump.ScreenPoint("lever")),"Pump padding cannot steal a direct neighbouring lever hit");StageBlock(pump,pump.Eye,pump.Lever,root);Need(!pump.Hit("lever",point),"Mapped pump padding respects opaque cover");UnityEngine.Object.DestroyImmediate(picture.gameObject);
                picture=new GameObject("Mapped hatch",typeof(RectTransform),typeof(RawImage)).GetComponent<RawImage>();picture.transform.SetParent(canvas,false);picture.rectTransform.sizeDelta=new Vector2(Screen.width*width,Screen.height*.86f);Canvas.ForceUpdateCanvases();
                var source=GameObject.CreatePrimitive(PrimitiveType.Cube);source.name="Sealed technical hatch";source.transform.SetParent(root.transform);source.transform.localScale=new Vector3(.8f,1.4f,.08f);
                var hatch=picture.gameObject.AddComponent<StoryHatchStage>();hatch.Configure(picture,source,()=>new Dictionary<string,object>{{"handle",0d}});point=StagePadding(hatch.Handle,hatch.ScreenPoint);
                var grip=picture.gameObject.AddComponent<StoryHatchInput>();grip.Stage=hatch;grip.Part="handle";grip.OnPointerDown(new PointerEventData(events){position=point,button=PointerEventData.InputButton.Left});if(!grip.PointerActivated)HatchDiagnostics(hatch,picture,point);Need(grip.PointerActivated,"Mapped hatch FIRST press accepts eight screen pixels beside handle, width "+width);grip.Finish();
                Need(!hatch.Hit("upper",hatch.ScreenPoint("handle")),"Hatch padding cannot steal a direct neighbouring handle hit");StageBlock(hatch,hatch.Eye,hatch.Handle,root);Need(!hatch.Hit("handle",point),"Mapped hatch padding respects opaque cover");UnityEngine.Object.DestroyImmediate(picture.gameObject);UnityEngine.Object.DestroyImmediate(source);
            }
        }
        public static void Run()
        {
            GameObject root=null;
            try
            {
                AudioListener.volume=0;AudioListener.pause=true;
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);root=new GameObject("Real mechanism first-press padding regression");var events=root.AddComponent<EventSystem>();
                var canvas=new GameObject("Pointer canvas",typeof(RectTransform),typeof(Canvas));canvas.transform.SetParent(root.transform);canvas.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;
                var eye=new GameObject("Pointer camera").AddComponent<Camera>();eye.transform.SetParent(root.transform);eye.fieldOfView=40;
                var record=RecordPlayerMechanism.Create(root.transform,null);record.transform.position=Vector3.zero;record.transform.rotation=Quaternion.identity;
                var control=new GameObject("Real volume first press",typeof(RectTransform)).AddComponent<RecordPartInput>();control.transform.SetParent(canvas.transform,false);control.Mechanism=record;control.Eye=eye;control.Part="volume";control.Target=record.Part("volume");control.HitShape=RecordPlayerMechanism.ControlShape(control.Target);control.Read=()=>.4f;
                foreach(float distance in new[]{.55f,.85f})
                {
                    eye.transform.position=control.Target.position+new Vector3(0,distance,-distance*.35f);eye.transform.LookAt(control.Target);Physics.SyncTransforms();
                    var point=Nearby(eye,control.Target,control.HitShape,record.PartShapes("volume"),record.Surfaces);
                    control.UpdateProjection();control.OnPointerDown(new PointerEventData(events){position=point,button=PointerEventData.InputButton.Left});
                    Need(control.PointerActivated,"Real record volume accepts FIRST press eight pixels beside visible metal at distance "+distance);control.OnPointerUp(null);
                    Need(!control.IsRaycastLocationValid(point+Vector2.right*200,null),"Remote empty space does not activate record volume");
                }
                var padded=Nearby(eye,control.Target,control.HitShape,record.PartShapes("volume"),record.Surfaces);Block(record,eye,control.Target,root);
                Need(!control.IsRaycastLocationValid(padded,null),"Record padding cannot reach through an opaque foreground cover");
                record.gameObject.SetActive(false);
                var transfer=FuelTransferMechanism.Install(root.transform);transfer.transform.position=Vector3.zero;
                var fuel=new GameObject("Real filter first press",typeof(RectTransform)).AddComponent<FuelTransferInput>();fuel.transform.SetParent(canvas.transform,false);fuel.Mechanism=transfer;fuel.Eye=eye;fuel.Part="filter";fuel.Target=transfer.Part("filter");fuel.HitShape=FuelTransferMechanism.ControlShape(fuel.Target);fuel.Read=()=>0;
                eye.transform.position=fuel.Target.position+new Vector3(0,.65f,-.22f);eye.transform.LookAt(fuel.Target);Physics.SyncTransforms();
                var fuelPoint=Nearby(eye,fuel.Target,fuel.HitShape,null,transfer.Surfaces);fuel.UpdateProjection();fuel.OnPointerDown(new PointerEventData(events){position=fuelPoint,button=PointerEventData.InputButton.Left});
                Need(fuel.PointerActivated,"Real loose filter accepts FIRST press eight pixels beside its visible surface");fuel.OnPointerUp(new PointerEventData(events){position=fuelPoint});transfer.CancelCarry(true);Block(transfer,eye,fuel.Target,root);
                Need(!fuel.IsRaycastLocationValid(fuelPoint,null),"Filter padding cannot reach through an opaque foreground cover");
                CheckStages(root,canvas.transform,events);
                Debug.Log("INTERACTION_TARGET_PADDING_OK: real first presses beside record/filter controls, sizes, empty space and opaque covers");
                UnityEngine.Object.DestroyImmediate(root);root=null;EditorApplication.Exit(0);
            }
            catch(Exception error){Debug.LogException(error);EditorApplication.Exit(1);}
            finally{if(root!=null)UnityEngine.Object.DestroyImmediate(root);}
        }
    }
}
#endif
