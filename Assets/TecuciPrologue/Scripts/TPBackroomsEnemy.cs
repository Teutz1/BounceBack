using System.Collections.Generic;
using UnityEngine;
namespace TecuciPrologue {
 [RequireComponent(typeof(CharacterController))]
 public sealed class TPBackroomsEnemy:MonoBehaviour {
 public TPBackrooms level;public string displayName;public Vector3 home;public Vector3[] patrol;
 public int unlockDocuments;public AudioSource song;
 public bool Chasing{get;private set;}public bool LevelRunning{get{return level!=null&&level.Running;}}
 public bool IsStunned{get{return Time.time<stunnedUntil;}}
 public CharacterController Body{get;private set;}
 public bool Eligible{get{return level.Elapsed>3;}}
 public Vector3 NavigationGoal{get;private set;}
 public int PatrolTrips{get;private set;}public int Recoveries{get;private set;}
 public float Travelled{get;private set;}
 List<Vector3> route=new List<Vector3>();readonly Queue<Vector3> recent=new Queue<Vector3>();
 int waypoint;float stunnedUntil,nextPath,alertUntil,vertical,gain,progressAt,progressDistance,nextDiversion;
 Vector3 lastKnown,progressPosition;System.Random random;
 static readonly List<TPBackroomsEnemy> all=new List<TPBackroomsEnemy>();
 readonly RaycastHit[] sightHits=new RaycastHit[24];
 void Awake(){Body=GetComponent<CharacterController>();Body.height=1.76f;Body.center=Vector3.up*.88f;Body.radius=.29f;Body.skinWidth=.025f;Body.stepOffset=.2f;Body.minMoveDistance=0;random=new System.Random(StableSeed(displayName+name));}
 static int StableSeed(string text){unchecked{int hash=17;foreach(char c in text)hash=hash*31+c;return hash&int.MaxValue;}}
 void OnEnable(){if(!all.Contains(this))all.Add(this);}
 void OnDisable(){all.Remove(this);if(song!=null)song.Stop();}
 void Start(){IgnoreOtherBodies();}
 void IgnoreOtherBodies(){foreach(var other in all)if(other!=null&&other!=this&&other.Body!=null)Physics.IgnoreCollision(Body,other.Body,true);}
 public void Stun(float seconds){stunnedUntil=Time.time+seconds;Chasing=false;alertUntil=0;route.Clear();ResetProgress();}
 public void Hear(Vector3 position,float seconds=10){if(!Eligible||!LevelRunning||IsStunned)return;lastKnown=position;alertUntil=Time.time+seconds;}
 void ResetProgress(){progressAt=Time.time;progressPosition=transform.position;progressDistance=0;}
 public void ResetToHome(){
 if(Body==null)Body=GetComponent<CharacterController>();Body.enabled=false;transform.position=home;Body.enabled=true;IgnoreOtherBodies();
 vertical=-2;Chasing=false;alertUntil=0;stunnedUntil=0;nextPath=0;nextDiversion=0;route.Clear();recent.Clear();PatrolTrips=0;Recoveries=0;Travelled=0;NavigationGoal=home;ResetProgress();
 if(song!=null){song.Stop();song.volume=0;}gain=0;
 }
 public void SetAudio(bool audible){if(song==null)return;if(!gameObject.activeInHierarchy){gain=0;return;}gain=Mathf.MoveTowards(gain,audible?.7f:0,Time.unscaledDeltaTime*1.4f);song.volume=gain;if(audible&&!song.isPlaying)song.Play();if(!audible&&gain<=.001f&&song.isPlaying)song.Stop();}
 bool SeePlayer(float distance){
 if(distance>25)return false;Vector3 eye=transform.position+Vector3.up*1.45f,target=level.story.player.view.transform.position;Vector3 delta=target-eye;
 int count=Physics.RaycastNonAlloc(eye,delta.normalized,sightHits,delta.magnitude,~0,QueryTriggerInteraction.Ignore);if(count==sightHits.Length)return false;float closest=float.MaxValue;Collider blocker=null;
 for(int i=0;i<count;i++){var hit=sightHits[i];if(hit.collider.GetComponentInParent<TPBackroomsEnemy>()!=null)continue;if(hit.distance<closest){closest=hit.distance;blocker=hit.collider;}}
 return blocker==null||blocker.transform.IsChildOf(level.story.player.transform);
 }
 static float FlatDistance(Vector3 a,Vector3 b){a.y=b.y=0;return Vector3.Distance(a,b);}
 void SetRoute(List<Vector3> path){
 route=path;waypoint=0;if(route.Count==0)return;NavigationGoal=route[route.Count-1];
 // Skip only nodes we can actually reach. Never rewind the route on a timer.
 while(waypoint<route.Count-1&&level.EnemySegmentClear(transform.position,route[waypoint+1]))waypoint++;
 ResetProgress();
 }
 bool PatrolRoute(){
 var choices=new List<KeyValuePair<float,Vector3>>();
 foreach(int id in level.walkCells){Vector3 p=level.Node(id);float distance=FlatDistance(p,transform.position);if(distance<6||level.IsSafe(p))continue;
 float score=(float)random.NextDouble()*12+Mathf.Min(distance,24)*.3f;
 foreach(var visited in recent)if(FlatDistance(visited,p)<9)score-=16;
 foreach(var other in all)if(other!=this&&other!=null&&other.level==level){float gap=FlatDistance(other.NavigationGoal,p);if(gap<9)score-=(9-gap)*2;}
 choices.Add(new KeyValuePair<float,Vector3>(score,p));
 }
 choices.Sort((a,b)=>b.Key.CompareTo(a.Key));
 foreach(var candidate in choices){var path=level.FindPath(transform.position,candidate.Value,true);if(path.Count<2||FlatDistance(path[path.Count-1],candidate.Value)>.2f)continue;
 SetRoute(path);PatrolTrips++;recent.Enqueue(candidate.Value);if(recent.Count>5)recent.Dequeue();return true;}
 route.Clear();return false;
 }
 bool HasNeighbourAhead(Vector3 heading){foreach(var other in all){if(other==null||other==this||other.level!=level||!other.LevelRunning)continue;Vector3 gap=other.transform.position-transform.position;gap.y=0;float distance=gap.magnitude;if(distance>.6f&&distance<2.5f&&Vector3.Dot(gap.normalized,heading)>.86f&&Vector3.Dot(other.transform.forward,heading)>.6f)return true;}return false;}
 void Update(){
 if(!LevelRunning||IsStunned){Chasing=false;ResetProgress();return;}
 Vector3 player=level.story.player.transform.position;float distance=Vector3.Distance(player,transform.position);
 bool protectedPlayer=level.PlayerSafe||Time.time<level.GraceUntil;
 if(Eligible&&!protectedPlayer&&(SeePlayer(distance)||distance<3.2f||(distance<(level.PlayerSpeed>4?22:14)&&level.PlayerSpeed>.6f)))Hear(player);
 bool wasChasing=Chasing;Chasing=Eligible&&!protectedPlayer&&Time.time<alertUntil;if(protectedPlayer)alertUntil=0;
 if(wasChasing!=Chasing)route.Clear();
 if(Chasing&&(route.Count==0||(Time.time>=nextPath&&FlatDistance(lastKnown,NavigationGoal)>.65f))){SetRoute(level.FindPath(transform.position,lastKnown,true));nextPath=Time.time+.3f;if(route.Count==0){Chasing=false;alertUntil=0;}}
 if(route.Count==0){if(!PatrolRoute()){nextPath=Time.time+.3f;return;}}
 while(waypoint<route.Count&&FlatDistance(transform.position,route[waypoint])<.18f)waypoint++;
 if(waypoint>=route.Count){
 if(Chasing){alertUntil=0;Chasing=false;}route.Clear();if(!PatrolRoute())return;
 }
 // Skip a corner only when the whole character capsule fits along that segment.
 while(waypoint<route.Count-1&&level.EnemySegmentClear(transform.position,route[waypoint+1]))waypoint++;
 Vector3 delta=route[waypoint]-transform.position;delta.y=0;float speed=Chasing?3.9f+level.Collected*.06f:1.6f;
 Vector3 direction=delta.normalized;
 if(!Chasing&&Time.time>nextDiversion&&HasNeighbourAhead(direction)){nextDiversion=Time.time+4;if(!PatrolRoute())return;delta=route[waypoint]-transform.position;delta.y=0;direction=delta.normalized;}
 Vector3 separation=Vector3.zero;
 foreach(var other in all){if(other==this||other==null||other.level!=level)continue;Vector3 away=transform.position-other.transform.position;away.y=0;float d=away.magnitude;if(d>.01f&&d<.9f)separation+=away/d*(.9f-d);}
 // Lateral avoidance cannot cancel forward travel or push a patrol through walls.
 Vector3 lateral=Vector3.ProjectOnPlane(separation,direction);Vector3 steered=(direction+Vector3.ClampMagnitude(lateral,.45f)).normalized;
 if(!level.EnemySegmentClear(transform.position,transform.position+steered*.55f))steered=direction;
 float dt=Mathf.Min(Time.deltaTime,.05f);Vector3 step=steered*Mathf.Min(speed*dt,delta.magnitude);
 if(step.sqrMagnitude>.00001f)transform.rotation=Quaternion.Slerp(transform.rotation,Quaternion.LookRotation(step),dt*9);
 if(Body.isGrounded&&vertical<0)vertical=-2;vertical=Mathf.Max(-12,vertical-18*dt);Vector3 before=transform.position;Body.Move(step+Vector3.up*vertical*dt);
 float travelled=FlatDistance(before,transform.position);Travelled+=travelled;progressDistance+=travelled;
 if(Time.time-progressAt>1.5f){
 if(progressDistance<.3f||FlatDistance(progressPosition,transform.position)<.2f){Recoveries++;route.Clear();if(Chasing){SetRoute(level.FindPath(transform.position,lastKnown,true));nextPath=Time.time+.3f;}else PatrolRoute();}
 ResetProgress();
 }
 if(Eligible&&!protectedPlayer&&Vector3.Distance(player,transform.position)<.83f)level.Catch(this);
 }
 }
}
