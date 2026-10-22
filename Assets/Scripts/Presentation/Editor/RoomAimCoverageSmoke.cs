#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace AfterTheKnock
{
    // Batch entry: AfterTheKnock.RoomAimCoverageSmoke.Run. Does not enter PlayMode or click actions.
    public static class RoomAimCoverageSmoke
    {
        sealed class Probe
        {
            public Renderer Renderer;
            public MeshCollider Shape;
            public Mesh BakedMesh;
        }
        sealed class Coverage
        {
            public int Visible, Picked, Boundary;
            public string Example;
        }
        static bool forcedAllSlots;
        static bool focusedFixture;
        public static void RunFocused(){forcedAllSlots=true;focusedFixture=true;Run();}
        public static void RunAllSlots(){forcedAllSlots=true;Run();}
        public static void Run()
        {
            GameObject root=null;bool success=false;
            try
            {
                if(Application.isPlaying)throw new InvalidOperationException("Run outside PlayMode to keep saves untouched.");
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                root=new GameObject("Room aim coverage acceptance");
                var view=root.AddComponent<ShelterView>();root.SendMessage("Start");view.BeginGame();
                var totals=new Totals();
                bool allSlots=forcedAllSlots||Environment.GetCommandLineArgs().Any(a=>string.Equals(a,"-residentAimAllSlots",StringComparison.OrdinalIgnoreCase));
                foreach(string room in new[]{"kitchen","infirmary","bedroom","storage"})
                {
                    if(focusedFixture&&room!="infirmary")continue;
                    view.OpenRoom(room);Canvas.ForceUpdateCanvases();Physics.SyncTransforms();
                    var input=root.GetComponentsInChildren<RoomObjectInput>().Single();
                    var stage=input.Stage;
                    var layout=(Dictionary<string,object>)typeof(RoomStage).GetField("layout",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).GetValue(stage);
                    int views=Mathf.Max(1,D.List(D.Get(layout,"views")).Count);
                    RunFixture(input,room+" / live",views,totals);
                    if(allSlots)
                    {
                        var slots=D.List(D.Get(layout,"slots"));
                        if(slots.Count==0)throw new InvalidOperationException("No authored resident slots: "+room);
                        var appearances=new[]{"vera","nina","mark","stranger","host","lev"};
                        var texture=Resources.Load<Texture2D>(CharacterArtwork.RoomPath("vera"));
                        if(texture==null)throw new InvalidOperationException("Missing resident fixture artwork: vera");
                        var sprite=Sprite.Create(texture,new Rect(0,0,texture.width,texture.height),new Vector2(.5f,.5f),100);
                        var imageObject=new GameObject("Resident aim fixture image",typeof(RectTransform),typeof(CanvasRenderer),typeof(Image));
                        imageObject.transform.SetParent(input.transform,false);
                        var image=imageObject.GetComponent<Image>();image.sprite=sprite;
                        try
                        {
                            for(int i=0;i<Mathf.Max(slots.Count,appearances.Length);i++)
                            {
                                if(focusedFixture&&i!=0)continue;
                                int slot=i%slots.Count;string appearance=appearances[i%appearances.Length];
                                stage.ClearResidents();
                                stage.AddResident(image,"aim_fixture_"+room+"_"+i,slot,1,appearance);
                                RunFixture(input,room+" / "+appearance+" / slot="+slot+" ("+D.S(D.Map(slots[slot]),"id")+")",views,totals);
                            }
                        }
                        finally
                        {
                            stage.ClearResidents();
                            UnityEngine.Object.DestroyImmediate(imageObject);
                            UnityEngine.Object.DestroyImmediate(sprite);
                        }
                    }
                    view.ReturnToCorridor();
                }
                Debug.Log("ROOM_AIM_COVERAGE_SUMMARY: fixtures="+totals.Fixtures+" parts="+totals.Parts+" visibleSamples="+totals.Visible+" failures="+totals.Failures+" fullyHiddenTargets="+totals.Hidden+" mixedSilhouetteEdgePixels="+totals.Boundary);
                if(totals.Failures!=0||totals.Hidden!=0)throw new InvalidOperationException("ROOM_AIM_COVERAGE_FAIL: visible geometry pick mismatch or fully hidden targets; see PART/FAIL/HIDDEN rows.");
                Debug.Log("ROOM_AIM_COVERAGE_OK: all sampled visible interactive geometry resolves through RoomObjectInput.Pick");success=true;
            }
            catch(Exception error){Debug.LogException(error);}
            finally{if(root!=null)UnityEngine.Object.DestroyImmediate(root);}
            EditorApplication.Exit(success?0:1);
        }
        sealed class Totals
        {
            public int Fixtures, Parts, Visible, Failures, Hidden, Boundary;
        }
        static void RunFixture(RoomObjectInput input,string fixture,int views,Totals totals)
        {
            var stage=input.Stage;
            var targets=stage.GetComponentsInChildren<RoomObjectTarget>().Where(t=>t.Activate!=null).ToArray();
            if(targets.Length==0)throw new InvalidOperationException("No active targets: "+fixture);
            var renderers=stage.GetComponentsInChildren<MeshRenderer>().Where(IsProbeable).ToArray();
            var coverage=new Dictionary<RoomObjectTarget,Dictionary<MeshRenderer,Coverage>>();
            foreach(var target in targets)
            {
                var expected=renderers.Where(r=>r.GetComponent<MeshFilter>()?.sharedMesh!=null&&Belongs(r,target)).ToArray();
                coverage[target]=expected.ToDictionary(r=>r,r=>new Coverage());
                if(expected.Length==0){totals.Failures++;Debug.LogError("ROOM_AIM_COVERAGE_FAIL: "+fixture+" / "+target.Label+" has no probeable visual meshes");}
            }
            for(int v=0;v<views;v++)
            {
                Canvas.ForceUpdateCanvases();
                var probes=new List<Probe>();
                try
                {
                    // Bake again for each view: resident.Sync() can change the current pose.
                    foreach(var renderer in stage.GetComponentsInChildren<Renderer>().Where(IsProbeable))
                    {
                        Mesh mesh=null,baked=null;
                        if(renderer is SkinnedMeshRenderer skinned&&skinned.sharedMesh!=null)
                        {
                            baked=new Mesh {name="Aim resident pose"};
                            skinned.BakeMesh(baked,true);mesh=baked;
                        }
                        else if(renderer is MeshRenderer)
                            mesh=renderer.GetComponent<MeshFilter>()?.sharedMesh;
                        if(mesh==null)continue;
                        // Independent visual geometry, excluded from the production Pick layer.
                        var go=new GameObject("Aim geometry probe"){hideFlags=HideFlags.HideAndDontSave,layer=2};
                        go.transform.SetParent(renderer.transform,false);
                        var shape=go.AddComponent<MeshCollider>();if(renderer.GetComponentInParent<RoomResident>()!=null)shape.cookingOptions=MeshColliderCookingOptions.None;shape.sharedMesh=mesh;
                        probes.Add(new Probe{Renderer=renderer,Shape=shape,BakedMesh=baked});
                    }
                    Physics.SyncTransforms();
                    foreach(var pair in coverage)
                        foreach(var part in pair.Value)
                            Sample(input,pair.Key,part.Key,part.Value,probes,v);
                }
                finally
                {
                    foreach(var probe in probes)
                    {
                        if(probe.Shape!=null)UnityEngine.Object.DestroyImmediate(probe.Shape.gameObject);
                        if(probe.BakedMesh!=null)UnityEngine.Object.DestroyImmediate(probe.BakedMesh);
                    }
                }
                // A complete cycle returns the stage to its initial view for the next fixture.
                stage.SwitchView();
            }
            totals.Fixtures++;
            foreach(var pair in coverage)
            {
                bool targetVisible=false;
                foreach(var part in pair.Value)
                {
                    totals.Parts++;var c=part.Value;totals.Visible+=c.Visible;totals.Boundary+=c.Boundary;targetVisible|=c.Visible>0;
                    string row=fixture+" / "+pair.Key.Label+" / "+part.Key.name+": picked="+c.Picked+" visible="+c.Visible;
                    if(c.Visible>c.Picked){totals.Failures++;Debug.LogError("ROOM_AIM_COVERAGE_FAIL: "+row+"; "+c.Example);}
                    else Debug.Log("ROOM_AIM_COVERAGE_PART: "+row+(c.Visible==0?" (occluded or outside authored views)":""));
                }
                if(!targetVisible)
                {
                    totals.Hidden++;
                    Debug.LogError("ROOM_AIM_COVERAGE_HIDDEN: "+fixture+" / "+pair.Key.Label+" has no visible geometry samples in authored views");
                }
            }
        }
        static bool IsProbeable(Renderer renderer)
        {
            return renderer.enabled&&renderer.gameObject.layer==RoomStage.StageLayer&&!renderer.name.StartsWith("Object contour",StringComparison.Ordinal);
        }
        static bool Belongs(MeshRenderer renderer,RoomObjectTarget target)
        {
            string name=renderer.name.Replace('_',' '),prefix=null;
            if(target.Label=="Кровать"||target.Label=="Кушетка")
            {
                bool bedPart=name.StartsWith("Bed ",StringComparison.Ordinal)||name.StartsWith("Bedpost",StringComparison.Ordinal)||name.StartsWith("Rumpled blanket",StringComparison.Ordinal)||name.StartsWith("Linen pillow",StringComparison.Ordinal)||name.StartsWith("Soft mattress",StringComparison.Ordinal)||name.IndexOf("headboard",StringComparison.OrdinalIgnoreCase)>=0||name.IndexOf("footboard",StringComparison.OrdinalIgnoreCase)>=0;
                if(!bedPart)return false;
                // Ward beds stand close together. Assign each visual part to its
                // nearest actual mattress in the floor plane, before consulting bindings.
                var stage=target.GetComponentInParent<RoomStage>();
                var nearest=stage.GetComponentsInChildren<MeshRenderer>()
                    .Where(r=>r.enabled&&r.gameObject.layer==RoomStage.StageLayer&&r.name.Replace('_',' ').StartsWith("Soft mattress",StringComparison.Ordinal))
                    .OrderBy(r=>FloorDistanceSquared(r.bounds.center,renderer.bounds.center)).FirstOrDefault();
                return nearest==target.GetComponent<MeshRenderer>();
            }
            var part=renderer.GetComponentInParent<RoomObjectPart>();
            if(part!=null&&part.Target==target)return true;
            if(renderer.GetComponentInParent<RoomObjectTarget>()==target)return true;
            // Include sibling meshes of known compound furniture, even if not bound yet.
            switch(target.Label)
            {
                case "Печь":prefix="Enamel cooker";break;
                case "Зеркало":prefix="One dressing mirror";break;
                case "Лекарства":prefix="Infirmary glass medicine";break;
                case "Запасы":prefix="Pantry wood shelf";break;
                case "Канистры":prefix="Horizontal oil cask";break;
                case "Инструменты":prefix="Pantry hand tools";break;
            }
            return prefix!=null&&name.StartsWith(prefix,StringComparison.Ordinal);
        }
        static float FloorDistanceSquared(Vector3 a,Vector3 b)
        {float x=a.x-b.x,z=a.z-b.z;return x*x+z*z;}
        static void Sample(RoomObjectInput input,RoomObjectTarget target,MeshRenderer renderer,Coverage coverage,List<Probe> probes,int view)
        {
            var eye=input.Stage.Eye;var b=renderer.bounds;
            Vector2 min=Vector2.one,max=Vector2.zero;bool front=false;
            for(int i=0;i<8;i++)
            {
                var p=eye.WorldToViewportPoint(b.center+Vector3.Scale(b.extents,new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1)));
                if(p.z<=eye.nearClipPlane)continue;front=true;min=Vector2.Min(min,p);max=Vector2.Max(max,p);
            }
            if(!front)return;
            min=Vector2.Max(Vector2.zero,min);max=Vector2.Min(Vector2.one,max);if(min.x>=max.x||min.y>=max.y)return;
            var own=probes.First(p=>p.Renderer==renderer);var rect=(RectTransform)input.transform;
            var canvas=input.GetComponentInParent<Canvas>();var uiCamera=canvas!=null&&canvas.renderMode!=RenderMode.ScreenSpaceOverlay?canvas.worldCamera:null;
            for(int y=0;y<13;y++)for(int x=0;x<13;x++)
            {
                var uv=new Vector2(Mathf.Lerp(min.x,max.x,(x+.5f)/13),Mathf.Lerp(min.y,max.y,(y+.5f)/13));
                var local=new Vector3(Mathf.Lerp(rect.rect.xMin,rect.rect.xMax,uv.x),Mathf.Lerp(rect.rect.yMin,rect.rect.yMax,uv.y),0);
                var screen=RectTransformUtility.WorldToScreenPoint(uiCamera,rect.TransformPoint(local));
                if(!input.Stage.PointerRay(screen,uiCamera,out var ray))continue;
                if(!own.Shape.Raycast(ray,out var hit,eye.farClipPlane))continue;
                bool blocked=false;
                foreach(var probe in probes)
                    if(probe!=own&&probe.Shape.Raycast(ray,out var other,eye.farClipPlane)&&other.distance+.0001f<hit.distance){blocked=true;break;}
                if(blocked)continue;
                coverage.Visible++;
                var picked=input.Pick(screen,uiCamera);
                if(picked!=target&&input.Stage.RaycastVisible(ray,out var candidate)&&candidate.collider.GetComponentInParent<RoomResident>() is RoomResident actor)
                {
                    // At a mixed silhouette pixel, rasterization and PhysX can
                    // disagree about subpixel coverage. Keep these separate from
                    // fully visible object pixels; never forgive a broad box gap.
                    bool edge=false;
                    foreach(var offset in new[]{Vector2.right,Vector2.left,Vector2.up,Vector2.down})
                        if(input.Stage.PointerRay(screen+offset*.5f,uiCamera,out var neighbor)&&probes.Any(p=>p.Renderer.GetComponentInParent<RoomResident>()==actor&&p.Shape.Raycast(neighbor,out var h,eye.farClipPlane)&&h.distance<hit.distance)){edge=true;break;}
                    if(edge){coverage.Visible--;coverage.Boundary++;continue;}
                }
                if(picked==target)coverage.Picked++;
                else if(coverage.Example==null)
                {
                    bool actual=Physics.Raycast(ray,out var first,eye.farClipPlane,1<<RoomStage.StageLayer,QueryTriggerInteraction.Ignore);
                    bool refined=input.Stage.RaycastVisible(ray,out var precise);float actorDepth=float.PositiveInfinity;
                    foreach(var probe in probes)if(probe.Renderer.GetComponentInParent<RoomResident>()!=null&&probe.Shape.Raycast(ray,out var actorHit,eye.farClipPlane))actorDepth=Mathf.Min(actorDepth,actorHit.distance);
                    int actorEdgeNeighbors=0;
                    foreach(var offset in new[]{Vector2.right,Vector2.left,Vector2.up,Vector2.down})
                        if(input.Stage.PointerRay(screen+offset*.5f,uiCamera,out var edgeRay)&&probes.Any(p=>p.Renderer.GetComponentInParent<RoomResident>()!=null&&p.Shape.Raycast(edgeRay,out var h,eye.farClipPlane)))actorEdgeNeighbors++;
                    coverage.Example="view="+view+" screen="+screen+" picked="+(picked==null?"none":picked.Label)
                        +" referenceDistance="+hit.distance.ToString("F6")+" referencePosition="+hit.point.ToString("F6")
                        +" refined="+(refined?precise.collider.name+" depth="+precise.distance:"none")+" actorProbeDepth="+actorDepth+" actorEdgeNeighbors="+actorEdgeNeighbors
                        +" firstCollider="+(actual?first.collider.name:"none")
                        +(actual?" firstPosition="+first.point.ToString("F6")+" firstDistance="+first.distance.ToString("F6")+" distanceDelta="+(first.distance-hit.distance).ToString("F6"):"");
                }
            }
        }
    }
}
#endif
