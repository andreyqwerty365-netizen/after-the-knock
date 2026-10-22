using UnityEngine;
namespace AfterTheKnock
{
    /// <summary>Independent room model motion. Rigged replacements can supply an Animator.</summary>
    public sealed class RoomCharacterMotion:MonoBehaviour
    {
        public float Threat;public bool Talking;Vector3 origin;Quaternion facing;Animator animator;
        public void Configure(Transform target,float yaw){origin=target.localPosition;facing=Quaternion.Euler(0,yaw,0);target.localRotation=facing;animator=GetComponentInChildren<Animator>();}
        void Update()
        {
            float time=Time.time;transform.localPosition=origin+Vector3.up*Mathf.Sin(time*1.45f)*.004f;
            if(animator!=null){foreach(var parameter in animator.parameters){if(parameter.name=="Talking"&&parameter.type==AnimatorControllerParameterType.Bool)animator.SetBool("Talking",Talking);if(parameter.name=="Threat"&&parameter.type==AnimatorControllerParameterType.Float)animator.SetFloat("Threat",Threat);}}
            else transform.localRotation=facing*Quaternion.Euler(Talking?Mathf.Sin(time*2.3f)*.8f:0,Mathf.Sin(time*.43f)*(.6f+Threat),0);
        }
    }
}
