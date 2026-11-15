using UnityEngine;
namespace TecuciPrologue {
 public sealed class TPSkyContext:MonoBehaviour {
 public TPStory story;
 public Material daySky;
 public Renderer mountains;
 public const float ViewDistance=850;
 int originalMask;
 void Awake(){if(story!=null)originalMask=story.player.view.cullingMask;}
 void LateUpdate(){
 if(story==null || story.player==null)return;
 bool city=story.Stage==TPStage.Menu || story.Stage==TPStage.Waking || story.Stage==TPStage.Apartment || story.Stage==TPStage.Stairs || story.Stage==TPStage.Street;
 if(mountains!=null)mountains.enabled=city;
 story.player.view.cullingMask=city?originalMask&~(1<<27):originalMask;
 if(!city)return;
 var camera=story.player.view;camera.clearFlags=CameraClearFlags.Skybox;camera.farClipPlane=ViewDistance;
 if(RenderSettings.skybox!=daySky)RenderSettings.skybox=daySky;
 RenderSettings.fogColor=new Color(.56f,.71f,.79f);RenderSettings.fogDensity=.0015f;
 }
 }
}
