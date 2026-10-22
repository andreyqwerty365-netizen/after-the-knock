using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UIEventSystem=UnityEngine.EventSystems.EventSystem;

namespace AfterTheKnock
{
    // Player-only QA: authored profile text, isolated capture profile, actual raycasts and pointer events.
    public sealed partial class ShelterView
    {
        string woodCaptureDirectory;
        bool woodCaptureException;
        const string WoodCapturePerson="vera";
        void WoodCaptureNeed(bool condition,string reason)
        {if(!condition)throw new InvalidOperationException("WOOD_DIALOGUE_FAIL: "+reason);}
        void WoodCaptureLog(string message,string trace,LogType type)
        {if(type==LogType.Exception)woodCaptureException=true;}
        RectTransform WoodCaptureRect(string name)
        {var node=CaptureNode(name);WoodCaptureNeed(node!=null,"visible node "+name);return node.GetComponent<RectTransform>();}
        RectTransform WoodCapturePanel()
        {
            var node=CaptureNode("Conversation wood panel")??CaptureNode("Reading area");
            WoodCaptureNeed(node!=null,"wood dialogue panel exists");return node.GetComponent<RectTransform>();
        }
        RectTransform WoodCapturePortrait()
        {
            var node=CaptureNode("Conversation illustration");
            WoodCaptureNeed(node!=null,"large resident portrait exists");return node.GetComponent<RectTransform>();
        }
        Rect WoodCaptureBounds(RectTransform rect)
        {
            var corners=new Vector3[4];rect.GetWorldCorners(corners);
            var pixels=corners.Select(c=>RectTransformUtility.WorldToScreenPoint(null,c)).ToArray();
            float left=pixels.Min(p=>p.x),bottom=pixels.Min(p=>p.y);
            return new Rect(left,bottom,pixels.Max(p=>p.x)-left,pixels.Max(p=>p.y)-bottom);
        }
        bool WoodCaptureInside(Rect inner,Rect outer,float tolerance=2)
        {return inner.xMin>=outer.xMin-tolerance&&inner.yMin>=outer.yMin-tolerance&&inner.xMax<=outer.xMax+tolerance&&inner.yMax<=outer.yMax+tolerance;}
        PointerEventData WoodCapturePointer(GameObject target)
        {
            Canvas.ForceUpdateCanvases();var rect=target.GetComponent<RectTransform>();
            var pointer=new PointerEventData(UIEventSystem.current){position=RectTransformUtility.WorldToScreenPoint(null,rect.TransformPoint(rect.rect.center)),button=PointerEventData.InputButton.Left};
            var hits=new List<RaycastResult>();UIEventSystem.current.RaycastAll(pointer,hits);
            WoodCaptureNeed(hits.Count>0&&(hits[0].gameObject==target||hits[0].gameObject.transform.IsChildOf(target.transform)),"actual raycast reaches "+target.name);
            return pointer;
        }
        Button WoodCaptureButton(string name)
        {var button=CaptureButton(name);WoodCaptureNeed(button!=null&&button.IsInteractable(),"available choice "+name);return button;}
        void WoodCaptureClick(string name)
        {
            var target=WoodCaptureButton(name).gameObject;var pointer=WoodCapturePointer(target);
            WoodCaptureNeed(ExecuteEvents.ExecuteHierarchy<IPointerClickHandler>(target,pointer,ExecuteEvents.pointerClickHandler)!=null,"actual pointer clicks "+name);
        }
        Texture WoodCaptureTexture(Graphic graphic)
        {return graphic is Image image?image.sprite?.texture:graphic is RawImage raw?raw.texture:graphic.mainTexture;}
        Color[] WoodCaptureTexturePixels(Texture texture)
        {
            var prior=RenderTexture.active;var target=RenderTexture.GetTemporary(32,32,0,RenderTextureFormat.ARGB32);var pixels=new Texture2D(32,32,TextureFormat.RGBA32,false);
            try{Graphics.Blit(texture,target);RenderTexture.active=target;pixels.ReadPixels(new Rect(0,0,32,32),0,0);pixels.Apply();return pixels.GetPixels();}
            finally{RenderTexture.active=prior;RenderTexture.ReleaseTemporary(target);Destroy(pixels);}
        }
        void WoodCaptureVisuals()
        {
            Canvas.ForceUpdateCanvases();WoodCaptureNeed(modalKind=="npc"&&modalUI!=null,"ordinary resident conversation is open");
            WoodCaptureNeed(modalUI.GetComponentsInChildren<ScrollRect>(true).Length==0&&modalUI.GetComponentsInChildren<RectMask2D>(true).Length==0,"ordinary dialogue has no scroll or rectangular mask");
            var panel=WoodCapturePanel();var portrait=WoodCapturePortrait();var panelBounds=WoodCaptureBounds(panel);var portraitBounds=WoodCaptureBounds(portrait);var screen=new Rect(0,0,Screen.width,Screen.height);
            WoodCaptureNeed(WoodCaptureInside(panelBounds,screen)&&WoodCaptureInside(portraitBounds,new Rect(0,-Screen.height*.03f,Screen.width,Screen.height*1.03f)),"panel fits the screen and portrait has only the intentional bottom overscan");
            WoodCaptureNeed(portraitBounds.width>=Screen.width*.14f&&portraitBounds.height>=Screen.height*.28f&&portraitBounds.xMax<=panelBounds.xMin+18,"large portrait stands left of the wood panel");
            var portraitArt=portrait.GetComponentsInChildren<Graphic>().Select(WoodCaptureTexture).FirstOrDefault(t=>t!=null&&t.width>=256&&t.height>=256);
            WoodCaptureNeed(portraitArt!=null,"portrait uses packaged high-resolution artwork");
            var surfaces=panel.GetComponentsInChildren<DialogueWoodPanelGraphic>();var surface=surfaces.SingleOrDefault(g=>!g.Frame);var frame=surfaces.SingleOrDefault(g=>g.Frame);
            WoodCaptureNeed(surface!=null&&frame!=null&&surface.mainTexture!=frame.mainTexture,"wood panel and hollow carved frame use their separate real textures");var texture=surface.mainTexture;
            WoodCaptureNeed(Mathf.Abs(frame.color.r-.40f)<.02f&&Mathf.Abs(frame.color.g-.39f)<.02f&&Mathf.Abs(frame.color.b-.37f)<.02f,"carved frame uses the approved quiet gray tint");
            WoodCaptureNeed(texture.width>=128&&texture.height>=128,"wood grain is an actual texture rather than a one-pixel fill");
            var pixels=WoodCaptureTexturePixels(texture);var opaque=pixels.Where(c=>c.a>.8f).ToArray();
            WoodCaptureNeed(opaque.Length>pixels.Length/3&&opaque.Max(c=>c.grayscale)-opaque.Min(c=>c.grayscale)>.08f,"wood texture contains visible grain variation");
            string name=Str(Npc(WoodCapturePerson),"name");var names=modalUI.GetComponentsInChildren<Text>().Where(t=>t.text.Trim()==name).ToArray();
            WoodCaptureNeed(names.Length==1&&names[0].font!=null&&names[0].font.name.IndexOf("Caveat",StringComparison.OrdinalIgnoreCase)>=0&&names[0].fontSize==Mathf.RoundToInt(26*GamePreferences.TextScale),"resident name appears once in scaled Caveat 26");
            WoodCaptureNeed(typingLine!=null&&typingLine.font!=null&&typingLine.font.name.Replace(" ","").IndexOf("PTSerif",StringComparison.OrdinalIgnoreCase)>=0&&typingLine.fontSize==Mathf.RoundToInt(19*GamePreferences.TextScale),"body uses scaled PT Serif 19");
            var color=typingLine.color;WoodCaptureNeed(color.r>.8f&&color.g>.75f&&color.b>.65f&&color.r-color.b>.025f&&color.a>.9f,"body is readable light ivory");
            foreach(var button in modalUI.GetComponentsInChildren<Button>().Where(b=>b.gameObject.activeInHierarchy))
            {
                var bounds=WoodCaptureBounds(button.GetComponent<RectTransform>());
                WoodCaptureNeed(bounds.height>=30&&WoodCaptureInside(bounds,screen)&&WoodCaptureInside(bounds,panelBounds),"every visible button fits without clipping: "+button.name);
                var label=button.GetComponentInChildren<Text>();
                WoodCaptureNeed(label==null||label.preferredHeight<=label.rectTransform.rect.height+3,"button text is fully visible: "+button.name);
            }
            var close=WoodCaptureButton("Choice: Закончить разговор");WoodCaptureNeed(close.GetComponentsInParent<Transform>().Any(t=>t.name.IndexOf("footer",StringComparison.OrdinalIgnoreCase)>=0),"only close is in the lower footer");
            foreach(var button in modalUI.GetComponentsInChildren<Button>().Where(b=>b.gameObject.activeInHierarchy&&b!=close))
                WoodCaptureNeed(!button.GetComponentsInParent<Transform>().Any(t=>t.name.IndexOf("footer",StringComparison.OrdinalIgnoreCase)>=0),"topics and answers stay in the dialogue body: "+button.name);
        }
        IEnumerator WoodCaptureFrame(string name)
        {
            yield return new WaitForSecondsRealtime(.16f);Canvas.ForceUpdateCanvases();WoodCaptureVisuals();
            string path=Path.Combine(woodCaptureDirectory,name+".png");CaptureBasementFrame(path);var decoded=new Texture2D(2,2);
            try{WoodCaptureNeed(File.Exists(path)&&decoded.LoadImage(File.ReadAllBytes(path))&&decoded.width==Screen.width&&decoded.height==Screen.height,"fresh frame pixels match actual screen: "+name);}
            finally{Destroy(decoded);}
            Debug.Log("WOOD_DIALOGUE_FRAME_OK: "+name+" "+Screen.width+"x"+Screen.height);
        }
        void WoodCaptureSetReply(string source,string question)
        {
            CloseModal();conversationPerson="";conversationAnchor="";conversationReadReply="";conversationShownReply="";
            var npc=Npc(WoodCapturePerson);npc["current_dialogue"]=AfterTheKnock.C.Obj("text",source,"topic","question","question_id",question);
            NarrativeSystem.StampCurrentDialogue(Model.State,WoodCapturePerson);
            WoodCaptureNeed(NarrativeSystem.CurrentText(Model.State,Model.Content,WoodCapturePerson)==source,"fixture presents unchanged authored profile text");
            OpenNpc(WoodCapturePerson);
        }
        IEnumerator WoodCaptureReadAll()
        {
            for(int pass=0;pass<60&&(DialogueTyping||DialogueHasNext);pass++)
            {
                WoodCaptureNeed(typingLine!=null,"current page remains present while reading");var pointer=WoodCapturePointer(typingLine.gameObject);
                WoodCaptureNeed(ExecuteEvents.ExecuteHierarchy<IPointerClickHandler>(typingLine.gameObject,pointer,ExecuteEvents.pointerClickHandler)!=null,"pointer reveals or advances the real dialogue page");
                yield return null;yield return null;
            }
            WoodCaptureNeed(!DialogueTyping&&!DialogueHasNext&&CurrentDialogueText==dialoguePages.Last().Trim()&&string.Concat(dialoguePages)==dialogueSource,"every authored character is preserved and the last fitted page is read");yield return null;
        }
        IEnumerator WoodCaptureTopics(bool fullyRead)
        {
            var modal=modalUI;var line=typingLine;var pages=dialoguePages;int page=dialoguePage;string source=dialogueSource,full=typingLine.GetComponent<DialogueRevealInput>().FullText;
            if(!fullyRead)WoodCaptureNeed(typingActive&&conversationReadReply!=conversationShownReply,"partial reply has not been recorded as read");
            WoodCaptureClick("Choice: Другие темы");for(int fit=0;fit<3;fit++)yield return null;
            WoodCaptureNeed(modalUI==modal&&typingLine==line&&ReferenceEquals(dialoguePages,pages)&&dialoguePage==page&&dialogueSource==source&&line.GetComponent<DialogueRevealInput>().FullText==full,"other topics preserve the same reply, page and reveal target");
            if(!fullyRead)WoodCaptureNeed(conversationReadReply!=conversationShownReply,"opening topics does not mark unread reply as read");
            WoodCaptureClick("Choice: Вернуться к разговору");for(int fit=0;fit<3;fit++)yield return null;
            WoodCaptureNeed(modalUI==modal&&typingLine==line&&ReferenceEquals(dialoguePages,pages)&&dialoguePage==page&&dialogueSource==source,"back preserves the exact current page");
            if(fullyRead)WoodCaptureNeed(!typingActive&&conversationReadReply==conversationShownReply&&line.text==full.Trim(),"read reply stays read without replaying");
        }
        IEnumerator WoodCaptureHover(string frame)
        {
            var answer=modalUI.GetComponentsInChildren<Button>().FirstOrDefault(b=>b.IsInteractable()&&b.name.StartsWith("Conversation question: ",StringComparison.Ordinal));
            WoodCaptureNeed(answer!=null,"an actual profile question is available for hover");var knot=answer.GetComponentsInChildren<Image>().SingleOrDefault(i=>i.name=="Conversation answer knot");
            WoodCaptureNeed(knot!=null&&knot.sprite!=null,"answer has its diamond marker");var pointer=WoodCapturePointer(answer.gameObject);
            UIEventSystem.current.SetSelectedGameObject(null);ExecuteEvents.Execute(answer.gameObject,pointer,ExecuteEvents.pointerExitHandler);yield return new WaitForSecondsRealtime(.15f);
            WoodCaptureNeed(knot.color.a<=.01f,"idle answer diamond is invisible");
            var pixels=WoodCaptureTexturePixels(knot.sprite.texture);WoodCaptureNeed(pixels[16*32+16].a>.9f&&pixels[0].a<.05f,"hover marker is a filled diamond rather than an outline ring");
            foreach(var graphic in answer.GetComponentsInChildren<Image>().Where(i=>i!=knot&&(i.name.IndexOf("border",StringComparison.OrdinalIgnoreCase)>=0||i.name.IndexOf("edge",StringComparison.OrdinalIgnoreCase)>=0||i.name.IndexOf("surface",StringComparison.OrdinalIgnoreCase)>=0)))
                if(graphic.color.a>.02f&&graphic.sprite!=null)WoodCaptureNeed(WoodCaptureTexturePixels(graphic.sprite.texture)[16*32+16].a<.1f,"answers have no opaque filled border/background: "+graphic.name);
            ExecuteEvents.ExecuteHierarchy<IPointerEnterHandler>(answer.gameObject,pointer,ExecuteEvents.pointerEnterHandler);yield return new WaitForSecondsRealtime(.15f);
            WoodCaptureNeed(knot.color.a>=.99f,"real pointer hover reveals the filled diamond");yield return WoodCaptureFrame(frame);
            ExecuteEvents.ExecuteHierarchy<IPointerExitHandler>(answer.gameObject,pointer,ExecuteEvents.pointerExitHandler);yield return new WaitForSecondsRealtime(.15f);
            WoodCaptureNeed(knot.color.a<=.01f,"leaving restores the idle diamond alpha");
        }
        IEnumerator WoodCaptureTopicPagination()
        {
            var next=CaptureButton("Choice: Далее →");if(next==null)yield break;
            var modal=modalUI;var line=typingLine;var pages=dialoguePages;int page=dialoguePage,offset=conversationOffset;string text=CurrentDialogueText;
            WoodCaptureClick(next.name);for(int fit=0;fit<3;fit++)yield return null;WoodCaptureVisuals();
            WoodCaptureNeed(conversationOffset>offset&&modalUI==modal&&typingLine==line&&ReferenceEquals(dialoguePages,pages)&&dialoguePage==page&&CurrentDialogueText==text&&!typingActive,"actual next topic page preserves the read reply and visible bounds");
            WoodCaptureClick("Choice: ← Назад");for(int fit=0;fit<3;fit++)yield return null;WoodCaptureVisuals();
            WoodCaptureNeed(conversationOffset==offset&&modalUI==modal&&typingLine==line&&ReferenceEquals(dialoguePages,pages)&&dialoguePage==page&&CurrentDialogueText==text,"previous topic page returns without replaying speech");
            Debug.Log("WOOD_DIALOGUE_TOPIC_PAGE_OK: "+Screen.width+"x"+Screen.height+" scale="+GamePreferences.TextScale);
        }
        IEnumerator WoodCaptureMatrix()
        {
            MainlinePresentationFixture.Opening(Model);MainlinePresentationFixture.Work(Model,"pavel_useful");
            Model.State["minute"]=600;var flags=Map(Get(Model.State,"flags"));flags["cycle_phase"]="morning";flags["story_active_vera"]="";flags["conversation_last_vera"]="work";
            var npc=Npc(WoodCapturePerson);npc["status"]="resident";npc["current_task"]="";npc["location"]="kitchen";
            NarrativeSystem.StampCurrentDialogue(Model.State,WoodCapturePerson);BeginGame();OpenRoom("kitchen");yield return null;
            var profile=NarrativeSystem.Profile(Model.State,Model.Content,WoodCapturePerson);var replies=List(Get(profile,"topics")).Select(Map).Where(t=>Str(t,"reply").Length>150).OrderBy(t=>Str(t,"reply").Length).ToArray();
            WoodCaptureNeed(replies.Length>=2,"real resident profile contains distinct authored replies");string authored=Str(replies.Last(),"reply"),question=Str(replies.Last(),"id");
            string shortText=Str(replies.First(),"reply");int firstSentence=shortText.IndexOfAny(new[]{'.','!','?','…'});WoodCaptureNeed(firstSentence>10,"short fixture is a complete authored sentence");shortText=shortText.Substring(0,firstSentence+1);
            WoodCaptureNeed(shortText.Length<authored.Length/2,"short authored excerpt is meaningfully shorter than the long reply");
            var report=new List<object>();
            foreach(var dimensions in new[]{new Vector2Int(1920,1080),new Vector2Int(1280,720)})foreach(float scale in new[]{1f,1.4f})
            {
                CloseModal();GamePreferences.Set("text_scale",scale);GamePreferences.Set("image_shake",.25f);Screen.SetResolution(dimensions.x,dimensions.y,FullScreenMode.Windowed);yield return new WaitForSecondsRealtime(.8f);
                WoodCaptureNeed(Screen.width==dimensions.x&&Screen.height==dimensions.y&&Mathf.Abs(GamePreferences.TextScale-scale)<.001f,"requested actual dimensions/font scale");
                string key="wood_"+dimensions.x+"x"+dimensions.y+"_"+Mathf.RoundToInt(scale*100);
                WoodCaptureSetReply(shortText,Str(replies.First(),"id"));for(int fit=0;fit<3;fit++)yield return null;yield return WoodCaptureReadAll();yield return WoodCaptureFrame(key+"_short");
                float shortHeight=WoodCaptureBounds(WoodCapturePanel()).height,shortWidth=WoodCaptureBounds(WoodCapturePanel()).width;
                WoodCaptureSetReply(authored,question);for(int fit=0;fit<3;fit++)yield return null;yield return WoodCaptureTopics(false);
                WoodCaptureNeed(typingActive,"long authored reply still has real partial typing after topic navigation");
                var partial=typingLine;var partialPage=dialoguePage;string partialSource=dialogueSource;
                string save=Path.Combine(woodCaptureDirectory,key+".partial.save.json");string savedReply=Json.Stringify(Map(Get(Npc(WoodCapturePerson),"current_dialogue")));
                WoodCaptureNeed(Model.SaveGame(save)&&typingLine==partial&&dialoguePage==partialPage&&dialogueSource==partialSource,"saving current speech does not replace the partial UI page");
                var reveal=WoodCapturePointer(typingLine.gameObject);ExecuteEvents.ExecuteHierarchy<IPointerClickHandler>(typingLine.gameObject,reveal,ExecuteEvents.pointerClickHandler);yield return null;yield return WoodCaptureFrame(key+"_long");
                float longHeight=WoodCaptureBounds(WoodCapturePanel()).height,longWidth=WoodCaptureBounds(WoodCapturePanel()).width;
                WoodCaptureNeed(Mathf.Abs(shortWidth-longWidth)<2&&longHeight>shortHeight+8,"actual auto height grows for the longer reply at identical width/font");
                yield return WoodCaptureReadAll();yield return WoodCaptureTopics(true);yield return WoodCaptureFrame(key+"_read");
                WoodCaptureClick("Choice: Другие темы");for(int fit=0;fit<3;fit++)yield return null;yield return WoodCaptureFrame(key+"_topic");yield return WoodCaptureTopicPagination();yield return WoodCaptureHover(key+"_hover");
                var answer=modalUI.GetComponentsInChildren<Button>().FirstOrDefault(b=>b.IsInteractable()&&b.name.StartsWith("Conversation question: ",StringComparison.Ordinal)&&b.name!="Conversation question: "+question);WoodCaptureNeed(answer!=null,"a different real topic is available for the new reply");string beforeSource=dialogueSource;
                WoodCaptureClick(answer.name);yield return null;WoodCaptureNeed(dialogueSource!=beforeSource&&typingActive,"an actual new question reveals its new authored answer");
                WoodCaptureNeed(Model.LoadGame(save)&&Json.Stringify(Map(Get(Npc(WoodCapturePerson),"current_dialogue")))==savedReply&&NarrativeSystem.CurrentText(Model.State,Model.Content,WoodCapturePerson)==authored,"isolated save/load preserves authored speech and valid context without inventing a saved UI cursor");
                report.Add(AfterTheKnock.C.Obj("width",dimensions.x,"height",dimensions.y,"font_scale",scale,"short_height",shortHeight,"long_height",longHeight,"panel_width",longWidth,"partial_page",partialPage,"short_source",shortText,"long_topic",question,"saved_dialogue",savedReply));
            }
            File.WriteAllText(Path.Combine(woodCaptureDirectory,"wood-dialogue-proof.json"),Json.Stringify(AfterTheKnock.C.Obj("matrix",report,"frames",20,"profile","isolated-profile","actual_pointer",true,"actual_hover",true,"no_scroll",true,"authored_person",WoodCapturePerson)));
            Debug.Log("WOOD_DIALOGUE_PLAYER_OK: four real resolution/font cases, 20 fresh frames, auto height, portrait/wood textures, all choices within bounds, partial/read topic continuity, diamond hover and isolated authored save/load");
        }
        public IEnumerator CaptureWoodDialogue()
        {
            var args=Environment.GetCommandLineArgs();int index=Array.IndexOf(args,"-captureDir");WoodCaptureNeed(index>=0&&index<args.Length-1,"captureDir is required for an isolated profile");woodCaptureDirectory=Path.GetFullPath(args[index+1]);Directory.CreateDirectory(woodCaptureDirectory);
            var profileField=typeof(GameModel).GetField("saveDirectory",BindingFlags.Instance|BindingFlags.NonPublic);
            WoodCaptureNeed(profileField!=null&&string.Equals(Path.GetFullPath(Convert.ToString(profileField.GetValue(Model))),Path.Combine(woodCaptureDirectory,"isolated-profile"),StringComparison.OrdinalIgnoreCase),"actual GameModel writes only to this capture's isolated profile");
            var preferences=GamePreferences.Capture();woodCaptureException=false;Application.logMessageReceived+=WoodCaptureLog;var routines=new Stack<IEnumerator>();routines.Push(WoodCaptureMatrix());bool failed=false;
            while(routines.Count>0)
            {
                bool next=false;object current=null;Exception failure=null;try{next=routines.Peek().MoveNext();if(next)current=routines.Peek().Current;}catch(Exception error){failure=error;}
                if(failure!=null||woodCaptureException)
                {
                    failed=true;File.WriteAllText(Path.Combine(woodCaptureDirectory,"capture-failure.json"),Json.Stringify(AfterTheKnock.C.Obj("error",failure?.ToString()??"Unity exception","modal",modalKind,"typing",typingActive,"page",dialoguePage,"pages",dialoguePages,"state",Model.State)));CaptureBasementFrame(Path.Combine(woodCaptureDirectory,"capture-failure.png"));Debug.LogError("WOOD_DIALOGUE_CAPTURE_FAIL: "+(failure?.ToString()??"Unity exception"));break;
                }
                if(!next){routines.Pop();continue;}if(current is IEnumerator child)routines.Push(child);else yield return current;
            }
            while(routines.Count>0){var routine=routines.Pop() as IDisposable;routine?.Dispose();}Application.logMessageReceived-=WoodCaptureLog;GamePreferences.Restore(preferences);Application.Quit(failed?1:0);
        }
    }
}
