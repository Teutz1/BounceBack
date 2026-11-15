using System.Collections.Generic;
using UnityEngine;
namespace TecuciPrologue {
 [RequireComponent(typeof(CharacterController))]
 public sealed class TPPedestrian:MonoBehaviour {
 public TPStory story;public Vector3 a,b;public float speed=1.2f,personalSpace=.82f;
 static readonly List<TPPedestrian> crowd=new List<TPPedestrian>();
 CharacterController body;Animator animator;Vector3 previous,start,finish,forward,right;
 float vertical,phase,cruise,straight,radius=.46f,lateral;bool configured;int serial;
 public CharacterController Body{get{return body;}}
 public Vector3 Goal{get;private set;}
 public float Phase{get{return phase;}}
 public float LoopLength{get{return 2*straight+2*Mathf.PI*radius;}}
 public Vector3 Direction{get;private set;}
 void Awake(){
 body=GetComponent<CharacterController>();var children=new List<Transform>();foreach(Transform child in transform)children.Add(child);
 body.enabled=false;foreach(var child in children)child.SetParent(transform.parent,true);transform.localScale=Vector3.one;foreach(var child in children)child.SetParent(transform,true);
 Vector3 scale=transform.lossyScale;body.height=1.72f/Mathf.Max(.001f,Mathf.Abs(scale.y));body.center=Vector3.up*(.86f/Mathf.Max(.001f,Mathf.Abs(scale.y)));body.radius=.27f/Mathf.Max(.001f,Mathf.Max(Mathf.Abs(scale.x),Mathf.Abs(scale.z)));
 body.skinWidth=.025f;body.stepOffset=.2f;body.minMoveDistance=0;body.slopeLimit=48;body.enabled=true;
 }
 void OnEnable(){serial=crowd.Count;foreach(var other in crowd)if(other!=null && other.body!=null && body!=null)Physics.IgnoreCollision(body,other.body,true);crowd.Add(this);}
 void OnDisable(){crowd.Remove(this);}
 void Start(){animator=GetComponentInChildren<Animator>();if(animator!=null && animator.enabled){animator.applyRootMotion=false;int walk=Animator.StringToHash("Base Layer.walk");if(animator.HasState(0,walk))animator.Play(walk,0,(serial*.173f)%1);}
 previous=transform.position;
 if(!configured)Configure(a,b,.46f,0,speed,false);
 }
 public void Configure(Vector3 low,Vector3 high,float turnRadius,float distance,float commonSpeed,bool place=true){
 start=low;finish=high;forward=(finish-start).normalized;right=Vector3.Cross(Vector3.up,forward);radius=turnRadius;straight=Mathf.Max(1,Vector3.Distance(start,finish)-2*radius);cruise=commonSpeed;phase=Mathf.Repeat(distance,LoopLength);configured=true;
 if(place){body.enabled=false;transform.position=Point(phase);transform.rotation=Quaternion.LookRotation((Point(phase+.15f)-Point(phase)).normalized);body.enabled=true;vertical=-2;}
 previous=transform.position;
 }
 public Vector3 Point(float distance){
 float s=Mathf.Repeat(distance,LoopLength);Vector3 leftCenter=start+forward*radius,rightCenter=finish-forward*radius;
 if(s<straight)return leftCenter+right*radius+forward*s;
 s-=straight;if(s<Mathf.PI*radius){float angle=s/radius;return rightCenter+right*(radius*Mathf.Cos(angle))+forward*(radius*Mathf.Sin(angle));}
 s-=Mathf.PI*radius;if(s<straight)return rightCenter-right*radius-forward*s;
 s-=straight;float theta=s/radius;return leftCenter-right*(radius*Mathf.Cos(theta))-forward*(radius*Mathf.Sin(theta));
 }
 bool Running{get{return story!=null && story.Started && !story.Paused;}}
 void Update(){
 if(!Running||!configured){if(animator!=null && animator.enabled)animator.speed=0;return;}
 float dt=Mathf.Min(Time.deltaTime,.05f);phase=Mathf.Repeat(phase+cruise*dt,LoopLength);
 Vector3 tangent=Point(phase+.25f)-Point(phase);tangent.y=0;tangent.Normalize();Direction=tangent;
 Vector3 side=Vector3.Cross(Vector3.up,tangent);float sidestep=0;
 if(story.player!=null){Vector3 gap=story.player.transform.position-transform.position;float height=Mathf.Abs(gap.y);gap.y=0;
 if(height<2 && gap.magnitude<1.8f && Vector3.Dot(gap,tangent)>-.4f){float sideOfPlayer=Vector3.Dot(gap,side);
 if(Mathf.Abs(sideOfPlayer)<.65f){Vector3 center=start+forward*Mathf.Clamp(Vector3.Dot(transform.position-start,forward),0,Vector3.Distance(start,finish));float inward=Vector3.Dot(center-transform.position,side)>=0?1:-1;
 sidestep=inward*1.02f*(1-Mathf.Clamp01((gap.magnitude-.65f)/1.15f));}}}
 lateral=Mathf.MoveTowards(lateral,sidestep,dt*.8f);Goal=Point(phase+.55f)+side*lateral;
 Vector3 delta=Goal-transform.position;delta.y=0;Vector3 heading=Vector3.ClampMagnitude(delta*2.1f,cruise*1.18f);
 // Avoid overlap laterally, without pushing the next walker forward into a queue.
 foreach(var other in crowd){if(other==null||other==this)continue;Vector3 gap=transform.position-other.transform.position;if(Mathf.Abs(gap.y)>1)continue;gap.y=0;float d=gap.magnitude;
 if(d>.001f && d<personalSpace){Vector3 lateralGap=Vector3.Project(gap,side);if(lateralGap.sqrMagnitude>.001f)heading+=lateralGap.normalized*(personalSpace-d)*2;}}
 if(Physics.SphereCast(transform.position+Vector3.up*.65f,.23f,heading.normalized,out var hit,.55f,~0,QueryTriggerInteraction.Ignore) && hit.collider!=body && hit.collider.GetComponentInParent<TPPedestrian>()==null && hit.normal.y<.55f){
 var slide=Vector3.ProjectOnPlane(heading,hit.normal);slide.y=0;heading=slide+side*lateral;
 }
 heading=Vector3.ClampMagnitude(heading,cruise*1.18f);
 if(heading.sqrMagnitude>.01f)transform.rotation=Quaternion.Slerp(transform.rotation,Quaternion.LookRotation(heading),dt*8);
 if(body.isGrounded && vertical<0)vertical=-2;vertical=Mathf.Max(-12,vertical-18*dt);
 body.Move((heading+Vector3.up*vertical)*dt);
 Vector3 actual=transform.position-previous;actual.y=0;if(animator!=null && animator.enabled)animator.speed=Mathf.Clamp(actual.magnitude/Mathf.Max(.001f,Time.deltaTime*cruise),0,1.3f);previous=transform.position;
 }
 }
}
