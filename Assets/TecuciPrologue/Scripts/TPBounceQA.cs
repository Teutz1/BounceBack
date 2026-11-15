#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
namespace TecuciPrologue {
 public sealed class TPBounceQA:MonoBehaviour {
 public TPStory story;string folder;int failures,errors;bool done;float began;TPPlayer player;Transform arena;
 readonly Vector3 center=new Vector3(900,0,0);
 void Start(){folder=Path.GetFullPath("QA/Bounce");Directory.CreateDirectory(folder);File.WriteAllText(folder+"/result.txt","");File.WriteAllText(folder+"/errors.txt","");began=Time.realtimeSinceStartup;Application.runInBackground=true;Application.logMessageReceived+=Log;StartCoroutine(Run());}
 void OnDestroy(){Application.logMessageReceived-=Log;Time.timeScale=1;}
 void Log(string text,string stack,LogType type){if(type==LogType.Exception||type==LogType.Error||type==LogType.Assert){errors++;File.AppendAllText(folder+"/errors.txt",text+"\n"+stack+"\n");}}
 void Check(bool value,string text){File.AppendAllText(folder+"/result.txt",(value?"PASS ":"FAIL ")+text+"\n");if(!value)failures++;}
 GameObject Box(string name,Vector3 p,Vector3 size){var o=GameObject.CreatePrimitive(PrimitiveType.Cube);o.name=name;o.transform.SetParent(arena,true);o.transform.position=p;o.transform.localScale=size;o.layer=28;return o;}
 IEnumerator Steps(int count,Vector2 axes,bool space=false,bool shift=false){for(int i=0;i<count;i++){player.TickMovement(axes,space,shift,1/60f);yield return null;}}
 IEnumerator Ground(Vector3 p,float yaw=0){player.Place(p+Vector3.up*.03f,yaw);player.inputEnabled=false;yield return Steps(15,Vector2.zero);Check(player.Body.isGrounded,"Ground contact established at "+p.ToString("F1"));}
 IEnumerator Run(){
 yield return null;player=story.player;story.StartOrResume();while(story.Busy)yield return null;story.alarmClock.StopAlarm();player.inputEnabled=false;
 arena=new GameObject("Temporary movement validation arena").transform;
 Box("QA floor",center+Vector3.down*.15f,new Vector3(24,.3f,24));
 foreach(var side in new[]{new Vector3(10,4,0),new Vector3(-10,4,0),new Vector3(0,4,10),new Vector3(0,4,-10)})Box("QA bounce wall",center+side,side.x!=0?new Vector3(.3f,8,24):new Vector3(24,8,.3f));Physics.SyncTransforms();
 yield return Ground(center);
 yield return Steps(1,Vector2.zero,true);yield return Steps(1,Vector2.zero);
 Check(player.Bouncing&&player.Velocity.y>5,"Quick Space tap launches a real jump in the normal world");
 Check(new Vector2(player.Velocity.x,player.Velocity.z).magnitude<.1f,"A quick stationary tap jumps in place instead of forcing a forward lunge");
 float quickPeak=0;for(int i=0;i<100;i++){yield return Steps(1,Vector2.zero);quickPeak=Mathf.Max(quickPeak,player.transform.position.y);}
 Check(quickPeak>.45f&&player.GroundBounces==1&&!player.Bouncing,"Jump has one ground rebound and then settles");
 yield return Ground(center);yield return Steps(45,Vector2.zero,true);Check(player.Charge>.99f,"Holding Space fully charges the launch");
 story.ui.BounceStatus(true,player.Charge,false,0);yield return null;ScreenCapture.CaptureScreenshot(folder+"/charge-meter.png");yield return null;
 yield return Steps(1,Vector2.zero);Check(player.Bouncing&&new Vector2(player.Velocity.x,player.Velocity.z).magnitude>10&&player.Velocity.y>8,"Releasing charged Space launches with stronger horizontal and vertical speed");
 yield return Steps(18,Vector2.zero);Check(player.transform.position.y>1.25f,"Charged jump reaches outdoor height");
 yield return Ground(center+Vector3.forward*7);yield return Steps(45,Vector2.zero,true);yield return Steps(1,Vector2.zero);yield return Steps(30,Vector2.zero);
 Check(player.WallBounces>=1&&player.Velocity.z<-2,"Solid wall reflects charged launch momentum");Check(player.transform.position.z<9.8f,"Fast launch remains inside wall collision");
 yield return Steps(12,Vector2.zero,false,true);Check(!player.Bouncing&&new Vector2(player.Velocity.x,player.Velocity.z).magnitude<1,"Shift brakes bounce momentum");
 yield return Ground(center+new Vector3(8,0,8),45);yield return Steps(45,Vector2.zero,true);yield return Steps(1,Vector2.zero);
 bool escaped=false;for(int i=0;i<60;i++){yield return Steps(1,Vector2.zero);Vector3 p=player.transform.position-center;if(Mathf.Abs(p.x)>9.8f||Mathf.Abs(p.z)>9.8f)escaped=true;}
 Check(!escaped&&player.WallBounces>0,"High-speed diagonal corner contact cannot escape the arena");
 player.Place(center,0);Check(player.Velocity.sqrMagnitude==0&&player.Charge==0&&!player.Bouncing,"Teleport and cinematic placement clear stored bounce momentum");
 yield return Ground(center);yield return Steps(30,Vector2.zero,true);Vector3 pausedPosition=player.transform.position;story.Pause();yield return new WaitForSecondsRealtime(.2f);Check(player.Charge==0&&Vector3.Distance(pausedPosition,player.transform.position)<.001f,"Pause clears charge without moving the player");story.StartOrResume();player.inputEnabled=false;yield return Steps(6,Vector2.zero);Check(!player.Bouncing,"Resume does not launch from a stale Space release");
 player.Place(center+Vector3.up*.45f,0);player.inputEnabled=false;yield return Steps(6,Vector2.zero,true);yield return Steps(1,Vector2.zero);Check(!player.Bouncing,"Releasing Space in mid-air does not grant an unintended double jump");yield return Steps(15,Vector2.zero);Check(player.Bouncing&&player.transform.position.y>.55f,"Release just before landing is buffered into the next jump");
 var platform=Box("QA coyote ledge",center+Vector3.up*1.85f,new Vector3(2,.3f,2));Physics.SyncTransforms();yield return Ground(center+new Vector3(0,2,.75f));int ledgeSteps=0;while(player.Body.isGrounded&&ledgeSteps++<30)yield return Steps(1,Vector2.up);yield return Steps(1,Vector2.up,true);yield return Steps(1,Vector2.up);Check(player.Bouncing&&player.Velocity.y>5,"Coyote time allows a late jump just after leaving a ledge");Destroy(platform);yield return null;
 var endpoints=new List<Vector3>();foreach(float timestep in new[]{.01f,.02f,.05f}){player.Place(center,0);player.inputEnabled=false;for(int i=0;i<Mathf.RoundToInt(.6f/timestep);i++)player.TickMovement(Vector2.zero,true,false,timestep);for(int i=0;i<Mathf.RoundToInt(.5f/timestep);i++)player.TickMovement(Vector2.zero,false,false,timestep);endpoints.Add(player.transform.position);yield return null;}Check(endpoints.All(p=>Vector3.Distance(p,endpoints[0])<.12f),"Charged arc and travel agree across 100, 50 and 20 Hz input frames");
 yield return Ground(center);yield return Steps(36,Vector2.up,true);yield return Steps(1,Vector2.up);yield return Steps(18,Vector2.right);Check(player.Velocity.x>3,"Air steering can turn a charged jump without removing its momentum");Check(player.view.fieldOfView>=72&&player.view.fieldOfView<=75.1f,"Speed feedback uses a restrained three-degree field-of-view change");
 yield return Ground(center);yield return Steps(90,Vector2.up);yield return Steps(20,Vector2.zero);float idleHeight=player.view.transform.localPosition.y;yield return Steps(30,Vector2.zero);Check(Mathf.Abs(idleHeight-player.view.transform.localPosition.y)<.002f,"Camera settles after walking and stays still while idle");
 story.StartBackroomsDirect();while(story.Busy)yield return null;player.inputEnabled=false;var level=story.backrooms;foreach(var e in level.enemies)e.gameObject.SetActive(false);
 var ceiling=Box("QA low ceiling",center+Vector3.up*3.125f,new Vector3(24,.25f,24));Physics.SyncTransforms();yield return Ground(center);yield return Steps(45,Vector2.zero,true);yield return Steps(1,Vector2.zero);
 float highest=0,maxCamera=0;for(int i=0;i<55;i++){yield return Steps(1,Vector2.zero);highest=Mathf.Max(highest,player.transform.position.y);maxCamera=Mathf.Max(maxCamera,player.view.transform.position.y);}
 Check(highest>.7f&&highest<1.3f&&maxCamera<2.95f,"Charged bounce respects a three-metre ceiling and keeps camera below it");
 Check(story.Stage==TPStage.Backrooms&&player.GroundBounces==1,"Same bounce motor works in backrooms with one landing rebound");
 yield return Ground(level.Cell(1,3)+new Vector3(.4f,0,0),270);yield return Steps(45,Vector2.zero,true);yield return Steps(1,Vector2.zero);yield return Steps(30,Vector2.zero);
 Check(player.WallBounces>0&&player.Velocity.x>1,"Imported backrooms wall reflects the player inside the actual level");
 Destroy(ceiling);yield return null;var enemy=level.enemies[0];Vector3 oldHome=enemy.home;enemy.gameObject.SetActive(true);enemy.enabled=false;enemy.home=center+Vector3.forward*2;enemy.ResetToHome();
 player.Place(enemy.home+Vector3.up*2.3f,0);player.inputEnabled=false;player.Stomp();int before=player.Stomps;yield return Steps(60,Vector2.zero);
 Check(player.Stomps>before&&enemy.IsStunned,"Landing on a pursuer rebounds the player and temporarily stuns it");enemy.home=oldHome;enemy.enabled=true;enemy.ResetToHome();enemy.gameObject.SetActive(false);
 var seams=level.transform.Find("Closed wall junctions");Check(seams!=null&&seams.GetComponentsInChildren<BoxCollider>().Length>100,"Opaque corner seals cover the modular wall junctions");
 var temporary=new List<MeshCollider>();foreach(var mesh in seams.GetComponentsInChildren<MeshFilter>().Where(f=>f.GetComponent<Renderer>().enabled)){var col=mesh.gameObject.AddComponent<MeshCollider>();col.sharedMesh=mesh.sharedMesh;mesh.gameObject.layer=29;temporary.Add(col);}Physics.SyncTransforms();
 int rays=0,holes=0,collisionHoles=0;foreach(var post in seams.GetComponentsInChildren<BoxCollider>())foreach(float y in new[]{.1f,1.5f,2.95f})foreach(var direction in new[]{new Vector3(1,0,1),new Vector3(-1,0,1),new Vector3(1,0,-1),new Vector3(-1,0,-1)}){
 Vector3 center=post.transform.TransformPoint(post.center);Vector3 target=new Vector3(center.x,y,center.z);Vector3 origin=target+direction.normalized;rays++;if(!Physics.Raycast(origin,-direction.normalized,1.5f,1<<29,QueryTriggerInteraction.Ignore))holes++;if(!Physics.Raycast(origin,-direction.normalized,1.5f,1<<27,QueryTriggerInteraction.Ignore))collisionHoles++;
 }
 Check(holes==0,"Rendered corner geometry seals all "+rays+" diagonal views at floor, eye and ceiling height");foreach(var col in temporary){col.gameObject.layer=27;Destroy(col);}yield return null;
 Check(collisionHoles==0,"Continuous collision seals all "+rays+" diagonal corner approaches; gaps="+collisionHoles);
 var nodes=new HashSet<int>(level.walkCells);int blocked=0;foreach(int id in level.walkCells)foreach(int next in new[]{id+1,id+level.width})if(nodes.Contains(next)&&Mathf.Abs(next%level.width-id%level.width)<=1){var p=level.Node(id);var delta=level.Node(next)-p;foreach(var hit in Physics.SphereCastAll(p+Vector3.up*.85f,.28f,delta.normalized,delta.magnitude,1<<27,QueryTriggerInteraction.Ignore))if(hit.collider.GetComponentInParent<TPBackroomsEnemy>()==null){blocked++;break;}}
 Check(blocked==0,"Corner seals preserve all walkable maze connections");
 player.Place(level.Cell(9,2)+Vector3.up*.03f,45);player.inputEnabled=false;player.Face(level.Cell(10,3)+new Vector3(-1.5f,1.5f,-1.5f));yield return null;yield return null;ScreenCapture.CaptureScreenshot(folder+"/closed-corner.png");yield return null;
 var doc=level.documents[0].GetComponent<TPInteractable>();player.Place(level.Cell(10,2)+Vector3.up*.03f,0);player.inputEnabled=false;player.Face(doc.transform.position);yield return null;Check(story.FindInteraction()==doc,"Generous document targeting still works after bouncing and sealing walls");story.InteractFocused();yield return null;Check(level.Collected==1,"Document collection still advances after using bounce");
 Check(errors==0,"No runtime errors in charge, jump, rebound, ceiling, stomp or wall-seam checks");done=true;File.AppendAllText(folder+"/result.txt","RESULT: "+(failures==0?"PASS":"FAIL "+failures)+"\n");Destroy(arena.gameObject);yield return new WaitForSeconds(.2f);UnityEditor.EditorApplication.isPlaying=false;
 }
 void Update(){if(!done&&Time.realtimeSinceStartup-began>110){File.AppendAllText(folder+"/result.txt","TIMEOUT\n");UnityEditor.EditorApplication.isPlaying=false;}}
 }
}
#endif
