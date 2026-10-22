using System;
using UnityEngine;
using UnityEngine.UI;
namespace AfterTheKnock
{
    /// <summary>Unscaled narration reveal; Space completes the sentence without advancing the scene.</summary>
    public sealed class PrologueTextReveal:MonoBehaviour
    {
        Text label;string full="";float elapsed,nextSound;int shown;Action pulse,finished;
        public const float CharactersPerSecond=26;
        public bool AnimateInEditor;
        public bool CompletionInputEnabled=true;
        public bool IsComplete=>shown>=full.Length;
        public void Set(Text target,string text,Action sound=null,Action onFinished=null)
        {
            if(label==target&&full==text)return;label=target;full=text;elapsed=0;shown=0;nextSound=0;pulse=sound;finished=onFinished;
            if(!Application.isPlaying&&!AnimateInEditor){Complete();return;}label.text="";
        }
        public void Complete(){shown=full.Length;if(label!=null)label.text=full;var done=finished;finished=null;done?.Invoke();}
        void Update()
        {
            if(label==null||shown>=full.Length)return;
            if(CompletionInputEnabled&&(GamePreferences.Down("complete")||Input.GetKeyDown(KeyCode.Return))){Complete();return;}
            elapsed+=Time.unscaledDeltaTime;int count=Mathf.Min(full.Length,Mathf.FloorToInt(elapsed*CharactersPerSecond));
            if(count<=shown)return;shown=count;label.text=full.Substring(0,shown);
            if(pulse!=null&&TesterPresentationPause.Time(this)>=nextSound&&!char.IsWhiteSpace(full[shown-1])){nextSound=TesterPresentationPause.Time(this)+.16f;pulse();}
            if(IsComplete)Complete();
        }
    }
    /// <summary>A feathered edge behind captions, without a framed dialogue panel.</summary>
    public sealed class PrologueReadingShade:MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();var r=rectTransform.rect;const int slices=32;
            for(int i=0;i<=slices;i++)
            {
                float u=(float)i/slices;float opacity=Mathf.SmoothStep(0,.94f,Mathf.InverseLerp(.42f,.78f,u));
                var c=new Color(.010f,.017f,.016f,opacity);vh.AddVert(new Vector3(Mathf.Lerp(r.xMin,r.xMax,u),r.yMin),c,Vector2.zero);vh.AddVert(new Vector3(Mathf.Lerp(r.xMin,r.xMax,u),r.yMax),c,Vector2.up);
                if(i>0){int a=(i-1)*2;vh.AddTriangle(a,a+1,a+2);vh.AddTriangle(a+1,a+3,a+2);}
            }
        }
    }
}
