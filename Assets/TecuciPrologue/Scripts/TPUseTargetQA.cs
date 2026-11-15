#if UNITY_EDITOR
using System.Collections;
using System.IO;
using UnityEngine;
namespace TecuciPrologue {
 public sealed class TPUseTargetQA:MonoBehaviour {
 public TPStory story;string folder;int failures,errors;bool done;float began;
 void Start(){folder=Path.GetFullPath("QA/UseTarget");Directory.CreateDirectory(folder);File.WriteAllText(folder+"/result.txt","");File.WriteAllText(folder+"/errors.txt","");began=Time.realtimeSinceStartup;Application.runInBackground=true;Application.logMessageReceived+=Log;StartCoroutine(Run());}
 void OnDestroy(){Application.logMessageReceived-=Log;}
 void Log(string text,string stack,LogType type){if(type==LogType.Error||type==LogType.Exception||type==LogType.Assert){errors++;File.AppendAllText(folder+"/errors.txt",text+"\n"+stack+"\n");}}
 void Check(bool value,string text){File.AppendAllText(folder+"/result.txt",(value?"PASS ":"FAIL ")+text+"\n");if(!value)failures++;}
 void Aim(TPUseTarget area,Vector3 origin,Vector2 offset){var camera=story.player.view.transform;story.player.inputEnabled=false;camera.position=origin;camera.LookAt(area.Center);Vector3 point=area.Center+camera.right*offset.x+camera.up*offset.y;camera.LookAt(point);}
 IEnumerator Probe(TPUseTarget area,Vector3 origin,string label){
 Vector2[] offsets={new Vector2(.32f,0),new Vector2(-.32f,0),new Vector2(0,.24f),new Vector2(.25f,-.12f),new Vector2(-.25f,.12f)};int physicalMisses=0;
 foreach(var offset in offsets){Aim(area,origin,offset);yield return null;
 var c=story.player.view;bool direct=Physics.Raycast(c.transform.position,c.transform.forward,out var hit,3.1f,~0,QueryTriggerInteraction.Collide)&&hit.collider.GetComponentInParent<TPInteractable>()==area.interaction;if(!direct)physicalMisses++;
 Check(story.FindInteraction()==area.interaction,label+" selected with aim offset "+offset);
 }
 Check(physicalMisses>=3,label+" accepts real misses beyond the physical collider");
 Vector3 away=(origin-area.Center).normalized;Aim(area,area.Center+away*4.5f,Vector2.zero);yield return null;Check(story.FindInteraction()!=area.interaction,label+" cannot be used beyond reach");
 Aim(area,origin,new Vector2(.32f,0));var blocker=GameObject.CreatePrimitive(PrimitiveType.Cube);blocker.name="Temporary interaction occlusion test";blocker.transform.position=(origin+area.Center)*.5f;blocker.transform.localScale=Vector3.one*.65f;Physics.SyncTransforms();yield return null;Check(story.FindInteraction()!=area.interaction,label+" is blocked by solid geometry");Destroy(blocker);yield return null;
 Aim(area,origin,Vector2.zero);story.player.view.transform.rotation*=Quaternion.Euler(0,180,0);yield return null;Check(story.FindInteraction()!=area.interaction,label+" is not selected behind the camera");
 }
 IEnumerator Run(){
 yield return null;story.StartOrResume();while(story.Busy)yield return null;
 var clock=story.alarmClock.GetComponent<TPUseTarget>();var paper=story.paper.GetComponent<TPUseTarget>();
 Check(clock!=null&&paper!=null,"Clock and application have generous selection areas");
 Vector3 clockOrigin=clock.Center+clock.transform.forward*1.1f+Vector3.up*.55f;
 Vector3 paperOrigin=paper.Center+Vector3.up*1.05f+Vector3.back*.9f;
 yield return Probe(clock,clockOrigin,"Alarm clock");yield return Probe(paper,paperOrigin,"Job application");
 Aim(paper,paperOrigin,new Vector2(.32f,0));yield return null;story.InteractFocused();yield return null;Check(!story.HasPaper && !story.Busy && !story.AlarmStopped,"Wide selection preserves the alarm-first objective order");
 Aim(clock,clockOrigin,new Vector2(.32f,.05f));yield return null;story.InteractFocused();Check(story.AlarmStopped && story.ui.objective.text.Contains("job application"),"E stops the alarm while aiming beside the clock");yield return new WaitForSeconds(.6f);
 Check(story.FindInteraction()!=clock.interaction,"Silenced clock no longer offers interaction");
 Aim(paper,paperOrigin,new Vector2(-.32f,.05f));yield return null;story.InteractFocused();while(story.Busy)yield return null;
 Check(story.HasPaper && story.ui.objective.text.Contains("Mergi la primărie"),"E collects the application while aiming beside the sheet");
 Aim(paper,paperOrigin,Vector2.zero);yield return null;Check(story.FindInteraction()!=story.paper,"Collected application cannot remain selected");
 story.player.Place(new Vector3(3.1f,12.03f,-9.05f),90);story.player.inputEnabled=false;story.player.Face(story.apartmentDoor.hinge.Find("Door leaf").GetComponent<Renderer>().bounds.center);yield return null;
 Check(story.FindInteraction()==story.apartmentDoor,"Normal exit-door interaction remains available");
 Check(errors==0,"No runtime errors during forgiving interactions and story progression");done=true;File.AppendAllText(folder+"/result.txt","RESULT: "+(failures==0?"PASS":"FAIL "+failures)+"\n");yield return new WaitForSeconds(.2f);UnityEditor.EditorApplication.isPlaying=false;
 }
 void Update(){if(!done&&Time.realtimeSinceStartup-began>60){File.AppendAllText(folder+"/result.txt","TIMEOUT\n");UnityEditor.EditorApplication.isPlaying=false;}}
 }
}
#endif
