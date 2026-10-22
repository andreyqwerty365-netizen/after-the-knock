using System;
using System.Linq;
using UnityEngine;

namespace AfterTheKnock
{
    public sealed class AlarmClockFace : MonoBehaviour
    {
        public float Minute,Setting=.25f;
        Transform hour,minute,second,signal;
        float hourRest,minuteRest,secondRest;
        Mesh signalMesh;
        Material signalMaterial;
        [Serializable] public sealed class Manifest
        {
            public float scale;
            public Vector3 dialCenter,alarmHandPivot;
        }
        public static Manifest ReadManifest()=>JsonUtility.FromJson<Manifest>(Resources.Load<TextAsset>("Environment/AlarmClock/parts-manifest").text);
        public static AlarmClockFace Install(Transform clock)
        {
            var face=clock.gameObject.AddComponent<AlarmClockFace>();face.Build();return face;
        }
        void Build()
        {
            hour=Find("HourHand");minute=Find("MinuteHand");second=Find("SecondHand");
            hourRest=TipAngle(hour);minuteRest=TipAngle(minute);secondRest=TipAngle(second);
            signal=new GameObject("Separate red alarm hand").transform;signal.SetParent(transform,false);signal.gameObject.layer=gameObject.layer;signal.localPosition=ReadManifest().alarmHandPivot;
            var outline=new[]{new Vector2(-.0017f,-.015f),new Vector2(.0017f,-.015f),new Vector2(.0017f,.060f),new Vector2(.004f,.060f),new Vector2(0,.085f),new Vector2(-.004f,.060f),new Vector2(-.0017f,.060f)};
            var vertices=new Vector3[outline.Length*2];var triangles=new System.Collections.Generic.List<int>();
            for(int i=0;i<outline.Length;i++){vertices[i]=new Vector3(outline[i].x,outline[i].y,-.0003f);vertices[i+outline.Length]=new Vector3(outline[i].x,outline[i].y,.0003f);}
            for(int i=1;i<outline.Length-1;i++){triangles.AddRange(new[]{0,i+1,i,outline.Length,outline.Length+i,outline.Length+i+1});}
            for(int i=0;i<outline.Length;i++){int j=(i+1)%outline.Length;triangles.AddRange(new[]{i,j,j+outline.Length,i,j+outline.Length,i+outline.Length});}
            signalMesh=new Mesh{name="Thin separate alarm indicator"};signalMesh.vertices=vertices;signalMesh.triangles=triangles.ToArray();signalMesh.RecalculateNormals();signalMesh.RecalculateBounds();
            signalMaterial=new Material(Shader.Find("Standard")){name="Alarm hand red enamel",color=new Color(.62f,.09f,.035f)};signalMaterial.SetFloat("_Metallic",.55f);signalMaterial.SetFloat("_Glossiness",.4f);
            signal.gameObject.AddComponent<MeshFilter>().sharedMesh=signalMesh;signal.gameObject.AddComponent<MeshRenderer>().sharedMaterial=signalMaterial;Pose();
        }
        Transform Find(string name)=>GetComponentsInChildren<Transform>(true).Single(t=>t.name==name);
        static float TipAngle(Transform hand)
        {
            var vertices=hand.GetComponent<MeshFilter>().sharedMesh.vertices;Vector2 tip=Vector2.zero;
            foreach(var vertex in vertices)if(new Vector2(vertex.x,vertex.y).sqrMagnitude>tip.sqrMagnitude)tip=new Vector2(vertex.x,vertex.y);
            return Mathf.Atan2(tip.x,tip.y)*Mathf.Rad2Deg;
        }
        public void Set(float time,float setting){Minute=time;Setting=setting;Pose();}
        public void Pose()
        {
            hour.localRotation=Quaternion.Euler(0,0,hourRest-Mathf.Repeat(Minute,720)*.5f);
            minute.localRotation=Quaternion.Euler(0,0,minuteRest-Mathf.Repeat(Minute,60)*6);
            float seconds=Application.isPlaying?Mathf.Floor(TesterPresentationPause.Time(this))%60:0;
            second.localRotation=Quaternion.Euler(0,0,secondRest-seconds*6);signal.localRotation=Quaternion.Euler(0,0,-Setting*360);
        }
        void Update(){if(!TesterPresentationPause.IsPaused(this))Pose();}
        void OnDestroy(){if(signalMesh!=null)RoomStage.Dispose(signalMesh);if(signalMaterial!=null)RoomStage.Dispose(signalMaterial);}
    }
}
