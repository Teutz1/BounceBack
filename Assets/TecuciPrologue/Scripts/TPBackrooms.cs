using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace TecuciPrologue {
 public sealed class TPBackrooms:MonoBehaviour {
 public TPStory story;
 public Vector3 origin=new Vector3(600,0,0);public int width=21;public float cellSize=3;
 public int[] walkCells;public Transform arrival,endingSpawn;public Transform[] refuges;
 public TPBackroomsDocument[] documents;public TPBackroomsEnemy[] enemies;public TPUseTarget[] useTargets;
 public TPInteractable exit;public Light[] ceilingLights;
 public bool Active{get;private set;}public int Collected{get;private set;}public int Attempts{get;private set;}
 public float Elapsed{get;private set;}public float GraceUntil{get;private set;}
 public bool Running{get{return Active&&story.Stage==TPStage.Backrooms&&!story.Busy&&!story.Paused&&!story.ui.ReadingNotice;}}
 public bool PlayerSafe{get{return IsSafe(story.player.transform.position);}}
 public float PlayerSpeed{get;private set;}
 HashSet<int> walkable;Vector3 previousPlayer;AudioSource pulse;float pulseGain;float[] lightRest;
 readonly Dictionary<long,bool> enemyEdges=new Dictionary<long,bool>();
 readonly RaycastHit[] navigationHits=new RaycastHit[32];
 public string LocationName{get{
 Vector3 p=(story.player.transform.position-origin)/cellSize;int col=Mathf.Clamp((int)p.x/7,0,2),row=Mathf.Clamp((int)p.z/7,0,2);
 string[] names={"RECEPȚIE · NIVEL 0","COPII & ORIGINALUL COPIEI","CANTINA FĂRĂ PROGRAM","DOVEZI DE EXISTENȚĂ","ARHIVA CENTRALĂ","VERIFICĂRI SUPLIMENTARE","DOSARE UITATE","AVIZE & ALTE AVIZE","LIFTUL DE SERVICIU"};return names[row*3+col];}}
 void Awake(){walkable=new HashSet<int>(walkCells??new int[0]);}
 void Start(){
 pulse=gameObject.AddComponent<AudioSource>();pulse.playOnAwake=false;pulse.loop=true;pulse.clip=Resources.Load<AudioClip>("BounceRooms/Audio/Heartbeat");pulse.volume=0;
 lightRest=ceilingLights.Select(l=>l!=null?l.intensity:0).ToArray();
 }
 public Vector3 Cell(int x,int z){return origin+new Vector3(x*cellSize,0,z*cellSize);}
 public Vector3 Node(int id){return Cell(id%width,id/width);}
 public bool IsSafe(Vector3 position){foreach(var r in refuges){Vector3 gap=position-r.position;if(Mathf.Abs(gap.y)>2)continue;gap.y=0;if(gap.sqrMagnitude<2.3f*2.3f)return true;}return false;}
 public void Prepare(bool fresh){
 enemyEdges.Clear();Physics.SyncTransforms();
 Active=false;if(fresh){Collected=0;Attempts=0;Elapsed=0;foreach(var document in documents){document.Collected=false;document.gameObject.SetActive(true);}}
 ResetEnemies();GraceUntil=Time.time+12;previousPlayer=arrival.position;story.ui.ending.SetActive(false);story.ui.BackroomsStatus(false,0,documents.Length,"",false);UpdateObjective();
 }
 public void Activate(){Active=true;GraceUntil=Time.time+10;previousPlayer=story.player.transform.position;UpdateObjective();}
 public void ResetEnemies(){foreach(var enemy in enemies)if(enemy!=null)enemy.ResetToHome();}
 public void GrantGrace(){GraceUntil=Time.time+8;previousPlayer=story.player.transform.position;}
 public void UpdateObjective(){story.ui.objective.text=Collected<documents.Length?"Acte: "+Collected+"/"+documents.Length:"5/5 · Mergi la lift.";}
 public void Collect(TPBackroomsDocument document){
 if(!Running||document.Collected)return;document.Collected=true;Collected++;document.gameObject.SetActive(false);story.Sound("Stamp",.5f,1.05f);UpdateObjective();
 story.Say(document.title,2);
 foreach(var enemy in enemies)if(enemy.Eligible&&Vector3.Distance(enemy.transform.position,document.transform.position)<18)enemy.Hear(document.transform.position);
 if(Collected==documents.Length)story.Say("Dosar complet.",2);
 }
 public void UseExit(){if(!Running)return;if(Collected<documents.Length){story.Say("Mai ai nevoie de "+(documents.Length-Collected)+" acte.",2);return;}story.FinishBackrooms();}
 public void Noise(Vector3 position,float radius){if(!Running)return;foreach(var enemy in enemies)if(enemy!=null&&enemy.isActiveAndEnabled&&enemy.Eligible&&Vector3.Distance(enemy.transform.position,position)<radius)enemy.Hear(position);}
 public void Catch(TPBackroomsEnemy enemy){if(!Running||Time.time<GraceUntil||PlayerSafe)return;Attempts++;story.CaughtInBackrooms(enemy);}
 public void Stop(){Active=false;foreach(var enemy in enemies)enemy.SetAudio(false);pulseGain=0;if(pulse!=null){pulse.Stop();pulse.volume=0;}story.ui.BackroomsStatus(false,Collected,documents.Length,"",false);}
 void Update(){
 if(Running){Elapsed+=Time.deltaTime;Vector3 step=story.player.transform.position-previousPlayer;step.y=0;PlayerSpeed=step.magnitude/Mathf.Max(.001f,Time.deltaTime);}else PlayerSpeed=0;
 previousPlayer=story.player.transform.position;
 TPBackroomsEnemy loudest=null;float closest=float.MaxValue;
 foreach(var enemy in enemies){if(enemy!=null&&enemy.isActiveAndEnabled&&enemy.Chasing&&Running){float distance=Vector3.Distance(enemy.transform.position,story.player.transform.position);if(distance<closest){closest=distance;loudest=enemy;}}}
 foreach(var enemy in enemies)if(enemy!=null)enemy.SetAudio(enemy==loudest);
 float danger=Running&&loudest!=null?Mathf.Clamp01(1-closest/22):0;pulseGain=Mathf.MoveTowards(pulseGain,danger*.2f,Time.unscaledDeltaTime*.3f);
 if(pulse!=null){pulse.volume=pulseGain;if(pulseGain>.005f&&!pulse.isPlaying)pulse.Play();if(pulseGain<=.001f&&pulse.isPlaying)pulse.Stop();}
 if(Active&&story.Stage==TPStage.Backrooms){
 string hint=PlayerSafe?"LUMINĂ VERDE · AICI NU INTRĂ":loudest!=null?"TE-AU VĂZUT · FUGI CU SHIFT":"ASCULTĂ. COLȚURILE ASCUND MAI MULT DECÂT ACTE.";
 story.ui.BackroomsStatus(!story.Paused&&!story.ui.ReadingNotice,Collected,documents.Length,hint,loudest!=null);
 for(int i=0;i<ceilingLights.Length;i++)if(ceilingLights[i]!=null)ceilingLights[i].intensity=lightRest[i]*(1+Mathf.Sin(Time.time*2.1f+i*3.2f)*.025f-(danger>.1f&&i%4==0?Mathf.Max(0,Mathf.Sin(Time.time*1.7f+i))*.19f:0));
 }
 }
 int Nearest(Vector3 point,bool enemy){int best=-1;float distance=float.MaxValue;foreach(int id in walkable){Vector3 p=Node(id);if(enemy&&IsSafe(p))continue;float d=(p-point).sqrMagnitude;if(d<distance){distance=d;best=id;}}return best;}
 public bool EnemySegmentClear(Vector3 from,Vector3 to){
 from.y=to.y=origin.y;Vector3 delta=to-from;float distance=delta.magnitude;if(distance<.01f)return true;
 foreach(var refuge in refuges){Vector3 center=refuge.position;center.y=from.y;float along=Mathf.Clamp(Vector3.Dot(center-from,delta)/delta.sqrMagnitude,0,1);if((center-(from+delta*along)).sqrMagnitude<2.6f*2.6f)return false;}
 int count=Physics.CapsuleCastNonAlloc(from+Vector3.up*.36f,from+Vector3.up*1.43f,.32f,delta/distance,navigationHits,distance,1<<27,QueryTriggerInteraction.Ignore);
 if(count==navigationHits.Length)return false;
 for(int i=0;i<count;i++)if(navigationHits[i].collider.GetComponentInParent<TPBackroomsEnemy>()==null)return false;
 return true;
 }
 bool EnemyEdge(int from,int to){long key=((long)Mathf.Min(from,to)<<32)|(uint)Mathf.Max(from,to);if(!enemyEdges.TryGetValue(key,out bool clear)){clear=EnemySegmentClear(Node(from),Node(to));enemyEdges[key]=clear;}return clear;}
 public List<Vector3> FindPath(Vector3 from,Vector3 to,bool enemy=false){
 int start=Nearest(from,enemy),end=Nearest(to,enemy);var output=new List<Vector3>();if(start<0||end<0)return output;
 var queue=new Queue<int>();var came=new Dictionary<int,int>();queue.Enqueue(start);came[start]=-1;
 while(queue.Count>0){int current=queue.Dequeue();if(current==end)break;int x=current%width,z=current/width;
 foreach(int next in new[]{x>0?current-1:-1,x<width-1?current+1:-1,z>0?current-width:-1,z<width-1?current+width:-1}){
 if(next<0||!walkable.Contains(next)||came.ContainsKey(next)||(enemy&&(IsSafe(Node(next))||!EnemyEdge(current,next))))continue;came[next]=current;queue.Enqueue(next);
 }}
 if(!came.ContainsKey(end))return output;for(int at=end;at>=0;at=came[at])output.Add(Node(at));output.Reverse();return output;
 }
 }
}
