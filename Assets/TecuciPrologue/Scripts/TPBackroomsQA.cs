#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
namespace TecuciPrologue {
 public sealed class TPBackroomsQA:MonoBehaviour {
 public TPStory story;string folder;int failures,errors;bool done;float began;
 void Start(){folder=Path.GetFullPath("QA/BackroomsQA");Directory.CreateDirectory(folder);File.WriteAllText(folder+"/result.txt","");File.WriteAllText(folder+"/errors.txt","");began=Time.realtimeSinceStartup;Application.runInBackground=true;Application.logMessageReceived+=Log;StartCoroutine(Run());}
 void OnDestroy(){Application.logMessageReceived-=Log;Time.timeScale=1;}
 void Log(string text,string stack,LogType type){if(type==LogType.Exception||type==LogType.Error||type==LogType.Assert){errors++;File.AppendAllText(folder+"/errors.txt",text+"\n"+stack+"\n");}}
 void Check(bool value,string text){File.AppendAllText(folder+"/result.txt",(value?"PASS ":"FAIL ")+text+"\n");if(!value)failures++;}
 void Set(object target,string property,object value){target.GetType().GetProperty(property).SetValue(target,value);}
 IEnumerator Shot(string name){yield return new WaitForEndOfFrame();ScreenCapture.CaptureScreenshot(folder+"/"+name+".png");yield return null;}
 void Aim(TPInteractable target){var area=target.GetComponent<TPUseTarget>();var center=area!=null?area.Center:target.transform.position;story.player.inputEnabled=false;story.player.view.transform.LookAt(center+story.player.view.transform.right*.12f);}
 IEnumerator Walk(TPBackrooms level,Vector3 destination){
 story.player.inputEnabled=false;var path=level.FindPath(story.player.transform.position,destination);Check(path.Count>0,"Reachable navigation path to "+destination.ToString("F1"));
 foreach(var node in path){float until=Time.realtimeSinceStartup+4;
 while(Time.realtimeSinceStartup<until){Vector3 delta=node-story.player.transform.position;delta.y=0;if(delta.magnitude<.16f)break;story.player.Body.Move((delta.normalized*4.2f+Vector3.down*3)*Mathf.Min(Time.deltaTime,.05f));yield return null;}
 }
 Vector3 gap=path.Count>0?path[path.Count-1]-story.player.transform.position:Vector3.one*100;gap.y=0;Check(gap.magnitude<.4f,"Player physically walks to destination without wall crossings");
 }
 IEnumerator Run(){
 yield return null;var level=story.backrooms;Check(level!=null&&level.documents.Length==5&&level.enemies.Length==3,"Archive has five documents and three supplied meme pursuers");
 story.StartOrResume();while(story.Busy)yield return null;Set(story,"HasPaper",true);Set(story,"AlarmStopped",true);story.alarmClock.StopAlarm();Set(story,"Stage",TPStage.Hall);
 var sign=(IEnumerator)typeof(TPStory).GetMethod("SignApplication",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(story,null);story.StartCoroutine(sign);
 while(story.Busy)yield return null;story.player.inputEnabled=false;
 Check(story.Stage==TPStage.Backrooms&&level.Active&&!story.ui.ending.activeSelf,"Town hall signing and collapse lead into playable backrooms");
 Check(story.Signed&&story.player.Body.enabled,"Signed application survives the transition and player collision is restored");
 Check(story.ui.objective.text.Contains("0 / 5")&&story.ui.hud.activeSelf,"Document objective and HUD appear after rising from the floor");
 Check(story.player.view.farClipPlane==75&&!story.sun.enabled,"Interior camera, fog and lighting replace the city sky");
 Check(level.GetComponentsInChildren<Renderer>().All(r=>r.sharedMaterials.All(m=>m!=null&&m.shader.name!="Hidden/InternalErrorShader")),"Imported modular surfaces render with compatible materials");
 Check(level.walkCells.Length>200&&level.walkCells.All(id=>level.FindPath(level.arrival.position,level.Node(id)).Count>0),"Entire archive navigation graph is connected");
 int blockedEdges=0,missingFloor=0;var edgeInfo=new List<string>();var nodes=new HashSet<int>(level.walkCells);
 foreach(int id in level.walkCells){Vector3 p=level.Node(id);var ground=Physics.RaycastAll(p+Vector3.up*2,Vector3.down,3,1<<27,QueryTriggerInteraction.Ignore).Where(h=>h.collider.GetComponentInParent<TPBackroomsEnemy>()==null).OrderBy(h=>h.distance).ToArray();if(ground.Length==0||Mathf.Abs(ground[0].point.y)>.08f)missingFloor++;
 foreach(int next in new[]{id+1,id+level.width})if(nodes.Contains(next)&&Mathf.Abs(next%level.width-id%level.width)<=1){Vector3 delta=level.Node(next)-p;
 foreach(var obstacle in Physics.SphereCastAll(p+Vector3.up*.85f,.28f,delta.normalized,delta.magnitude,1<<27,QueryTriggerInteraction.Ignore))if(obstacle.collider.GetComponentInParent<TPBackroomsEnemy>()==null){blockedEdges++;edgeInfo.Add(id+" -> "+next+" "+obstacle.collider.name);break;}
 }}
 File.WriteAllText(folder+"/blocked-edges.txt",string.Join("\n",edgeInfo));Check(missingFloor==0,"Every walkable cell has a sealed physical floor");Check(blockedEdges==0,"Grid paths agree with actual walls and furniture collision");
 Check(level.PlayerSafe,"Arrival checkpoint is a protected refuge");
 foreach(var enemy in level.enemies)enemy.gameObject.SetActive(false);
 yield return Shot("01-arrival");
 story.player.Place(level.exit.transform.position+Vector3.back*2.1f,0);story.player.inputEnabled=false;Aim(level.exit);yield return null;
 Check(story.FindInteraction()==level.exit,"Lift can be reached using the generous interaction area");story.InteractFocused();yield return null;Check(story.Stage==TPStage.Backrooms&&!story.Busy&&level.Collected==0,"Lift refuses an incomplete dossier");
 Time.timeScale=3;yield return Walk(level,level.documents[0].transform.position);Time.timeScale=1;Aim(level.documents[0].GetComponent<TPInteractable>());yield return null;
 Check(story.FindInteraction()==level.documents[0].GetComponent<TPInteractable>(),"Physical route reaches first document interaction");story.InteractFocused();yield return null;
 Check(level.Collected==1&&level.documents[0].Collected&&!level.documents[0].gameObject.activeSelf,"Collecting a document updates checklist and removes it once");
 var enemyTest=level.enemies[0];Vector3 oldHome=enemyTest.home;Set(level,"Elapsed",15f);Set(level,"GraceUntil",Time.time-1);
 enemyTest.gameObject.SetActive(true);enemyTest.home=level.Cell(8,3)+Vector3.up*.03f;enemyTest.ResetToHome();story.player.Place(level.Cell(12,3)+Vector3.up*.03f,270);story.player.inputEnabled=false;enemyTest.Hear(story.player.transform.position,30);
 Vector3 previous=enemyTest.transform.position;float travel=0,maxStep=0;float end=Time.time+3.5f;
 while(Time.time<end&&!story.Busy){yield return null;float step=Vector3.Distance(previous,enemyTest.transform.position);travel+=step;maxStep=Mathf.Max(maxStep,step);previous=enemyTest.transform.position;}
 Check(enemyTest.Chasing&&travel>5&&maxStep<.5f,"Meme pursuer navigates around partitions without teleporting");
 Check(enemyTest.song.clip!=null&&enemyTest.song.isPlaying&&enemyTest.song.volume>.2f,"Pursuit plays the character's supplied spatial song");
 story.player.view.transform.LookAt(enemyTest.transform.position+Vector3.up*1.2f);yield return Shot("02-pursuit");
 story.player.Place(level.refuges[1].position+Vector3.up*.03f,0);story.player.inputEnabled=false;yield return new WaitForSeconds(.8f);
 Check(level.PlayerSafe&&!enemyTest.Chasing&&!enemyTest.song.isPlaying,"Green refuge breaks pursuit and fades the chase song");
 story.player.Place(level.Cell(12,2)+Vector3.up*.03f,180);story.player.inputEnabled=false;enemyTest.home=story.player.transform.position+Vector3.forward*.5f;enemyTest.ResetToHome();Set(level,"GraceUntil",Time.time-1);yield return null;
 float wait=Time.realtimeSinceStartup+5;while((story.Busy||level.Attempts==0)&&Time.realtimeSinceStartup<wait)yield return null;
 Check(level.Attempts==1&&story.Stage==TPStage.Backrooms&&!story.Busy,"Being caught returns to backrooms checkpoint");
 Check(level.Collected==1&&level.documents[0].Collected&&!level.documents[0].gameObject.activeSelf,"Caught checkpoint retains collected documents");
 Check(Vector3.Distance(story.player.transform.position,level.arrival.position)<.2f&&Time.time<level.GraceUntil,"Checkpoint has a safe respawn and temporary grace period");
 enemyTest.home=oldHome;foreach(var enemy in level.enemies)enemy.gameObject.SetActive(false);
 float elapsed=level.Elapsed;story.Pause();yield return new WaitForSecondsRealtime(.4f);Check(AudioListener.pause&&Mathf.Abs(level.Elapsed-elapsed)<.05f,"Pause freezes archive timer and audio");story.StartOrResume();
 Time.timeScale=3;
 for(int i=1;i<level.documents.Length;i++){
 yield return Walk(level,level.documents[i].transform.position);Aim(level.documents[i].GetComponent<TPInteractable>());yield return null;Check(story.FindInteraction()==level.documents[i].GetComponent<TPInteractable>(),"Document "+(i+1)+" has an accessible E interaction");story.InteractFocused();yield return null;
 }
 Time.timeScale=1;Check(level.Collected==5&&story.ui.objective.text.Contains("Dosar complet"),"All five physical pickups unlock final objective");
 yield return Walk(level,level.exit.transform.position+Vector3.back*2);Aim(level.exit);yield return null;yield return Shot("03-complete-dossier");story.InteractFocused();
 while(story.Busy)yield return null;
 Check(story.Stage==TPStage.Complete&&story.ui.ending.activeSelf&&!story.ui.hud.activeSelf,"Completed dossier triggers cinematic ending and result screen");
 Check(Cursor.visible&&!level.Active,"Ending releases cursor and stops archive threats");yield return Shot("04-ending");
 foreach(var enemy in level.enemies)enemy.gameObject.SetActive(true);
 story.StartBackroomsDirect();while(story.Busy)yield return null;
 Check(level.Active&&level.Collected==0&&level.documents.All(d=>!d.Collected&&d.gameObject.activeSelf),"Direct archive replay resets documents without replaying the prologue");
 Check(level.enemies.All(e=>e.song.clip!=null)&&level.Attempts==0,"Replay resets pursuers and checkpoint counter");
 Check(errors==0,"No runtime errors through intro, navigation, pursuit, capture, collection, ending and replay");done=true;File.AppendAllText(folder+"/result.txt","RESULT: "+(failures==0?"PASS":"FAIL "+failures)+"\n");yield return new WaitForSeconds(.2f);UnityEditor.EditorApplication.isPlaying=false;
 }
 void Update(){if(!done&&Time.realtimeSinceStartup-began>180){File.AppendAllText(folder+"/result.txt","TIMEOUT\n");Time.timeScale=1;UnityEditor.EditorApplication.isPlaying=false;}}
 }
}
#endif
