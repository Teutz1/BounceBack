#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Reflection;
using UnityEngine;
namespace TecuciPrologue {
 public sealed class TPAlarmObjectiveQA:MonoBehaviour {
 public TPStory story;string folder;int failures,errors;bool done;float started;
 void Start(){folder=Path.GetFullPath("QA/AlarmObjective");Directory.CreateDirectory(folder);File.WriteAllText(folder+"/result.txt","");File.WriteAllText(folder+"/errors.txt","");started=Time.realtimeSinceStartup;Application.runInBackground=true;Application.logMessageReceived+=Log;StartCoroutine(Run());}
 void Log(string text,string stack,LogType type){if(type==LogType.Error||type==LogType.Exception||type==LogType.Assert){errors++;File.AppendAllText(folder+"/errors.txt",text+"\n"+stack+"\n");}}
 void OnDestroy(){Application.logMessageReceived-=Log;}
 void Check(bool value,string text){File.AppendAllText(folder+"/result.txt",(value?"PASS ":"FAIL ")+text+"\n");if(!value)failures++;}
 void Aim(Vector3 center,Vector3 offset){story.player.inputEnabled=false;story.player.view.transform.position=center+offset;story.player.view.transform.LookAt(center);}
 IEnumerator Run(){
 yield return null;var clock=story.alarmClock;Check(!clock.Ringing&&!clock.speaker.isPlaying,"Alarm is silent on menu");float wakeAt=Time.time;story.StartOrResume();yield return new WaitForSeconds(1);
 Check(clock.alarmVolume==.5f && clock.speaker.volume>.45f,"Alarm gain increased from 0.16 to 0.5");
 Check(!story.AlarmStopped && story.ui.objective.text.Contains("Oprește ceasul"),"Stopping the clock is the first waking objective");
 while(story.Busy)yield return null;
 Aim(story.paper.transform.position,Vector3.up*.8f);yield return null;Check(story.FindInteraction()==story.paper,"Raycast reaches the application before clock is stopped");story.InteractFocused();yield return null;
 Check(!story.HasPaper&&!story.Busy && story.ui.objective.text.Contains("Oprește ceasul"),"Paper cannot bypass the alarm objective");
 story.player.Place(new Vector3(3.1f,12.03f,-9.05f),90);story.player.inputEnabled=false;story.player.Face(story.apartmentDoor.hinge.position+Vector3.up*1.1f);yield return null;
 Check(story.FindInteraction()==story.apartmentDoor,"Raycast reaches the apartment exit");story.InteractFocused();yield return null;Check(!story.apartmentDoor.opened && story.Stage==TPStage.Apartment,"Exit remains closed until morning objectives are done");
 while(Time.time-wakeAt<clock.speaker.clip.length+1.3f)yield return null;
 Check(clock.Ringing && clock.speaker.loop && clock.speaker.isPlaying && !story.AlarmStopped,"Alarm loops beyond the end of the recording until E");
 Aim(clock.transform.position+Vector3.up*.085f,clock.transform.forward*.8f+Vector3.up*.45f);yield return null;
 Check(story.FindInteraction()!=null && story.FindInteraction().action==TPAction.AlarmClock,"Normal E interaction reaches bedside clock");
 yield return new WaitForEndOfFrame();ScreenCapture.CaptureScreenshot(folder+"/first-objective.png");yield return null;
 story.InteractFocused();Check(story.AlarmStopped && story.ui.objective.text.Contains("Ia job application"),"Stopping clock unlocks the job application objective");yield return new WaitForSeconds(.6f);
 Check(!clock.Ringing && !clock.speaker.isPlaying,"Clock fades out after interaction");
 Aim(story.paper.transform.position,Vector3.up*.8f);yield return null;story.InteractFocused();while(story.Busy)yield return null;
 Check(story.HasPaper && story.ui.objective.text.Contains("Mergi la primărie"),"Collecting application advances to the existing town hall objective");
 story.player.Place(new Vector3(3.1f,12.03f,-9.05f),90);story.player.inputEnabled=false;story.player.Face(story.apartmentDoor.hinge.position+Vector3.up*1.1f);yield return null;story.InteractFocused();while(story.Busy)yield return null;
 Check(story.Stage==TPStage.Stairs && story.ui.objective.text.Contains("Coboară"),"Apartment exit and stairwell objective still work in sequence");
 typeof(TPStory).GetProperty("HasPaper").SetValue(story,false);story.apartmentDoor.ResetDoor();
 var wake=(IEnumerator)typeof(TPStory).GetMethod("Wake",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(story,null);story.StartCoroutine(wake);yield return new WaitForSeconds(1);
 Check(!story.AlarmStopped && clock.Ringing && story.ui.objective.text.Contains("Oprește ceasul"),"A fresh wake restores the first alarm objective");while(story.Busy)yield return null;
 Check(errors==0,"No runtime errors during complete alarm/application/exit flow");done=true;File.AppendAllText(folder+"/result.txt","RESULT: "+(failures==0?"PASS":"FAIL "+failures)+"\n");yield return new WaitForSeconds(.2f);UnityEditor.EditorApplication.isPlaying=false;
 }
 void Update(){if(!done && Time.realtimeSinceStartup-started>75){File.AppendAllText(folder+"/result.txt","TIMEOUT\n");UnityEditor.EditorApplication.isPlaying=false;}}
 }
}
#endif
