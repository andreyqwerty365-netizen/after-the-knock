using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
namespace AfterTheKnock
{
    /// <summary>Small circular grab area follows the imported spindle in rendered screen coordinates.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class PrologueDialTarget:MaskableGraphic,IPointerEnterHandler,IPointerExitHandler,ICanvasRaycastFilter
    {
        BunkerPrologueStage stage;RawImage surface;bool hover,illuminated;
        bool Captured=>GetComponent<PhysicalControlCue>()?.Held==true;
        public void Configure(BunkerPrologueStage view,RawImage picture){stage=view;surface=picture;raycastTarget=true;rectTransform.anchorMin=rectTransform.anchorMax=Vector2.zero;LateUpdate();}
        void LateUpdate()
        {
            bool visible=hover||Captured;if(illuminated!=visible){illuminated=visible;SetVerticesDirty();}
            if(stage==null||stage.TuningDial==null)return;var v=stage.Eye.WorldToViewportPoint(stage.TuningDial.position);var sr=surface.rectTransform;
            var at=sr.TransformPoint(new Vector3(sr.rect.xMin+v.x*sr.rect.width,sr.rect.yMin+v.y*sr.rect.height));rectTransform.position=at;
            var edge=stage.Eye.WorldToViewportPoint(stage.TuningDial.position+stage.Eye.transform.right*.075f);float radius=Mathf.Clamp(Mathf.Abs(edge.x-v.x)*sr.rect.width,24,58);rectTransform.sizeDelta=Vector2.one*radius*2;
        }
        public void OnPointerEnter(PointerEventData e){hover=true;SetVerticesDirty();}
        public void OnPointerExit(PointerEventData e){hover=false;SetVerticesDirty();}
        public bool IsRaycastLocationValid(Vector2 screen,Camera eye){RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform,screen,eye,out var point);return point.magnitude<=rectTransform.rect.width*.5f;}
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();if(!hover&&!Captured)return;const int n=48;float radius=rectTransform.rect.width*.48f;
            for(int i=0;i<=n;i++){float a=i*Mathf.PI*2/n;var direction=new Vector3(Mathf.Cos(a),Mathf.Sin(a));var c=new Color(.72f,.59f,.37f,.6f);vh.AddVert(direction*radius,c,Vector2.zero);vh.AddVert(direction*(radius-1.5f),c,Vector2.one);if(i>0){int p=(i-1)*2;vh.AddTriangle(p,p+2,p+1);vh.AddTriangle(p+1,p+2,p+3);}}
        }
    }
}
