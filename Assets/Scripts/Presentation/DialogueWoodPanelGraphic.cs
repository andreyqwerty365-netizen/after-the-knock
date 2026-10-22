using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace AfterTheKnock
{
    /// <summary>Real diffuse wood on a fitted UI mesh; the frame is a hollow ring with small chips.</summary>
    public sealed class DialogueWoodPanelGraphic:MaskableGraphic
    {
        Texture2D wood;
        public bool Frame{get;private set;}
        public override Texture mainTexture=>wood!=null?wood:Texture2D.whiteTexture;
        public void Configure(Texture2D texture,bool frame)
        {wood=texture;if(wood!=null)wood.wrapMode=TextureWrapMode.Repeat;Frame=frame;raycastTarget=false;color=frame?new Color(.40f,.39f,.37f,1):new Color(.56f,.52f,.47f,1);SetAllDirty();}
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();var rect=GetPixelAdjustedRect();if(rect.width<4||rect.height<4)return;
            if(Frame)
            {
                var outer=Contour(rect,24);var inner=Contour(Inset(rect,16),10);
                for(int i=0;i<outer.Count;i++)
                {
                    float chip=(i*37+19)%17==0?2.8f:(i*13+7)%11==0?1.3f:0;
                    if(chip>0)outer[i]=Vector2.MoveTowards(outer[i],rect.center,chip);
                }
                for(int i=0;i<outer.Count;i++){int next=(i+1)%outer.Count;Quad(mesh,outer[i],outer[next],inner[next],inner[i],rect,color);}
            }
            else
            {
                var points=Contour(Inset(rect,13),13);int center=mesh.currentVertCount;Vertex(mesh,rect.center,rect,color);
                foreach(var point in points)Vertex(mesh,point,rect,color);
                for(int i=0;i<points.Count;i++)mesh.AddTriangle(center,center+1+i,center+1+(i+1)%points.Count);
            }
        }
        static Rect Inset(Rect rect,float inset)=>new Rect(rect.x+inset,rect.y+inset,Mathf.Max(1,rect.width-inset*2),Mathf.Max(1,rect.height-inset*2));
        static List<Vector2> Contour(Rect rect,float radius)
        {
            radius=Mathf.Min(radius,rect.width*.5f,rect.height*.5f);var points=new List<Vector2>(56);
            var centers=new[]{new Vector2(rect.xMax-radius,rect.yMax-radius),new Vector2(rect.xMax-radius,rect.yMin+radius),new Vector2(rect.xMin+radius,rect.yMin+radius),new Vector2(rect.xMin+radius,rect.yMax-radius)};
            for(int corner=0;corner<4;corner++)
            {
                for(int step=0;step<=8;step++){float angle=(90-corner*90-step*90/8f)*Mathf.Deg2Rad;points.Add(centers[corner]+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*radius);}
                var start=points[points.Count-1];float nextAngle=(90-((corner+1)%4)*90)*Mathf.Deg2Rad;var end=centers[(corner+1)%4]+new Vector2(Mathf.Cos(nextAngle),Mathf.Sin(nextAngle))*radius;
                for(int step=1;step<=5;step++)points.Add(Vector2.Lerp(start,end,step/6f));
            }
            return points;
        }
        void Vertex(VertexHelper mesh,Vector2 point,Rect rect,Color tint)
        {
            // Keep grain scale consistent as the panel grows; repeating textures avoid stretching the bark.
            var uv=Frame?new Vector2((point.x-rect.xMin)/240f,(point.y-rect.yMin)/320f):new Vector2((point.x-rect.xMin)/620f,(point.y-rect.yMin)/620f);
            mesh.AddVert(new Vector3(point.x,point.y,0),tint,uv);
        }
        void Quad(VertexHelper mesh,Vector2 a,Vector2 b,Vector2 c,Vector2 d,Rect rect,Color tint)
        {int first=mesh.currentVertCount;Vertex(mesh,a,rect,tint);Vertex(mesh,b,rect,tint);Vertex(mesh,c,rect,tint);Vertex(mesh,d,rect,tint);mesh.AddTriangle(first,first+1,first+2);mesh.AddTriangle(first,first+2,first+3);}
    }
    public sealed class DialogueWoodWearGraphic:MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();var rect=GetPixelAdjustedRect();if(rect.width<70||rect.height<70)return;
            var light=new Color(.76f,.64f,.44f,.055f);var dark=new Color(.02f,.018f,.014f,.15f);
            for(int i=0;i<15;i++)
            {
                float x=.08f+((i*47+13)%89)/100f*.84f,y=.08f+((i*31+7)%83)/100f*.84f;
                var start=new Vector2(rect.xMin+rect.width*x,rect.yMin+rect.height*y);
                var end=start+new Vector2(8+(i*7)%23,9+(i*13)%34);
                Stroke(mesh,start,end,.4f,i%3==0?dark:light);
            }
            Stroke(mesh,new Vector2(rect.xMin+19,rect.yMax-30),new Vector2(rect.xMin+32,rect.yMax-23),1.2f,light);
            Stroke(mesh,new Vector2(rect.xMax-31,rect.yMin+21),new Vector2(rect.xMax-19,rect.yMin+37),1.1f,light);
        }
        static void Stroke(VertexHelper mesh,Vector2 start,Vector2 end,float width,Color tint)
        {
            var direction=(end-start).normalized;var normal=new Vector2(-direction.y,direction.x)*width*.5f;int first=mesh.currentVertCount;
            foreach(var point in new[]{start-normal,start+normal,end+normal,end-normal})mesh.AddVert(new Vector3(point.x,point.y,0),tint,Vector2.zero);
            mesh.AddTriangle(first,first+1,first+2);mesh.AddTriangle(first,first+2,first+3);
        }
    }
}
