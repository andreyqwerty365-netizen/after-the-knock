#if UNITY_EDITOR
using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
namespace AfterTheKnock
{
    public static class AlarmClockSmoke
    {
        static object Call(ShelterView view,string name,params object[] args)=>typeof(ShelterView).GetMethods(BindingFlags.Instance|BindingFlags.NonPublic).Single(m=>m.Name==name&&m.GetParameters().Length==args.Length).Invoke(view,args);
        static void Need(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        public static void RunUsability()
        {
            GameObject root=null;
            try
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);root=new GameObject("Clock grab regression");var view=root.AddComponent<ShelterView>();Call(view,"Start");view.Model.NewGame();view.Model.State["day"]=2;view.Model.State["minute"]=1000;view.Model.Content["events"]=new System.Collections.Generic.List<object>();view.Model.CampaignStatus();TimeCycleSystem.Begin(view.Model.State,view.Model.Content);view.OpenRoom("bedroom");Call(view,"OpenAlarmClock");
                var events=root.GetComponentInChildren<UnityEngine.EventSystems.EventSystem>();typeof(UnityEngine.EventSystems.EventSystem).GetMethod("OnEnable",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(events,null);
                foreach(var raycaster in root.GetComponentsInChildren<BaseRaycaster>(true))typeof(BaseRaycaster).GetMethod("OnEnable",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(raycaster,null);
                var inputs=root.GetComponentsInChildren<AlarmClockInput>();var turn=inputs.Single(i=>i.Part=="turn");Canvas.ForceUpdateCanvases();Physics.SyncTransforms();foreach(var input in inputs)input.UpdateProjection();Canvas.ForceUpdateCanvases();
                var canvas=turn.GetComponentInParent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=view.World.Eye;canvas.planeDistance=.3f;Canvas.ForceUpdateCanvases();view.World.Eye.Render();canvas.renderMode=RenderMode.ScreenSpaceOverlay;Canvas.ForceUpdateCanvases();foreach(var input in inputs)input.UpdateProjection();
                Debug.Log("CLOCK_UI_DIAG: raycasters="+RaycasterManager.GetRaycasters().Count+" graphics="+UnityEngine.UI.GraphicRegistry.GetGraphicsForCanvas(turn.GetComponentInParent<Canvas>()).Count+" depth="+turn.GetComponent<UnityEngine.UI.Image>().depth+" rect="+((RectTransform)turn.transform).rect+" scale="+turn.GetComponentInParent<Canvas>().scaleFactor);
                foreach(string part in new[]{"BellLeft","BellRight"})
                {
                    var shape=turn.Mechanism.Part(part).GetComponent<Collider>();var position=(Vector2)view.World.Eye.WorldToScreenPoint(shape.bounds.center);var pointer=new PointerEventData(events){position=position,button=PointerEventData.InputButton.Left};var hits=new System.Collections.Generic.List<RaycastResult>();events.RaycastAll(pointer,hits);
                    Debug.Log("CLOCK_GRAB_POINT: "+part+" point="+position+" hits="+string.Join(",",hits.Select(h=>h.gameObject.name))+" filters="+string.Join(",",inputs.Select(i=>i.Part+":"+i.IsRaycastLocationValid(position,null))));Need(hits.Count>0&&hits[0].gameObject==turn.gameObject,"Visible "+part+" accepts body turn on first press through actual canvas raycaster");
                    ExecuteEvents.Execute(hits[0].gameObject,pointer,ExecuteEvents.pointerDownHandler);Need(turn.PointerActivated,"Broad clock body press activates immediately");var origin=pointer.position;float beforeX=view.World.Eye.WorldToScreenPoint(turn.Target.TransformPoint(new Vector3(0,.12f,-.06f))).x;pointer.position=origin+Vector2.right*Mathf.Max(80,Screen.height*.25f)*.15f;ExecuteEvents.Execute(turn.gameObject,pointer,ExecuteEvents.dragHandler);Need(view.World.Eye.WorldToScreenPoint(turn.Target.TransformPoint(new Vector3(0,.12f,-.06f))).x>beforeX,"Visible front surface follows mouse RIGHT instead of moving left");pointer.position=origin+Vector2.right*Mathf.Max(80,Screen.height*.25f);ExecuteEvents.Execute(turn.gameObject,pointer,ExecuteEvents.dragHandler);ExecuteEvents.Execute(turn.gameObject,pointer,ExecuteEvents.pointerUpHandler);Need(turn.Mechanism.Turn>.995f,"Visible bell drag turns clock right");
                    turn.Mechanism.PreviewPart("turn",0);Physics.SyncTransforms();foreach(var input in inputs)input.UpdateProjection();
                }
                turn.Mechanism.PreviewPart("turn",1);Physics.SyncTransforms();foreach(var input in inputs)input.UpdateProjection();var setting=inputs.Single(i=>i.Part=="setting");var wheelData=(PointerEventData)Call(view,"ClockPointer",setting);Need(wheelData!=null,"Rear wheel remains individually selectable");ExecuteEvents.Execute(setting.gameObject,wheelData,ExecuteEvents.pointerDownHandler);Need(setting.PointerActivated,"Rear wheel starts rotation");var wheelOrigin=wheelData.position;float prior=setting.Value;
                for(int step=1;step<=36;step++){wheelData.position=wheelOrigin+Vector2.right*Mathf.Max(80,Screen.height*.30f)*step/30;ExecuteEvents.Execute(setting.gameObject,wheelData,ExecuteEvents.dragHandler);Need(setting.Value>=prior-.0001f,"Continuous clockwise setting drag never wraps backward during gesture");prior=setting.Value;}Need(setting.Value>1,"Wheel gesture retains complete turns before commit");ExecuteEvents.Execute(setting.gameObject,wheelData,ExecuteEvents.pointerUpHandler);turn.Mechanism.PreviewPart("turn",0);
                view.Model.Perform("alarm_clock_move",new System.Collections.Generic.Dictionary<string,object>{{"source","alarm_clock"},{"part","wind"},{"value",1d}});view.Model.Perform("alarm_clock_move",new System.Collections.Generic.Dictionary<string,object>{{"source","alarm_clock"},{"part","setting"},{"value",2d/3d}});turn.Mechanism.Apply(view.Model.AlarmClockSnapshot(),1000,true);
                var lever=inputs.Single(i=>i.Part=="lever");foreach(var input in inputs)input.UpdateProjection();var leverPoint=(Vector2)view.World.Eye.WorldToScreenPoint(lever.HitShape.bounds.center)+Vector2.up*12;
                float leverBeforeX=view.World.Eye.WorldToScreenPoint(lever.HitShape.bounds.center).x;var leverPointer=new PointerEventData(events){position=leverPoint,button=PointerEventData.InputButton.Left};var leverHits=new System.Collections.Generic.List<RaycastResult>();events.RaycastAll(leverPointer,leverHits);Need(leverHits.Count>0&&leverHits[0].gameObject==lever.gameObject,"Top lever has comfortable target outside tiny imported mesh");ExecuteEvents.Execute(lever.gameObject,leverPointer,ExecuteEvents.pointerDownHandler);Need(lever.PointerActivated,"Top lever grabs on first press");leverPointer.position+=Vector2.right*Mathf.Max(80,Screen.height*.14f);ExecuteEvents.Execute(lever.gameObject,leverPointer,ExecuteEvents.dragHandler);ExecuteEvents.Execute(lever.gameObject,leverPointer,ExecuteEvents.pointerUpHandler);Need(turn.Mechanism.ActualLever>.995f,"Top lever drag RIGHT enables bell");Need(view.World.Eye.WorldToScreenPoint(lever.HitShape.bounds.center).x>leverBeforeX,"Actual top lever moves RIGHT with mouse");
                Debug.Log("ALARM_CLOCK_USABILITY_OK: actual UI first press on both visible bells rotates full clock; no narrow body-only target");UnityEngine.Object.DestroyImmediate(root);root=null;EditorApplication.Exit(0);
            }
            catch(Exception error){Debug.LogException(error);EditorApplication.Exit(1);}
            finally{if(root!=null)UnityEngine.Object.DestroyImmediate(root);}
        }
        struct Triangle
        {
            public Vector3 A,B,C,AB,BC,CA,Normal;public Bounds Bounds;
            public Triangle(Vector3 a,Vector3 b,Vector3 c){A=a;B=b;C=c;AB=b-a;BC=c-b;CA=a-c;Normal=Vector3.Cross(AB,c-a);Bounds=new Bounds();Bounds.SetMinMax(Vector3.Min(a,Vector3.Min(b,c)),Vector3.Max(a,Vector3.Max(b,c)));}
        }
        static Triangle[] Triangles(Transform part,Transform clock)
        {
            // Compose local matrices, avoiding precision loss from the isolated rig's Y=-38.
            var matrix=Matrix4x4.identity;for(var t=part;t!=clock;t=t.parent){Need(t!=null,"clock geometry shares one rigid hierarchy");matrix=Matrix4x4.TRS(t.localPosition,t.localRotation,t.localScale)*matrix;}
            var mesh=part.GetComponent<MeshFilter>().sharedMesh;var vertices=mesh.vertices;var indices=mesh.triangles;var triangles=new Triangle[indices.Length/3];
            for(int i=0;i<triangles.Length;i++)triangles[i]=new Triangle(matrix.MultiplyPoint3x4(vertices[indices[i*3]]),matrix.MultiplyPoint3x4(vertices[indices[i*3+1]]),matrix.MultiplyPoint3x4(vertices[indices[i*3+2]]));return triangles;
        }
        static bool Separated(Triangle a,Triangle b,Vector3 axis)
        {
            if(axis.sqrMagnitude<1e-20f)return false;
            float a0=Vector3.Dot(a.A,axis),a1=Vector3.Dot(a.B,axis),a2=Vector3.Dot(a.C,axis),b0=Vector3.Dot(b.A,axis),b1=Vector3.Dot(b.B,axis),b2=Vector3.Dot(b.C,axis);
            float epsilon=axis.magnitude*1e-8f;return Mathf.Max(a0,Mathf.Max(a1,a2))<Mathf.Min(b0,Mathf.Min(b1,b2))-epsilon||Mathf.Max(b0,Mathf.Max(b1,b2))<Mathf.Min(a0,Mathf.Min(a1,a2))-epsilon;
        }
        static bool TriangleIntersection(Triangle a,Triangle b)
        {
            if(!a.Bounds.Intersects(b.Bounds)||a.Normal.sqrMagnitude<1e-20f||b.Normal.sqrMagnitude<1e-20f)return false;
            if(Separated(a,b,a.Normal)||Separated(a,b,b.Normal))return false;
            var ae=new[]{a.AB,a.BC,a.CA};var be=new[]{b.AB,b.BC,b.CA};
            foreach(var edge in ae){if(Separated(a,b,Vector3.Cross(a.Normal,edge)))return false;foreach(var other in be)if(Separated(a,b,Vector3.Cross(edge,other)))return false;}
            foreach(var edge in be)if(Separated(a,b,Vector3.Cross(b.Normal,edge)))return false;
            return true;
        }
        static float RefineSafeBoundary(Func<float,bool> intersects,float a,float b,bool aBlocked)
        {for(int i=0;i<16;i++){float middle=(a+b)*.5f;if(intersects(middle)==aBlocked)a=middle;else b=middle;}return aBlocked?b:a;}
        static void HammerClearance(AlarmClockMechanism actor)
        {
            var clock=actor.Part("turn");var hammer=actor.Hammer;var old=hammer.localRotation;
            var left=Triangles(actor.Part("BellLeft"),clock);var right=Triangles(actor.Part("BellRight"),clock);
            float swing=(float)typeof(AlarmClockMechanism).GetField("swing",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(actor);
            float center=(float)(typeof(AlarmClockMechanism).GetField("hammerCenter",BindingFlags.Instance|BindingFlags.NonPublic)?.GetValue(actor)??0f);
            int blocked=0;float first=0,last=0;string bell="";
            Func<float,bool> intersects=angle=>
            {
                hammer.localRotation=Quaternion.Euler(0,0,angle);var moving=Triangles(hammer,clock);
                foreach(var a in moving){foreach(var b in left)if(TriangleIntersection(a,b)){bell="BellLeft";return true;}foreach(var b in right)if(TriangleIntersection(a,b)){bell="BellRight";return true;}}return false;
            };
            try
            {
                bool priorHit=intersects(-12);float lower=priorHit?float.NaN:-12,previous=-12;
                for(int sample=1;sample<=480;sample++)
                {
                    float angle=-12+sample*.025f;bool hit=intersects(angle);
                    if(priorHit&&!hit)lower=RefineSafeBoundary(intersects,previous,angle,true);
                    if(!priorHit&&hit){float upper=RefineSafeBoundary(intersects,previous,angle,false);Debug.Log(string.Format(System.Globalization.CultureInfo.InvariantCulture,"ALARM_HAMMER_SAFE_RANGE: min={0:F6} max={1:F6} recommendedMin={2:F6} recommendedMax={3:F6} center={4:F6} swing={5:F6}",lower,upper,lower+.2f,upper-.2f,(lower+upper)*.5f,(upper-lower)*.5f-.2f));lower=float.NaN;}
                    priorHit=hit;previous=angle;
                }
                if(!priorHit)Debug.Log(string.Format(System.Globalization.CultureInfo.InvariantCulture,"ALARM_HAMMER_SAFE_RANGE: min={0:F6} max=0.000000 recommendedMin={1:F6} recommendedMax=-0.200000 center={2:F6} swing={3:F6}",lower,lower+.2f,lower*.5f,-lower*.5f-.2f));
                for(int sample=0;sample<=128;sample++)
                {
                    float angle=Mathf.Lerp(center-swing,center+swing,sample/128f);bool hit=intersects(angle);
                    if(hit){if(blocked==0)first=angle;last=angle;blocked++;}
                }
            }
            finally{hammer.localRotation=old;}
            Debug.Log("ALARM_HAMMER_TRIANGLES: samples=129 center="+center+" swing="+swing+" blocked="+blocked+" first="+first+" last="+last+" bell="+bell+" minimumSurfaceGapIfIntersecting=0");
            Need(blocked==0,"Actual hammer triangles intersect bell shell in swept angle ["+first+", "+last+"] degrees; sampled intersections="+blocked);
        }
        static int WheelSweep(Transform wheel,Transform clock,Triangle[] body,float shift,float turns=1,bool firstOnly=false,int samples=72)
        {
            var position=wheel.localPosition;var rotation=wheel.localRotation;int blocked=0;
            try
            {
                wheel.localPosition=position+Vector3.forward*shift;
                if(wheel.parent==clock)
                {
                    var vertices=wheel.GetComponent<MeshFilter>().sharedMesh.vertices;var scale=wheel.localScale;
                    float radius=vertices.Max(v=>new Vector2(v.x*scale.x,v.y*scale.y).magnitude),z0=wheel.localPosition.z+vertices.Min(v=>v.z*scale.z),z1=wheel.localPosition.z+vertices.Max(v=>v.z*scale.z);
                    var swept=new Bounds(new Vector3(wheel.localPosition.x,wheel.localPosition.y,(z0+z1)*.5f),new Vector3(radius*2+.000002f,radius*2+.000002f,z1-z0+.000002f));body=body.Where(t=>t.Bounds.Intersects(swept)).ToArray();
                }
                for(int sample=0;sample<=samples;sample++)
                {
                    wheel.localRotation=Quaternion.Euler(0,0,360*turns*sample/samples);var moving=Triangles(wheel,clock);bool hit=false;
                    foreach(var a in moving){foreach(var b in body)if(TriangleIntersection(a,b)){hit=true;break;}if(hit)break;}
                    if(hit){blocked++;if(firstOnly)return blocked;}
                }
            }
            finally{wheel.localPosition=position;wheel.localRotation=rotation;}
            return blocked;
        }
        static void WheelAudit(Transform wheel,Transform clock,Triangle[] body,float turns)
        {
            var mesh=Triangles(wheel,clock);float minZ=mesh.Min(t=>t.Bounds.min.z),bodyMax=body.Max(t=>t.Bounds.max.z);
            int samples=Mathf.RoundToInt(360*turns);int blocked=WheelSweep(wheel,clock,body,0,turns,false,samples);float low=0,high=Mathf.Max(0,bodyMax-minZ+.0005f);
            if(blocked>0){for(int i=0;i<14;i++){float middle=(low+high)*.5f;if(WheelSweep(wheel,clock,body,middle,turns,true)>0)low=middle;else high=middle;}}
            else high=0;
            Debug.Log(string.Format(System.Globalization.CultureInfo.InvariantCulture,"ALARM_REAR_TRIANGLES: part={0} samples={7} turns={1} blocked={2} currentMinZ={3:F8} bodyMaxZ={4:F8} minAdditionalClearShiftZ={5:F8} recommendAdditionalShiftWithHalfMillimeter={6:F8}",wheel.name,turns,blocked,minZ,bodyMax,high,high>0?high+.0005f:0,samples+1));
        }
        public static void AuditRearControls()
        {
            GameObject root=null;
            try
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);root=new GameObject("Actual rear clock geometry audit");var actor=AlarmClockMechanism.Install(root.transform,null);var clock=actor.Part("turn");
                var body=Triangles(actor.Part("Body"),clock);var left=actor.Part("SettingWheelLeft");var right=actor.Part("SettingWheelRight");
                WheelAudit(right,clock,body,2);WheelAudit(left,clock,body,1);
                int mutual=WheelSweep(right,clock,Triangles(left,clock),0,2)+WheelSweep(left,clock,Triangles(right,clock),0,1);
                Debug.Log("ALARM_REAR_MUTUAL_TRIANGLES: blocked="+mutual+" samples=146; no attachment triangles ignored");
                UnityEngine.Object.DestroyImmediate(root);root=null;Debug.Log("ALARM_REAR_AUDIT_OK: source circular wheels swept against actual body and one another; running current pointer smoke next");Run();
            }
            catch(Exception error){Debug.LogException(error);EditorApplication.Exit(1);}
            finally{if(root!=null)UnityEngine.Object.DestroyImmediate(root);}
        }
        static void Frame(ShelterView view,string name)
        {
            var target=new RenderTexture(1920,1080,24);target.Create();var old=view.World.Eye.targetTexture;var previous=RenderTexture.active;Texture2D pixels=null;
            try{view.World.Eye.targetTexture=target;view.World.Eye.Render();RenderTexture.active=target;pixels=new Texture2D(1920,1080,TextureFormat.RGB24,false);pixels.ReadPixels(new Rect(0,0,1920,1080),0,0);pixels.Apply();string dir=System.IO.Path.GetFullPath("tests/artifacts/alarm-clock-editor");System.IO.Directory.CreateDirectory(dir);System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir,name+".png"),pixels.EncodeToPNG());}
            finally{view.World.Eye.targetTexture=old;RenderTexture.active=previous;target.Release();UnityEngine.Object.DestroyImmediate(target);if(pixels!=null)UnityEngine.Object.DestroyImmediate(pixels);}
        }
        public static void Run()
        {
            GameObject root=null;
            try
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);root=new GameObject("Alarm clock acceptance");var view=root.AddComponent<ShelterView>();Call(view,"Start");view.Model.NewGame();view.Model.State["day"]=2;view.Model.State["minute"]=1000;view.Model.Content["events"]=new System.Collections.Generic.List<object>();view.Model.CampaignStatus();TimeCycleSystem.Begin(view.Model.State,view.Model.Content);view.OpenRoom("bedroom");
                var stage=(RoomStage)typeof(ShelterView).GetField("roomStage",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(view);var target=stage.ObjectTarget("Будильник");Need(target!=null&&target.Activate!=null,"Actual existing bedside alarm clock opens physical winding, setting and bell controls");target.Click();
                var actor=typeof(ShelterView).GetField("activeAlarmClock",BindingFlags.Instance|BindingFlags.NonPublic)?.GetValue(view) as Component;Need(actor!=null&&!view.RoomOverlayActive,"Physical clock is visible instead of being covered by the room image");
                if(UnityEngine.EventSystems.EventSystem.current==null)typeof(UnityEngine.EventSystems.EventSystem).GetMethod("OnEnable",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(root.GetComponentInChildren<UnityEngine.EventSystems.EventSystem>(),null);
                foreach(var raycaster in root.GetComponentsInChildren<BaseRaycaster>(true))typeof(BaseRaycaster).GetMethod("OnEnable",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(raycaster,null);
                int minute=D.I(view.Model.State,"minute");double energy=view.Model.Energy;string resources=Json.Stringify(D.Map(D.Get(view.Model.State,"resources")));Frame(view,"01_front");
                Need(!(bool)Call(view,"ClockPointerMove","wind",.3f),"front body blocks actual rear winding key");
                Need((bool)Call(view,"ClockPointerMove","turn",1f),"actual clock body turns to rear");Frame(view,"02_back");
                Need((bool)Call(view,"ClockPointerRadial","wind")&&D.F(view.Model.AlarmClockSnapshot(),"wind")==0,"radial key drag cannot wind the spring");
                Need((bool)Call(view,"ClockPointerRadial","setting")&&D.F(view.Model.AlarmClockSnapshot(),"setting")==.25,"radial setting drag cannot move the hand");
                Need((bool)Call(view,"ClockPointerMove","wind",.37f)&&Math.Abs(D.F(view.Model.AlarmClockSnapshot(),"wind")-.37)<.0001,"actual circular winding preserves partial winding");
                Need((bool)Call(view,"ClockPointerMove","wind",.63f)&&D.F(view.Model.AlarmClockSnapshot(),"wind")==1,"remaining physical winding completes spring");
                Need((bool)Call(view,"ClockPointerMove","setting",5f/12f)&&Math.Abs(D.F(view.Model.AlarmClockSnapshot(),"setting")-2d/3d)<.000001,"actual rear setting wheel snaps alarm hand to eight");Frame(view,"03_wound_back");
                Need((bool)Call(view,"ClockPointerMove","turn",-1f)&&(bool)Call(view,"ClockPointerMove","lever",1f),"front top hook has real unoccluded pointer access");
                var clock=(AlarmClockMechanism)actor;Need(clock.ActualLever>=.995f&&D.B(view.Model.AlarmClockSnapshot(),"ringing"),"real hook pose releases manual signal");HammerClearance(clock);
                for(int i=0;i<9;i++)Need(view.Model.Perform("alarm_clock_tick",new System.Collections.Generic.Dictionary<string,object>{{"source","alarm_clock"},{"lever",(double)clock.ActualLever},{"dt",.1d}}).Ok,"editor test uses actual hook pose for test ticks");
                Need(D.B(view.Model.AlarmClockSnapshot(),"tested")&&(bool)Call(view,"ClockPointerMove","lever",-1f)&&D.B(view.Model.AlarmClockSnapshot(),"ready"),"fully tested physical lever return arms next morning");
                Need(clock.CheckClearances()&&minute==D.I(view.Model.State,"minute")&&energy==view.Model.Energy&&resources==Json.Stringify(D.Map(D.Get(view.Model.State,"resources"))),"actual clock clearances and all preparation costs remain unchanged");Frame(view,"04_ready");
                int due=D.I(view.Model.AlarmClockSnapshot(),"due_at");Call(view,"CloseModal");Need(view.RoomOverlayActive,"Closing clock returns to the same bedroom");
                view.Model.State["day"]=due/1440+1;view.Model.State["minute"]=due%1440;Call(view,"UpdateAlarmClock");Need(D.B(view.Model.AlarmClockSnapshot(),"ringing"),"morning due is computed outside inspection without advancing world");
                stage=(RoomStage)typeof(ShelterView).GetField("roomStage",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(view);stage.ObjectTarget("Будильник").Click();Need(!view.RoomOverlayActive&&(bool)Call(view,"ClockPointerMove","lever",-1f),"due release hook can actually be stopped from reopened bedroom clock");
                Need(!D.B(view.Model.AlarmClockSnapshot(),"armed")&&D.F(view.Model.AlarmClockSnapshot(),"wind")==0&&!D.B(view.Model.AlarmClockSnapshot(),"ringing"),"due stop spends spring and clears deadline");Frame(view,"05_due_stopped");
                Call(view,"CloseModal");Need(view.RoomOverlayActive,"due stop returns to same bedroom");Debug.Log("ALARM_CLOCK_SMOKE_OK: actual room entry, rear occlusion, body turn, circular key/setting, top hook, prepared deadline and physical due stop");UnityEngine.Object.DestroyImmediate(root);root=null;EditorApplication.Exit(0);
            }
            catch(Exception error){Debug.LogException(error);EditorApplication.Exit(1);}
            finally{if(root!=null)UnityEngine.Object.DestroyImmediate(root);}
        }
    }
}
#endif
