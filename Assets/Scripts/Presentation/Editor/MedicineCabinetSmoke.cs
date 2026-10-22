#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace AfterTheKnock
{
    public static class MedicineCabinetSmoke
    {
        static object Call(ShelterView view,string name,params object[] args)=>typeof(ShelterView).GetMethods(BindingFlags.Instance|BindingFlags.NonPublic).Single(m=>m.Name==name&&m.GetParameters().Length==args.Length).Invoke(view,args);
        static void Need(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        static Component Actor(ShelterView view)=>typeof(ShelterView).GetField("activeMedicineCabinet",BindingFlags.Instance|BindingFlags.NonPublic)?.GetValue(view) as Component;
        static Dictionary<string,object> Snapshot(ShelterView view)=>(Dictionary<string,object>)typeof(GameModel).GetMethod("MedicineCabinetSnapshot").Invoke(view.Model,null);
        static void Settle(ShelterView view){var actor=Actor(view);actor.GetType().GetMethod("Apply").Invoke(actor,new object[]{Snapshot(view),true});}
        static void DrawCanvas(ShelterView view)
        {
            var modal=(GameObject)typeof(ShelterView).GetField("modalUI",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(view);
            var canvas=modal.GetComponentInParent<Canvas>();var raycaster=canvas.GetComponent<UnityEngine.UI.GraphicRaycaster>();
            if(!UnityEngine.EventSystems.RaycasterManager.GetRaycasters().Contains(raycaster))typeof(UnityEngine.EventSystems.BaseRaycaster).GetMethod("OnEnable",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(raycaster,null);
            var mode=canvas.renderMode;var eye=canvas.worldCamera;float distance=canvas.planeDistance;
            canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=view.World.Eye;canvas.planeDistance=.3f;Canvas.ForceUpdateCanvases();view.World.Eye.Render();
            canvas.renderMode=mode;canvas.worldCamera=eye;canvas.planeDistance=distance;Canvas.ForceUpdateCanvases();
        }
        static bool Move(ShelterView view,string part,float amount){DrawCanvas(view);bool moved=(bool)Call(view,"MedicinePointerMove",part,amount,false);Settle(view);return moved;}
        static bool Click(ShelterView view,string part){DrawCanvas(view);bool clicked=(bool)Call(view,"MedicinePointerClick",part);Settle(view);return clicked;}
        static void LabelMaterialRegression(ShelterView view)
        {
            var cabinet=(MedicineCabinetMechanism)Actor(view);
            foreach(int i in Enumerable.Range(0,3))
            {
                var label=cabinet.Part("bottle_"+i).GetComponentsInChildren<TextMesh>().First(t=>t.name=="Readable stock label");var material=label.GetComponent<Renderer>().sharedMaterial;
                Need(material!=null&&material!=label.font.material&&material.shader.name=="AfterTheKnock/Clock Cutout","Bottle label must use depth tested, back culled Clock Cutout ink instead of the font overlay material");
                var ink=material.color;Need(Mathf.Max(ink.r,Mathf.Max(ink.g,ink.b))<.1f&&ink.a>=.99f&&label.color==Color.white&&material.mainTexture==label.font.material.mainTexture,"Bottle label has dark solid ink, white text vertex tint and current font atlas");
            }
            var original=Snapshot(view);
            try
            {
                foreach(int target in Enumerable.Range(0,3))
                {
                    var shuffled=D.Clone(original);shuffled["target_index"]=target;shuffled["held"]=target;shuffled["door"]=1d;shuffled["latch"]=1d;shuffled["read_"+target]=true;cabinet.Apply(shuffled,true);
                    foreach(int index in Enumerable.Range(0,3))
                    {
                        var bottle=cabinet.Part("bottle_"+index);var text=bottle.GetComponentsInChildren<TextMesh>().Single(t=>t.name=="Readable stock label").text;
                        var stripe=bottle.GetComponentsInChildren<Renderer>().Single(r=>r.name=="Stock tag status stripe").sharedMaterial.color;
                        Need((index==target)==text.StartsWith("ГОДЕН",StringComparison.Ordinal),"Actual stock label follows usable content at every shelf position");
                        Need((index==target)==(stripe.g>stripe.r&&stripe.g>stripe.b),"Only the actual usable bottle has a green stripe");
                    }
                    Need(cabinet.PlacementHighlighted("tray")&&cabinet.PlacementHighlighted("shelf_"+target),"Read usable bottle highlights real tray at every shelf position");
                    shuffled["held"]=(target+1)%3;shuffled["read_"+((target+1)%3)]=true;cabinet.Apply(shuffled,true);
                    Need(!cabinet.PlacementHighlighted("tray"),"Read unusable bottle never highlights the issue tray");
                }
            }
            finally{cabinet.Apply(original,true);}
            Debug.Log("MEDICINE_LAYOUT_REGRESSION_OK: all three usable positions update actual labels, status stripes and tray outlines");
            Debug.Log("MEDICINE_LABEL_MATERIAL_REGRESSION_OK: depth tested back culled dark cutout ink uses current font atlas without default font overlay");
        }
        static bool Uncovered(ShelterView view,Bounds bounds)
        {
            Canvas.ForceUpdateCanvases();Physics.SyncTransforms();Vector2 min=Vector2.one*float.MaxValue,max=Vector2.one*float.MinValue;
            for(int i=0;i<8;i++){var p=view.World.Eye.WorldToScreenPoint(bounds.center+Vector3.Scale(bounds.extents,new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1)));min=Vector2.Min(min,p);max=Vector2.Max(max,p);}
            var modal=(GameObject)typeof(ShelterView).GetField("modalUI",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(view);var panel=(RectTransform)modal.transform.Find("Medicine cabinet instructions");var corners=new Vector3[4];panel.GetWorldCorners(corners);Vector2 a=RectTransformUtility.WorldToScreenPoint(null,corners[0]),b=RectTransformUtility.WorldToScreenPoint(null,corners[2]);
            var projected=Rect.MinMaxRect(min.x,min.y,max.x,max.y);var sidebar=Rect.MinMaxRect(a.x,a.y,b.x,b.y);bool clear=!projected.Overlaps(sidebar);Debug.Log("MEDICINE_FRAMING_RECT: object="+projected+" sidebar="+sidebar+" clear="+clear+" eye="+view.World.Eye.transform.position+" fov="+view.World.Eye.fieldOfView+" screen="+Screen.width+"x"+Screen.height+" aspect="+view.World.Eye.aspect+" pixelRect="+view.World.Eye.pixelRect);return clear;
        }
        static void FramingRegression(ShelterView view)
        {
            int good=D.I(Snapshot(view),"target_index");
            Need(Move(view,"latch",1)&&Move(view,"door",1)&&Click(view,"bottle_"+good),"Framing audit holds the actual medicine bottle");var cabinet=(MedicineCabinetMechanism)Actor(view);var eye=view.World.Eye;
            eye.transform.position=cabinet.transform.TransformPoint(new Vector3(.18f,.98f,-2.05f));eye.transform.LookAt(cabinet.transform.TransformPoint(new Vector3(.13f,.50f,-.02f)));eye.fieldOfView=43;
            var label=cabinet.Part("bottle_"+good).GetComponentsInChildren<TextMesh>().First(t=>t.name=="Readable stock label").GetComponent<Renderer>();Need(!Uncovered(view,label.bounds)&&!Uncovered(view,cabinet.ControlShape("tray").bounds),"Original camera reproduces label and tray coverage by instruction panel");
            Call(view,"OpenMedicineCabinet");Need(Click(view,"bottle_"+good),"Current default cabinet camera restores actual held inspection");Physics.SyncTransforms();cabinet=(MedicineCabinetMechanism)Actor(view);label=cabinet.Part("bottle_"+good).GetComponentsInChildren<TextMesh>().First(t=>t.name=="Readable stock label").GetComponent<Renderer>();var bottle=cabinet.ControlShape("bottle_"+good).bounds;foreach(var shape in cabinet.PartShapes("bottle_"+good))bottle.Encapsulate(shape.bounds);
            bool bottleVisible=Uncovered(view,bottle),labelVisible=Uncovered(view,label.bounds),trayVisible=Uncovered(view,cabinet.ControlShape("tray").bounds);Need(bottleVisible&&labelVisible&&trayVisible,"Current default camera keeps whole held bottle, actual readable label and real tray outside panel");Debug.Log("MEDICINE_FRAMING_REGRESSION_OK: original camera reproduces hidden label and tray; actual reopened cabinet defaults expose whole bottle, label and tray");
        }
        public static void Run()
        {
            GameObject root=null;
            try
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);root=new GameObject("Medicine cabinet acceptance");var view=root.AddComponent<ShelterView>();Call(view,"Start");view.Model.NewGame();view.Model.State["day"]=2;view.Model.State["minute"]=1000;view.Model.Content["events"]=new System.Collections.Generic.List<object>();view.Model.CampaignStatus();
                view.OpenRoom("infirmary");
                var stage=(RoomStage)typeof(ShelterView).GetField("roomStage",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(view);var target=stage.ObjectTarget("Лекарства");Need(target!=null&&target.Activate!=null,"Existing infirmary medicines target must open a physical medicine cabinet");target.Click();
                var actor=Actor(view);int good=D.I(Snapshot(view),"target_index"),bad=(good+1)%3;Need(actor!=null&&!view.RoomOverlayActive,"Medicine target opens a visible physical cabinet instead of a treatment text dialog");
                LabelMaterialRegression(view);
                if(UnityEngine.EventSystems.EventSystem.current==null)typeof(UnityEngine.EventSystems.EventSystem).GetMethod("OnEnable",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(root.GetComponentInChildren<UnityEngine.EventSystems.EventSystem>(),null);
                int minute=D.I(view.Model.State,"minute");double energy=view.Model.Energy;string resources=Json.Stringify(D.Map(D.Get(view.Model.State,"resources"))),tasks=Json.Stringify(D.Get(view.Model.State,"tasks"));
                Need(!Move(view,"door",1)&&!Click(view,"bottle_"+good),"Actual closed latch and glass block opening and bottle pickup");
                Need(Move(view,"latch",1)&&Move(view,"door",1),"Actual latch slides and glass door swings on left hinge");
                Need(Click(view,"bottle_"+bad)&&!Move(view,"door",-1),"A real bottle lifts and blocks door closure while held");
                Need(Move(view,"bottle_"+bad,.25f)&&!D.B(Snapshot(view),"read_"+bad),"Quarter turn cannot read a hidden back label");
                Need(Move(view,"bottle_"+bad,.25f),"Left drag rotates actual bottle to visible back label");
                // Observation uses the same actual pose gate as the live update, never a fabricated angle.
                Call(view,"UpdateMedicineCabinet");Need(D.B(Snapshot(view),"read_"+bad)&&Click(view,"tray"),"Visible label permits trying real tray");
                Need(D.I(Snapshot(view),"held",-1)==-1&&D.I(Snapshot(view),"selected",-1)==-1,"Wrong medicine automatically returns without selection");
                Need(Click(view,"bottle_"+good)&&Move(view,"bottle_"+good,.5f),"Correct actual bottle lifts and rotates");Call(view,"UpdateMedicineCabinet");Need(D.B(Snapshot(view),"read_"+good)&&Click(view,"tray"),"Correct read bottle reaches tray by real click");
                Need(Move(view,"door",-1)&&Move(view,"latch",-1)&&D.B(Snapshot(view),"ready"),"Actual door and latch secure prepared cabinet");
                Need((bool)actor.GetType().GetMethod("CheckClearances").Invoke(actor,null)&&minute==D.I(view.Model.State,"minute")&&energy==view.Model.Energy&&resources==Json.Stringify(D.Map(D.Get(view.Model.State,"resources")))&&tasks==Json.Stringify(D.Get(view.Model.State,"tasks")),"Physical preparation has clearances and preserves resources, energy, time and assignments");
                FramingRegression(view);
                Debug.Log("MEDICINE_CABINET_SMOKE_OK: actual infirmary entry, latch, hinged door, held bottles, LMB rotation, observed labels, wrong return, tray and secured ready without original treatment costs");UnityEngine.Object.DestroyImmediate(root);root=null;EditorApplication.Exit(0);
            }
            catch(Exception error){Debug.LogException(error);EditorApplication.Exit(1);}
            finally{if(root!=null)UnityEngine.Object.DestroyImmediate(root);}
        }
    }
}
#endif
