using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
namespace AfterTheKnock
{
    // The equipment is world geometry; the camera's existing light also illuminates its small moving parts.
    public sealed class GeneratorMechanism : MonoBehaviour
    {
        Transform wrench,needle,lever,primer,mountingBolt;
        public Transform IsolationControl=>lever;public Transform BoltControl=>mountingBolt;public Transform PrimerControl=>primer;
        public Transform StartControl {get;private set;}public Transform FuelControl {get;private set;}
        float leverPreview=-1,shownLever;
        Vector3 rest,primerRest;float pressure,shownPressure,angle,stroke,runBlend;bool running,isolated;
        Material[] ownedMaterials;Texture2D dialPrinting;Coroutine pumpAnimation;
        readonly List<Mesh> ownedMeshes=new List<Mesh>();
        public static GeneratorMechanism Install(Transform engine)
        {
            var m=engine.GetComponent<GeneratorMechanism>();if(m!=null)return m;
            m=engine.gameObject.AddComponent<GeneratorMechanism>();m.rest=engine.localPosition;
            var steel=Surface("Generator brushed steel",new Color(.39f,.43f,.44f),.75f,.31f);
            var panelPaint=Surface("Generator service plate enamel",new Color(.25f,.29f,.28f),.35f,.24f);
            var rubber=Surface("Generator rubber and dial ink",new Color(.052f,.058f,.055f),0,.13f);
            var ivory=Surface("Generator printed pressure dial",new Color(.96f,.95f,.91f),0,.09f);
            m.ownedMaterials=new[]{steel,panelPaint,rubber,ivory};
            // Keep the actual mechanism left of the reading panel, inside the illuminated close-up.
            m.MeshPart(engine,"Service panel",new Vector3(-.08f,.035f,-.398f),RoundedPlate(.43f,.42f,.052f,.024f),panelPaint);
            foreach(float x in new[]{-.255f,.095f})foreach(float y in new[]{-.128f,.198f})
                m.Screw(engine,"Service plate screw",new Vector3(x,y,-.429f),.009f,steel,rubber);
            m.BuildPressureGauge(engine,steel,rubber,ivory);m.BuildIsolator(engine,steel,rubber);m.BuildPrimer(engine,steel,rubber);
            m.StartControl=Group(engine,"Physical generator starter",new Vector3(.21f,-.13f,-.452f));Cylinder(m.StartControl,"Starter push button",Vector3.zero,.025f,.025f,rubber);
            m.FuelControl=Group(engine,"Physical fuel valve",new Vector3(.30f,.10f,-.40f));Cylinder(m.FuelControl,"Fuel valve spindle",Vector3.zero,.02f,.022f,steel);Part(m.FuelControl,"Fuel valve handle",PrimitiveType.Cube,new Vector3(0,0,-.022f),new Vector3(.095f,.022f,.020f),rubber);
            m.mountingBolt=m.MeshPart(engine,"Mounting bolt",new Vector3(-.40f,-.27f,-.38f),HollowHexHead(.031f,.010f,.035f),steel).transform;
            m.wrench=Group(engine,"Service wrench pivot",m.mountingBolt.localPosition+Vector3.back*.035f);
            var key=Resources.Load<GameObject>("Environment/PolyHaven/combination_wrench");
            if(key!=null)
            {
                var prop=Instantiate(key,m.wrench);prop.name="Real combination wrench";
                prop.transform.localRotation=Quaternion.Euler(90,90,0);prop.transform.localPosition=new Vector3(.145f,0,-.02f);
                foreach(var child in prop.GetComponentsInChildren<Transform>())child.gameObject.layer=engine.gameObject.layer;
            }
            else
            {
                Part(m.wrench,"Spanner handle",PrimitiveType.Cube,new Vector3(.16f,0,0),new Vector3(.31f,.035f,.024f),steel);
                foreach(float y in new[]{-.035f,.035f})Part(m.wrench,"Spanner open jaw",PrimitiveType.Cube,new Vector3(-.023f,y,0),new Vector3(.08f,.025f,.028f),steel);
            }
            return m;
        }
        static Material Surface(string name,Color color,float metal,float gloss)
        {var material=new Material(Shader.Find("Standard")){name=name,color=color};material.SetFloat("_Metallic",metal);material.SetFloat("_Glossiness",gloss);return material;}
        static Transform Group(Transform parent,string name,Vector3 position)
        {var node=new GameObject(name).transform;node.SetParent(parent,false);node.localPosition=position;node.gameObject.layer=parent.gameObject.layer;return node;}
        static GameObject Part(Transform parent,string name,PrimitiveType shape,Vector3 position,Vector3 scale,Material material)
        {
            var node=GameObject.CreatePrimitive(shape);node.name=name;node.transform.SetParent(parent,false);node.transform.localPosition=position;node.transform.localScale=scale;node.layer=parent.gameObject.layer;
            node.GetComponent<Renderer>().sharedMaterial=material;RoomStage.Dispose(node.GetComponent<Collider>());return node;
        }
        static GameObject Cylinder(Transform parent,string name,Vector3 position,float radius,float depth,Material material)
        {
            var node=Part(parent,name,PrimitiveType.Cylinder,position,new Vector3(radius*2,depth*.5f,radius*2),material);
            node.transform.localRotation=Quaternion.Euler(90,0,0);return node;
        }
        GameObject MeshPart(Transform parent,string name,Vector3 position,Mesh mesh,Material material)
        {
            ownedMeshes.Add(mesh);var node=Group(parent,name,position).gameObject;
            node.AddComponent<MeshFilter>().sharedMesh=mesh;node.AddComponent<MeshRenderer>().sharedMaterial=material;return node;
        }
        void Screw(Transform parent,string name,Vector3 position,float radius,Material steel,Material ink)
        {
            var root=Group(parent,name,position);Cylinder(root,"Slotted screw head",Vector3.zero,radius,.006f,steel);
            Part(root,"Recessed screw slot",PrimitiveType.Cube,new Vector3(0,0,-.0034f),new Vector3(radius*1.35f,.0017f,.0007f),ink);
        }
        void BuildPressureGauge(Transform engine,Material steel,Material rubber,Material ivory)
        {
            var gauge=Group(engine,"Analog pressure gauge",new Vector3(-.08f,.112f,-.45f));
            Cylinder(gauge,"Pressure gauge housing",Vector3.zero,.128f,.035f,steel);
            Cylinder(gauge,"Pressure dial gasket",new Vector3(0,0,-.019f),.111f,.009f,rubber);
            MeshPart(gauge,"Rounded pressure gauge bezel",new Vector3(0,0,-.024f),Torus(.117f,.012f,64,12),steel);
            dialPrinting=DialTexture();ivory.mainTexture=dialPrinting;
            MeshPart(gauge,"Pressure dial face",new Vector3(0,0,-.025f),Disc(.106f,64),ivory);
            foreach(float degrees in new[]{45f,135f,225f,315f})
            {float a=degrees*Mathf.Deg2Rad;Screw(gauge,"Pressure bezel screw",new Vector3(Mathf.Cos(a)*.117f,Mathf.Sin(a)*.117f,-.037f),.005f,steel,rubber);}
            needle=Group(gauge,"Pressure needle",new Vector3(0,0,-.034f));
            MeshPart(needle,"Tapered pressure pointer",Vector3.zero,PointerMesh(),rubber);
            Cylinder(gauge,"Pressure needle hub",new Vector3(0,0,-.037f),.011f,.010f,steel);
            Cylinder(gauge,"Pressure hub rivet",new Vector3(0,0,-.043f),.004f,.003f,rubber);
            needle.localRotation=Quaternion.Euler(0,0,135);
        }
        void BuildIsolator(Transform engine,Material steel,Material rubber)
        {
            var socket=Group(engine,"Isolation switch socket",new Vector3(.083f,-.105f,-.438f));
            Cylinder(socket,"Isolation switch mounting washer",Vector3.zero,.026f,.016f,steel);
            MeshPart(socket,"Isolation switch locking nut",new Vector3(0,0,-.010f),HollowHexHead(.020f,.008f,.010f),steel);
            lever=Group(engine,"Isolation lever",new Vector3(.083f,-.105f,-.46f));
            Part(lever,"Polished isolator stem",PrimitiveType.Cylinder,new Vector3(0,.041f,0),new Vector3(.012f,.048f,.012f),steel);
            Part(lever,"Rounded isolator grip",PrimitiveType.Capsule,new Vector3(0,.088f,0),new Vector3(.029f,.026f,.029f),rubber);
            Part(lever,"Isolator grip end cap",PrimitiveType.Sphere,new Vector3(0,.113f,0),new Vector3(.020f,.014f,.020f),steel);
        }
        void BuildPrimer(Transform engine,Material steel,Material rubber)
        {
            Cylinder(engine,"Primer stationary collar",new Vector3(-.205f,-.09f,-.441f),.025f,.018f,steel);
            Cylinder(engine,"Primer shaft gasket",new Vector3(-.205f,-.09f,-.452f),.016f,.008f,rubber);
            primer=Group(engine,"Manual primer handle",new Vector3(-.205f,-.09f,-.463f));primerRest=primer.localPosition;
            Cylinder(primer,"Primer sliding shaft",new Vector3(0,0,-.022f),.009f,.067f,steel);
            Cylinder(primer,"Primer rounded palm button",new Vector3(0,0,-.061f),.029f,.018f,rubber);
            MeshPart(primer,"Primer grip curved lip",new Vector3(0,0,-.061f),Torus(.0235f,.006f,40,8),rubber);
            Cylinder(primer,"Primer cap inset",new Vector3(0,0,-.072f),.016f,.0025f,steel);
        }
        public void Set(float p,float degrees,float s,bool isolate,bool run,bool toolVisible=true)
        {pressure=Mathf.Clamp01(p);angle=degrees;stroke=s;isolated=isolate;running=run;wrench.gameObject.SetActive(!running&&toolVisible);}
        public void PreviewIsolation(float amount){leverPreview=amount<=0?-1:Mathf.Clamp01(amount);}
        public void SetFuelValve(bool open){if(FuelControl!=null)FuelControl.localRotation=Quaternion.Euler(0,0,open?90:0);}
        void Update()
        {
            if(needle==null)return;
            shownPressure=Mathf.Lerp(shownPressure,pressure,1-Mathf.Exp(-12*Time.unscaledDeltaTime));
            needle.localRotation=Quaternion.Euler(0,0,Mathf.Lerp(135,-135,shownPressure));
            shownLever=Mathf.MoveTowards(shownLever,leverPreview>=0?leverPreview:isolated?1:0,Time.unscaledDeltaTime*6);
            lever.localRotation=Quaternion.Euler(0,0,Mathf.Lerp(40,140,shownLever));wrench.localRotation=Quaternion.Euler(0,0,-stroke);
            mountingBolt.localRotation=Quaternion.Euler(0,0,-angle);
            runBlend=Mathf.MoveTowards(runBlend,running?1:0,Time.unscaledDeltaTime*2);
            transform.localPosition=rest+Vector3.up*(Mathf.Sin(TesterPresentationPause.Time(this)*42)*.003f*runBlend);
        }
        public void Pump()
        {
            if(primer==null)return;if(pumpAnimation!=null)StopCoroutine(pumpAnimation);
            primer.localPosition=primerRest;pumpAnimation=StartCoroutine(TesterPresentationPause.Run(this,PumpMotion()));
        }
        IEnumerator PumpMotion()
        {
            float t=0;while(t<.3f){t=Mathf.Min(.3f,t+Time.unscaledDeltaTime);primer.localPosition=primerRest+Vector3.forward*(Mathf.Sin(t/.3f*Mathf.PI)*.04f);yield return null;}
            primer.localPosition=primerRest;pumpAnimation=null;
        }
        static Mesh Disc(float radius,int segments)
        {
            var vertices=new List<Vector3>{Vector3.zero};var uv=new List<Vector2>{new Vector2(.5f,.5f)};var triangles=new List<int>();
            for(int i=0;i<segments;i++){float a=i*Mathf.PI*2/segments;var p=new Vector2(Mathf.Cos(a),Mathf.Sin(a));vertices.Add(new Vector3(p.x*radius,p.y*radius,0));uv.Add(p*.5f+Vector2.one*.5f);}
            for(int i=0;i<segments;i++)triangles.AddRange(new[]{0,1+(i+1)%segments,1+i});
            return MakeMesh("Printed round instrument face",vertices,triangles,uv);
        }
        static Mesh PointerMesh()
        {
            // The pivot is at the hub, with a narrow tip and a short weighted tail.
            var vertices=new List<Vector3>{new Vector3(-.0038f,-.018f,0),new Vector3(.0038f,-.018f,0),new Vector3(.0015f,.077f,0),new Vector3(0,.087f,0),new Vector3(-.0015f,.077f,0)};
            return MakeMesh("Tapered analog pressure needle",vertices,new List<int>{0,2,1,0,3,2,0,4,3});
        }
        static Mesh Torus(float radius,float tube,int rings,int sides)
        {
            var vertices=new List<Vector3>();var normals=new List<Vector3>();var triangles=new List<int>();
            for(int ring=0;ring<=rings;ring++)for(int side=0;side<=sides;side++)
            {
                float a=ring*Mathf.PI*2/rings,b=side*Mathf.PI*2/sides;var radial=new Vector3(Mathf.Cos(a),Mathf.Sin(a),0);var normal=radial*Mathf.Cos(b)+Vector3.forward*Mathf.Sin(b);
                vertices.Add(radial*radius+normal*tube);normals.Add(normal);
            }
            for(int ring=0;ring<rings;ring++)for(int side=0;side<sides;side++){int a=ring*(sides+1)+side,b=a+1,c=a+sides+1,d=c+1;triangles.AddRange(new[]{a,c,b,b,c,d});}
            var mesh=MakeMesh("Rounded instrument metal lip",vertices,triangles);mesh.SetNormals(normals);return mesh;
        }
        static Mesh HollowHexHead(float outer,float inner,float depth)
        {
            const int sides=6;var vertices=new List<Vector3>();var triangles=new List<int>();
            for(int ring=0;ring<4;ring++)for(int side=0;side<sides;side++){float a=(30+side*60)*Mathf.Deg2Rad,r=ring%2==0?outer:inner;vertices.Add(new Vector3(Mathf.Cos(a)*r,Mathf.Sin(a)*r,ring<2?-depth*.5f:depth*.5f));}
            for(int side=0;side<sides;side++)
            {
                int a=side,b=(side+1)%sides;
                triangles.AddRange(new[]{a,b+6,b,a,a+6,b+6,a,b,b+12,a,b+12,a+12,a+6,b+18,b+6,a+6,a+18,b+18,a+12,b+12,b+18,a+12,b+18,a+18});
            }
            return MakeMesh("Hexagonal socket fastening",vertices,triangles);
        }
        static Mesh RoundedPlate(float width,float height,float depth,float radius)
        {
            const int steps=6;int sides=4*(steps+1);var vertices=new List<Vector3>();var triangles=new List<int>();
            for(int ring=0;ring<3;ring++)for(int corner=0;corner<4;corner++)for(int step=0;step<=steps;step++)
            {
                float inset=ring==2?.006f:0,r=radius-inset,halfX=width*.5f-inset,halfY=height*.5f-inset,a=(corner*90+step*90f/steps)*Mathf.Deg2Rad;
                float centerX=(corner==0||corner==3?1:-1)*(halfX-r),centerY=(corner<2?1:-1)*(halfY-r);
                vertices.Add(new Vector3(centerX+Mathf.Cos(a)*r,centerY+Mathf.Sin(a)*r,ring==0?depth*.5f:ring==1?-depth*.5f+.006f:-depth*.5f));
            }
            for(int ring=0;ring<2;ring++)for(int side=0;side<sides;side++){int a=ring*sides+side,b=ring*sides+(side+1)%sides,c=a+sides,d=b+sides;triangles.AddRange(new[]{a,c,b,b,c,d});}
            int center=vertices.Count;vertices.Add(new Vector3(0,0,-depth*.5f));for(int side=0;side<sides;side++)triangles.AddRange(new[]{center,2*sides+(side+1)%sides,2*sides+side});
            return MakeMesh("Beveled generator service plate",vertices,triangles);
        }
        static Mesh MakeMesh(string name,List<Vector3> vertices,List<int> triangles,List<Vector2> uv=null)
        {var mesh=new Mesh{name=name};mesh.SetVertices(vertices);mesh.SetTriangles(triangles,0);if(uv!=null)mesh.SetUVs(0,uv);mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;}
        static Vector2 ScalePoint(float pressure,float radius)
        {float a=Mathf.Lerp(135,-135,pressure)*Mathf.Deg2Rad;return new Vector2(-Mathf.Sin(a),Mathf.Cos(a))*radius;}
        static Texture2D DialTexture()
        {
            const int size=512;var pixels=new Color[size*size];var paper=new Color(.79f,.78f,.70f);var ink=new Color(.075f,.084f,.078f);
            for(int y=0;y<size;y++)for(int x=0;x<size;x++){float speckle=(((x*17+y*29)%23)/23f-.5f)*.012f;pixels[y*size+x]=paper+new Color(speckle,speckle,speckle,0);}
            Action<Vector2,Vector2,float,Color> stroke=(a,b,width,color)=>PaintStroke(pixels,size,a,b,width,color);
            for(int i=0;i<=20;i++){bool major=i%2==0;stroke(ScalePoint(i/20f,major?.77f:.825f),ScalePoint(i/20f,.90f),major?2.2f:1.15f,ink);}
            for(int i=0;i<48;i++)stroke(ScalePoint(Mathf.Lerp(.58f,.97f,i/48f),.95f),ScalePoint(Mathf.Lerp(.58f,.97f,(i+1)/48f),.95f),3.2f,new Color(.25f,.38f,.29f));
            for(int i=0;i<5;i++)stroke(ScalePoint(Mathf.Lerp(.97f,1,i/5f),.95f),ScalePoint(Mathf.Lerp(.97f,1,(i+1)/5f),.95f),3.2f,new Color(.53f,.20f,.15f));
            for(int value=0;value<=10;value+=2)Print(stroke,value.ToString(),ScalePoint(value/10f,.62f),.045f,.083f,1.55f,ink);
            Print(stroke,"BAR",new Vector2(0,-.28f),.050f,.075f,1.45f,ink);
            var texture=new Texture2D(size,size,TextureFormat.RGB24,true){name="Analog pressure gauge / printed divisions",filterMode=FilterMode.Trilinear,wrapMode=TextureWrapMode.Clamp};texture.SetPixels(pixels);texture.Apply();return texture;
        }
        static void PaintStroke(Color[] pixels,int size,Vector2 from,Vector2 to,float width,Color ink)
        {
            from=(from*.5f+Vector2.one*.5f)*(size-1);to=(to*.5f+Vector2.one*.5f)*(size-1);float radius=width*.5f;
            int x0=Mathf.Clamp(Mathf.FloorToInt(Mathf.Min(from.x,to.x)-radius-1),0,size-1),x1=Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(from.x,to.x)+radius+1),0,size-1);
            int y0=Mathf.Clamp(Mathf.FloorToInt(Mathf.Min(from.y,to.y)-radius-1),0,size-1),y1=Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(from.y,to.y)+radius+1),0,size-1);
            var segment=to-from;float length=Mathf.Max(.0001f,segment.sqrMagnitude);
            for(int y=y0;y<=y1;y++)for(int x=x0;x<=x1;x++){var point=new Vector2(x,y);float along=Mathf.Clamp01(Vector2.Dot(point-from,segment)/length),distance=Vector2.Distance(point,from+segment*along);float opacity=Mathf.Clamp01(radius+.7f-distance);if(opacity>0)pixels[y*size+x]=Color.Lerp(pixels[y*size+x],ink,opacity);}
        }
        static void Print(Action<Vector2,Vector2,float,Color> stroke,string text,Vector2 center,float width,float height,float weight,Color ink)
        {
            float spacing=width*.35f,total=text.Length*width+(text.Length-1)*spacing;var origin=center-new Vector2(total*.5f,height*.5f);
            for(int index=0;index<text.Length;index++)foreach(var path in Glyph(text[index]))for(int i=1;i<path.Length;i++)
                stroke(origin+new Vector2(index*(width+spacing)+path[i-1].x*width,path[i-1].y*height),origin+new Vector2(index*(width+spacing)+path[i].x*width,path[i].y*height),weight,ink);
        }
        static Vector2[][] Glyph(char glyph)
        {
            Func<float[],Vector2[]> path=values=>{var points=new Vector2[values.Length/2];for(int i=0;i<points.Length;i++)points[i]=new Vector2(values[i*2],values[i*2+1]);return points;};
            switch(glyph)
            {
                case '0':return new[]{path(new[]{.2f,0,.8f,0,1,.2f,1,.8f,.8f,1,.2f,1,0,.8f,0,.2f,.2f,0})};
                case '1':return new[]{path(new[]{.2f,.75f,.55f,1,.55f,0}),path(new[]{.15f,0,.95f,0})};
                case '2':return new[]{path(new[]{0,.78f,.12f,.94f,.34f,1,.66f,1,.9f,.90f,1,.73f,.93f,.53f,0,0,1,0})};
                case '4':return new[]{path(new[]{.75f,0,.75f,1,0,.3f,1,.3f})};
                case '6':return new[]{path(new[]{.85f,.98f,.45f,1,.15f,.83f,0,.48f,.05f,.14f,.3f,0,.73f,0,.97f,.18f,1,.40f,.84f,.56f,.35f,.60f,0,.49f})};
                case '8':return new[]{path(new[]{.5f,.5f,.15f,.62f,0,.82f,.18f,1,.82f,1,1,.82f,.85f,.62f,.5f,.5f,.12f,.35f,0,.18f,.18f,0,.82f,0,1,.18f,.88f,.35f,.5f,.5f})};
                case 'B':return new[]{path(new[]{0,0,0,1,.7f,1,1,.85f,1,.65f,.7f,.5f,0,.5f,.7f,.5f,1,.35f,1,.15f,.7f,0,0,0})};
                case 'A':return new[]{path(new[]{0,0,.5f,1,1,0}),path(new[]{.22f,.4f,.78f,.4f})};
                case 'R':return new[]{path(new[]{0,0,0,1,.7f,1,1,.85f,1,.65f,.7f,.5f,0,.5f,.6f,.5f,1,0})};
                default:return new Vector2[0][];
            }
        }
        void OnDestroy()
        {
            transform.localPosition=rest;if(ownedMaterials!=null)foreach(var material in ownedMaterials)if(material!=null)RoomStage.Dispose(material);
            foreach(var mesh in ownedMeshes)if(mesh!=null)RoomStage.Dispose(mesh);if(dialPrinting!=null)RoomStage.Dispose(dialPrinting);
        }
    }
}
