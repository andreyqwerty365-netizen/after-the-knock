using UnityEngine;
namespace AfterTheKnock
{
    public sealed class MapRouteLabel : MonoBehaviour
    {
        public MapInspectionMechanism Mechanism;public Camera Eye;public Vector3 Anchor;
        CanvasGroup group;
        void LateUpdate()
        {
            if(TesterPresentationPause.IsPaused(this))return;if(group==null)group=gameObject.AddComponent<CanvasGroup>();group.blocksRaycasts=false;
            if(Mechanism==null||Eye==null||!Mechanism.RoutesVisible){group.alpha=0;return;}var p=Eye.WorldToScreenPoint(Mechanism.transform.TransformPoint(Anchor));if(p.z<=0){group.alpha=0;return;}
            group.alpha=1;var rect=(RectTransform)transform;RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)rect.parent,p,null,out var local);rect.anchorMin=rect.anchorMax=Vector2.one*.5f;rect.anchoredPosition=local;
        }
    }
}
