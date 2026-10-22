using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace AfterTheKnock
{
    // Disabling a MonoBehaviour does not suspend its coroutines. Keep their
    // iterators and remaining realtime waits alive while a note is being edited.
    public static class TesterPresentationPause
    {
        public static bool IsPaused(Component owner)
        {
            var view=owner.GetComponentInParent<ShelterView>();
            return view!=null&&view.TesterFeedbackActive;
        }
        public static float Time(Component owner)
        {
            var view=owner.GetComponentInParent<ShelterView>();
            return view!=null&&view.TesterMode?view.TesterPresentationTime:UnityEngine.Time.unscaledTime;
        }

        public static IEnumerator Run(MonoBehaviour owner,IEnumerator routine)
        {
            var view=owner.GetComponentInParent<ShelterView>();
            return view==null||!view.TesterMode?routine:PausedRoutine(view,routine);
        }
        static IEnumerator PausedRoutine(ShelterView view,IEnumerator routine)
        {
            var stack=new Stack<IEnumerator>();stack.Push(routine);
            try
            {
                while(stack.Count>0)
                {
                    if(view.TesterFeedbackActive){yield return null;continue;}
                    var current=stack.Peek();
                    if(!current.MoveNext()){stack.Pop();(current as IDisposable)?.Dispose();continue;}
                    var wait=current.Current as WaitForSecondsRealtime;
                    if(wait!=null)
                    {
                        float remaining=wait.waitTime;
                        while(remaining>0)
                        {
                            yield return null;
                            if(!view.TesterFeedbackActive)remaining-=UnityEngine.Time.unscaledDeltaTime;
                        }
                    }
                    else if(current.Current is IEnumerator nested)stack.Push(nested);
                    else yield return current.Current;
                }
            }
            finally{while(stack.Count>0)(stack.Pop() as IDisposable)?.Dispose();}
        }
    }
}
