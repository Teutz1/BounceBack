#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;
namespace TecuciPrologue {
 public sealed class TPAnalogQA:MonoBehaviour {
 public TPStory story;string folder;int failures,errors;bool done;float began;
 void Start(){folder=Path.GetFullPath("QA/Analog");Directory.CreateDirectory(folder);File.WriteAllText(folder+"/result.txt","");File.WriteAllText(folder+"/errors.txt","");began=Time.realtimeSinceStartup;Application.runInBackground=true;Application.logMessageReceived+=Log;StartCoroutine(Run());}
 void OnDestroy(){Application.logMessageReceived-=Log;Time.timeScale=1;AudioListener.pause=false;}
 void Log(string text,string stack,LogType type){if(type==LogType.Exception||type==LogType.Error||type==LogType.Assert){errors++;File.AppendAllText(folder+"/errors.txt",text+"\n"+stack+"\n");}}
 void Check(bool value,string text){File.AppendAllText(folder+"/result.txt",(value?"PASS ":"FAIL ")+text+"\n");if(!value)failures++;}
 void Set(object target,string property,object value){target.GetType().GetProperty(property).SetValue(target,value);}
 IEnumerator Steps(int count,Vector2 axes,Vector2 look){for(int i=0;i<count;i++){story.player.TickLook(look,1/60f);story.player.TickMovement(axes,false,false,1/60f);yield return null;}}
 Color32[] Render(string file){var camera=story.player.view;var old=camera.targetTexture;var active=RenderTexture.active;var rt=new RenderTexture(1280,720,24);var image=new Texture2D(1280,720,TextureFormat.RGB24,false);camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;image.ReadPixels(new Rect(0,0,1280,720),0,0);image.Apply();var pixels=image.GetPixels32();File.WriteAllBytes(folder+"/"+file+".png",image.EncodeToPNG());RenderTexture.active=active;camera.targetTexture=old;rt.Release();Destroy(rt);Destroy(image);return pixels;}
 void Aim(TPInteractable target,Vector3 offset){var area=target.GetComponent<TPUseTarget>();Vector3 p=area!=null?area.Center:target.transform.position;story.player.inputEnabled=false;story.player.view.transform.position=p+offset;story.player.view.transform.LookAt(p);}
 IEnumerator Run(){
 yield return null;var player=story.player;var tape=player.view.GetComponent<TPVHS>();Check(tape!=null&&tape.Supported&&!tape.Active,"VHS shader is supported and stays off on the menu");
 var models=new[]{story.paper.transform,story.heldPaper,story.deskPaper.transform}.Select(t=>t.GetComponentsInChildren<MeshFilter>(true).First(f=>f.name=="Job application props")).ToArray();Check(models.Select(f=>f.sharedMesh).Distinct().Count()==1&&models[0].sharedMesh.vertexCount==8,"All three application props use the actual supplied double-sided GLB mesh");
 story.StartOrResume();while(story.Busy)yield return null;player.inputEnabled=false;Check(!tape.Active,"Apartment uses the clear daytime camera");
 Aim(story.alarmClock.GetComponent<TPInteractable>(),Vector3.up*.45f+story.alarmClock.transform.forward*.8f);yield return null;story.InteractFocused();yield return new WaitForSeconds(.6f);Aim(story.paper,Vector3.up*.8f);yield return null;Check(story.FindInteraction()==story.paper,"Supplied paper model retains the easy E interaction");story.InteractFocused();while(!story.HasPaper)yield return null;yield return new WaitForSeconds(1.05f);Render("supplied-job-application");Check(story.hand.gameObject.activeSelf&&story.heldPaper.GetComponentsInChildren<Renderer>().Any(r=>r.name=="Job application props"&&r.enabled),"VR hands hold the replacement application in the existing pickup animation");while(story.Busy)yield return null;player.inputEnabled=false;
 var floor=GameObject.CreatePrimitive(PrimitiveType.Cube);floor.name="Temporary camera motion floor";floor.transform.position=new Vector3(920,-.15f,0);floor.transform.localScale=new Vector3(30,.3f,30);player.Place(new Vector3(920,.03f,0),0);player.inputEnabled=false;
 foreach(var stage in new[]{TPStage.Apartment,TPStage.Stairs,TPStage.Street,TPStage.Hall,TPStage.Backrooms}){Set(story,"Stage",stage);player.Place(new Vector3(920,.03f,0),0);player.inputEnabled=false;yield return Steps(30,Vector2.right,Vector2.zero);Check(player.CameraLean<-1,"Movement lean is visible in "+stage);yield return Steps(40,Vector2.zero,Vector2.zero);Check(Mathf.Abs(player.CameraLean)<.03f,"Camera returns to level after stopping in "+stage);}Set(story,"Stage",TPStage.Apartment);player.Place(new Vector3(920,.03f,0),0);
 yield return Steps(60,Vector2.up,new Vector2(1.5f,0));Check(player.CameraLean<-.4f&&Mathf.Abs(player.CameraLean)<=4.21f,"Moving right turns produce a damped right lean");
 yield return Steps(60,Vector2.up,new Vector2(-1.5f,0));Check(player.CameraLean>.4f&&Mathf.Abs(player.CameraLean)<=4.21f,"Left turns reverse the lean smoothly");
 yield return Steps(60,Vector2.right,new Vector2(9,0));Check(Mathf.Abs(player.CameraLean)<=4.21f,"Fast turns and strafing stay within the 4.2-degree limit");
 yield return Steps(60,Vector2.zero,new Vector2(1.5f,0));Check(Mathf.Abs(player.CameraLean)<.02f,"Looking around while stationary keeps the horizon level");
 player.Place(new Vector3(920,.03f,0),0);Check(player.CameraLean==0&&Mathf.Abs(Mathf.DeltaAngle(0,player.view.transform.localEulerAngles.z))<.001f,"Teleport and cinematic placement reset camera lean");Destroy(floor);yield return null;
 story.StartBackroomsDirect();while(story.Busy)yield return null;player.inputEnabled=false;yield return null;Check(tape.Active&&story.ui.hud.transform.Find("VHS viewfinder").gameObject.activeSelf,"Entering backrooms enables VHS and the recording viewfinder");
 var source=(AudioSource)typeof(TPStory).GetField("ambience",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(story);Check(source.clip==story.backroomsLights&&source.loop&&source.isPlaying&&Mathf.Abs(source.volume-.16f)<.001f,"Supplied electric light buzz loops at the reduced 0.16 gain");
 Render("backrooms-vhs");tape.enabled=false;var clean=Render("backrooms-clean");tape.enabled=true;var filtered=Render("backrooms-vhs");double difference=0;for(int i=0;i<clean.Length;i++)difference+=Mathf.Abs(clean[i].r-filtered[i].r)+Mathf.Abs(clean[i].g-filtered[i].g)+Mathf.Abs(clean[i].b-filtered[i].b);difference/=clean.Length*3;Check(difference>.4&&difference<30,"VHS changes the rendered image subtly; mean pixel difference="+difference.ToString("F2"));
 ScreenCapture.CaptureScreenshot(folder+"/vhs-viewfinder.png");yield return new WaitForSeconds(.3f);
 float audioTime=source.time;story.Pause();yield return new WaitForSecondsRealtime(.3f);Check(!tape.Active&&Mathf.Abs(source.time-audioTime)<.12f,"Pause removes VHS and pauses the ambient loop");story.StartOrResume();player.inputEnabled=false;
 var notice=story.backrooms.GetComponentsInChildren<TPNotice>().First();story.ui.ShowNotice(notice);yield return null;Check(!tape.Active,"Reading a notice hides the VHS framing");story.CloseNotice();player.inputEnabled=false;
 player.Place(story.backrooms.Cell(12,2)+Vector3.up*.03f,0);player.inputEnabled=false;Set(story.backrooms,"GraceUntil",Time.time-1);story.backrooms.Catch(story.backrooms.enemies[0]);yield return new WaitForSeconds(.25f);Check(story.jumpscare.Active&&!tape.Active&&story.jumpscare.portraitCamera.GetComponent<TPVHS>()==null,"Jumpscares keep their separate clean portrait camera");while(story.Busy)yield return null;player.inputEnabled=false;Check(tape.Active&&source.isPlaying&&Mathf.Abs(source.volume-.16f)<.001f,"VHS and the reduced buzz return after respawn");
 Set(story,"Stage",TPStage.Complete);Check(!tape.Active,"Ending screen has no VHS overlay");Check(errors==0,"No runtime errors in camera lean, GLB pickup, VHS rendering, ambience, pause or respawn");done=true;File.AppendAllText(folder+"/result.txt","RESULT: "+(failures==0?"PASS":"FAIL "+failures)+"\n");yield return new WaitForSeconds(.2f);UnityEditor.EditorApplication.isPlaying=false;
 }
 void Update(){if(!done&&Time.realtimeSinceStartup-began>100){File.AppendAllText(folder+"/result.txt","TIMEOUT stage="+story.Stage+", busy="+story.Busy+"\n");UnityEditor.EditorApplication.isPlaying=false;}}
 }
}
#endif
