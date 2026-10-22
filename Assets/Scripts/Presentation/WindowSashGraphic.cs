using UnityEngine;
using UnityEngine.UI;
namespace AfterTheKnock
{
    // A hinged sash viewed from the room. The jamb and exterior stay stationary.
    public sealed class WindowSashGraphic : MaskableGraphic
    {
        public RectTransform Handle,Grip;
        public bool Closed {get;private set;}
        public float OpenAmount {get;private set;}
        float target;
        public void SetClosed(bool closed,bool animate=true)
        {Closed=closed;target=closed?0:1;if(!animate||GamePreferences.MotionScale==0)OpenAmount=target;RefreshGeometry();}
        void Update()
        {
            if(Mathf.Approximately(OpenAmount,target))return;
            OpenAmount=Mathf.MoveTowards(OpenAmount,target,Time.unscaledDeltaTime/.48f);RefreshGeometry();
        }
        Vector2 Project(float u,float v)
        {
            var r=rectTransform.rect;float angle=Mathf.SmoothStep(0,1,OpenAmount)*55*Mathf.Deg2Rad;
            float perspective=1/(1-Mathf.Sin(angle)*u*.18f);
            return new Vector2(r.xMin+u*r.width*Mathf.Cos(angle)*perspective,r.center.y+(v-.5f)*r.height*perspective);
        }
        void RefreshGeometry()
        {
            SetVerticesDirty();if(Handle!=null)Handle.anchoredPosition=Project(.94f,.5f);if(Grip!=null)Grip.localRotation=Quaternion.Euler(0,0,Closed?0:75);
        }
        void Quad(VertexHelper helper,Vector2 a,Vector2 b,Vector2 c,Vector2 d,Color tint)
        {
            int start=helper.currentVertCount;helper.AddVert(a,tint,Vector2.zero);helper.AddVert(b,tint,Vector2.zero);helper.AddVert(c,tint,Vector2.zero);helper.AddVert(d,tint,Vector2.zero);
            helper.AddTriangle(start,start+1,start+2);helper.AddTriangle(start+2,start+3,start);
        }
        void Panel(VertexHelper helper,float left,float bottom,float right,float top,Color tint)
        {Quad(helper,Project(left,bottom),Project(left,top),Project(right,top),Project(right,bottom),tint);}
        protected override void OnPopulateMesh(VertexHelper helper)
        {
            helper.Clear();var wood=new Color(.25f,.17f,.095f,.98f);var edge=new Color(.46f,.33f,.19f,.9f);
            Panel(helper,0,0,1,1,new Color(.12f,.20f,.19f,.10f));
            Panel(helper,0,0,.026f,1,wood);Panel(helper,.974f,0,1,1,wood);Panel(helper,0,0,1,.02f,wood);Panel(helper,0,.98f,1,1,wood);
            Panel(helper,.492f,0,.508f,1,wood);Panel(helper,0,.493f,1,.507f,wood);
            Panel(helper,.026f,.02f,.030f,.98f,edge);Panel(helper,.970f,.02f,.974f,.98f,edge);
        }
    }
}
