using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace AfterTheKnock
{
    public sealed partial class CorridorWorld : MonoBehaviour
    {
        public Camera Eye { get; private set; }
        public Light MainLamp { get; private set; }
        public CorridorLighting Lighting { get; private set; }
        public BasementWorld Basement {get;private set;}
        public ThermometerMechanism Thermometer {get;private set;}
        public CharacterController Controller { get; private set; }
        public Dictionary<string, ShelterPoint> Points { get; } = new Dictionary<string, ShelterPoint>();
        public bool InputEnabled { get; private set; }
        public bool DoorMoving { get; private set; }
        public string HoverName { get; private set; } = "";
        public Action<string> PreviewInteraction;
        public int DoorCount => doors.Count;
        readonly List<Material> windowMaterials = new List<Material>();
        ClockHands clockHands;
        readonly Dictionary<string,CorridorDoor> doors = new Dictionary<string,CorridorDoor>();
        readonly Dictionary<string,string> names = new Dictionary<string,string> {
            {"kitchen","Кухня"},{"bedroom","Спальня"},{"infirmary","Лазарет"},{"storage","Кладовая"},
            {"door","Входная дверь"},{"window","Окно"},{"clock","Часы"},{"radio","Радио"},
            {"thermometer","Термометр"},{"map","Карта вылазки"},{"generator","Генератор"},
            {"basement_switch","Выключатель лампочки"},{"basement_tools","Ящик с инструментами"},{"basement_wrench","Гаечный ключ"},{"pump","Цистерна и насос"},{"basement_hatch","Технический лаз"},
            {"basement_cabinet","Старый шкаф"},
            {"journal","Журнал"},{"music","Проигрыватель"},{"mirror","Зеркало"},{"rats","Следы"},{"neighbor","Окно на дом Егора"}
        };
        Action<string> interact, roomReady;
        Transform body, spawn;
        float yaw=180, pitch, gravity, stepPhase;
        AudioSource doorSound, steps;
        AmbientAudio ambientAudio;
        Material wood, plaster, paper, metal, dark;
        Font labelFont;
        public void SetAmbientAudio(AmbientAudio audio) { ambientAudio=audio;audio?.SetAcousticListener(Eye.transform); }

        public static CorridorWorld Build(Transform parent, Font font, Action<string> onInteract, Action<string> onRoomReady)
        {
            var root=new GameObject("Walkable corridor"); root.transform.SetParent(parent,false);
            var world=root.AddComponent<CorridorWorld>();world.labelFont=font;world.interact=onInteract;world.roomReady=onRoomReady;
            world.CreateWorld();PolyHavenProps.Install(world.transform,"corridor",0);ReadyEnvironmentProps.InstallCorridor(world);world.Lighting=CorridorLighting.Install(world);world.Basement=BasementWorld.Build(world);StairApproachLighting.Install(world);HorrorCameraEffect.Install(world.Eye,world);world.SetInputEnabled(false);return world;
        }

        void CreateWorld()
        {
            RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight=new Color(.25f,.30f,.24f)*.22f;
            RenderSettings.fog=true;RenderSettings.fogColor=new Color(.095f,.098f,.079f);
            RenderSettings.fogMode=FogMode.Exponential;RenderSettings.fogDensity=.026f;
            paper=ShelterSurfaceMaterials.Create("wallpaper",new Color(.88f,.89f,.84f),.46f);
            wood=ShelterSurfaceMaterials.Create("joinery",new Color(.57f,.45f,.31f),.65f);
            plaster=ShelterSurfaceMaterials.Create("paint",new Color(.83f,.83f,.75f),.55f);
            metal=Mat("Aged brass",new Color(.32f,.25f,.13f));
            dark=Mat("Shadow",new Color(.028f,.029f,.022f));
            var prefab=Resources.Load<GameObject>("Environment/Corridor");
            if(prefab!=null)
            {
                var custom=Instantiate(prefab,transform);custom.name="Custom corridor";spawn=custom.transform.Find("PlayerSpawn");
                foreach(var point in custom.GetComponentsInChildren<ShelterPoint>())Points[point.Id]=point;
                foreach(var door in custom.GetComponentsInChildren<CorridorDoor>())
                {if(door.Hinge==null)door.Hinge=door.transform;door.ClosedRotation=door.Hinge.localRotation;doors[door.RoomId]=door;}
            }
            else if(Resources.Load<GameObject>("Environment/ReferenceCorridor/Architecture")!=null&&
                Resources.Load<GameObject>("Environment/ReferenceCorridor/Door")!=null&&
                Resources.Load<GameObject>("Environment/ReferenceCorridor/Lantern")!=null)BuildReferenceManor();
            else BuildManor();
            var player=new GameObject("First person body");player.transform.SetParent(transform,false);body=player.transform;
            body.position=spawn!=null?spawn.position:new Vector3(0,.06f,1.8f);yaw=spawn!=null?spawn.eulerAngles.y:180;body.rotation=Quaternion.Euler(0,yaw,0);
            Controller=player.AddComponent<CharacterController>();Controller.height=1.76f;Controller.radius=.23f;
            Controller.center=new Vector3(0,.88f,0);Controller.skinWidth=.025f;Controller.stepOffset=.19f;Controller.slopeLimit=45;
            Controller.minMoveDistance=0;
            var cameraObject=new GameObject("Corridor camera");cameraObject.transform.SetParent(body,false);
            cameraObject.transform.localPosition=new Vector3(0,1.64f,0);Eye=cameraObject.AddComponent<Camera>();
            Eye.fieldOfView=66;Eye.nearClipPlane=.045f;Eye.farClipPlane=45;
            Eye.backgroundColor=new Color(.05f,.055f,.043f);Eye.clearFlags=CameraClearFlags.SolidColor;
            Eye.allowHDR=true;cameraObject.AddComponent<AudioListener>();
            doorSound=gameObject.AddComponent<AudioSource>();doorSound.playOnAwake=false;
            doorSound.clip=Resources.Load<AudioClip>("Audio/door_open");
            steps=gameObject.AddComponent<AudioSource>();steps.playOnAwake=false;steps.clip=Resources.Load<AudioClip>("Audio/footstep");steps.volume=.24f;
            if(MainLamp==null)MainLamp=LightAt("Hall lamp",new Vector3(0,2.62f,-2.3f),new Color(1,.72f,.40f),1.7f,7.5f);
            var silver=transform.Find("Зеркало surface");
            if(silver!=null)gameObject.AddComponent<PlanarRoomMirror>().Configure(Eye,silver.GetComponent<Renderer>(),silver.forward,~((1<<RoomStage.StageLayer)|(1<<28)));
        }

        void BuildManor()
        {
            // Large continuous surfaces with material-scale UVs, not a stack of blocks.
            Box("Solid floor",new Vector3(0,-.1f,-4),new Vector3(3.24f,.2f,14.2f),wood);
            var floor=ShelterSurfaceMaterials.Create("woodfloor",new Color(.88f,.82f,.73f),.48f);floor.SetFloat("_RoughnessScale",1.12f);
            Surface("Floorboards",new Vector3(0,.004f,-4),Quaternion.Euler(-90,0,0),new Vector2(3.1f,14),floor,new Vector2(1.65f,7));
            Box("Ceiling",new Vector3(0,3.04f,-4),new Vector3(3.25f,.15f,14.3f),plaster);
            Box("End wall",new Vector3(0,1.5f,-11),new Vector3(3.25f,3,.18f),plaster);
            foreach(float x in new[]{-1.26f,1.26f})Box("Rear wall",new Vector3(x,1.5f,3),new Vector3(.73f,3,.18f),plaster);
            Box("Basement doorway lintel",new Vector3(0,2.73f,3),new Vector3(1.80f,.55f,.18f),plaster);
            PaperWall(new Vector3(0,1.5f,-10.9f),Quaternion.identity,3.1f);
            foreach(float x in new[]{-1.26f,1.26f})PaperWall(new Vector3(x,1.5f,2.9f),Quaternion.Euler(0,180,0),.73f);
            WallSide(-1.57f,new[]{-1.7f,-6.2f});WallSide(1.57f,new[]{-2.5f,-7.2f});
            Surface("Woven runner",new Vector3(0,.012f,-4.1f),Quaternion.Euler(-90,0,0),new Vector2(1.2f,12.2f),Mat("Runner",Color.white,"rug"),Vector2.one);
            for(int side=-1;side<=1;side+=2)
            {
                Box("Cornice",new Vector3(side*1.45f,2.88f,-4),new Vector3(.16f,.12f,14),wood);
                Box("Skirting",new Vector3(side*1.47f,.085f,-4),new Vector3(.1f,.17f,14),wood);
                Box("Picture rail",new Vector3(side*1.49f,2.51f,-4),new Vector3(.055f,.065f,14),wood);
            }
            AddDoor("kitchen",-1,-1.7f);AddDoor("bedroom",-1,-6.2f);
            AddDoor("infirmary",1,-2.5f);AddDoor("storage",1,-7.2f);
            var entrance=Box("Entrance",new Vector3(0,1.16f,-10.86f),new Vector3(1.05f,2.32f,.10f),dark);Bind(entrance,"door");
            Surface("Entrance walnut",new Vector3(0,1.16f,-10.79f),Quaternion.identity,new Vector2(1.05f,2.32f),wood,Vector2.one);
            DoorFrame(new Vector3(0,0,-10.79f),Quaternion.identity);
            for(int i=0;i<3;i++)
            {
                float z=.15f-i*4.25f;
                Box("Lamp cable",new Vector3(0,2.85f,z),new Vector3(.025f,.22f,.025f),dark);
                var shade=GameObject.CreatePrimitive(PrimitiveType.Cylinder);shade.name="Milk-glass shade";shade.transform.SetParent(transform);
                shade.transform.position=new Vector3(0,2.65f,z);shade.transform.localScale=new Vector3(.30f,.055f,.30f);
                var glow=Mat("Frosted lamp",new Color(.72f,.62f,.42f));glow.EnableKeyword("_EMISSION");glow.SetColor("_EmissionColor",new Color(.65f,.40f,.16f));shade.GetComponent<Renderer>().sharedMaterial=glow;
                var light=LightAt("Tungsten pool",new Vector3(0,2.53f,z),new Color(.94f,.88f,.70f),1.22f,4.4f);if(i==0)MainLamp=light;
            }
            // Hall furnishings are small, functional and placed against the wall.
            Box("Console tabletop",new Vector3(-1.08f,.86f,-4.02f),new Vector3(.63f,.08f,1.25f),wood);
            for(int j=0;j<2;j++)Box("Console leg",new Vector3(-1.12f,.42f,-4.45f+j*.85f),new Vector3(.07f,.82f,.07f),wood);
            var radio=Box("Radio cabinet",new Vector3(-1.04f,1.09f,-4.03f),new Vector3(.27f,.39f,.65f),wood);Bind(radio,"radio");
            Surface("Radio front",new Vector3(-.888f,1.10f,-4.03f),Quaternion.Euler(0,90,0),new Vector2(.65f,.39f),Mat("Radio cloth",new Color(.69f,.65f,.48f),"radio"),Vector2.one);
            var notebook=Box("Field journal",new Vector3(-1.03f,.925f,-4.52f),new Vector3(.30f,.035f,.24f),Mat("Leather journal",new Color(.14f,.12f,.082f)));Bind(notebook,"journal");
            WallProp("map",1,new Vector3(1.46f,1.63f,-4.78f),new Vector2(.76f,.83f),"noticeboard",new Color(.57f,.49f,.34f));
            WallProp("window",-1,new Vector3(-1.46f,1.87f,.20f),new Vector2(1.0f,1.32f),"window",new Color(.34f,.41f,.36f));
            WindowGlazing("Окно surface");
            WallProp("neighbor",-1,new Vector3(-1.46f,1.85f,-10.02f),new Vector2(.89f,1.25f),"window",Color.white);
            WindowGlazing("Окно на дом Егора surface");
            LightAt("Window glow",new Vector3(-1.2f,2,.3f),new Color(.48f,.65f,.57f),1.10f,4.0f);
            BuildClock();
            InstallThermometer(new Vector3(1.45f,1.455f,1.1f));
            WallProp("mirror",-1,new Vector3(-1.46f,1.68f,-8.64f),new Vector2(.52f,.87f),null,new Color(.16f,.22f,.20f));
            MirrorGlazing();
            var scratches=Box("Scratched skirting",new Vector3(1.42f,.13f,-5.63f),new Vector3(.08f,.15f,.32f),dark);Bind(scratches,"rats");
        }

        void WallSide(float x,float[] gaps)
        {
            var boundaries=new List<float>{-11,3};foreach(float g in gaps){boundaries.Add(g-.57f);boundaries.Add(g+.57f);}boundaries.Sort();
            for(int i=0;i<boundaries.Count-1;i++)
            {
                float a=boundaries[i],b=boundaries[i+1],mid=(a+b)/2;bool gap=false;
                foreach(float g in gaps)if(Mathf.Abs(mid-g)<.58f)gap=true;
                if(!gap)
                {
                    Box("Structural wall",new Vector3(x,1.48f,mid),new Vector3(.19f,2.96f,b-a),plaster);
                    PaperWall(new Vector3(x-Mathf.Sign(x)*.10f,1.5f,mid),Quaternion.Euler(0,x<0?90:-90,0),b-a);
                }
                else Box("Door lintel",new Vector3(x,2.68f,mid),new Vector3(.19f,.56f,b-a),paper);
            }
            // Prevent walking into the unfinished 3D side rooms while a door opens.
            var barrier=new GameObject("Room transition boundary");barrier.transform.SetParent(transform);barrier.transform.position=new Vector3(x+Mathf.Sign(x)*.23f,1.4f,-4);
            var collider=barrier.AddComponent<BoxCollider>();collider.size=new Vector3(.12f,2.8f,14);
        }

        void PaperWall(Vector3 center,Quaternion rotation,float width)
        {
            Surface("Botanical wallpaper",center,rotation,new Vector2(width,3.0f),paper,Vector2.one);
        }

        void AddDoor(string id,int side,float z)
        {
            Quaternion orientation=Quaternion.Euler(0,side<0?90:-90,0);var center=new Vector3(side*1.48f,0,z);
            DoorFrame(center,orientation);
            var hingeObject=new GameObject("Door hinge: "+id);hingeObject.transform.SetParent(transform);hingeObject.transform.position=center+orientation*new Vector3(-.525f,0,0);hingeObject.transform.rotation=orientation;
            var door=hingeObject.AddComponent<CorridorDoor>();door.RoomId=id;door.Hinge=hingeObject.transform;door.OpenAngle=92;door.ClosedRotation=door.Hinge.localRotation;doors[id]=door;
            var leaf=Box("Door leaf: "+id,Vector3.zero,new Vector3(1.05f,2.30f,.064f),wood);leaf.transform.SetParent(door.Hinge,false);leaf.transform.localPosition=new Vector3(.525f,1.15f,0);Bind(leaf,id);
            var face=Surface("Walnut panels: "+id,Vector3.zero,Quaternion.identity,new Vector2(1.05f,2.3f),wood,Vector2.one);face.transform.SetParent(door.Hinge,false);face.transform.localPosition=new Vector3(.525f,1.15f,.034f);
            var preview=Surface("Beyond "+id,center+new Vector3(side*.10f,1.15f,0),orientation,new Vector2(1.04f,2.29f),RoomMaterial(id),Vector2.one);
            preview.GetComponent<Renderer>().receiveShadows=false;

        }

        void DoorFrame(Vector3 center,Quaternion orientation)
        {
            foreach(float x in new[]{-.60f,.60f}){var frame=Box("Door jamb",center+orientation*new Vector3(x,1.18f,.012f),new Vector3(.13f,2.43f,.16f),wood);frame.transform.rotation=orientation;}
            var top=Box("Door architrave",center+orientation*new Vector3(0,2.39f,.012f),new Vector3(1.33f,.16f,.16f),wood);top.transform.rotation=orientation;
        }

        void WallProp(string id,int side,Vector3 p,Vector2 size,string texture,Color tint)
        {
            var backing=Box(names[id],p,new Vector3(.08f,size.y+.07f,size.x+.07f),wood);Bind(backing,id);
            var material=Mat(id,tint,texture);
            if(id=="map"){material.mainTextureScale=new Vector2(-1,1);material.mainTextureOffset=Vector2.right;}
            Surface(names[id]+" surface",p+new Vector3(-side*.046f,0,0),Quaternion.Euler(0,side<0?90:-90,0),size,material,Vector2.one);
        }
        void Bind(GameObject o,string id){var point=o.GetComponent<ShelterPoint>()??o.AddComponent<ShelterPoint>();point.Id=id;Points[id]=point;}
        void InstallThermometer(Vector3 position)
        {Thermometer=ThermometerMechanism.Create(transform);Thermometer.transform.localPosition=position;Thermometer.transform.localRotation=Quaternion.Euler(0,-90,0);Bind(Thermometer.gameObject,"thermometer");}
        void MirrorGlazing()
        {
            var face=transform.Find("Зеркало surface");
            var material=new Material(Resources.Load<Shader>("Shaders/RoomMirror")){name="Live corridor silver"};
            face.GetComponent<Renderer>().sharedMaterial=material;
            face.GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        void WindowGlazing(string name)
        {
            var face=transform.Find(name);if(face==null)return;
            var shader=Resources.Load<Shader>("Shaders/WindowSurface")??Shader.Find("Unlit/Texture");
            var material=new Material(shader){name="Window glazing",mainTexture=Resources.Load<Texture2D>("Art/Textures/window")};
            material.SetTexture("_DayTex",Resources.Load<Texture2D>("Art/Textures/window_day"));material.SetTexture("_NightTex",Resources.Load<Texture2D>("Art/Textures/window_night"));
            face.GetComponent<Renderer>().sharedMaterial=material;face.GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            windowMaterials.Add(material);
        }
        void BuildClock()
        {
            var clock=GameObject.CreatePrimitive(PrimitiveType.Cylinder);clock.name="Hall clock";clock.transform.SetParent(transform);
            clock.transform.position=new Vector3(1.46f,2.13f,.4f);clock.transform.rotation=Quaternion.Euler(0,0,90);clock.transform.localScale=new Vector3(.56f,.034f,.56f);clock.GetComponent<Renderer>().sharedMaterial=wood;Bind(clock,"clock");
            var dialShader=Resources.Load<Shader>("Shaders/ClockCutout");if(dialShader==null)throw new System.InvalidOperationException("Missing clock cutout shader");
            var dialMaterial=new Material(dialShader){name="Clock dial",color=Color.white,mainTexture=Resources.Load<Texture2D>("Art/Textures/clock")};dialMaterial.SetFloat("_Cutoff",.1f);dialMaterial.renderQueue=2450;
            // This wall surface's local X points left when viewed from the hall.
            dialMaterial.mainTextureScale=new Vector2(-1,1);dialMaterial.mainTextureOffset=Vector2.right;
            var dial=Surface("Detailed clock dial",new Vector3(1.42f,2.13f,.4f),Quaternion.Euler(0,-90,0),new Vector2(.58f,.58f),dialMaterial,Vector2.one);
            clockHands=dial.AddComponent<ClockHands>();clockHands.Build(dark,metal);clockHands.SetTime(480);
        }
        public void SetClockTime(int minute){if(clockHands!=null)clockHands.SetTime(minute);}
        public void PlaySwitchSound(){ambientAudio?.PlayEnvironment("switch",.65f);}
        public void PlayBasementCreak(Vector3 at){ambientAudio?.PlayCreakAt(at,.8f);}
        public void PlacePlayer(Vector3 feet,float heading,float tilt=0)
        {Controller.enabled=false;body.position=feet;yaw=heading;pitch=tilt;gravity=0;body.rotation=Quaternion.Euler(0,yaw,0);Eye.transform.localRotation=Quaternion.Euler(pitch,0,0);Controller.enabled=true;Physics.SyncTransforms();}
        public void GoToBasementStairs(){PlacePlayer(new Vector3(0,.06f,2.4f),0);}
        void Label(string text,Vector3 p,Quaternion rotation)
        {
            var go=new GameObject("Room name");go.transform.SetParent(transform);go.transform.position=p;go.transform.rotation=rotation*Quaternion.Euler(0,180,0);go.transform.localScale=Vector3.one*.008f;
            var label=go.AddComponent<TextMesh>();label.font=labelFont;label.text=text.ToUpperInvariant();label.fontSize=40;label.characterSize=1;label.anchor=TextAnchor.MiddleCenter;label.color=new Color(.75f,.67f,.49f);go.GetComponent<MeshRenderer>().sharedMaterial=labelFont.material;
        }
        Material RoomMaterial(string id)
        {
            var material=Mat("Room beyond "+id,Color.white);var texture=Resources.Load<Texture2D>("Art/RoomPreviews/"+id);material.mainTexture=texture;
            if(texture!=null){float crop=(1.04f/2.29f)/((float)texture.width/texture.height);material.mainTextureScale=new Vector2(crop,1);material.mainTextureOffset=new Vector2((1-crop)*.5f,0);}
            return material;
        }
        Material Mat(string name,Color color,string texture=null)
        {
            var material=new Material(Shader.Find("Standard")){name=name,color=color};material.SetFloat("_Glossiness",.08f);
            if(texture!=null){material.mainTexture=Resources.Load<Texture2D>("Art/Textures/"+texture);if(material.mainTexture!=null)material.mainTexture.wrapMode=texture=="wallpaper"||texture=="woodfloor"?TextureWrapMode.Repeat:TextureWrapMode.Clamp;}
            return material;
        }
        GameObject Box(string name,Vector3 p,Vector3 size,Material material)
        {var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name=name;go.transform.SetParent(transform);go.transform.position=p;go.transform.localScale=size;go.GetComponent<Renderer>().sharedMaterial=material;return go;}
        GameObject Surface(string name,Vector3 p,Quaternion rotation,Vector2 size,Material material,Vector2 uvScale)
        {
            var go=new GameObject(name);go.transform.SetParent(transform);go.transform.position=p;go.transform.rotation=rotation;
            var mesh=new Mesh{name=name};float w=size.x/2,h=size.y/2;
            mesh.vertices=new[]{new Vector3(-w,-h,0),new Vector3(w,-h,0),new Vector3(w,h,0),new Vector3(-w,h,0)};
            mesh.triangles=new[]{0,1,2,0,2,3};mesh.uv=new[]{Vector2.zero,new Vector2(uvScale.x,0),uvScale,new Vector2(0,uvScale.y)};mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();
            go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterial=material;return go;
        }
        Light LightAt(string name,Vector3 p,Color color,float strength,float range)
        {var go=new GameObject(name);go.transform.SetParent(transform);go.transform.position=p;var light=go.AddComponent<Light>();light.type=LightType.Point;light.color=color;light.intensity=strength;light.range=range;light.shadows=LightShadows.Soft;return light;}

        public void SetInputEnabled(bool enabled)
        {
            InputEnabled=enabled&&!DoorMoving;
            if(enabled&&!DoorMoving)foreach(var door in doors.Values)door.Hinge.localRotation=door.ClosedRotation;
            if(Application.isPlaying){Cursor.lockState=InputEnabled?CursorLockMode.Locked:CursorLockMode.None;Cursor.visible=!InputEnabled;}
        }
        public float DoorAngle(string roomId){return doors.TryGetValue(roomId,out var door)?Quaternion.Angle(door.ClosedRotation,door.Hinge.localRotation):0;}
        public void BeginDoor(string roomId)
        {if(DoorMoving)return;if(doors.ContainsKey(roomId))StartCoroutine(TesterPresentationPause.Run(this,OpenDoor(roomId)));else{Debug.LogWarning("Missing corridor hinge for room: "+roomId);roomReady?.Invoke(roomId);}}
        IEnumerator OpenDoor(string id)
        {
            DoorMoving=true;SetInputEnabled(false);var door=doors[id];float elapsed=0;
            if(ambientAudio!=null)ambientAudio.PlayDoor(true);else if(doorSound.clip!=null)doorSound.Play();
            while(elapsed<.72f){elapsed+=Time.unscaledDeltaTime;float t=Mathf.SmoothStep(0,1,Mathf.Clamp01(elapsed/.72f));door.Hinge.localRotation=door.ClosedRotation*Quaternion.Euler(0,door.OpenAngle*t,0);yield return null;}
            door.Hinge.localRotation=door.ClosedRotation*Quaternion.Euler(0,door.OpenAngle,0);
            yield return new WaitForSecondsRealtime(.16f);DoorMoving=false;roomReady?.Invoke(id);
        }
        public void FocusDoorForCapture(string id)
        {
            if(!doors.TryGetValue(id,out var door))return;Controller.enabled=false;
            Vector3 center=door.Hinge.position+door.ClosedRotation*Vector3.right*.525f;
            body.position=new Vector3(0,.06f,center.z+.08f);
            yaw=center.x>0?90:270;pitch=0;body.rotation=Quaternion.Euler(0,yaw,0);Eye.transform.localRotation=Quaternion.identity;Controller.enabled=true;Physics.SyncTransforms();
        }
        public void FocusPointForCapture(string id)
        {
            if(!Points.TryGetValue(id,out var point))return;
            Physics.SyncTransforms();
            if(id=="generator"){PlacePlayer(new Vector3(3.25f,BasementWorld.Floor+.04f,10.55f),-63,14);return;}
            if(id=="pump")
            {
                var pumpAt=new Vector3(1.05f,BasementWorld.Floor+.04f,13.0f);var pumpShape=point.GetComponent<Collider>();var pumpBounds=pumpShape!=null?pumpShape.bounds:new Bounds(point.transform.position,Vector3.one*.2f);
                if(point.VisualRoot!=null)foreach(var shape in point.VisualRoot.GetComponentsInChildren<Collider>())if(shape.enabled){pumpBounds=shape.bounds;break;}
                var pumpTarget=pumpBounds.center;
                for(int sample=0;sample<25;sample++)
                {
                    var candidate=pumpBounds.center+new Vector3((sample%5-2)*pumpBounds.extents.x*.3f,(sample/5-2)*pumpBounds.extents.y*.3f,0);
                    var visible=PickPoint(new Ray(pumpAt+Vector3.up*1.64f,candidate-(pumpAt+Vector3.up*1.64f)));
                    if(visible!=null&&visible.Id=="pump"){pumpTarget=candidate;break;}
                }
                var pumpDirection=pumpTarget-(pumpAt+Vector3.up*1.64f);PlacePlayer(pumpAt,Mathf.Atan2(pumpDirection.x,pumpDirection.z)*Mathf.Rad2Deg,-Mathf.Atan2(pumpDirection.y,new Vector2(pumpDirection.x,pumpDirection.z).magnitude)*Mathf.Rad2Deg);return;
            }
            if(id=="main_breaker"&&MainBreaker!=null){var at=MainBreaker.transform.TransformPoint(new Vector3(0,.92f,0));at.y=.06f;var direction=point.transform.position-(at+Vector3.up*1.64f);PlacePlayer(at,Mathf.Atan2(direction.x,direction.z)*Mathf.Rad2Deg,-Mathf.Atan2(direction.y,new Vector2(direction.x,direction.z).magnitude)*Mathf.Rad2Deg);return;}
            var targetShape=point.GetComponent<Collider>();Vector3 target=targetShape!=null&&targetShape.enabled?targetShape.bounds.center:point.transform.position;
            if(point.VisualRoot!=null){bool found=false;var bounds=new Bounds();foreach(var renderer in point.VisualRoot.GetComponentsInChildren<Renderer>())if(renderer.enabled){if(!found){bounds=renderer.bounds;found=true;}else bounds.Encapsulate(renderer.bounds);}if(found)target=bounds.center;}
            float side=Mathf.Sign(target.x);Controller.enabled=false;
            if(id=="door"){body.position=new Vector3(target.x,.06f,target.z+2.6f);yaw=180;body.rotation=Quaternion.Euler(0,yaw,0);pitch=6;Eye.transform.localRotation=Quaternion.Euler(pitch,0,0);Controller.enabled=true;Physics.SyncTransforms();return;}
            body.position=new Vector3(target.x-side*1.14f,point.transform.IsChildOf(Basement.transform)?BasementWorld.Floor+.04f:.06f,target.z);yaw=side>0?90:270;
            body.rotation=Quaternion.Euler(0,yaw,0);pitch=-Mathf.Atan2(target.y-Eye.transform.position.y,1.14f)*Mathf.Rad2Deg;
            Eye.transform.localRotation=Quaternion.Euler(pitch,0,0);Controller.enabled=true;Physics.SyncTransforms();
        }
        public void TriggerHallucination(){StartCoroutine(TesterPresentationPause.Run(this,Hallucination()));}
        IEnumerator Hallucination()
        {float original=Eye.fieldOfView;for(float t=0;t<3.8f;t+=Time.unscaledDeltaTime){Eye.fieldOfView=original+Mathf.Sin(t/3.8f*Mathf.PI)*5.4f*GamePreferences.Shake;yield return null;}Eye.fieldOfView=original;}
        void Update()
        {
            if(Lighting!=null)SetWindowDaylight(Lighting.DayBlend);
            if(!InputEnabled||DoorMoving||Controller==null)return;
            yaw+=Input.GetAxis("Mouse X")*1.85f*GamePreferences.MouseSensitivity;pitch=Mathf.Clamp(pitch-Input.GetAxis("Mouse Y")*1.65f*GamePreferences.MouseSensitivity,-64,66);
            if(Input.GetKey(KeyCode.LeftArrow))yaw-=65*Time.unscaledDeltaTime;if(Input.GetKey(KeyCode.RightArrow))yaw+=65*Time.unscaledDeltaTime;
            body.rotation=Quaternion.Euler(0,yaw,0);Eye.transform.localRotation=Quaternion.Euler(pitch,0,0);
            MovePlayer(GamePreferences.Movement,Time.unscaledDeltaTime);
            HoverName="";
            var point=PickPoint(Eye.ViewportPointToRay(new Vector3(.5f,.5f)));
            if(point!=null){HoverName=names.ContainsKey(point.Id)?names[point.Id]:point.Id;PreviewInteraction?.Invoke(point.Id);if(GamePreferences.Down("interact")||Input.GetMouseButtonDown(0))interact?.Invoke(point.Id);}
        }
        public ShelterPoint PickPoint(Ray ray)
        {
            int mask=~((1<<RoomStage.StageLayer)|(1<<28));
            if(!Physics.Raycast(ray,out var hit,2.7f,mask,QueryTriggerInteraction.Ignore))return null;
            if(hit.collider!=Controller)return hit.collider.GetComponentInParent<ShelterPoint>();
            // Looking down can put the camera ray inside the player's capsule edge.
            // Ignore only our own body; walls and furniture still block interaction.
            float nearest=float.PositiveInfinity;ShelterPoint point=null;
            foreach(var candidate in Physics.RaycastAll(ray,2.7f,mask,QueryTriggerInteraction.Ignore))
            {
                if(candidate.collider==Controller||candidate.distance>=nearest)continue;
                nearest=candidate.distance;point=candidate.collider.GetComponentInParent<ShelterPoint>();
            }
            return point;
        }
        /// <summary>Shared movement entry point for keyboard/controller input and replayed player actions.</summary>
        public void MovePlayer(Vector2 input,float deltaTime)
        {
            if(!InputEnabled||DoorMoving||Controller==null)return;Vector3 move=Vector3.ClampMagnitude(body.right*input.x+body.forward*input.y,1);Vector3 before=Controller.transform.position;
            float speed=GamePreferences.Held("sprint")?3.5f:2.65f;
            gravity=Controller.isGrounded?-1.5f:Mathf.Max(-12,gravity-18*deltaTime);Controller.Move((move*speed+Vector3.up*gravity)*deltaTime);
            var travel=Controller.transform.position-before;travel.y=0;
            if(travel.sqrMagnitude>.000001f){stepPhase+=deltaTime;Eye.transform.localPosition=new Vector3(0,1.64f+Mathf.Sin(stepPhase*10)*.012f*GamePreferences.MotionScale,0);if(stepPhase>(speed>3?.30f:.39f)){stepPhase=0;if(ambientAudio!=null)ambientAudio.PlayFootstep();else if(steps.clip!=null)steps.Play();}}
            else if(move.sqrMagnitude>.1f)stepPhase=0;
            else Eye.transform.localPosition=GamePreferences.Shake==0?new Vector3(0,1.64f,0):Vector3.Lerp(Eye.transform.localPosition,new Vector3(0,1.64f,0),deltaTime*6);
        }
        void OnDestroy(){if(InputEnabled){Cursor.lockState=CursorLockMode.None;Cursor.visible=true;}}
    }
}
