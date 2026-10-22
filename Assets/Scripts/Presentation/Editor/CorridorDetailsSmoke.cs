#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace AfterTheKnock
{
    public static class CorridorDetailsSmoke
    {
        public static void Run()
        {
            try
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                var root=new GameObject("Corridor details acceptance");
                var view=root.AddComponent<ShelterView>();root.SendMessage("Start");view.BeginGame();
                var failures=new List<string>();
                var mirror=view.World.GetComponentsInChildren<Renderer>().Single(r=>r.name=="Зеркало surface");
                var material=mirror.sharedMaterial;
                var reflection=view.World.GetComponent<PlanarRoomMirror>();view.World.FocusPointForCapture("mirror");reflection?.Refresh();
                Check(reflection!=null&&reflection.Texture!=null&&material.GetTexture("_ReflectionTex")==reflection.Texture&&reflection.RenderCount>0,"physical mirror renders the current corridor into its assigned reflection texture (camera="+view.World.Eye.enabled+", covered="+reflection?.Covered+", renders="+reflection?.RenderCount+", visible="+GeometryUtility.TestPlanesAABB(GeometryUtility.CalculateFrustumPlanes(view.World.Eye),mirror.bounds)+")",failures);
                Check(material.shader.name=="AfterTheKnock/RoomMirror"&&!ShaderUtil.ShaderHasError(material.shader),"live mirror shader compiles",failures);
                view.SelectObject("map");Canvas.ForceUpdateCanvases();
                var map=root.GetComponentsInChildren<Image>().SingleOrDefault(i=>i.name=="Expedition map artwork");
                var wallMap=view.World.GetComponentsInChildren<Renderer>().Single(r=>r.name=="Карта вылазки surface");
                Check(map!=null&&map.sprite!=null&&map.sprite.texture==wallMap.sharedMaterial.mainTexture,"map menu must show the same detailed map as the wall",failures);
                Check(map!=null&&map.preserveAspect&&map.rectTransform.rect.height>=650&&map.color==Color.white,"map must be large, complete and readable",failures);
                view.ReturnToCorridor();
                Check(!view.World.GetComponentsInChildren<TextMesh>().Any(t=>t.text.Contains("ПОДВАЛ")),"unnecessary basement arrow must be removed",failures);
                var candles=view.World.GetComponentsInChildren<Light>().Where(l=>l.name.StartsWith("Candle / stair approach")).ToArray();
                foreach(int minute in new[]{720,1380})
                {
                    view.World.Lighting.SetTime(minute,"acid_rain");view.World.Lighting.SetAtmosphere(0,1);view.World.Lighting.SetThreatPulse(1);view.World.Lighting.SendMessage("LateUpdate");
                    Check(candles.Length>=3&&candles.All(l=>l.enabled&&l.intensity>.1f&&l.range<=8f),"dim wall candles must illuminate the turn, stairs and cellar route even at night and during an outage",failures);
                }
                Check(view.World.Basement.GetComponentsInChildren<Light>().Length==1,"cellar retains its single controllable bulb",failures);
                UnityEngine.Object.DestroyImmediate(root);
                if(failures.Count>0)throw new InvalidOperationException("CORRIDOR_DETAILS_FAIL: "+string.Join("; ",failures));
                Debug.Log("CORRIDOR_DETAILS_SMOKE_OK: physical mirror, full detailed map, candle-lit turn and removed arrow");EditorApplication.Exit(0);
            }
            catch(Exception error){Debug.LogException(error);EditorApplication.Exit(1);}
        }
        static void Check(bool condition,string message,List<string> failures){if(!condition)failures.Add(message);}
    }
}
#endif
