#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
namespace TecuciPrologue {
 public sealed class TPPursuitQA:MonoBehaviour {
 public TPStory story;string folder;int failures,errors;bool done;float began;
 void Start(){folder=Path.GetFullPath("QA/Pursuit");Directory.CreateDirectory(folder);File.WriteAllText(folder+"/result.txt","");File.WriteAllText(folder+"/errors.txt","");began=Time.realtimeSinceStartup;Application.runInBackground=true;Application.logMessageReceived+=Log;StartCoroutine(Run());}
 void OnDestroy(){Application.logMessageReceived-=Log;Time.timeScale=1;}
 void Log(string text,string stack,LogType type){if(type==LogType.Exception||type==LogType.Error||type==LogType.Assert){errors++;File.AppendAllText(folder+"/errors.txt",text+"\n"+stack+"\n");}}
 void Check(bool value,string text){File.AppendAllText(folder+"/result.txt",(value?"PASS ":"FAIL ")+text+"\n");if(!value)failures++;}
 void Set(object target,string property,object value){target.GetType().GetProperty(property).SetValue(target,value);}
 IEnumerator Run(){
 yield return null;story.StartBackroomsDirect();while(story.Busy)yield return null;var level=story.backrooms;var player=story.player;player.inputEnabled=false;
 yield return new WaitForSeconds(3.3f);Check(level.Collected==0&&level.enemies.All(e=>e.Eligible),"All four pursuers can detect the player without document locks");Check(level.enemies.All(e=>!e.Chasing),"Opening refuge and grace period remain protected");
 foreach(var e in level.enemies)e.gameObject.SetActive(false);
 foreach(var enemy in level.enemies){
 Vector3 home=enemy.home;enemy.gameObject.SetActive(true);enemy.home=level.Cell(8,3)+Vector3.up*.03f;enemy.ResetToHome();player.Place(level.Cell(12,3)+Vector3.up*.03f,0);player.inputEnabled=false;Set(level,"GraceUntil",Time.time-1);yield return null;
 Check(Physics.Linecast(enemy.transform.position+Vector3.up*1.45f,player.view.transform.position,1<<27,QueryTriggerInteraction.Ignore),enemy.displayName+" hearing test starts behind an opaque partition");
 for(int i=0;i<18;i++){player.TickMovement(Vector2.up,false,false,1/60f);yield return null;}
 yield return new WaitForSeconds(.7f);Check(enemy.Chasing&&enemy.Travelled>1,enemy.displayName+" detects ordinary footsteps through the nearby corridor with zero documents");
 float travel=enemy.Travelled;yield return new WaitForSeconds(2);Check(enemy.Chasing&&enemy.Travelled-travel>4,enemy.displayName+" keeps following the last heard position instead of returning to patrol immediately");Check(enemy.song.isPlaying&&enemy.song.volume>.2f,enemy.displayName+" chase music still plays");
 player.Place(level.arrival.position,0);player.inputEnabled=false;yield return new WaitForSeconds(.7f);Check(!enemy.Chasing&&!enemy.song.isPlaying,enemy.displayName+" respects green refuges and fades the song");enemy.home=home;enemy.gameObject.SetActive(false);
 }
 foreach(var e in level.enemies){e.gameObject.SetActive(true);e.ResetToHome();}player.Place(level.Cell(12,10)+Vector3.up*.03f,0);player.inputEnabled=false;Set(level,"GraceUntil",Time.time-1);yield return null;
 level.Noise(player.transform.position,40);yield return new WaitForSeconds(.4f);Check(level.enemies.All(e=>e.Chasing),"A loud bounce alerts all four nearby pursuers");
 player.Place(level.arrival.position,0);player.inputEnabled=false;yield return new WaitForSeconds(.8f);Check(level.enemies.All(e=>!e.Chasing),"Refuge remains a reliable escape even from all four pursuers");
 Check(errors==0,"No runtime errors during detection, memory, navigation, audio or refuge checks");done=true;File.AppendAllText(folder+"/result.txt","RESULT: "+(failures==0?"PASS":"FAIL "+failures)+"\n");yield return new WaitForSeconds(.2f);UnityEditor.EditorApplication.isPlaying=false;
 }
 void Update(){if(!done&&Time.realtimeSinceStartup-began>90){File.AppendAllText(folder+"/result.txt","TIMEOUT\n");UnityEditor.EditorApplication.isPlaying=false;}}
 }
}
#endif
