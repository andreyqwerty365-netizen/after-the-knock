using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
namespace AfterTheKnock
{
    /// <summary>A furnished 3D interior seen through a fixed camera. No player controller.</summary>
    public sealed partial class RoomStage : MonoBehaviour
    {
        public const int StageLayer=30;
        public Camera Eye {get;private set;}
        public RenderTexture Texture {get;private set;}
        public string RoomId {get;private set;}
        RawImage surface;
        readonly List<RoomResident> residents=new List<RoomResident>();
        readonly Dictionary<RectTransform,Vector3> hotspots=new Dictionary<RectTransform,Vector3>();
        readonly List<Rect> placedHotspots=new List<Rect>();
        Material pointerMaterial;
        PlanarRoomMirror mirror;
        Dictionary<string,object> layout;
        float baseFov;
        int currentView;readonly Dictionary<string,RoomResident> residentById=new Dictionary<string,RoomResident>();
        float readingBoundary;
        Dictionary<string,object> state;
        readonly Dictionary<Light,float> lightLevels=new Dictionary<Light,float>();
        readonly List<AtmosphericLightDust> lightDust=new List<AtmosphericLightDust>();
        readonly List<Renderer> stockProps=new List<Renderer>();GameObject dampTrace;Material dampMaterial;
        ShelterWorldConsequences consequences;
        readonly List<WindowDayCycle> windows=new List<WindowDayCycle>();
        static Vector3 V(object data){var a=D.List(data);return new Vector3(Convert.ToSingle(a[0]),Convert.ToSingle(a[1]),Convert.ToSingle(a[2]));}
        public static RoomStage Create(Transform parent,string room,RawImage image)
        {
            var root=new GameObject("Fixed 3D room: "+room);root.transform.SetParent(parent,false);root.transform.localPosition=new Vector3(1000,0,1000);
            var stage=root.AddComponent<RoomStage>();stage.RoomId=room;stage.surface=image;
            stage.layout=D.Map(D.Get(D.Map(Json.Parse(Resources.Load<TextAsset>("Environment/Rooms/layouts").text)),room));
            var authoredViews=ShelterWorldConsequences.Views(parent,room);if(authoredViews.Count>1)stage.layout["views"]=authoredViews;
            stage.baseFov=Convert.ToSingle(D.Get(stage.layout,"fov"));
            var prefab=Resources.Load<GameObject>("Environment/Rooms/"+room);
            if(prefab==null)throw new InvalidOperationException("Missing furnished room: "+room);
            var model=Instantiate(prefab,root.transform);model.name="Furnished interior";RoomGeometryCorrection.Install(model,room);PolyHavenProps.Install(model.transform,room,StageLayer);
            stage.consequences=ShelterWorldConsequences.Install(stage,model.transform);
            foreach(var child in model.GetComponentsInChildren<Transform>())child.gameObject.layer=StageLayer;
            foreach(var renderer in model.GetComponentsInChildren<MeshRenderer>())
                if(renderer.name.Replace('_',' ').StartsWith("Exterior through true window"))stage.windows.Add(WindowDayCycle.Install(renderer));
            foreach(var renderer in model.GetComponentsInChildren<Renderer>())if(renderer.name.Contains("Vegetable")||renderer.name.Contains("Crusted bread")||renderer.name.Contains("Pantry vegetables"))stage.stockProps.Add(renderer);
            foreach(var renderer in model.GetComponentsInChildren<MeshRenderer>())
                if(renderer.name.Replace('_',' ').StartsWith("Reflection only"))renderer.gameObject.layer=28;
            foreach(var mesh in model.GetComponentsInChildren<MeshFilter>())
            {var renderer=mesh.GetComponent<MeshRenderer>();if(renderer!=null&&mesh.sharedMesh!=null&&mesh.gameObject.layer==StageLayer&&renderer.enabled&&mesh.GetComponent<Collider>()==null&&mesh.sharedMesh.isReadable){var collider=mesh.gameObject.AddComponent<MeshCollider>();collider.sharedMesh=mesh.sharedMesh;}}
            var camera=new GameObject("Fixed room camera");camera.transform.SetParent(root.transform,false);camera.transform.localPosition=V(D.Get(stage.layout,"camera"));
            camera.transform.LookAt(root.transform.TransformPoint(V(D.Get(stage.layout,"target"))));
            stage.Eye=camera.AddComponent<Camera>();stage.Eye.cullingMask=(1<<StageLayer)|(1<<PlanarRoomMirror.MirrorLayer);stage.Eye.fieldOfView=stage.baseFov;stage.Eye.nearClipPlane=.1f;stage.Eye.farClipPlane=18;
            stage.Eye.clearFlags=CameraClearFlags.SolidColor;stage.Eye.backgroundColor=new Color(.045f,.05f,.043f);stage.Eye.allowHDR=false;stage.Eye.allowMSAA=true;
            foreach(var entry in D.List(D.Get(stage.layout,"lights")))
            {
                var spec=D.Map(entry);var rgb=V(D.Get(spec,"color"));
                stage.Light(D.S(spec,"name"),V(D.Get(spec,"position")),new Color(rgb.x,rgb.y,rgb.z),Convert.ToSingle(D.Get(spec,"intensity")),Convert.ToSingle(D.Get(spec,"range")));
            }
            stage.EmergencyCandles(model);
            foreach(var renderer in model.GetComponentsInChildren<MeshRenderer>())
                foreach(var material in renderer.sharedMaterials)
                    if(material!=null&&material.shader.name=="AfterTheKnock/RoomMirror")
                    {stage.mirror=root.AddComponent<PlanarRoomMirror>();stage.mirror.Configure(stage.Eye,renderer,V(D.Get(stage.layout,"mirrorNormal")));break;}
            HorrorCameraEffect.InstallRoom(stage.Eye,stage.CameraExposure);
            stage.InstallDutyBoard();stage.pointerMaterial=new Material(Resources.Load<Shader>("Shaders/RoomPointer"));stage.Resize();return stage;
        }
        float CameraExposure()
        {
            bool night=state!=null&&(D.I(state,"minute")>=1200||D.I(state,"minute")<420);
            float exposure=0;foreach(var pair in lightLevels)
            {
                var light=pair.Key;if(light==null||!light.enabled||!light.gameObject.activeInHierarchy)continue;
                // Fixed room cameras sit outside the furnished aisle: the room's light,
                // rather than irradiance at that camera position, determines visibility.
                float weight=light.name=="Cold light through window"?(night?.12f:1):light.name=="Soft reflected room light"?.25f:.5f;
                exposure+=light.intensity*weight;
            }
            return exposure;
        }
        void Light(string name,Vector3 position,Color color,float intensity,float range)
        {
            if(name=="Bedroom chandelier")name="Bedroom candle chandelier";
            if(name=="Bedroom bedside lamp")position=new Vector3(0,1.00f,.38f);
            // The authored pendant point sits inside its closed shade; place its
            // source below the rim so the kitchen table receives the warm light.
            if(name=="Kitchen enamel pendant")position.y-=.12f;
            var o=new GameObject(name);o.transform.SetParent(transform,false);o.transform.localPosition=position;o.layer=StageLayer;
            bool window=name=="Cold light through window",bounce=name=="Soft reflected room light";
            // Warm practicals illuminate their work area; exterior and reflected light retain neutral detail.
            color=window?new Color(.62f,.74f,.91f):bounce?new Color(.74f,.79f,.84f):Color.Lerp(color,new Color(1f,.84f,.65f),.48f);
            if(!window&&!bounce)intensity*=1.3f;
            var light=o.AddComponent<Light>();light.type=LightType.Point;light.color=color;light.intensity=intensity;light.range=range;light.cullingMask=(1<<StageLayer)|(1<<28);light.shadows=LightShadows.Soft;
            light.shadowBias=.025f;light.shadowNormalBias=.055f;light.shadowNearPlane=.05f;
            lightLevels[light]=light.intensity;light.shadowResolution=UnityEngine.Rendering.LightShadowResolution.High;light.shadowCustomResolution=2048;
            if(name=="Soft reflected room light"||name=="Cold light through window"||name.Contains("secondary")||name.Contains("candle")||name.Contains("task"))light.shadows=LightShadows.None;
            if(!bounce&&!name.Contains("secondary")&&!name.Contains("task")&&!name.Contains("candle"))lightDust.Add(AtmosphericLightDust.Install(light,window?new Vector3(2.0f,1.8f,2.2f):new Vector3(1.5f,1.4f,2.0f)));
            foreach(var renderer in GetComponentsInChildren<MeshRenderer>())
            {var fixture=renderer.name.Replace('_',' ');if(fixture.StartsWith("Bedroom ribbed bedside lamp")||fixture.StartsWith("Bedroom candle chandelier")||fixture.StartsWith("Clinic wall lantern")||fixture.StartsWith("Pantry suspended oil lantern")||fixture.StartsWith("Cellar suspended oil lantern")||fixture.StartsWith("Kitchen green enamel pendant"))renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;}
        }
        void EmergencyCandles(GameObject model)
        {
            Vector3 p=RoomId=="bedroom"?new Vector3(-.23f,.715f,.38f):RoomId=="kitchen"?new Vector3(.52f,.815f,2.7f):RoomId=="infirmary"?new Vector3(-1.68f,.855f,2.47f):RoomId=="storage"?new Vector3(-.9f,.02f,1.3f):new Vector3(0,.02f,1.5f);
            var prefab=Resources.Load<GameObject>("Environment/Candleholders/Holder01");
            if(prefab==null)throw new InvalidOperationException("Import original Poly Haven candleholders with CandleholderImport.Prepare.");
            for(int i=0;i<2;i++)
            {
                var holder=Instantiate(prefab,transform,false);holder.name="Reserve original brass candleholder "+i;
                holder.transform.localPosition=p+new Vector3(i*.11f,0,0);holder.transform.localScale=Vector3.one*(i==0?.70f:.56f);
                foreach(var child in holder.GetComponentsInChildren<Transform>())child.gameObject.layer=StageLayer;
                CandleFlameMotion.Install(holder);
            }
            Light("Reserve candle pool",p+new Vector3(.055f,.265f,-.04f),new Color(1,.79f,.46f),.65f,3.5f);
        }
        void Resize()
        {
            int width=Mathf.Max(640,Screen.width),height=Mathf.Max(400,Screen.height);
            if(Texture!=null&&Texture.width==width&&Texture.height==height)return;
            if(Texture!=null){Eye.targetTexture=null;Texture.Release();Dispose(Texture);}
            Texture=new RenderTexture(width,height,24,RenderTextureFormat.ARGB32){name="Room view: "+RoomId,antiAliasing=1};Texture.Create();Eye.targetTexture=Texture;Eye.aspect=(float)width/height;surface.texture=Texture;
        }
        public void RegisterHotspot(RectTransform rect,string label)
        {
            var points=D.Map(D.Get(layout,"hotspots"));object authored=D.Get(points,label);
            if(authored==null)authored=D.Get(points,"Инструменты");
            if(authored==null)throw new InvalidOperationException("Missing authored object action: "+RoomId+"/"+label);
            var point=V(authored);hotspots[rect]=point;Project(rect,point);RegisterPhysicalObject(label,point);
        }
        public void RegisterObject(string label)
        {
            var points=D.Map(D.Get(layout,"hotspots"));object authored=D.Get(points,label)??D.Get(points,"Инструменты");
            if(authored==null)throw new InvalidOperationException("Missing authored object action: "+RoomId+"/"+label);
            RegisterPhysicalObject(label,V(authored));
        }
        void Project(RectTransform rect,Vector3 position)
        {
            var p=Eye.WorldToViewportPoint(transform.TransformPoint(position));rect.gameObject.SetActive(p.z>0);if(p.z<=0)return;
            var parent=rect.parent as RectTransform;float width=Mathf.Max(1,parent.rect.width),height=Mathf.Max(1,parent.rect.height);
            rect.sizeDelta=new Vector2(190,66)*GamePreferences.TextScale;
            float x=Mathf.Min(.49f,(rect.sizeDelta.x*.5f+16)/width),y=Mathf.Min(.49f,(rect.sizeDelta.y*.5f+16)/height);
            float upper=Mathf.Min(1-y,.84f),lower=Mathf.Min(upper,Mathf.Max(y,Mathf.Max(.29f,(readingBoundary+rect.sizeDelta.y*.5f+12)/height)));
            rect.anchorMin=rect.anchorMax=new Vector2(Mathf.Clamp(p.x,x,1-x),Mathf.Clamp(p.y,lower,upper));rect.anchoredPosition=Vector2.zero;
        }
        public void ReserveReadingArea(float canvasBottom)
        {readingBoundary=canvasBottom;foreach(var hotspot in hotspots)if(hotspot.Key!=null)Project(hotspot.Key,hotspot.Value);ResolveHotspotOverlaps();}
        void ResolveHotspotOverlaps()
        {
            placedHotspots.Clear();
            foreach(var hotspot in hotspots)
            {
                var rect=hotspot.Key;if(rect==null||!rect.gameObject.activeSelf)continue;var parent=rect.parent as RectTransform;
                float width=Mathf.Max(1,parent.rect.width),height=Mathf.Max(1,parent.rect.height),w=rect.sizeDelta.x/width,h=rect.sizeDelta.y/height;
                float left=w*.5f+16/width,right=1-left,upper=Mathf.Min(1-h*.5f-16/height,.84f),lower=Mathf.Min(upper,Mathf.Max(.29f,(readingBoundary+rect.sizeDelta.y*.5f+12)/height));
                Vector2 origin=rect.anchorMin,best=origin;float distance=float.PositiveInfinity;Rect bestArea=new Rect(origin.x-w*.5f,origin.y-h*.5f,w,h);
                for(int x=-3;x<=3;x++)for(int y=-3;y<=3;y++)
                {
                    var point=new Vector2(Mathf.Clamp(origin.x+x*(w+8/width),left,right),Mathf.Clamp(origin.y+y*(h+8/height),lower,upper));
                    var area=new Rect(point.x-w*.5f,point.y-h*.5f,w,h);bool overlaps=false;foreach(var previous in placedHotspots)if(area.Overlaps(previous)){overlaps=true;break;}if(overlaps)continue;
                    float candidate=(point.x-origin.x)*(point.x-origin.x)*width*width+(point.y-origin.y)*(point.y-origin.y)*height*height;
                    if(candidate<distance){distance=candidate;best=point;bestArea=area;}
                }
                if(float.IsPositiveInfinity(distance)){PackHotspots();return;}
                rect.anchorMin=rect.anchorMax=best;placedHotspots.Add(bestArea);
            }
        }
        void PackHotspots()
        {
            int index=0;
            foreach(var hotspot in hotspots)
            {
                var rect=hotspot.Key;if(rect==null||!rect.gameObject.activeSelf)continue;var parent=rect.parent as RectTransform;
                float width=parent.rect.width,height=parent.rect.height,w=rect.sizeDelta.x,h=rect.sizeDelta.y;int columns=Mathf.Max(1,Mathf.FloorToInt((width-24)/(w+8)));
                float left=(w*.5f+16)/width,right=1-left,upper=Mathf.Min(1-(h*.5f+16)/height,.84f),lower=Mathf.Min(upper,Mathf.Max(.29f,(readingBoundary+h*.5f+12)/height));
                rect.anchorMin=rect.anchorMax=new Vector2(columns==1?.5f:Mathf.Lerp(left,right,(float)(index%columns)/(columns-1)),Mathf.Clamp(lower+(index/columns)*(h+8)/height,lower,upper));index++;
            }
        }
        public void AddResident(Image image,string id,int index,int count,string characterId=null)
        {
            InvalidatePicking();
            string appearance=characterId??id;
            image.material=pointerMaterial;
            // Residents occupy the clear foreground aisle; furniture behind and in front
            // is resolved by the same depth buffer as the character cutout.
            float x=count==1?.52f:Mathf.Lerp(-1.30f,1.30f,(float)index/Mathf.Max(1,count-1));
            float height=1.77f*CharacterArtwork.RoomHeight(appearance);
            // A wider view for a large group retains body proportions rather than shortening people.
            if(count>5){Eye.fieldOfView=54;x=Mathf.Lerp(-2.6f,2.6f,(float)index/Mathf.Max(1,count-1));}
            float depth=Mathf.Min(Convert.ToSingle(D.Get(layout,"residentZ")),Eye.transform.localPosition.z-3.4f);
            if(RoomId=="kitchen"&&appearance=="lev"){x=-1.2f;depth=2.70f;}
            var slots=D.List(D.Get(layout,"slots"));var slot=state==null?null:slots.ConvertAll(D.Map).Find(s=>D.S(s,"id")==D.S(ModernizationSystem.Entity(state,id),"room_slot"));
            if(slot==null&&index<slots.Count)slot=D.Map(slots[index]);if(slot!=null){var position=V(D.Get(slot,"position"));x=position.x;depth=position.z;}
            var o=new GameObject("3D resident: "+id);o.transform.SetParent(transform,false);o.layer=StageLayer;o.transform.localPosition=new Vector3(x,0,depth);
            var config=Resources.Load<TextAsset>("Environment/Characters/representations");
            var definition=config==null?new Dictionary<string,object>():D.Map(D.Get(D.Map(Json.Parse(config.text)),appearance));
            var prefab=Resources.Load<GameObject>(D.S(definition,"model","Environment/Characters/"+appearance));
            if(prefab!=null)
            {
                var model=Instantiate(prefab,o.transform);foreach(var child in model.GetComponentsInChildren<Transform>())child.gameObject.layer=StageLayer;
                if(appearance=="lev")
                {
                    var glow=new GameObject("Lantern warm light");glow.transform.SetParent(o.transform,false);glow.transform.localPosition=new Vector3(.38f,.54f,.16f);
                    var light=glow.AddComponent<Light>();light.type=LightType.Point;light.color=new Color(1,.59f,.24f);light.intensity=.85f;light.range=2.4f;light.cullingMask=1<<StageLayer;
                }
                float modelHeight=(float)D.F(definition,"height",1.86f);
                var resident3D=o.AddComponent<RoomResident>();resident3D.ConfigureModel(this,image,modelHeight);resident3D.Id=id;residents.Add(resident3D);residentById[id]=resident3D;
                var collider=o.AddComponent<BoxCollider>();collider.center=new Vector3(0,modelHeight*.5f,0);collider.size=new Vector3(.7f,modelHeight,.55f);
                var motion=model.AddComponent<RoomCharacterMotion>();motion.Configure(model.transform,(slot==null?180:(float)D.F(slot,"yaw",180))+(float)D.F(definition,"yaw_offset",-180));return;
            }
            var sprite=o.AddComponent<SpriteRenderer>();sprite.sprite=image.sprite;sprite.sharedMaterial=new Material(Resources.Load<Shader>("Shaders/RoomResident"));
            var resident=o.AddComponent<RoomResident>();resident.Configure(this,image,sprite,height);resident.Id=id;residents.Add(resident);residentById[id]=resident;
            var spriteCollider=o.AddComponent<BoxCollider>();spriteCollider.size=new Vector3(image.sprite.bounds.size.x*.75f,image.sprite.bounds.size.y,.08f);
        }
        public void SetState(Dictionary<string,object> gameState)
        {
            state=gameState;float influence=(float)D.F(C.M(state,"horror_state"),"pressure")/100f;bool night=D.I(state,"minute")>=1200||D.I(state,"minute")<420;float brightness=Mathf.Lerp(.65f,1.35f,GamePreferences.Get("image_brightness",.5f));
            bool moon=WindowDayCycle.MoonVisible(D.I(state,"day"),D.S(C.M(state,"weather"),"id"));
            foreach(var window in windows)window.SetDaylight(night?0:1,moon,D.S(C.M(state,"weather"),"id"));
            if(consequences!=null)consequences.SetState(state);
            SetAlarmClockState(state);
            bool powered=FirstDaysSystem.PowerOn(state)&&D.F(state,"generator")>10&&D.F(C.M(state,"resources"),"fuel")>0;
            string route=D.S(C.M(state,"flags"),"power_route","corridor");
            float electric=powered?(RoomId=="infirmary"&&route=="infirmary"?1.45f:route=="corridor"?.62f:.28f):0;
            if(D.B(C.M(state,"flags"),"manual_cycle")&&!D.B(C.M(state,"flags"),"electric_lights_on",true))electric=0;
            var switchTarget=ObjectTarget("Выключатель");if(switchTarget!=null){var rocker=switchTarget.transform.Find("Bedside ivory rocker");if(rocker!=null)rocker.localRotation=Quaternion.Euler(0,0,D.B(C.M(state,"flags"),"electric_lights_on",true)?8:-8);}
            foreach(var pair in lightLevels)if(pair.Key!=null)
            {
                string name=pair.Key.name;
                bool window=name=="Cold light through window",bounce=name=="Soft reflected room light";
                float scale=bounce?.18f*(night?Mathf.Max(.18f,electric):1):window?(night?(moon?.035f:0):.95f):name.Contains("candle")||name.Contains("oil lantern")?1:electric;
                if(window)pair.Key.color=night?new Color(.38f,.50f,.72f):new Color(.62f,.74f,.91f);
                else if(bounce)pair.Key.color=night?new Color(.55f,.60f,.68f):new Color(.74f,.79f,.84f);
                pair.Key.intensity=pair.Value*scale*brightness*(1-influence*.18f);
            }
            foreach(var dust in lightDust)if(dust!=null)dust.SetPower(powered);
            foreach(var motion in GetComponentsInChildren<RoomCharacterMotion>())motion.Threat=influence;
            foreach(var prop in stockProps)if(prop!=null)prop.enabled=D.F(C.M(state,"resources"),"food")>5;
            if(dampTrace==null){dampTrace=GameObject.CreatePrimitive(PrimitiveType.Cube);dampTrace.name="Crisis / wet trace";dampTrace.transform.SetParent(transform,false);dampTrace.layer=StageLayer;dampTrace.transform.localPosition=new Vector3(0,.007f,1.9f);dampTrace.transform.localScale=new Vector3(.8f,.005f,1.35f);dampMaterial=new Material(Resources.Load<Material>("Materials/ShelterStandard"));dampMaterial.color=new Color(.10f,.16f,.12f);dampMaterial.SetFloat("_Glossiness",.68f);dampTrace.GetComponent<Renderer>().material=dampMaterial;if(!TimeCycleSystem.Enabled(state))Dispose(dampTrace.GetComponent<Collider>());}
            dampTrace.SetActive(TimeCycleSystem.Enabled(state)?D.B(C.M(state,"flags"),"room_damp")||D.F(C.M(state,"flags"),"house_condition",100)<100:D.F(state,"generator")<20||influence>.45f);
        }
        public void SetSpeaker(string id,bool talking){foreach(var resident in residents)if(resident!=null){var motion=resident.GetComponentInChildren<RoomCharacterMotion>();if(motion!=null)motion.Talking=talking&&resident.Id==id;}}
        public void SetResidentHover(string id,bool hovered){if(residentById.TryGetValue(id,out var resident)&&resident!=null)resident.SetHover(hovered);}
        public void SwitchView()
        {
            var views=D.List(D.Get(layout,"views"));if(views.Count<2)return;currentView=(currentView+1)%views.Count;var view=D.Map(views[currentView]);Eye.transform.localPosition=V(D.Get(view,"camera"));Eye.transform.LookAt(transform.TransformPoint(V(D.Get(view,"target"))));
            foreach(var pair in hotspots)Project(pair.Key,pair.Value);ResolveHotspotOverlaps();foreach(var resident in residents)resident.Sync();
        }
        public bool CanInteract(string id,Vector2 screenPoint,Camera eventCamera=null)
        {
            if(!residentById.TryGetValue(id,out var resident)||resident==null)return false;
            if(PointerRay(screenPoint,eventCamera,out var ray)&&RaycastVisible(ray,out var hit))return hit.collider.GetComponentInParent<RoomResident>()==resident;
            return false;
        }
        public void ClearResidents()
        {InvalidatePicking();foreach(var resident in residents)if(resident!=null)Dispose(resident.gameObject);residents.Clear();residentById.Clear();Eye.fieldOfView=baseFov;}
        void LateUpdate()
        {
            Resize();foreach(var pair in hotspots)if(pair.Key!=null)Project(pair.Key,pair.Value);ResolveHotspotOverlaps();
            foreach(var resident in residents)if(resident!=null)resident.Sync();
        }
        public void Release()
        {if(Eye!=null){Eye.enabled=false;Eye.targetTexture=null;}if(Texture!=null){Texture.Release();Dispose(Texture);Texture=null;}if(surface!=null)surface.texture=null;gameObject.SetActive(false);Dispose(gameObject);}
        void OnDestroy(){ReleaseDutyBoardMaterials();if(Texture!=null){Texture.Release();Dispose(Texture);}if(pointerMaterial!=null)Dispose(pointerMaterial);if(dampMaterial!=null)Dispose(dampMaterial);}
        public static void Dispose(UnityEngine.Object o){if(Application.isPlaying)Destroy(o);else DestroyImmediate(o);}
    }
    public sealed partial class RoomResident : MonoBehaviour
    {
        public string Id;
        RoomStage stage;Image source;SpriteRenderer visual;ObjectContour contour;float height;Vector3 origin;Vector2 baseSize;
        public void Configure(RoomStage owner,Image image,SpriteRenderer renderer,float bodyHeight)
        {stage=owner;source=image;visual=renderer;height=bodyHeight;origin=transform.localPosition;Sync();}
        public void ConfigureModel(RoomStage owner,Image image,float bodyHeight)
        {stage=owner;source=image;height=bodyHeight;origin=transform.localPosition;InitializePicking();contour=ObjectContour.Install(transform);Sync();}
        public void SetHover(bool value){contour?.SetHover(value);if(visual!=null)visual.sharedMaterial.SetFloat("_Hover",value?1:0);}
        public void Sync()
        {
            if(source==null||source.sprite==null)return;
            if(visual==null)
            {
                if(ProjectModelPicking()){transform.localPosition=origin;return;}
                var bottom3D=stage.Eye.WorldToViewportPoint(stage.transform.TransformPoint(origin));var top3D=stage.Eye.WorldToViewportPoint(stage.transform.TransformPoint(origin+Vector3.up*height));
                var target=source.rectTransform;var panel=(RectTransform)target.parent;float pixels=(top3D.y-bottom3D.y)*panel.rect.height;
                target.anchorMin=target.anchorMax=new Vector2(bottom3D.x,(bottom3D.y+top3D.y)*.5f);target.sizeDelta=new Vector2(pixels*.46f,pixels);
                transform.localPosition=origin;return;
            }
            visual.sprite=source.sprite;visual.sharedMaterial.color=source.color;
            var bounds=source.sprite.bounds;float factor=height/bounds.size.y;transform.localScale=Vector3.one*factor;
            transform.rotation=stage.Eye.transform.rotation;transform.localPosition=origin+Vector3.up*height*.5f;
            // Existing portrait motion drives the actual 3D cutout as well as its click target.
            transform.localPosition+=new Vector3(source.rectTransform.anchoredPosition.x*.0015f,source.rectTransform.anchoredPosition.y*.0015f,0);
            stage.ProjectResidentBounds(visual.bounds,source.rectTransform,(RectTransform)source.rectTransform.parent);
        }
        void OnDestroy(){ReleasePicking();if(visual!=null&&visual.sharedMaterial!=null)RoomStage.Dispose(visual.sharedMaterial);}
    }
}
