#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
namespace TecuciPrologue {
 public sealed class TPArchivePatrolQA:MonoBehaviour {
 public TPStory story;string folder;int failures,errors;bool done;float began;
 void Start(){bool recovery=UnityEditor.SessionState.GetBool("TecuciPatrolRecoveryOnly",false);UnityEditor.SessionState.SetBool("TecuciPatrolRecoveryOnly",false);folder=Path.GetFullPath(recovery?"QA/ArchivePatrol/Recovery":"QA/ArchivePatrol");Directory.CreateDirectory(folder);File.WriteAllText(folder+"/result.txt","");File.WriteAllText(folder+"/errors.txt","");began=Time.realtimeSinceStartup;Application.runInBackground=true;Application.logMessageReceived+=Log;StartCoroutine(recovery?Recovery():Run());}
 void OnDestroy(){Application.logMessageReceived-=Log;Time.timeScale=1;AudioListener.pause=false;}
 void Log(string text,string stack,LogType type){if(type==LogType.Exception||type==LogType.Error||type==LogType.Assert){errors++;File.AppendAllText(folder+"/errors.txt",text+"\n"+stack+"\n");}}
 void Check(bool value,string text){File.AppendAllText(folder+"/result.txt",(value?"PASS ":"FAIL ")+text+"\n");if(!value)failures++;}
 void Set(object target,string property,object value){target.GetType().GetProperty(property).SetValue(target,value);}
 IEnumerator Shot(string name){yield return new WaitForEndOfFrame();ScreenCapture.CaptureScreenshot(folder+"/"+name+".png");yield return null;}
 IEnumerator Recovery(){
 yield return null;story.StartBackroomsDirect();while(story.Busy)yield return null;var level=story.backrooms;story.player.inputEnabled=false;var martin=level.enemies.First(e=>e.displayName=="Martin Leonardo");foreach(var e in level.enemies)if(e!=martin)e.gameObject.SetActive(false);
 martin.home=level.Cell(8,4)+Vector3.up*.03f;martin.ResetToHome();var cage=new GameObject("Temporary blocked passage test");Vector3 center=martin.transform.position;
 foreach(var side in new[]{Vector3.left,Vector3.right,Vector3.forward,Vector3.back}){var wall=GameObject.CreatePrimitive(PrimitiveType.Cube);wall.name="Temporary obstacle";wall.transform.SetParent(cage.transform);wall.transform.position=center+side+Vector3.up*1.2f;wall.transform.localScale=side.x!=0?new Vector3(.15f,2.4f,2.2f):new Vector3(2.2f,2.4f,.15f);wall.layer=28;}Physics.SyncTransforms();
 yield return new WaitForSeconds(5.5f);Check(martin.Recoveries>0,"A physically trapped patrol detects lack of progress and selects another route");Check(Vector3.Distance(center,martin.transform.position)<1.2f,"Recovery keeps physical collision and does not teleport through the obstacle");
 Destroy(cage);yield return null;Physics.SyncTransforms();float distance=martin.Travelled;yield return new WaitForSeconds(2);Check(martin.Travelled-distance>1.5f,"Patrol walks on after the obstacle clears");Check(errors==0,"No errors during blocked-patrol recovery");done=true;File.AppendAllText(folder+"/result.txt","RESULT: "+(failures==0?"PASS":"FAIL "+failures)+"\n");yield return new WaitForSeconds(.2f);UnityEditor.EditorApplication.isPlaying=false;
 }
 IEnumerator Run(){
 yield return null;var level=story.backrooms;var enemies=level.enemies;var martin=enemies.FirstOrDefault(e=>e.displayName=="Martin Leonardo");Check(enemies.Length==4&&martin!=null&&martin.song.clip!=null,"Four pursuers include Martin Leonardo with his supplied song");
 story.StartBackroomsDirect();while(story.Busy)yield return null;story.player.inputEnabled=false;story.player.Place(level.arrival.position,0);story.player.inputEnabled=false;
 var homes=enemies.Select(e=>e.transform.position).ToArray();yield return new WaitForSeconds(4);
 Check(level.Collected==0&&enemies.All(e=>e.Travelled>1.2f),"All four patrol before any document is collected, including locked pursuers");
 Check(enemies.All(e=>!e.Chasing),"Protected arrival does not trigger a chase");
 var last=enemies.Select(e=>e.transform.position).ToArray();var lastMovement=Enumerable.Repeat(Time.time,enemies.Length).ToArray();var longestIdle=new float[enemies.Length];var cells=enemies.Select(e=>new HashSet<int>()).ToArray();float maxStep=0;int penetrations=0,safeEntries=0;float nextSample=0;
 Time.timeScale=3;float until=Time.time+95;
 while(Time.time<until){
 yield return null;
 for(int i=0;i<enemies.Length;i++){
 Vector3 position=enemies[i].transform.position;float step=Vector3.Distance(position,last[i]);maxStep=Mathf.Max(maxStep,step);if(step>.008f)lastMovement[i]=Time.time;else longestIdle[i]=Mathf.Max(longestIdle[i],Time.time-lastMovement[i]);last[i]=position;
 Vector3 local=(position-level.origin)/level.cellSize;cells[i].Add(Mathf.RoundToInt(local.x)+Mathf.RoundToInt(local.z)*level.width);
 }
 if(Time.time>=nextSample){nextSample=Time.time+.5f;foreach(var e in enemies){Vector3 p=e.transform.position;if(level.IsSafe(p))safeEntries++;foreach(var c in Physics.OverlapCapsule(p+Vector3.up*.36f,p+Vector3.up*1.43f,.26f,1<<27,QueryTriggerInteraction.Ignore))if(c.GetComponentInParent<TPBackroomsEnemy>()==null)penetrations++;}}
 }
 Time.timeScale=1;
 for(int i=0;i<enemies.Length;i++)Check(enemies[i].Travelled>35&&enemies[i].PatrolTrips>=3&&cells[i].Count>=12&&longestIdle[i]<2.5f,enemies[i].displayName+" continuous patrol: "+enemies[i].Travelled.ToString("F1")+"m, "+cells[i].Count+" cells, "+enemies[i].PatrolTrips+" destinations, longest idle "+longestIdle[i].ToString("F2")+"s, recoveries "+enemies[i].Recoveries);
 Check(maxStep<.25f&&penetrations==0,"Long patrol stays inside physical walls and furniture without teleports; overlaps="+penetrations+", max step="+maxStep.ToString("F3"));Check(safeEntries==0,"Patrols stay out of green refuges");
 Vector3 paused=martin.transform.position;story.Pause();yield return new WaitForSecondsRealtime(.3f);Check(Vector3.Distance(paused,martin.transform.position)<.001f,"Pause freezes patrols");story.StartOrResume();story.player.inputEnabled=false;
 foreach(var e in enemies)e.gameObject.SetActive(false);martin.gameObject.SetActive(true);Vector3 originalHome=martin.home;martin.home=level.Cell(8,3)+Vector3.up*.03f;martin.ResetToHome();Set(level,"Collected",1);Set(level,"Elapsed",30f);Set(level,"GraceUntil",Time.time-1);story.player.Place(level.Cell(12,3)+Vector3.up*.03f,270);story.player.inputEnabled=false;martin.Hear(story.player.transform.position,20);
 float prior=martin.Travelled;yield return new WaitForSeconds(2.5f);Check(martin.Chasing&&martin.Travelled-prior>4&&!story.Busy,"Martin follows a heard player around partitions after first document");Check(martin.song.isPlaying&&martin.song.volume>.2f,"Martin's spatial music plays during pursuit");
 Set(level,"GraceUntil",Time.time+3);var viewNode=level.walkCells.Select(level.Node).Where(p=>Vector3.Distance(p,martin.transform.position)>2.5f&&Vector3.Distance(p,martin.transform.position)<5&&level.EnemySegmentClear(p,martin.transform.position)).OrderBy(p=>Vector3.Distance(p,martin.transform.position)).First();story.player.Place(viewNode+Vector3.up*.03f,0);story.player.inputEnabled=false;story.player.Face(martin.transform.position+Vector3.up*1.2f);yield return Shot("martin-pursuit");
 story.player.Place(level.arrival.position,0);story.player.inputEnabled=false;yield return new WaitForSeconds(.8f);Check(!martin.Chasing&&!martin.song.isPlaying,"Refuge breaks chase and fades Martin's music");
 martin.Stun(1.1f);Vector3 stunned=martin.transform.position;yield return new WaitForSeconds(.65f);Check(martin.IsStunned&&Vector3.Distance(stunned,martin.transform.position)<.001f,"Bounce stun still stops a pursuer temporarily");yield return new WaitForSeconds(1.5f);Check(!martin.IsStunned&&Vector3.Distance(stunned,martin.transform.position)>.4f,"Pursuer resumes walking after stun");
 martin.home=originalHome;foreach(var e in enemies)e.gameObject.SetActive(true);File.AppendAllText(folder+"/result.txt","INFO Replay beginning: busy="+story.Busy+", paused="+story.Paused+", scale="+Time.timeScale+"\n");story.StartBackroomsDirect();float replayDeadline=Time.realtimeSinceStartup+20;while(story.Busy&&Time.realtimeSinceStartup<replayDeadline)yield return null;Check(!story.Busy,"Replay cinematic finishes; stage="+story.Stage+", paused="+story.Paused+", scale="+Time.timeScale);story.player.inputEnabled=false;yield return new WaitForSeconds(2);Check(level.Collected==0&&enemies.All(e=>e.Travelled>.5f),"Replay resets all four pursuers and immediately resumes patrols");
 Check(errors==0,"No runtime errors in patrol, avoidance, pursuit, sound, refuge, pause, stun or replay");done=true;File.AppendAllText(folder+"/result.txt","RESULT: "+(failures==0?"PASS":"FAIL "+failures)+"\n");yield return new WaitForSeconds(.2f);UnityEditor.EditorApplication.isPlaying=false;
 }
 void Update(){if(!done&&Time.realtimeSinceStartup-began>160){File.AppendAllText(folder+"/result.txt","TIMEOUT stage="+story.Stage+", busy="+story.Busy+", paused="+story.Paused+", scale="+Time.timeScale+"\n");Time.timeScale=1;UnityEditor.EditorApplication.isPlaying=false;}}
 }
}
#endif
