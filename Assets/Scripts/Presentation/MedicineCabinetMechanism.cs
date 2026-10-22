using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace AfterTheKnock
{
    public sealed class MedicineCabinetMechanism : MonoBehaviour
    {
        public Light InspectionLight;
        public Collider[] Surfaces { get; private set; }
        public float DoorValue => actualDoor;
        public float LatchValue => actualLatch;
        public int HeldIndex => held;
        public bool IsSettled => !Application.isPlaying || Mathf.Abs(actualDoor-Goal("door"))<.002f&&Mathf.Abs(actualLatch-Goal("latch"))<.002f&&Enumerable.Range(0,3).All(i=>travel[i]>=1&&Mathf.Abs(angles[i]-AngleGoal(i))*360<.5f);
        readonly Dictionary<string,Transform> parts=new Dictionary<string,Transform>();
        readonly Dictionary<string,Collider> shapes=new Dictionary<string,Collider>();
        readonly Dictionary<string,ObjectContour> placementContours=new Dictionary<string,ObjectContour>();
        readonly List<Collider> fixedBody=new List<Collider>(),doorShapes=new List<Collider>();
        readonly List<Material> materials=new List<Material>();
        readonly Transform[] bottles=new Transform[3];
        readonly TextMesh[] stockLabels=new TextMesh[3];
        readonly Material[] stockBands=new Material[3];
        readonly Transform[,] stockSeals=new Transform[3,3];
        readonly List<Mesh> sealMeshes=new List<Mesh>();
        readonly Vector3[] origins=new Vector3[3],starts=new Vector3[3];
        readonly float[] angles=new float[3],angleGoals=new float[3],travel={1,1,1},startScales=new float[3];
        readonly int[] zones=new int[3],fromZones=new int[3];
        readonly Bounds[] bottleBounds=new Bounds[3];
        readonly Vector3 heldPosition=new Vector3(.58f,.38f,-.61f),trayPosition=new Vector3(.69f,.056f,-.43f);
        Transform hinge,latch;
        Font labelFont;
        Material labelInk;
        Vector3 latchRest;
        int held=-1,selected=-1,labelTarget=-1;
        float door,actualDoor,lockValue,actualLatch,previousClock,previewValue,inspectionScale=2.4f;
        string previewPart;
        bool known;
        public void SetInspectionScale(float value) { inspectionScale=Mathf.Clamp(value,2.4f,3f); }
        public static MedicineCabinetMechanism Install(Transform parent,Font font)
        {
            var root=new GameObject("Medicine cabinet / physical inspection");root.transform.SetParent(parent,false);root.transform.localPosition=new Vector3(0,-42,0);
            var actor=root.AddComponent<MedicineCabinetMechanism>();actor.Build(font,true);return actor;
        }
        public static MedicineCabinetMechanism InstallDisplay(Transform parent,Font font)
        {
            var root=new GameObject("Clinical medicine cabinet");root.transform.SetParent(parent,false);var actor=root.AddComponent<MedicineCabinetMechanism>();actor.Build(font,false);actor.enabled=false;return actor;
        }
        void Build(Font font,bool inspection)
        {
            labelFont=font;
            labelInk=Ink("Depth-tested medicine stock ink",new Color(.035f,.045f,.025f));
            Font.textureRebuilt+=RefreshLabelAtlas;RefreshLabelAtlas(font);
            var enamel=ShelterSurfaceMaterials.Create("paint",new Color(.76f,.80f,.72f),1.6f);materials.Add(enamel);
            var wood=ShelterSurfaceMaterials.Create("wood",new Color(.40f,.33f,.25f),1.8f);materials.Add(wood);
            var paper=Material("Inspection stock labels",new Color(.88f,.83f,.66f),0,.12f);
            var ink=Material("Medical tray enamel",new Color(.20f,.32f,.28f),.15f,.35f);
            if(inspection)
            {
                FixedBox("Clinical workbench",new Vector3(.08f,-.025f,-.12f),new Vector3(2.05f,.05f,1.65f),wood);
                var wall=ShelterSurfaceMaterials.Create("plaster",new Color(.56f,.62f,.54f),1.4f);materials.Add(wall);Box(transform,"Infirmary inspection wall",new Vector3(0,.65f,.42f),new Vector3(3,2.4f,.035f),wall,false);
                Box(transform,"Infirmary floor",new Vector3(0,-.72f,0),new Vector3(3,.03f,3),wood,false);
                foreach(float x in new[]{-.81f,.91f})foreach(float z in new[]{-.74f,.44f})Box(transform,"Workbench leg",new Vector3(x,-.36f,z),new Vector3(.04f,.68f,.04f),enamel,false);
            }
            BuildImportedCabinet();
            for(int i=0;i<3;i++)
            {
                string part="bottle_"+i;origins[i]=new Vector3((i-1)*.25f,.185f,.015f);
                var source=Resources.Load<GameObject>("Environment/MeshyInteractive/Bottle");if(source==null)throw new InvalidOperationException("Imported Meshy medicine bottle prefab is missing: Environment/MeshyInteractive/Bottle");
                bottles[i]=Instantiate(source,transform).transform;bottles[i].name="Medical stock bottle "+i;bottles[i].localPosition=origins[i];parts[part]=bottles[i];
                BuildStockSeals(i,paper);
                var card=Box(bottles[i],"Rigid inspection tag",new Vector3(0,.066f,.042f),new Vector3(.064f,.059f,.0015f),paper,true);
                var tag=new GameObject("Readable stock label");tag.transform.SetParent(bottles[i],false);tag.transform.localPosition=new Vector3(0,.066f,.0431f);tag.transform.localRotation=Quaternion.Euler(0,180,0);
                var text=tag.AddComponent<TextMesh>();text.font=font;text.fontSize=64;text.characterSize=.0015f;text.anchor=TextAnchor.MiddleCenter;text.alignment=TextAlignment.Center;text.lineSpacing=1.05f;text.color=Color.white;text.text=i==0?"ГОДЕН\nК ВЫДАЧЕ\nПЛОМБА ЦЕЛА":i==1?"ПОВРЕЖДЕНА\nПЛОМБА\nНЕ ВЫДАВАТЬ":"СПИСАНО\nНЕ ВЫДАВАТЬ";var labelRenderer=tag.GetComponent<MeshRenderer>();labelRenderer.sharedMaterial=labelInk;labelRenderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;labelRenderer.receiveShadows=false;RefreshLabelAtlas(font);
                var band=Box(bottles[i],"Stock tag status stripe",new Vector3(0,.091f,.043f),new Vector3(.058f,.005f,.001f),Material("Stock status "+i,i==0?new Color(.17f,.34f,.21f):i==1?new Color(.52f,.13f,.08f):new Color(.27f,.27f,.24f),0,.10f),true);
                stockLabels[i]=text;stockBands[i]=band.GetComponent<Renderer>().sharedMaterial;
                var tie=new GameObject("Stock tag hanging thread");tie.transform.SetParent(bottles[i],false);var line=tie.AddComponent<LineRenderer>();line.useWorldSpace=false;line.positionCount=3;line.SetPositions(new[]{new Vector3(-.011f,.143f,.019f),new Vector3(0,.096f,.042f),new Vector3(.011f,.143f,.019f)});line.startWidth=line.endWidth=.0011f;line.sharedMaterial=paper;line.numCornerVertices=2;
                shapes[part]=bottles[i].GetComponentsInChildren<MeshCollider>().OrderByDescending(c=>c.bounds.size.sqrMagnitude).First();bottleBounds[i]=LocalVisualBounds(bottles[i]);
                var slot=Box(transform,"Empty bottle rest "+i,new Vector3(origins[i].x,.180f,origins[i].z),new Vector3(.094f,.006f,.094f),ink,true);parts["shelf_"+i]=slot.transform;shapes["shelf_"+i]=slot.GetComponent<Collider>();fixedBody.Add(shapes["shelf_"+i]);
                starts[i]=origins[i];startScales[i]=1;
            }
            if(inspection)
            {
                var tray=Box(transform,"Actual medicine tray floor",new Vector3(.69f,.042f,-.43f),new Vector3(.28f,.022f,.27f),ink,true);parts["tray"]=tray.transform;shapes["tray"]=tray.GetComponent<Collider>();fixedBody.Add(shapes["tray"]);
                foreach(float x in new[]{.545f,.835f})FixedBox("Medical tray side",new Vector3(x,.062f,-.43f),new Vector3(.009f,.045f,.28f),ink);
                foreach(float z in new[]{-.572f,-.288f})FixedBox("Medical tray end",new Vector3(.69f,.062f,z),new Vector3(.28f,.045f,.009f),ink);
                var trayText=new GameObject("Medical tray label");trayText.transform.SetParent(transform,false);trayText.transform.localPosition=new Vector3(.69f,.095f,-.285f);var label=trayText.AddComponent<TextMesh>();label.text="К ВЫДАЧЕ";label.font=font;label.fontSize=48;label.characterSize=.005f;label.anchor=TextAnchor.MiddleCenter;label.color=new Color(.85f,.87f,.73f);var trayRenderer=label.GetComponent<MeshRenderer>();trayRenderer.sharedMaterial=font.material;trayRenderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;trayRenderer.receiveShadows=false;RefreshLabelAtlas(font);
                var lamp=new GameObject("Medical detail light");lamp.transform.SetParent(transform,false);lamp.transform.localPosition=new Vector3(.38f,1.42f,-.80f);InspectionLight=lamp.AddComponent<Light>();InspectionLight.type=LightType.Point;InspectionLight.range=3;InspectionLight.intensity=1.8f;InspectionLight.color=new Color(1,.96f,.86f);
                var fill=new GameObject("Medical soft fill");fill.transform.SetParent(transform,false);fill.transform.localPosition=new Vector3(-.70f,.78f,-1.3f);var fillLight=fill.AddComponent<Light>();fillLight.type=LightType.Point;fillLight.range=3;fillLight.intensity=.8f;fillLight.color=new Color(.81f,.90f,1);
            }
            SetStockLayout(0);Surfaces=GetComponentsInChildren<Collider>();previousClock=TesterPresentationPause.Time(this);RenderPose();
        }
        void BuildImportedCabinet()
        {
            var source=Resources.Load<GameObject>("Environment/MeshyInteractiveV2/MedicineCabinet");
            if(source==null)throw new InvalidOperationException("Imported articulated Meshy cabinet prefab is missing: Environment/MeshyInteractiveV2/MedicineCabinet");
            var cabinet=Instantiate(source,transform).transform;cabinet.name="Meshy medicine cabinet / articulated source";
            Transform Find(string name)=>cabinet.GetComponentsInChildren<Transform>().Single(t=>t.name==name);
            hinge=Find("DoorFrame_LeftHinge");latch=Find("Latch_Slide");var pane=Find("GlassPane");
            parts["door"]=hinge;parts["latch"]=latch;latchRest=latch.localPosition;
            var glass=InteractivePropGlass.Create("Old cabinet clear glass",new Color(.70f,.82f,.79f,.06f));materials.Add(glass);
            pane.GetComponent<Renderer>().sharedMaterial=glass;shapes["door"]=pane.GetComponent<Collider>();shapes["latch"]=latch.GetComponent<Collider>();
            // Source triangle colliders retain precise picking. Conservative panel volumes
            // audit the existing bottle paths without treating the hollow body as a solid AABB.
            foreach(float sign in new[]{-1f,1f})fixedBody.Add(CollisionPanel(cabinet,"Cabinet side clearance",new Vector3(sign*.43f,.57f,0),new Vector3(.025f,.84f,.30f)));
            fixedBody.Add(CollisionPanel(cabinet,"Cabinet back clearance",new Vector3(0,.57f,.141f),new Vector3(.835f,.84f,.018f)));
            foreach(float y in new[]{.1625f,.48f,.9775f})fixedBody.Add(CollisionPanel(cabinet,"Cabinet shelf clearance",new Vector3(0,y,0),new Vector3(.835f,.025f,.28f)));
            foreach(float x in new[]{.0125f,.8975f})doorShapes.Add(CollisionPanel(hinge,"Door upright clearance",new Vector3(x,.42f,0),new Vector3(.025f,.84f,.025f)));
            foreach(float y in new[]{.0125f,.8275f})doorShapes.Add(CollisionPanel(hinge,"Door rail clearance",new Vector3(.455f,y,0),new Vector3(.86f,.025f,.025f)));
            doorShapes.Add(CollisionPanel(hinge,"Glass clearance",new Vector3(.455f,.42f,0),new Vector3(.857f,.787f,.009f)));
            doorShapes.Add(CollisionPanel(latch,"Latch clearance",Vector3.zero,new Vector3(.030f,.047f,.020f)));
        }
        BoxCollider CollisionPanel(Transform parent,string name,Vector3 position,Vector3 size)
        {
            var node=new GameObject(name);node.transform.SetParent(parent,false);node.transform.localPosition=position;
            var shape=node.AddComponent<BoxCollider>();shape.size=size;return shape;
        }
        void BuildStockSeals(int index,Material paper)
        {
            var bottle=bottles[index];var surfaces=bottle.GetComponentsInChildren<MeshCollider>();
            if(surfaces.Length==0)throw new InvalidOperationException("Meshy medicine source needs its surface MeshCollider");
            Physics.SyncTransforms();
            string[] names={"Controlled intact tamper seal","Controlled broken tamper seal","Controlled withdrawn tamper seal"};
            for(int status=0;status<3;status++){var node=new GameObject(names[status]).transform;node.SetParent(bottle,false);stockSeals[index,status]=node;}
            // The imported PBR base is neutral. Only these independent paper strips express stock validity.
            SealStrip(stockSeals[index,0],"Continuous seal strip",bottle,surfaces,paper,new[]{.179f,.170f,.160f,.153f,.145f,.135f,.126f},true,false);
            SealStrip(stockSeals[index,1],"Upper torn seal",bottle,surfaces,paper,new[]{.179f,.170f,.160f,.158f},true,true);
            SealStrip(stockSeals[index,1],"Lower torn seal",bottle,surfaces,paper,new[]{.149f,.145f,.135f,.126f},false,true);
            var withdrawn=Material("Withdrawn medicine seal "+index,new Color(.39f,.065f,.045f),0,.13f);
            SealStrip(stockSeals[index,2],"Cancelled red seal strip",bottle,surfaces,withdrawn,new[]{.179f,.170f,.160f,.153f,.145f,.135f,.126f},true,false);
            var cancelInk=Material("Withdrawn seal cancellation "+index,new Color(.055f,.025f,.015f),0,.05f);
            var markPosition=SealSurface(bottle,surfaces,0,.164f)+Vector3.forward*.0008f;
            foreach(float roll in new[]{-42f,42f}){var mark=Box(stockSeals[index,2],"Crossed withdrawal mark",markPosition,new Vector3(.014f,.0018f,.0006f),cancelInk,false);mark.transform.localRotation=Quaternion.Euler(0,0,roll);}
        }
        Vector3 SealSurface(Transform bottle,MeshCollider[] surfaces,float x,float y)
        {
            var ray=new Ray(bottle.TransformPoint(new Vector3(x,y,.12f)),bottle.TransformDirection(Vector3.back));
            float length=bottle.TransformVector(Vector3.forward*.24f).magnitude,best=float.MaxValue;Vector3 point=default;
            foreach(var surface in surfaces)if(surface.Raycast(ray,out var hit,length)&&hit.distance<best){best=hit.distance;point=bottle.InverseTransformPoint(hit.point);}
            if(best==float.MaxValue)throw new InvalidOperationException("Meshy bottle cannot support tamper seal at height "+y);
            return point+Vector3.forward*.0006f;
        }
        void SealStrip(Transform parent,string name,Transform bottle,MeshCollider[] surfaces,Material paper,float[] heights,bool top,bool torn)
        {
            var rows=new List<Vector3[]>();
            if(top){rows.Add(new[]{new Vector3(-.004f,.1806f,0),new Vector3(.004f,.1806f,0)});rows.Add(new[]{new Vector3(-.004f,.1806f,.012f),new Vector3(.004f,.1806f,.012f)});}
            for(int row=0;row<heights.Length;row++)
            {
                bool edge=torn&&(top?row==heights.Length-1:row==0);float y=heights[row];
                rows.Add(new[]{SealSurface(bottle,surfaces,-.004f,y+(edge?.0011f:0)),SealSurface(bottle,surfaces,.004f,y-(edge?.0011f:0))});
            }
            var vertices=rows.SelectMany(r=>r).ToArray();var triangles=new List<int>();
            for(int row=0;row<rows.Count-1;row++){int a=row*2;triangles.AddRange(new[]{a,a+2,a+1,a+1,a+2,a+3});}
            var mesh=new Mesh{name=name};mesh.vertices=vertices;mesh.triangles=triangles.ToArray();mesh.RecalculateNormals();mesh.RecalculateBounds();sealMeshes.Add(mesh);
            var node=new GameObject(name);node.transform.SetParent(parent,false);node.AddComponent<MeshFilter>().sharedMesh=mesh;node.AddComponent<MeshRenderer>().sharedMaterial=paper;
        }
        Material Material(string name,Color color,float metal,float gloss){var value=new Material(Shader.Find("Standard")){name=name,color=color};value.SetFloat("_Metallic",metal);value.SetFloat("_Glossiness",gloss);materials.Add(value);return value;}
        GameObject Box(Transform parent,string name,Vector3 position,Vector3 size,Material material,bool solid)
        {
            var node=GameObject.CreatePrimitive(PrimitiveType.Cube);node.name=name;node.transform.SetParent(parent,false);node.transform.localPosition=position;node.transform.localScale=size;node.GetComponent<Renderer>().sharedMaterial=material;if(!solid)RoomStage.Dispose(node.GetComponent<Collider>());return node;
        }
        void FixedBox(string name,Vector3 position,Vector3 size,Material material){fixedBody.Add(Box(transform,name,position,size,material,true).GetComponent<Collider>());}
        public Transform Part(string part)=>parts[part];
        public Collider ControlShape(string part)=>shapes[part];
        public Collider[] PartShapes(string part)=>parts[part].GetComponentsInChildren<Collider>();
        public bool PlacementHighlighted(string part)=>placementContours.TryGetValue(part,out var contour)&&contour!=null&&contour.GetComponentsInChildren<MeshRenderer>().Any(r=>r.name.StartsWith("Object contour")&&r.enabled&&r.gameObject.activeInHierarchy);
        void HighlightPlacements(Dictionary<string,object> state)
        {
            foreach(string part in new[]{"tray","shelf_0","shelf_1","shelf_2"})
            {
                if(!parts.ContainsKey(part))continue;
                bool show=held>=0&&(part=="shelf_"+held||part=="tray"&&held==D.I(state,"target_index",0)&&D.B(state,"read_"+held));
                if(show&&!placementContours.ContainsKey(part))placementContours[part]=InstallContour(parts[part],.0025f);
                if(placementContours.TryGetValue(part,out var contour))contour.SetHover(show);
            }
        }
        public ObjectContour InstallContour(Transform target,float width)
        {
            // An outline shell behind transparent glass would fill the pane with the hover colour.
            var pane=shapes["door"].GetComponent<Renderer>();bool visible=pane.enabled;pane.enabled=false;
            try{return ObjectContour.Install(target,width);}finally{pane.enabled=visible;}
        }
        public float BottleAngle(int index)=>Mathf.Repeat(angles[index],1);
        public float BottleTurns(int index)=>angles[index];
        public bool CanRotateBottle(int index)=>held==index&&travel[index]>=1;
        float Goal(string part)=>previewPart==part?previewValue:part=="door"?door:lockValue;
        float AngleGoal(int i)=>previewPart=="bottle_"+i?previewValue:angleGoals[i];
        public void PreviewPart(string part,float value){previewPart=part;previewValue=value;if(!Application.isPlaying){if(part=="door")actualDoor=value;else if(part=="latch")actualLatch=value;else angles[int.Parse(part.Substring(7))]=value;RenderPose();}}
        public void CancelPreview(){previewPart=null;}
        public void CompletePreview(){if(previewPart!=null&&previewPart.StartsWith("bottle_"))angleGoals[int.Parse(previewPart.Substring(7))]=previewValue;previewPart=null;}
        public void SetStockLayout(int target)
        {
            target=Mathf.Clamp(target,0,2);
            if(labelTarget!=target)
            {
                labelTarget=target;
                for(int i=0;i<3;i++)
                {
                    int status=(i-target+3)%3;
                    stockLabels[i].text=status==0?"ГОДЕН\nК ВЫДАЧЕ\nПЛОМБА ЦЕЛА":status==1?"ПОВРЕЖДЕНА\nПЛОМБА\nНЕ ВЫДАВАТЬ":"СПИСАНО\nНЕ ВЫДАВАТЬ";
                    stockBands[i].color=status==0?new Color(.17f,.34f,.21f):status==1?new Color(.52f,.13f,.08f):new Color(.27f,.27f,.24f);
                    for(int variant=0;variant<3;variant++)stockSeals[i,variant].gameObject.SetActive(variant==status);
                }
                RefreshLabelAtlas(labelFont);
            }
        }
        public void Apply(Dictionary<string,object> state,bool immediate=false)
        {
            SetStockLayout(D.I(state,"target_index",0));
            door=(float)D.F(state,"door");lockValue=(float)D.F(state,"latch");held=D.I(state,"held",-1);selected=D.I(state,"selected",-1);
            for(int i=0;i<3;i++)
            {
                float saved=(float)D.F(state,"angle_"+i);
                if(!known||immediate)angleGoals[i]=saved;
                else if(Mathf.Abs(Mathf.DeltaAngle(Mathf.Repeat(angleGoals[i],1)*360,saved*360))>.01f)angleGoals[i]+=Mathf.DeltaAngle(Mathf.Repeat(angleGoals[i],1)*360,saved*360)/360;
                int next=held==i?1:selected==i?2:0;
                if(next!=zones[i]){fromZones[i]=zones[i];zones[i]=next;starts[i]=bottles[i].localPosition;startScales[i]=bottles[i].localScale.x;travel[i]=0;}
            }
            if(!known||immediate||!Application.isPlaying)
            {
                actualDoor=door;actualLatch=lockValue;previewPart=null;
                for(int i=0;i<3;i++){angles[i]=angleGoals[i];travel[i]=1;bottles[i].localPosition=Position(i,zones[i]);bottles[i].localScale=Vector3.one*(zones[i]==1?inspectionScale:1);}
                RenderPose();
            }
            known=true;HighlightPlacements(state);
        }
        Vector3 Position(int i,int zone)=>zone==1?heldPosition:zone==2?trayPosition:origins[i];
        Vector3 Exit(int i)=>new Vector3(origins[i].x,origins[i].y+.040f,-.30f);
        void Update()
        {
            if(TesterPresentationPause.IsPaused(this))return;
            float now=TesterPresentationPause.Time(this),dt=Mathf.Clamp(now-previousClock,0,.05f);previousClock=now;
            AdvancePose(dt);
        }
        void AdvancePose(float dt)
        {
            dt=Mathf.Clamp(dt,0,.05f);
            actualDoor=Mathf.MoveTowards(actualDoor,Goal("door"),dt*1.7f);actualLatch=Mathf.MoveTowards(actualLatch,Goal("latch"),dt*3.5f);
            for(int i=0;i<3;i++)
            {
                angles[i]=Mathf.MoveTowards(angles[i],AngleGoal(i),dt*280/360);
                if(travel[i]>=1)continue;
                travel[i]=Mathf.Min(1,travel[i]+dt/1.05f);float t=Mathf.SmoothStep(0,1,travel[i]);var goal=Position(i,zones[i]);float scale=zones[i]==1?inspectionScale:1;
                if(fromZones[i]==0&&zones[i]==1)
                {
                    if(t<.40f){bottles[i].localPosition=Vector3.Lerp(starts[i],Exit(i),t/.40f);bottles[i].localScale=Vector3.one;}
                    else{bottles[i].localPosition=Vector3.Lerp(Exit(i),goal,(t-.40f)/.60f);bottles[i].localScale=Vector3.one*Mathf.Lerp(1,scale,(t-.40f)/.60f);}
                }
                else if(fromZones[i]==1&&zones[i]==0)
                {
                    if(t<.60f){bottles[i].localPosition=Vector3.Lerp(starts[i],Exit(i),t/.60f);bottles[i].localScale=Vector3.one*Mathf.Lerp(startScales[i],1,t/.60f);}
                    else{bottles[i].localPosition=Vector3.Lerp(Exit(i),goal,(t-.60f)/.40f);bottles[i].localScale=Vector3.one;}
                }
                else{bottles[i].localPosition=Vector3.Lerp(starts[i],goal,t)+Vector3.up*(Mathf.Sin(t*Mathf.PI)*.055f);bottles[i].localScale=Vector3.one*Mathf.Lerp(startScales[i],scale,t);}
            }
            RenderPose();
        }
        void RenderPose(){hinge.localRotation=Quaternion.Euler(0,105*Mathf.SmoothStep(0,1,actualDoor),0);latch.localPosition=latchRest+Vector3.up*(actualLatch*.065f);for(int i=0;i<3;i++)bottles[i].localRotation=Quaternion.Euler(0,angles[i]*360,0);}
        Bounds LocalVisualBounds(Transform root)
        {
            bool first=true;var result=new Bounds();
            foreach(var renderer in root.GetComponentsInChildren<MeshRenderer>())
            {
                if(renderer.GetComponent<TextMesh>()!=null||renderer.name.StartsWith("Object contour"))continue;
                var mesh=renderer.GetComponent<MeshFilter>();if(mesh==null)continue;var bounds=mesh.sharedMesh.bounds;
                for(int k=0;k<8;k++){var p=root.InverseTransformPoint(renderer.transform.TransformPoint(bounds.center+Vector3.Scale(bounds.extents,new Vector3((k&1)==0?-1:1,(k&2)==0?-1:1,(k&4)==0?-1:1))));if(first){result=new Bounds(p,Vector3.zero);first=false;}else result.Encapsulate(p);}
            }
            return result;
        }
        Bounds InRig(Transform node,Bounds bounds)
        {
            var result=new Bounds();for(int k=0;k<8;k++){var p=transform.InverseTransformPoint(node.TransformPoint(bounds.center+Vector3.Scale(bounds.extents,new Vector3((k&1)==0?-1:1,(k&2)==0?-1:1,(k&4)==0?-1:1))));if(k==0)result=new Bounds(p,Vector3.zero);else result.Encapsulate(p);}return result;
        }
        Bounds RigBox(Collider shape){var box=(BoxCollider)shape;return InRig(box.transform,new Bounds(box.center,box.size));}
        static bool Overlap(Bounds a,Bounds b){a.Expand(-.0006f);b.Expand(-.0006f);return a.Intersects(b);}
        public bool CheckClearances()
        {
            var stationary=fixedBody.Select(RigBox).ToArray();var moving=doorShapes.Where(s=>s!=null).Select(RigBox).ToArray();
            foreach(var leaf in moving)foreach(var body in stationary)if(Overlap(leaf,body))return false;
            var bounds=Enumerable.Range(0,3).Select(i=>InRig(bottles[i],bottleBounds[i])).ToArray();
            for(int i=0;i<3;i++)
            {
                if(bounds[i].min.y<-.0003f)return false;
                foreach(var body in stationary)if(Overlap(bounds[i],body))return false;
                foreach(var leaf in moving)if(Overlap(bounds[i],leaf))return false;
                for(int j=0;j<i;j++)if(Overlap(bounds[i],bounds[j]))return false;
            }
            return true;
        }
        Material Ink(string name,Color color){var ink=new Material(Resources.Load<Shader>("Shaders/ClockCutout")){name=name,color=color};ink.SetFloat("_Cutoff",.05f);materials.Add(ink);return ink;}
        void RefreshLabelAtlas(Font rebuilt){if(rebuilt!=labelFont||labelFont==null)return;var atlas=labelFont.material.mainTexture;if(labelInk!=null)labelInk.mainTexture=atlas;}
        void LateUpdate(){RefreshLabelAtlas(labelFont);}
        void OnDestroy(){Font.textureRebuilt-=RefreshLabelAtlas;foreach(var material in materials)RoomStage.Dispose(material);foreach(var mesh in sealMeshes)RoomStage.Dispose(mesh);}
    }
}
