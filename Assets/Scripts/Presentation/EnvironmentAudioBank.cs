using System.Collections.Generic;
using UnityEngine;
namespace AfterTheKnock
{
    public sealed class EnvironmentAudioBank
    {
        readonly Dictionary<string,List<AudioClip>> roles=new Dictionary<string,List<AudioClip>>();
        readonly Dictionary<string,int> next=new Dictionary<string,int>();
        public int Count {get;private set;}
        public EnvironmentAudioBank()
        {LoadCatalog("Audio/Mixkit/catalog");LoadCatalog("Audio/UserEnvironment/catalog");}
        void LoadCatalog(string resource)
        {
            var catalog=Resources.Load<TextAsset>(resource);if(catalog==null)return;
            foreach(var raw in D.List(D.Get(D.Map(Json.Parse(catalog.text.TrimStart('\uFEFF'))),"clips"))){
                var entry=D.Map(raw);var clip=Resources.Load<AudioClip>(D.S(entry,"resource"));if(clip==null)continue;
                string role=D.S(entry,"role");if(!roles.TryGetValue(role,out var clips))roles[role]=clips=new List<AudioClip>();clips.Add(clip);Count++;
            }
        }
        public AudioClip Take(string role)
        {
            if(!roles.TryGetValue(role??"",out var clips)||clips.Count==0)return null;
            next.TryGetValue(role,out int index);next[role]=(index+1)%clips.Count;return clips[index%clips.Count];
        }
    }
}
