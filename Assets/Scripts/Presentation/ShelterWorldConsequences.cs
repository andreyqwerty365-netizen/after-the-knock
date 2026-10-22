using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace AfterTheKnock
{
    /// <summary>Observable domestic facts. Presentation reads saved choices and never judges a person's origin.</summary>
    public sealed class ShelterWorldConsequences:MonoBehaviour
    {
        readonly List<Material> materials=new List<Material>();readonly List<Mesh> meshes=new List<Mesh>();
        Texture2D clothTexture;RoomStage stage;Transform furnished;
        GameObject admittedPlace,refusedFlask,helpedWrapper,isolationTray,intactSeal,brokenSeal;
        public Transform BlueCup {get;private set;}
        public Transform PatchedTowel {get;private set;}
        public Transform ClockHands {get;private set;}
        public string MorningDecision {get;private set;}="";
        public static ShelterWorldConsequences Install(RoomStage owner,Transform model)
        {
            var component=owner.gameObject.AddComponent<ShelterWorldConsequences>();component.stage=owner;component.furnished=model;
            if(owner.RoomId=="kitchen")component.BuildKitchen();else if(owner.RoomId=="storage")component.BuildStorage();return component;
        }
        public static List<object> Views(Transform parent,string room)
        {
            var view=parent.GetComponent<ShelterView>();Dictionary<string,object> development;
            if(view!=null&&view.Model!=null)development=D.Map(D.Get(view.Model.Content,"development"));
            else
            {
                string path=Path.Combine(Application.streamingAssetsPath,"development.json");
                development=File.Exists(path)?D.Map(Json.Parse(File.ReadAllText(path))):new Dictionary<string,object>();
            }
            return D.List(D.Get(D.Map(D.Get(D.Map(D.Get(development,"rooms")),room)),"views"));
        }
        Material Material(string name,Color color,float smoothness=.15f)
        {var material=new Material(Shader.Find("Standard")){name=name,color=color};material.SetFloat("_Glossiness",smoothness);materials.Add(material);return material;}
        Transform Group(string name,Vector3 position,Transform parent=null)
        {var node=new GameObject(name).transform;node.SetParent(parent??transform,false);node.localPosition=position;node.gameObject.layer=RoomStage.StageLayer;return node;}
        GameObject Primitive(string name,PrimitiveType shape,Transform parent,Vector3 position,Vector3 scale,Material material)
        {var node=GameObject.CreatePrimitive(shape);node.name=name;node.transform.SetParent(parent,false);node.transform.localPosition=position;node.transform.localScale=scale;node.layer=RoomStage.StageLayer;node.GetComponent<Renderer>().sharedMaterial=material;RoomStage.Dispose(node.GetComponent<Collider>());return node;}
        LineRenderer Line(string name,Transform parent,Vector3[] points,float width,Material material)
        {var node=Group(name,Vector3.zero,parent);var line=node.gameObject.AddComponent<LineRenderer>();line.useWorldSpace=false;line.positionCount=points.Length;line.SetPositions(points);line.startWidth=line.endWidth=width;line.numCapVertices=2;line.numCornerVertices=2;line.alignment=LineAlignment.View;line.generateLightingData=true;line.sharedMaterial=material;return line;}
        GameObject MeshObject(string name,Transform parent,Mesh mesh,Material material)
        {meshes.Add(mesh);var node=Group(name,Vector3.zero,parent);node.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;node.gameObject.AddComponent<MeshRenderer>().sharedMaterial=material;return node.gameObject;}
        void BuildKitchen()
        {
            var blue=Material("Home detail / blue glazed ceramic",new Color(.18f,.38f,.56f),.35f);var dark=Material("Home detail / ceramic fracture",new Color(.055f,.069f,.075f));
            BlueCup=Group("Home detail / blue cup with handle crack",new Vector3(.48f,.826f,2.98f));
            MeshObject("Hollow blue cup",BlueCup,CupMesh(),blue);MeshObject("Blue cup integral handle",BlueCup,HandleMesh(),blue);
            Line("Visible crack beside handle",BlueCup,new[]{new Vector3(.050f,.114f,.033f),new Vector3(.047f,.085f,.038f),new Vector3(.053f,.071f,.031f),new Vector3(.045f,.041f,.040f)},.004f,dark);
            PatchedTowel=Group("Home detail / towel with square patch",new Vector3(1.87f,1.055f,2.04f));
            clothTexture=TowelTexture();var fabric=Material("Home detail / woven patched towel",new Color(.92f,.91f,.85f),.02f);fabric.mainTexture=clothTexture;
            MeshObject("Folded woven kitchen towel",PatchedTowel,TowelMesh(),fabric);
            var diningTable=furnished.GetComponentsInChildren<MeshRenderer>().FirstOrDefault(r=>r.name.Replace('_',' ').StartsWith("Kitchen carved dining table",StringComparison.Ordinal));
            if(diningTable!=null)
            {
                var tabletop=diningTable.bounds;
                PatchedTowel.localRotation=Quaternion.Euler(-90,0,0);
                PatchedTowel.position=new Vector3(tabletop.max.x-.25f,tabletop.max.y+.03f,tabletop.min.z+.15f);
                var towel=PatchedTowel.GetComponentInChildren<MeshRenderer>();
                PatchedTowel.position+=Vector3.up*(tabletop.max.y+.004f-towel.bounds.min.y);
            }
            BuildClock(dark);

            var porcelain=Material("Morning / shared table porcelain",new Color(.74f,.72f,.62f),.25f);
            admittedPlace=Group("Morning consequence / additional place at table",new Vector3(-.46f,.823f,2.98f)).gameObject;
            Primitive("Additional plate",PrimitiveType.Cylinder,admittedPlace.transform,Vector3.zero,new Vector3(.30f,.006f,.30f),porcelain);
            Primitive("Additional drinking cup",PrimitiveType.Cylinder,admittedPlace.transform,new Vector3(.18f,.065f,-.08f),new Vector3(.11f,.065f,.11f),porcelain);
            var metal=Material("Morning / travel flask tin",new Color(.40f,.44f,.42f),.22f);metal.SetFloat("_Metallic",.32f);
            refusedFlask=Group("Morning consequence / flask left after refusal",new Vector3(-.68f,.827f,2.90f)).gameObject;
            Primitive("Travel flask",PrimitiveType.Capsule,refusedFlask.transform,new Vector3(0,.14f,0),new Vector3(.13f,.15f,.08f),metal);
            Primitive("Flask cap",PrimitiveType.Cylinder,refusedFlask.transform,new Vector3(0,.29f,0),new Vector3(.035f,.018f,.035f),metal);
            helpedWrapper=Group("Morning consequence / empty ration wrapping",new Vector3(-.62f,.829f,2.95f)).gameObject;
            var paper=Material("Morning / ration wrapping",new Color(.67f,.59f,.43f),0);
            var wrapper=Primitive("Opened paper wrapping",PrimitiveType.Cube,helpedWrapper.transform,Vector3.zero,new Vector3(.31f,.006f,.23f),paper);wrapper.transform.localRotation=Quaternion.Euler(0,-17,0);
            Primitive("Unfolded paper edge",PrimitiveType.Cube,helpedWrapper.transform,new Vector3(-.16f,.018f,0),new Vector3(.025f,.035f,.23f),paper);
            admittedPlace.SetActive(false);refusedFlask.SetActive(false);helpedWrapper.SetActive(false);
        }
        void BuildClock(Material dark)
        {
            var clock=furnished.GetComponentsInChildren<Transform>().FirstOrDefault(t=>t.name=="Poly Haven / wall_clock");
            if(clock==null){Debug.LogWarning("Home detail: imported wall clock is unavailable.");return;}
            var body=clock.GetComponentsInChildren<MeshRenderer>().FirstOrDefault(r=>r.name=="wall_clock");if(body==null)return;
            Bounds bounds=body.bounds;Vector3 position=transform.InverseTransformPoint(new Vector3(bounds.center.x,bounds.center.y,bounds.max.z+.005f));
            ClockHands=Group("Home detail / kitchen clock stopped at 08:17",position);
            foreach(var original in clock.GetComponentsInChildren<MeshRenderer>())if(original.name.Contains("_hand"))original.enabled=false;
            float radius=Mathf.Min(bounds.size.x,bounds.size.y)*.42f;
            float hour=(8*30+17*.5f)*Mathf.Deg2Rad,minute=17*6*Mathf.Deg2Rad;
            Line("Stopped hour hand / 08:17",ClockHands,new[]{Vector3.zero,new Vector3(Mathf.Sin(hour),Mathf.Cos(hour),0)*radius*.59f},.007f,dark);
            Line("Stopped minute hand / 08:17",ClockHands,new[]{Vector3.zero,new Vector3(Mathf.Sin(minute),Mathf.Cos(minute),0)*radius*.91f},.0045f,dark);
            Primitive("Clock hand pin",PrimitiveType.Sphere,ClockHands,Vector3.forward*.002f,Vector3.one*.018f,dark);
        }
        void BuildStorage()
        {
            isolationTray=Group("Morning consequence / isolation water tray",new Vector3(.36f,.028f,2.0f)).gameObject;
            var metal=Material("Morning / isolation tray",new Color(.46f,.48f,.45f),.24f);var linen=Material("Morning / folded isolation linen",new Color(.68f,.70f,.65f),0);
            Primitive("Isolation tray",PrimitiveType.Cube,isolationTray.transform,Vector3.zero,new Vector3(.42f,.018f,.29f),metal);
            Primitive("Isolation water cup",PrimitiveType.Cylinder,isolationTray.transform,new Vector3(-.10f,.075f,0),new Vector3(.11f,.069f,.11f),metal);
            Primitive("Folded clean linen",PrimitiveType.Cube,isolationTray.transform,new Vector3(.10f,.034f,0),new Vector3(.16f,.045f,.21f),linen);isolationTray.SetActive(false);
            var wax=Material("Evidence / red thread seal",new Color(.57f,.26f,.18f),.1f);
            intactSeal=Group("Saved evidence / intact supply seal",new Vector3(1.06f,.87f,1.29f)).gameObject;
            Line("Unbroken sealing thread",intactSeal.transform,new[]{new Vector3(-.18f,0,0),new Vector3(0,-.025f,.006f),new Vector3(.18f,0,0)},.007f,wax);
            Primitive("Wax on knot",PrimitiveType.Sphere,intactSeal.transform,new Vector3(0,-.025f,.01f),new Vector3(.035f,.03f,.01f),wax);
            brokenSeal=Group("Saved evidence / cut supply seal",intactSeal.transform.localPosition).gameObject;
            Line("Severed thread left",brokenSeal.transform,new[]{new Vector3(-.18f,0,0),new Vector3(-.03f,-.11f,.006f)},.007f,wax);
            Line("Severed thread right",brokenSeal.transform,new[]{new Vector3(.18f,0,0),new Vector3(.04f,-.13f,.006f)},.007f,wax);intactSeal.SetActive(false);brokenSeal.SetActive(false);
        }
        public void SetState(Dictionary<string,object> state)
        {
            var progress=D.Map(D.Get(state,"modernization"));var changes=D.Map(D.Get(progress,"world_changes"));var flags=D.Map(D.Get(state,"flags"));
            string decision=D.S(changes,"first_visitor_decision",D.S(D.Map(D.Get(D.Map(D.Get(state,"campaign_state")),"outcomes")),"lev"));
            if(decision=="")foreach(string choice in new[]{"admit","isolate","help","refuse"})if(D.B(flags,"campaign_"+choice+"_lev")){decision=choice;break;}
            bool morning=MorningAftermathSystem.IsMorningAfterDecision(state);
            MorningDecision=morning&&new[]{"admit","isolate","help","refuse"}.Contains(decision)?decision:"";
            if(admittedPlace!=null)admittedPlace.SetActive(MorningDecision=="admit");if(refusedFlask!=null)refusedFlask.SetActive(MorningDecision=="refuse");if(helpedWrapper!=null)helpedWrapper.SetActive(MorningDecision=="help");if(isolationTray!=null)isolationTray.SetActive(MorningDecision=="isolate");
            bool broken=D.B(changes,"storage_seal_broken");if(intactSeal!=null)intactSeal.SetActive(D.B(changes,"storage_sealed")&&!broken);if(brokenSeal!=null)brokenSeal.SetActive(broken);
        }
        static Mesh CupMesh()
        {
            const int sides=48;var vertices=new List<Vector3>();var triangles=new List<int>();float[] radius={.050f,.060f,.051f,.043f};float[] height={0,.118f,.118f,.015f};
            for(int ring=0;ring<4;ring++)for(int side=0;side<sides;side++){float angle=side*Mathf.PI*2/sides;vertices.Add(new Vector3(Mathf.Cos(angle)*radius[ring],height[ring],Mathf.Sin(angle)*radius[ring]));}
            for(int ring=0;ring<3;ring++)for(int side=0;side<sides;side++){int a=ring*sides+side,b=ring*sides+(side+1)%sides,c=(ring+1)*sides+side,d=(ring+1)*sides+(side+1)%sides;triangles.AddRange(new[]{a,c,b,b,c,d});}
            int center=vertices.Count;vertices.Add(new Vector3(0,.015f,0));for(int side=0;side<sides;side++)triangles.AddRange(new[]{center,3*sides+(side+1)%sides,3*sides+side});
            var mesh=new Mesh{name="Hollow domestic cup"};mesh.SetVertices(vertices);mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;
        }
        static Mesh HandleMesh()
        {
            const int rings=24,sides=8;var vertices=new List<Vector3>();var triangles=new List<int>();
            for(int ring=0;ring<=rings;ring++)for(int side=0;side<sides;side++){float angle=(-100+200f*ring/rings)*Mathf.Deg2Rad,tube=side*Mathf.PI*2/sides;var radial=new Vector3(Mathf.Cos(angle),Mathf.Sin(angle),0);vertices.Add(new Vector3(.051f,.063f,0)+radial*.040f+radial*Mathf.Cos(tube)*.008f+Vector3.forward*Mathf.Sin(tube)*.008f);}
            for(int ring=0;ring<rings;ring++)for(int side=0;side<sides;side++){int a=ring*sides+side,b=ring*sides+(side+1)%sides,c=a+sides,d=b+sides;triangles.AddRange(new[]{a,c,b,b,c,d});}
            var mesh=new Mesh{name="Integral ceramic cup handle"};mesh.SetVertices(vertices);mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;
        }
        static Mesh TowelMesh()
        {
            const int across=10,down=14;var vertices=new List<Vector3>();var uv=new List<Vector2>();var triangles=new List<int>();
            for(int y=0;y<=down;y++)for(int x=0;x<=across;x++){float u=x/(float)across,v=y/(float)down;vertices.Add(new Vector3((u-.5f)*.34f,-v*.43f,.025f*Mathf.Sin(u*Mathf.PI*5)*(v*.8f+.2f)));uv.Add(new Vector2(u,1-v));}
            for(int y=0;y<down;y++)for(int x=0;x<across;x++){int a=y*(across+1)+x,b=a+1,c=a+across+1,d=c+1;triangles.AddRange(new[]{a,c,b,b,c,d});}
            var mesh=new Mesh{name="Folded cloth with square patch"};mesh.SetVertices(vertices);mesh.SetUVs(0,uv);mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;
        }
        static Texture2D TowelTexture()
        {
            const int size=256;var texture=new Texture2D(size,size,TextureFormat.RGB24,false){name="Kitchen linen / woven square patch",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};var pixels=new Color[size*size];
            for(int y=0;y<size;y++)for(int x=0;x<size;x++)
            {bool patch=x>90&&x<164&&y>90&&y<164;float weave=((x+y)%3==0?-.035f:.02f);Color color=patch?new Color(.52f,.49f,.39f):new Color(.76f,.77f,.70f);if(x<12||x>243)color=new Color(.24f,.37f,.43f);if(patch&&((x<95||x>158)&&y%9<3||(y<95||y>158)&&x%9<3))color=new Color(.88f,.85f,.70f);pixels[y*size+x]=color+new Color(weave,weave,weave,0);}
            texture.SetPixels(pixels);texture.Apply();return texture;
        }
        void OnDestroy(){foreach(var material in materials)if(material!=null)RoomStage.Dispose(material);foreach(var mesh in meshes)if(mesh!=null)RoomStage.Dispose(mesh);if(clothTexture!=null)RoomStage.Dispose(clothTexture);}
    }
}
