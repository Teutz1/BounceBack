#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
namespace TecuciPrologue {
 public sealed class TPMorningQA:MonoBehaviour {
 public TPStory story;string folder;float started;int failures,errors;bool done;
 void Start(){folder=Path.GetFullPath("QA/MorningQA");Directory.CreateDirectory(folder);File.WriteAllText(folder+"/result.txt","");File.WriteAllText(folder+"/errors.txt","");started=Time.realtimeSinceStartup;Application.runInBackground=true;Application.logMessageReceived+=Log;StartCoroutine(Run());}
 void Log(string text,string stack,LogType type){if(type==LogType.Exception||type==LogType.Error||type==LogType.Assert){errors++;File.AppendAllText(folder+"/errors.txt",text+"\n"+stack+"\n");}}
 void OnDestroy(){Application.logMessageReceived-=Log;Time.timeScale=1;}
 void Check(bool value,string text){File.AppendAllText(folder+"/result.txt",(value?"PASS ":"FAIL ")+text+"\n");if(!value)failures++;}
 IEnumerator Call(string method){return (IEnumerator)typeof(TPStory).GetMethod(method,BindingFlags.NonPublic|BindingFlags.Instance).Invoke(story,null);}
 IEnumerator Run(){
 yield return null;var clock=story.alarmClock;Check(clock!=null && !clock.Ringing && !clock.speaker.isPlaying,"Alarm is silent on the menu");
 var copies=GameObject.Find("Additional apartment doors · fixed poses").GetComponentsInChildren<Transform>(true).Skip(1).ToArray();var positions=copies.Select(t=>t.position).ToArray();var rotations=copies.Select(t=>t.rotation).ToArray();
 Check(copies.Length>=8 && copies.All(t=>!t.IsChildOf(story.apartmentDoor.hinge)),"Additional door leaves are independent of the exit hinge");
 story.StartOrResume();yield return new WaitForSeconds(1);
 Check(clock.Ringing && clock.speaker.isPlaying && clock.speaker.volume>=clock.alarmVolume-.02f && clock.speaker.volume<=clock.alarmVolume+.001f,"Supplied alarm melody plays at the configured wake volume");
 while(story.Busy)yield return null;
 Check(UnityEditor.AssetDatabase.GetAssetPath(clock.speaker.clip).EndsWith("MorningAlarm.wav"),"Clock uses supplied Video-Project-16 recording");
 story.player.inputEnabled=false;story.player.view.transform.position=clock.transform.position+clock.transform.forward*.8f+Vector3.up*.45f;story.player.view.transform.LookAt(clock.transform.position+Vector3.up*.08f);
 yield return new WaitForEndOfFrame();ScreenCapture.CaptureScreenshot(folder+"/alarm.png");yield return null;
 float audioTime=clock.speaker.time;story.Pause();yield return new WaitForSecondsRealtime(.5f);Check(Mathf.Abs(clock.speaker.time-audioTime)<.12f,"Pause pauses the alarm playback");story.StartOrResume();story.player.inputEnabled=false;
 Check(story.FindInteraction()!=null && story.FindInteraction().action==TPAction.AlarmClock,"Clock has an E interaction through the normal raycast");story.InteractFocused();yield return new WaitForSeconds(1.2f);Check(!clock.Ringing && !clock.speaker.isPlaying,"E silences the clock with a fade");
 story.StartCoroutine(Call("Wake"));yield return new WaitForSeconds(.5f);Check(clock.Ringing && clock.speaker.time<1.1f,"A fresh wake restarts the alarm from the beginning");while(story.Busy)yield return null;clock.StopAlarm();
 Quaternion hingeRest=story.apartmentDoor.hinge.rotation;yield return story.apartmentDoor.Open();
 Check(Quaternion.Angle(hingeRest,story.apartmentDoor.hinge.rotation)>90,"Original exit door still opens normally");
 Check(copies.Select((t,i)=>Vector3.Distance(t.position,positions[i])<.0001f && Quaternion.Angle(t.rotation,rotations[i])<.001f).All(v=>v),"Opening the exit does not move any added door");story.apartmentDoor.ResetDoor();
 Check(copies.Select((t,i)=>Vector3.Distance(t.position,positions[i])<.0001f).All(v=>v),"Resetting the exit retains decorative door positions");
 typeof(TPStory).GetProperty("HasPaper").SetValue(story,true);yield return Call("EnterStreet");foreach(var car in FindObjectsByType<TPCar>())car.enabled=false;
 story.player.Place(new Vector3(0,.03f,-32),0);story.player.inputEnabled=false;
 var people=story.GetComponent<TPCrowdFlow>().walkers;Check(people.Length==12 && people.All(p=>p.Body.enabled),"Twelve meme NPCs keep active collision controllers");
 Check(people.GroupBy(p=>Mathf.RoundToInt(p.a.z)).Count()==2,"Crowd uses separate sidewalk circuits");
 var previous=people.Select(p=>p.transform.position).ToArray();var phases=people.Select(p=>p.Phase).ToArray();var routeTravel=new float[people.Length];var actualTravel=new float[people.Length];float minDistance=100,minFollowing=100,maxDeviation=0;int samples=0;
 Time.timeScale=4;
 while(routeTravel.Min()<people.Max(p=>p.LoopLength)+3){
 yield return null;samples++;
 for(int i=0;i<people.Length;i++){
 routeTravel[i]+=Mathf.Repeat(people[i].Phase-phases[i],people[i].LoopLength);phases[i]=people[i].Phase;
 Vector3 shift=people[i].transform.position-previous[i];shift.y=0;actualTravel[i]+=shift.magnitude;previous[i]=people[i].transform.position;
 maxDeviation=Mathf.Max(maxDeviation,Mathf.Abs(people[i].transform.position.z-people[i].a.z));
 for(int j=0;j<i;j++){
 if(Mathf.Abs(people[i].a.z-people[j].a.z)>2)continue;
 Vector3 gap=people[i].transform.position-people[j].transform.position;gap.y=0;minDistance=Mathf.Min(minDistance,gap.magnitude);
 if(Vector3.Dot(people[i].Direction,people[j].Direction)>.8f && Mathf.Abs(Vector3.Dot(gap,Vector3.Cross(Vector3.up,people[i].Direction)))<.55f)minFollowing=Mathf.Min(minFollowing,gap.magnitude);
 }
 }
 }
 Time.timeScale=1;
 File.AppendAllText(folder+"/result.txt","METRICS samples="+samples+" min separation="+minDistance.ToString("F3")+" min following="+minFollowing.ToString("F3")+" max sidewalk offset="+maxDeviation.ToString("F3")+"\n");
 for(int i=0;i<people.Length;i++)File.AppendAllText(folder+"/result.txt","TRAVEL "+people[i].name+" planned="+routeTravel[i].ToString("F1")+" actual="+actualTravel[i].ToString("F1")+"\n");
 Check(actualTravel.All(d=>d>70),"Every NPC walks an entire circuit including both turns");
 Check(minDistance>.65f,"No intersecting pedestrian spawns or walking bodies");
 Check(minFollowing>3,"NPCs retain headway instead of forming a train");
 Check(maxDeviation<.9f,"All NPCs remain within their sidewalk corridor");
 story.player.view.transform.position=new Vector3(22,4.2f,-3);story.player.view.transform.LookAt(new Vector3(0,1,-6.3f));yield return new WaitForEndOfFrame();ScreenCapture.CaptureScreenshot(folder+"/crowd.png");yield return null;
 var target=people.First(p=>Mathf.Abs(p.transform.position.x)<13 && Mathf.Abs(p.Direction.x)>.95f);Vector3 direction=target.Direction;Vector3 obstacle=target.transform.position+direction*2;story.player.Place(new Vector3(obstacle.x,.03f,obstacle.z),0);story.player.inputEnabled=false;
 yield return new WaitForSeconds(5);
 Check(Vector3.Dot(target.transform.position-obstacle,direction)>.5f,"A pedestrian walks around a stationary player and continues");
 var sound=story.GetComponent<TPMemeSoundscape>();Check(sound.Current!=null && sound.Current.source.isPlaying,"Proximity music still works with the new crowd routes");
 story.player.Place(new Vector3(0,.03f,-32),0);story.player.inputEnabled=false;yield return new WaitForSeconds(1);Check(sound.Current==null && sound.characters.All(c=>!c.source.isPlaying),"Proximity songs fade out outside the crowd");
 Check(errors==0,"No runtime errors during doors, alarm and full crowd circuits");done=true;File.AppendAllText(folder+"/result.txt","RESULT: "+(failures==0?"PASS":"FAIL "+failures)+"\n");yield return new WaitForSeconds(.2f);UnityEditor.EditorApplication.isPlaying=false;
 }
 void Update(){if(!done && Time.realtimeSinceStartup-started>180){File.AppendAllText(folder+"/result.txt","TIMEOUT\n");Time.timeScale=1;UnityEditor.EditorApplication.isPlaying=false;}}
 }
}
#endif
