#if UNITY_EDITOR
using System;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
namespace AfterTheKnock
{
    public static class MedicineRotationSmoke
    {
        static void Need(bool value,string message){if(!value)throw new InvalidOperationException(message);}
        public static void Run()
        {
            try
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                var parent=new GameObject("Medicine rotation regression");var actor=MedicineCabinetMechanism.Install(parent.transform,Resources.Load<Font>("Fonts/Manrope"));
                var state=new System.Collections.Generic.Dictionary<string,object>{{"door",1d},{"latch",1d},{"held",0},{"selected",-1},{"angle_0",0d},{"angle_1",0d},{"angle_2",0d}};actor.Apply(state,true);
                var eye=new GameObject("Inspection eye").AddComponent<Camera>();eye.transform.position=actor.transform.TransformPoint(new Vector3(.35f,.98f,-2.6f));eye.transform.LookAt(actor.transform.TransformPoint(new Vector3(.29f,.5f,-.02f)));eye.fieldOfView=45;Physics.SyncTransforms();
                var input=new GameObject("Bottle input",typeof(RectTransform)).AddComponent<MedicineCabinetInput>();input.Mechanism=actor;input.Target=actor.Part("bottle_0");input.HitShape=actor.ControlShape("bottle_0");input.Eye=eye;input.Part="bottle_0";input.Read=()=>0;input.Begin=()=>true;
                input.Commit=value=>{state["angle_0"]=(double)value;actor.CompletePreview();actor.Apply(state);};
                Vector2 origin=eye.WorldToScreenPoint(input.HitShape.bounds.center);var pointer=new PointerEventData(null){position=origin,button=PointerEventData.InputButton.Left};input.OnPointerDown(pointer);Need(input.PointerActivated,"Visible held bottle must accept first press");
                pointer.position=origin+Vector2.up*90;input.OnDrag(pointer);Need(Mathf.Abs(input.Value)<.0001f,"Vertical mouse movement must not yaw the bottle");
                Vector3 visibleFront=new Vector3(0,.07f,-.035f);float before=eye.WorldToScreenPoint(input.Target.TransformPoint(visibleFront)).x;
                pointer.position=origin+Vector2.right*(Screen.height*.036f);input.OnDrag(pointer);
                float after=eye.WorldToScreenPoint(input.Target.TransformPoint(visibleFront)).x;
                Need(after>before+1,"Right drag must move the visible front surface right, without inverted yaw");
                pointer.position=origin+Vector2.right*(Screen.height*.36f*1.2f);input.OnDrag(pointer);Need(input.Value<-1.19f,"A fast right drag must retain its continuous negative yaw beyond a full turn");
                var angles=(float[])typeof(MedicineCabinetMechanism).GetField("angles",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(actor);angles[0]=0;
                var advance=typeof(MedicineCabinetMechanism).GetMethod("AdvancePose",BindingFlags.Instance|BindingFlags.NonPublic);Need(advance!=null,"Animation must expose the same deterministic frame step used by live Update");advance.Invoke(actor,new object[]{.02f});Need(angles[0]<0,"Lagging animation follows the gesture instead of choosing the opposite shortest arc");
                float previous=angles[0];input.OnPointerUp(pointer);Need(D.F(state,"angle_0")>=0&&D.F(state,"angle_0")<1,"Saved turn remains canonical for existing saves");advance.Invoke(actor,new object[]{.02f});Need(angles[0]<previous,"Releasing a fast drag must not reverse the unfinished rotation");
                Debug.Log("MEDICINE_ROTATION_SMOKE_OK: right follows surface, vertical ignored, continuous multi-turn yaw and no release reversal");EditorApplication.Exit(0);
            }
            catch(Exception error){Debug.LogException(error);EditorApplication.Exit(1);}
        }
    }
}
#endif
