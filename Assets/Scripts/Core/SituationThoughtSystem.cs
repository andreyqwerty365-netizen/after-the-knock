using System.Collections.Generic;
namespace AfterTheKnock
{
    public sealed class SituationThoughtSystem
    {
        static readonly string[] milestones={"generator_started","opening_radio","opening_sky","opening_ration"};
        static readonly string[] reactions={
            "В доме снова свет. Мне всё ещё трудно назвать его своим.",
            "Этот голос звучал так, будто за стенами ещё кто-то отвечает за порядок.",
            "С той стороны стекла всё выглядит слишком тихо.",
            "Чужая кухня, чужие чашки. А голод всё тот же."
        };
        readonly HashSet<string> observed=new HashSet<string>();bool initialized;
        public string Observe(Dictionary<string,object> flags)
        {
            if(flags==null)return "";
            if(!initialized){initialized=true;foreach(string id in milestones)if(D.B(flags,id))observed.Add(id);return "";}
            for(int i=0;i<milestones.Length;i++)
            {
                string id=milestones[i];if(!D.B(flags,id)||!observed.Add(id))continue;
                string recorded="presentation_observation_"+id;if(D.B(flags,recorded))continue;
                flags[recorded]=true;return reactions[i];
            }
            return "";
        }
    }
}
