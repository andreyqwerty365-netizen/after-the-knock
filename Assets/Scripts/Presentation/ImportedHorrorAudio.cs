using System;
using System.Collections.Generic;
using UnityEngine;
namespace AfterTheKnock
{
    /// <summary>Supplied recordings and their intentionally quiet, role-specific playback gains.</summary>
    public sealed class ImportedHorrorAudio
    {
        public sealed class Recording { public string Id;public AudioClip Clip;public float Gain; }
        readonly Dictionary<string,List<Recording>> roles=new Dictionary<string,List<Recording>>();
        readonly Dictionary<string,int> next=new Dictionary<string,int>();
        public int Count { get; private set; }
        public ImportedHorrorAudio()
        {
            var catalog=Resources.Load<TextAsset>("Audio/HorrorImported/catalog");if(catalog==null)return;
            foreach(var raw in D.List(D.Get(D.Map(Json.Parse(catalog.text.TrimStart('\uFEFF'))),"clips"))){
                var entry=D.Map(raw);var clip=Resources.Load<AudioClip>(D.S(entry,"resource"));if(clip==null)continue;
                string role=D.S(entry,"role","reserve");if(!roles.TryGetValue(role,out var list))roles[role]=list=new List<Recording>();
                list.Add(new Recording{Id=D.S(entry,"id"),Clip=clip,Gain=Mathf.Clamp((float)Convert.ToDouble(D.Get(entry,"gain")),0,1)});Count++;
            }
        }
        public int CueCount(string role)=>roles.TryGetValue(role??"",out var recordings)?recordings.Count:0;
        public Recording Take(string role)
        {
            if(!roles.TryGetValue(role??"",out var recordings)||recordings.Count==0)return null;
            next.TryGetValue(role,out int index);next[role]=(index+1)%recordings.Count;return recordings[index%recordings.Count];
        }
        public Recording Peak(int chapter)
        {
            if(!roles.TryGetValue("climax",out var recordings)||recordings.Count==0)return null;
            return recordings[Mathf.Clamp(chapter-1,0,recordings.Count-1)];
        }
    }
}
