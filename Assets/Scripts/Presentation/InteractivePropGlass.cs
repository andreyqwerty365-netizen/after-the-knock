using System;
using UnityEngine;
namespace AfterTheKnock
{
    public static class InteractivePropGlass
    {
        public static Material Create(string name,Color tint)
        {
            var shader=Resources.Load<Shader>("Shaders/PropGlass");
            if(shader==null)throw new InvalidOperationException("Interactive prop glass shader is missing");
            return new Material(shader){name=name,color=tint,renderQueue=3000};
        }
    }
}
