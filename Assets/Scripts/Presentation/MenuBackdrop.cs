using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace AfterTheKnock
{
    public sealed class MenuBackdrop : MonoBehaviour
    {
        public const int Layer=27;
        public Camera Eye {get;private set;}
        public Transform Door {get;private set;}
        public Renderer Host {get;private set;}
        public string RoomId=>"corridor";
        RawImage surface;RenderTexture texture;
        Vector3 cameraPosition;Quaternion cameraRotation;
        Transform chest,head;Quaternion chestRotation,headRotation;Vector3 chestScale;
        readonly List<Light> candles=new List<Light>();
        readonly List<Material> owned=new List<Material>();
        readonly List<Material> flames=new List<Material>();
        readonly List<Color> flameColors=new List<Color>();
        readonly List<Transform> lanterns=new List<Transform>();
        Light storm;Material nightSky,lightning;Renderer[] lightningBranches;
        float started;

        public static MenuBackdrop Create(Transform parent,RawImage surface)
        {
            var root=new GameObject("Menu / the waiting corridor");root.transform.SetParent(parent,false);
            root.transform.localPosition=new Vector3(1200,0,1000);
            var scene=root.AddComponent<MenuBackdrop>();scene.surface=surface;scene.Build();return scene;
        }
        void Build()
        {
            started=TesterPresentationPause.Time(this);
            var corridor=Model("Environment/ReferenceCorridor/Architecture","Our corridor from the stair landing");
            var closedDoor=corridor.transform.Find("Entrance carved door");
            if(closedDoor==null)throw new InvalidOperationException("The corridor entrance leaf is missing.");
            closedDoor.gameObject.SetActive(false);
            Door=new GameObject("Menu entrance / open door hinge").transform;Door.SetParent(transform,false);
            Door.localPosition=new Vector3(-.525f,0,-10.94f);Door.localRotation=Quaternion.Euler(0,-100,0);
            var entranceLeaf=Model("Environment/ReferenceCorridor/Door","Open entrance door");entranceLeaf.transform.SetParent(Door,false);
            BuildNight();
            foreach(var doorway in new[]{new Vector3(1.48f,0,-1.7f),new Vector3(1.48f,0,-6.2f),new Vector3(-1.48f,0,-2.5f),new Vector3(-1.48f,0,-7.2f)})
            {
                var leaf=Model("Environment/ReferenceCorridor/Door","Closed corridor door");
                var rotation=Quaternion.Euler(0,doorway.x<0?90:-90,0);
                leaf.transform.localPosition=doorway+rotation*new Vector3(-.525f,0,0);leaf.transform.localRotation=rotation;
            }
            for(int i=0;i<3;i++)
            {
                float z=.05f-i*4.7f;
                var fixture=Model("Environment/Candleholders/Chandelier","Menu generator chandelier "+(i+1));
                fixture.transform.localPosition=new Vector3(0,3.0f,z);fixture.transform.localScale=Vector3.one*.78f;lanterns.Add(fixture.transform);
                GeneratorFixtureGlow.Install(fixture);fixture.GetComponent<GeneratorFixtureGlow>().SetPower(i==2?.12f:.38f);
                foreach(var renderer in fixture.GetComponentsInChildren<Renderer>())
                {
                    var slots=renderer.sharedMaterials;
                    for(int slot=0;slot<slots.Length;slot++)
                    {
                        if(slots[slot]==null)continue;
                        if(slots[slot].name.Contains("Flame"))
                        {
                            var material=new Material(slots[slot]);owned.Add(material);slots[slot]=material;
                            material.color=new Color(1,.72f,.38f);
                            flames.Add(material);flameColors.Add(material.name.Contains("core")?new Color(2,1.3f,.6f):new Color(1.35f,.64f,.22f));
                            material.SetColor("_EmissionColor",flameColors[flameColors.Count-1]);
                            renderer.shadowCastingMode=ShadowCastingMode.Off;
                        }
                        if(slots[slot].name.Contains("Glass"))renderer.shadowCastingMode=ShadowCastingMode.Off;
                    }
                    renderer.sharedMaterials=slots;
                }
                var candle=Lamp("Menu chandelier pool "+(i+1),new Vector3(0,2.38f,z),new Color(1,.86f,.63f),i==2?.13f:.48f,4.4f);
                candles.Add(candle);AtmosphericLightDust.Install(candle,new Vector3(2.3f,2.2f,3.4f));
            }
            var figure=Model("Environment/CharacterLibrary/GrinningRingmaster","The figure at the end of the corridor");
            var animator=figure.GetComponent<Animator>();if(animator!=null)animator.enabled=false;
            var pose=Resources.Load<AnimationClip>("Environment/CharacterLibrary/Animations/Big_Wave_Hello");
            if(pose!=null)pose.SampleAnimation(figure,0);
            figure.transform.localPosition=new Vector3(0,.025f,-10.7f);figure.transform.localRotation=Quaternion.identity;
            Host=figure.GetComponentInChildren<SkinnedMeshRenderer>();
            if(Host==null)throw new InvalidOperationException("Menu requires the supplied skeletal character.");
            // Measure the posed geometry, then enforce the requested height uniformly on the entire rig.
            var baked=new Mesh();var skin=(SkinnedMeshRenderer)Host;skin.BakeMesh(baked,true);
            var bounds=new Bounds(transform.InverseTransformPoint(skin.transform.TransformPoint(baked.vertices[0])),Vector3.zero);
            foreach(var vertex in baked.vertices)bounds.Encapsulate(transform.InverseTransformPoint(skin.transform.TransformPoint(vertex)));
            figure.transform.localScale*=1.94f/bounds.size.y;skin.BakeMesh(baked,true);
            bounds=new Bounds(transform.InverseTransformPoint(skin.transform.TransformPoint(baked.vertices[0])),Vector3.zero);
            foreach(var vertex in baked.vertices)bounds.Encapsulate(transform.InverseTransformPoint(skin.transform.TransformPoint(vertex)));
            figure.transform.localPosition+=new Vector3(-bounds.center.x,.026f-bounds.min.y,-10.7f-bounds.center.z);RoomStage.Dispose(baked);
            foreach(var bone in figure.GetComponentsInChildren<Transform>())
            {
                if(bone.name=="mixamorig:Spine2")chest=bone;
                if(bone.name=="mixamorig:Head")head=bone;
            }
            if(chest!=null){chestRotation=chest.localRotation;chestScale=chest.localScale;}
            if(head!=null)headRotation=head.localRotation;
            var side=Lamp("Menu villain / dim upper-right light",new Vector3(-.85f,2.62f,-9.85f),new Color(1,.78f,.52f),1.6f,4.6f);
            side.type=LightType.Spot;side.spotAngle=54;side.innerSpotAngle=30;
            side.transform.LookAt(transform.TransformPoint(new Vector3(0,1.33f,-10.7f)));
            AtmosphericLightDust.Install(side,new Vector3(.9f,1.2f,1.8f),false);
            var moon=Lamp("Menu near window / moonlight",new Vector3(-1.25f,1.9f,.2f),new Color(.36f,.49f,.62f),.08f,4.3f);
            AtmosphericLightDust.Install(moon,new Vector3(1.4f,1.6f,2.3f),false);
            var eye=new GameObject("Menu camera / full corridor vista");eye.transform.SetParent(transform,false);eye.layer=Layer;Eye=eye.AddComponent<Camera>();
            cameraPosition=new Vector3(0,1.56f,2.7f);eye.transform.localPosition=cameraPosition;
            eye.transform.LookAt(transform.TransformPoint(new Vector3(.9f,1.30f,-10.7f)));cameraRotation=eye.transform.localRotation;
            Eye.cullingMask=1<<Layer;Eye.fieldOfView=36;Eye.nearClipPlane=.08f;Eye.farClipPlane=26;
            Eye.clearFlags=CameraClearFlags.SolidColor;Eye.backgroundColor=new Color(.006f,.009f,.012f);Eye.allowHDR=true;
            Eye.depthTextureMode=DepthTextureMode.Depth;eye.AddComponent<MenuBackdropLens>();Resize();
        }
        void BuildNight()
        {
            var shader=Resources.Load<Shader>("Shaders/MenuStorm");
            nightSky=new Material(shader){name="Night beyond the doorway"};owned.Add(nightSky);
            var sky=GameObject.CreatePrimitive(PrimitiveType.Quad);sky.name="Menu outside / black storm sky";
            sky.transform.SetParent(transform,false);sky.layer=Layer;sky.transform.localPosition=new Vector3(0,2.4f,-17);
            sky.transform.localRotation=Quaternion.Euler(0,180,0);sky.transform.localScale=new Vector3(10,8,1);
            sky.GetComponent<Renderer>().sharedMaterial=nightSky;sky.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;RoomStage.Dispose(sky.GetComponent<Collider>());
            storm=Lamp("Menu storm / outside lightning",new Vector3(0,2.6f,-13.1f),new Color(.47f,.61f,.78f),0,5.4f);storm.enabled=false;
            lightning=new Material(shader){name="Distant lightning / branching silhouette"};lightning.SetFloat("_Bolt",1);owned.Add(lightning);
            lightningBranches=new Renderer[]{
                Bolt("Distant lightning",new[]{new Vector3(.38f,3.8f,-16),new Vector3(.12f,2.8f,-16),new Vector3(.34f,2.5f,-16),new Vector3(-.06f,1.7f,-16),new Vector3(.09f,1.25f,-16)}),
                Bolt("Distant lightning fork",new[]{new Vector3(.34f,2.5f,-16),new Vector3(.62f,2.18f,-16),new Vector3(.49f,1.84f,-16)})};
        }
        Renderer Bolt(string name,Vector3[] points)
        {
            var node=new GameObject(name);node.transform.SetParent(transform,false);node.layer=Layer;
            var line=node.AddComponent<LineRenderer>();line.useWorldSpace=false;line.positionCount=points.Length;line.SetPositions(points);
            line.startWidth=.026f;line.endWidth=.009f;line.sharedMaterial=lightning;
            line.shadowCastingMode=ShadowCastingMode.Off;line.receiveShadows=false;line.enabled=false;return line;
        }
        GameObject Model(string path,string name)
        {
            var prefab=Resources.Load<GameObject>(path);if(prefab==null)throw new InvalidOperationException("Menu asset missing: "+path);
            var model=Instantiate(prefab,transform,false);model.name=name;
            foreach(var child in model.GetComponentsInChildren<Transform>(true))child.gameObject.layer=Layer;
            return model;
        }
        Light Lamp(string name,Vector3 position,Color color,float intensity,float range)
        {
            var obj=new GameObject(name);obj.transform.SetParent(transform,false);obj.transform.localPosition=position;obj.layer=Layer;
            var light=obj.AddComponent<Light>();light.type=LightType.Point;light.color=color;light.intensity=intensity;light.range=range;
            light.cullingMask=1<<Layer;light.renderMode=LightRenderMode.ForcePixel;light.shadows=LightShadows.Soft;
            light.shadowBias=.008f;light.shadowNormalBias=.015f;return light;
        }
        public void SetVisible(bool visible){gameObject.SetActive(visible);surface.gameObject.SetActive(visible);}
        void Resize()
        {
            int width=Mathf.Max(640,Screen.width),height=Mathf.Max(400,Screen.height);
            if(texture!=null&&texture.width==width&&texture.height==height)return;
            if(texture!=null){Eye.targetTexture=null;texture.Release();RoomStage.Dispose(texture);}
            texture=new RenderTexture(width,height,24,RenderTextureFormat.DefaultHDR){name="The waiting corridor / main menu"};
            texture.Create();Eye.targetTexture=texture;Eye.aspect=(float)width/height;surface.texture=texture;
        }
        void LateUpdate()
        {
            Resize();Animate(TesterPresentationPause.Time(this)-started);
        }
        void Animate(float time)
        {
            float motion=GamePreferences.Shake*4;
            Eye.transform.localPosition=cameraPosition+new Vector3(Mathf.Sin(time*.13f)*.018f,Mathf.Sin(time*.19f)*.008f,-(1-Mathf.Cos(time*.09f))*.07f)*motion;
            Eye.transform.localRotation=cameraRotation*Quaternion.Euler(Mathf.Sin(time*.15f)*.09f*motion,Mathf.Sin(time*.11f)*.12f*motion,0);
            float disturbance=GamePreferences.Get("image_flashes",.45f);
            for(int i=0;i<candles.Count;i++)
            {
                float uneven=Mathf.PerlinNoise(time*1.2f+i*9.1f,3.7f);
                float dip=Mathf.Pow(Mathf.Max(0,Mathf.Sin(time*.43f+i*1.8f)),18)*.18f;
                candles[i].intensity=(i==2?.13f:.48f)*(1+((uneven-.5f)*.14f-dip)*disturbance);
                lanterns[i].localRotation=Quaternion.Euler(Mathf.Sin(time*.39f+i)*.35f,0,Mathf.Sin(time*.31f+i)*.55f);
            }
            for(int i=0;i<flames.Count;i++)flames[i].SetColor("_EmissionColor",flameColors[i]*(1+(Mathf.PerlinNoise(time*1.2f+i,3.7f)-.5f)*.12f*disturbance));
            if(chest!=null){chest.localRotation=chestRotation*Quaternion.Euler(Mathf.Sin(time*.85f)*.38f,0,0);chest.localScale=chestScale*(1+Mathf.Sin(time*.85f)*.003f);}
            if(head!=null)head.localRotation=headRotation*Quaternion.Euler(0,Mathf.Sin(time*.17f)*1.8f,Mathf.Sin(time*.23f)*.8f);
            float phase=Mathf.Repeat(time,23);
            float flash=(Mathf.Exp(-Mathf.Pow((phase-7.2f)/.22f,2))*.65f+Mathf.Exp(-Mathf.Pow((phase-7.72f)/.34f,2)))*disturbance;
            storm.intensity=3.2f*flash;storm.enabled=flash>.005f;
            nightSky.SetFloat("_Clock",time);nightSky.SetFloat("_Flash",flash);
            lightning.SetFloat("_Flash",flash);
            foreach(var branch in lightningBranches)branch.enabled=flash>.07f;
        }
        void OnDestroy()
        {
            if(Eye!=null)Eye.targetTexture=null;
            if(texture!=null){if(surface!=null)surface.texture=null;texture.Release();RoomStage.Dispose(texture);}
            foreach(var material in owned)RoomStage.Dispose(material);
        }
    }
    [RequireComponent(typeof(Camera))]
    public sealed class MenuBackdropLens : MonoBehaviour
    {
        Material material;
        void OnEnable(){if(material==null)material=new Material(Resources.Load<Shader>("Shaders/MenuAtmosphere"));}
        void OnRenderImage(RenderTexture source,RenderTexture destination)
        {
            material.SetFloat("_Clock",TesterPresentationPause.Time(this));material.SetFloat("_Brightness",Mathf.Lerp(.8f,1.2f,GamePreferences.Get("image_brightness",.5f)));
            material.SetFloat("_Grain",GamePreferences.Grain);Graphics.Blit(source,destination,material);
        }
        void OnDestroy(){if(material!=null)RoomStage.Dispose(material);}
    }
}
