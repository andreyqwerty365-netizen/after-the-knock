using System;
using UnityEngine;
using UnityEngine.Rendering;
namespace AfterTheKnock
{
    public sealed partial class CorridorWorld
    {
        void BuildReferenceManor()
        {
            var architecture=Resources.Load<GameObject>("Environment/ReferenceCorridor/Architecture");
            if(architecture==null)throw new InvalidOperationException("Reference corridor models have not been imported. Run ReferenceCorridorImport.Run.");
            var model=Instantiate(architecture,transform,false);model.name="Reference architecture";
            foreach(var part in model.GetComponentsInChildren<Transform>())if(part.name=="Thermometer case")part.gameObject.SetActive(false);
            var arrival=new GameObject("PlayerSpawn");arrival.transform.SetParent(transform,false);arrival.transform.localPosition=new Vector3(0,.06f,2.65f);arrival.transform.localRotation=Quaternion.Euler(0,180,0);spawn=arrival.transform;
            // The reference deliberately uses bare warm wood on doors, dado and ceiling.
            AddReferenceDoor("kitchen",1,-1.7f);AddReferenceDoor("bedroom",1,-6.2f);
            AddReferenceDoor("infirmary",-1,-2.5f);AddReferenceDoor("storage",-1,-7.2f);
            var entrance=PointBox("Entrance",new Vector3(0,1.15f,-10.84f),new Vector3(1.05f,2.30f,.07f),"door");
            var chandelier=Resources.Load<GameObject>("Environment/Candleholders/Chandelier");
            if(chandelier==null)throw new InvalidOperationException("Import the selected Poly Haven chandelier with CandleholderImport.Prepare.");
            for(int i=0;i<3;i++)
            {
                float z=.05f-i*4.7f;var fixture=Instantiate(chandelier,transform,false);fixture.name="Generator chandelier "+(i+1);
                fixture.transform.localPosition=new Vector3(0,3.0f,z);fixture.transform.localScale=Vector3.one*.78f;GeneratorFixtureGlow.Install(fixture);
                var lamp=LightAt("Generator chandelier pool "+(i+1),new Vector3(0,2.38f,z),new Color(1,.88f,.65f),2.55f,5.7f);
                lamp.renderMode=LightRenderMode.ForcePixel;lamp.shadowResolution=LightShadowResolution.VeryHigh;lamp.shadowBias=.008f;lamp.shadowNormalBias=.015f;
                lamp.enabled=false;lamp.intensity=0;
            }
            var sconce=Resources.Load<GameObject>("Environment/Candleholders/WallSconce");
            if(sconce==null)throw new InvalidOperationException("Import the selected industrial wall sconces with CandleholderImport.Prepare.");
            for(int i=0;i<4;i++)
            {
                // Free wall spans only: keep backplates clear of all four doors, both windows and the map.
                int side=i%2==0?1:-1;float z=new[]{-.20f,-3.60f,-7.35f,-8.20f}[i];
                var fixture=Instantiate(sconce,transform,false);fixture.name="Reserve wall candle sconce "+(i+1);
                fixture.transform.localPosition=new Vector3(side*1.49f,1.72f,z);fixture.transform.localRotation=Quaternion.Euler(0,side<0?90:-90,0);CandleFlameMotion.Install(fixture);
                var anchor=fixture.transform.Find("Wick light anchor");
                if(anchor==null)throw new InvalidOperationException("Imported wall candle is missing its visible wick anchor.");
                var source=anchor.position;
                var lamp=LightAt("Candle pool "+(i+1),transform.InverseTransformPoint(source),new Color(1,.79f,.46f),1.25f,4.6f);
                lamp.renderMode=LightRenderMode.ForcePixel;lamp.shadowBias=.008f;lamp.shadowNormalBias=.015f;if(i==0)MainLamp=lamp;
            }
            BuildReferenceWindow("window",-1,.20f,1.46f,1.67f,1.10f);
            BuildReferenceWindow("neighbor",-1,-9.85f,.73f,1.35f,1.24f);
            PointBox("Clock interaction",new Vector3(1.44f,2.15f,.45f),new Vector3(.07f,.61f,.61f),"clock");
            var dialShader=Resources.Load<Shader>("Shaders/ClockCutout");
            var dialMaterial=new Material(dialShader){name="Clock parchment dial",color=new Color(.87f,.78f,.59f),mainTexture=Resources.Load<Texture2D>("Art/Textures/clock")};
            dialMaterial.SetFloat("_Cutoff",.1f);dialMaterial.renderQueue=2450;dialMaterial.mainTextureScale=new Vector2(-1,1);dialMaterial.mainTextureOffset=Vector2.right;
            var dial=Surface("Detailed clock dial",new Vector3(1.417f,2.15f,.45f),Quaternion.Euler(0,-90,0),new Vector2(.537f,.537f),dialMaterial,Vector2.one);
            clockHands=dial.AddComponent<ClockHands>();clockHands.Build(dark,metal);clockHands.SetTime(480);
            InstallThermometer(new Vector3(1.45f,1.495f,1.3f));
            AddReferencePainting(1,-4.12f,1.77f,.42f,.57f);
            // Existing usable objects occupy the far end; the main reference vista stays restrained.
            var radio=Box("Radio cabinet",new Vector3(-1.18f,.98f,-5.53f),new Vector3(.23f,.19f,.31f),wood);Bind(radio,"radio");
            Surface("Radio front",new Vector3(-1.052f,.98f,-5.53f),Quaternion.Euler(0,90,0),new Vector2(.31f,.19f),Mat("Radio cloth",new Color(.47f,.37f,.22f),"radio"),Vector2.one);
            var notebook=Box("Field journal",new Vector3(-1.15f,.899f,-4.69f),new Vector3(.24f,.025f,.19f),Mat("Leather journal",new Color(.12f,.065f,.028f)));Bind(notebook,"journal");
            WallProp("map",-1,new Vector3(-1.46f,1.75f,-8.86f),new Vector2(.42f,.57f),"noticeboard",new Color(.64f,.53f,.36f));
            WallProp("mirror",1,new Vector3(1.46f,1.73f,-8.20f),new Vector2(.38f,.64f),null,new Color(.12f,.14f,.14f));
            MirrorGlazing();
            // Keep the inspection point on the free wall span, clear of the bedroom leaf and dado.
            var scratches=Box("Scratched skirting",new Vector3(1.30f,.13f,-5.10f),new Vector3(.025f,.13f,.25f),wood);Bind(scratches,"rats");
        }
        GameObject PointBox(string name,Vector3 center,Vector3 size,string id)
        {
            var go=new GameObject(name);go.transform.SetParent(transform,false);go.transform.localPosition=center;go.AddComponent<BoxCollider>().size=size;Bind(go,id);return go;
        }
        void AddReferenceDoor(string id,int side,float z)
        {
            Quaternion orientation=Quaternion.Euler(0,side<0?90:-90,0);var center=new Vector3(side*1.48f,0,z);
            var hinge=new GameObject("Door hinge: "+id);hinge.transform.SetParent(transform,false);hinge.transform.localPosition=center+orientation*new Vector3(-.525f,0,0);hinge.transform.localRotation=orientation;
            var door=hinge.AddComponent<CorridorDoor>();door.RoomId=id;door.Hinge=hinge.transform;door.OpenAngle=92;door.ClosedRotation=orientation;doors[id]=door;
            var leaf=Instantiate(Resources.Load<GameObject>("Environment/ReferenceCorridor/Door"),hinge.transform,false);leaf.name="Carved walnut door: "+id;
            var collider=leaf.AddComponent<BoxCollider>();collider.center=new Vector3(.525f,1.15f,0);collider.size=new Vector3(1.05f,2.3f,.08f);Bind(leaf,id);
            var preview=Surface("Beyond "+id,center+new Vector3(side*.14f,1.15f,0),orientation,new Vector2(1.04f,2.29f),RoomMaterial(id),Vector2.one);preview.GetComponent<Renderer>().receiveShadows=false;
            var barrier=new GameObject("Room transition boundary: "+id);barrier.transform.SetParent(transform,false);barrier.transform.localPosition=new Vector3(side*1.87f,1.15f,z);barrier.AddComponent<BoxCollider>().size=new Vector3(.10f,2.3f,1.16f);
        }
        void BuildReferenceWindow(string id,int side,float z,float width,float height,float sill)
        {
            PointBox(id=="window"?"Окно":"Окно на дом Егора",new Vector3(side*1.535f,sill+height/2,z),new Vector3(.018f,height,width),id);
            var shader=Resources.Load<Shader>("Shaders/WindowSurface");
            var material=new Material(shader){name="Original gameplay window glazing",mainTexture=Resources.Load<Texture2D>("Art/Textures/window")};material.SetColor("_Color",new Color(.74f,.81f,.74f));
            material.SetTexture("_DayTex",Resources.Load<Texture2D>("Art/Textures/window_day"));material.SetTexture("_NightTex",Resources.Load<Texture2D>("Art/Textures/window_night"));
            var face=Surface(id+" outdoor view",new Vector3(side*1.665f,sill+height/2,z),Quaternion.Euler(0,side<0?90:-90,0),new Vector2(width,height),material,Vector2.one);
            face.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;windowMaterials.Add(material);
        }
        internal void SetWindowDaylight(float blend)
        {foreach(var material in windowMaterials){material.SetColor("_Color",Color.white);material.SetFloat("_DayBlend",blend);material.SetFloat("_Moon",Lighting!=null&&Lighting.Moonlit?1:0);material.SetFloat("_Rain",Lighting!=null&&Lighting.Raining?1:0);}}
        void AddReferencePainting(int side,float z,float y,float width,float height)
        {
            var back=Box("Framed small oil painting",new Vector3(side*1.49f,y,z),new Vector3(.065f,height+.07f,width+.07f),wood);
            Surface("Antique landscape painting",new Vector3(side*1.45f,y,z),Quaternion.Euler(0,side<0?90:-90,0),new Vector2(width,height),new Material(Shader.Find("Standard")){name="Antique painted canvas",mainTexture=Resources.Load<Texture2D>("Art/Corridor/Painting"),color=new Color(.65f,.53f,.34f)},Vector2.one);
            for(float e=-1;e<=1;e+=2){Box("Picture carved stile",new Vector3(side*1.43f,y,z+e*(width/2+.02f)),new Vector3(.04f,height+.10f,.045f),wood);Box("Picture carved rail",new Vector3(side*1.43f,y+e*(height/2+.02f),z),new Vector3(.04f,.045f,width+.10f),wood);}
        }
    }
}
