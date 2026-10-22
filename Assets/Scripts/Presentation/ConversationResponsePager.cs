using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace AfterTheKnock
{
    public sealed class ConversationResponsePager:MonoBehaviour
    {
        RectTransform group;Button next;readonly List<RectTransform> items=new List<RectTransform>();
        readonly List<float> heights=new List<float>();readonly List<List<int>> pages=new List<List<int>>();
        int page;float lastWidth=-1,lastScale=-1,lastBudget=-1;
        public void Configure(RectTransform responses,Button navigation)
        {
            group=responses;next=navigation;
            foreach(Transform child in group)
            {
                var buttons=child.GetComponentsInChildren<Button>(true);
                bool isNavigation=buttons.Any(b=>b.name=="Choice: Другие темы"||b.name=="Choice: Вернуться к разговору"||b.name=="Choice: ← Назад"||b.name=="Choice: Далее →");
                if(child!=next.transform&&buttons.Length>0&&!isNavigation)items.Add((RectTransform)child);
            }
            next.onClick.AddListener(()=>{page=(page+1)%Mathf.Max(1,pages.Count);Apply();});
        }
        public void Refresh(ConversationPanelLayout panel)
        {
            if(group==null||next==null||!group.gameObject.activeInHierarchy||items.Count==0)return;
            float budget=panel.GetContentBudget(group),width=group.rect.width,scale=GamePreferences.TextScale;
            if(Mathf.Abs(width-lastWidth)<.5f&&Mathf.Abs(scale-lastScale)<.001f&&Mathf.Abs(budget-lastBudget)<.5f)return;
            lastWidth=width;lastScale=scale;lastBudget=budget;
            foreach(var item in items)item.gameObject.SetActive(true);next.gameObject.SetActive(false);
            LayoutRebuilder.ForceRebuildLayoutImmediate(group);heights.Clear();
            foreach(var item in items)heights.Add(Mathf.Max(44,LayoutUtility.GetPreferredHeight(item)));
            float gap=group.GetComponent<AdaptiveInteractionChoices>()!=null?12:group.GetComponent<VerticalLayoutGroup>()?.spacing??0;
            float fixedHeight=Mathf.Max(0,LayoutUtility.GetPreferredHeight(group)-heights.Sum()-Mathf.Max(0,items.Count-1)*gap);
            pages.Clear();
            if(heights.Sum()+fixedHeight+Mathf.Max(0,items.Count-1)*gap<=budget){pages.Add(Enumerable.Range(0,items.Count).ToList());page=0;Apply();return;}
            float available=Mathf.Max(44,budget-fixedHeight-60*scale);var current=new List<int>();float used=0;
            for(int index=0;index<items.Count;index++)
            {
                float cost=heights[index]+(current.Count>0?gap:0);
                if(current.Count>0&&used+cost>available){pages.Add(current);current=new List<int>();used=0;cost=heights[index];}
                current.Add(index);used+=cost;
            }
            if(current.Count>0)pages.Add(current);page=Mathf.Clamp(page,0,pages.Count-1);Apply();
        }
        void Apply()
        {
            if(pages.Count==0)return;
            for(int index=0;index<items.Count;index++)if(items[index]!=null)items[index].gameObject.SetActive(pages[page].Contains(index));
            next.gameObject.SetActive(pages.Count>1);LayoutRebuilder.MarkLayoutForRebuild(group);
        }
    }
    public sealed partial class ShelterView
    {
        void SetupConversationResponsePager(GameObject target)
        {
            if(target.GetComponent<ConversationResponsePager>()!=null||target.GetComponentsInChildren<Button>().Length<2)return;
            var pager=target.AddComponent<ConversationResponsePager>();
            var next=Choice(target.transform,"Ещё ответы →",()=>{},false,17);next.name="Conversation response next";
            pager.Configure(target.GetComponent<RectTransform>(),next);next.gameObject.SetActive(false);
        }
    }
}
