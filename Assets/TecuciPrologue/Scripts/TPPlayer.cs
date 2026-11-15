using UnityEngine;
using BounceRooms;
namespace TecuciPrologue {
 [RequireComponent(typeof(CharacterController))]
 public sealed class TPPlayer:MonoBehaviour {
 public Camera view;public TPStory story;public bool inputEnabled;public float sensitivity=1;
 public TPFootsteps footsteps;
 public float CameraLean{get;private set;}
 float turnRate;
 public CharacterController Body{get;private set;}
 public Vector3 Velocity{get;private set;}
 public float Charge{get;private set;}
 public bool Bouncing{get;private set;}
 public int WallBounces{get;private set;}public int GroundBounces{get;private set;}public int Stomps{get;private set;}
 float pitch,bob,motorTime,lastGrounded=-100,launchAt,stompLock,bufferUntil=-100,queuedPower,launchPower;
 float impactDip,cameraHeight=1.62f,baseFov=72,lastWallAt=-100,bobWeight;bool wasHeld;
 Vector3 contactNormal,lastWallNormal;int contactCount;
 const float RiseGravity=20,FallGravity=27;
 readonly RaycastHit[] headHits=new RaycastHit[24];
 void Awake(){Body=GetComponent<CharacterController>();Body.height=1.76f;Body.center=Vector3.up*.88f;Body.radius=.27f;Body.stepOffset=.22f;Body.slopeLimit=48;Body.skinWidth=.025f;Body.minMoveDistance=0;if(view!=null)baseFov=view.fieldOfView;if(footsteps==null)footsteps=GetComponent<TPFootsteps>();}
 void Update(){
 if(story==null)return;
 if(!inputEnabled||story.Paused){
 if(story.Paused||story.ui.ReadingNotice){Charge=0;bufferUntil=-100;wasHeld=BRInput.Key(KeyCode.Space);}
 if(story.Busy)ClearMotion();story.ui.BounceStatus(false,0,false,0);return;
 }
 TickLook(BRInput.Look()*sensitivity,Mathf.Min(Time.deltaTime,.05f));
 TickMovement(BRInput.Move(),BRInput.Key(KeyCode.Space),BRInput.Key(KeyCode.LeftShift),Mathf.Min(Time.deltaTime,.05f));
 story.ui.BounceStatus(true,Charge,Bouncing,new Vector2(Velocity.x,Velocity.z).magnitude);
 if(transform.position.y<-6)story.ReturnToBed();
 }
 public void TickLook(Vector2 look,float dt){if(story==null||story.Busy||story.Paused||dt<=0)return;transform.Rotate(0,look.x,0);pitch=Mathf.Clamp(pitch-look.y,-78,78);turnRate=Mathf.Lerp(turnRate,Mathf.Clamp(look.x/dt,-450,450),1-Mathf.Exp(-dt*12));view.transform.localRotation=Quaternion.Euler(pitch,0,CameraLean);}
 float FitJump(float requested){
 // Keep the arc below low ceilings instead of slamming the camera into them.
 Vector3 top=transform.position+Vector3.up*(Body.height-Body.radius);float clearance=4;
 int count=Physics.SphereCastNonAlloc(top,Body.radius-.025f,Vector3.up,headHits,4,~0,QueryTriggerInteraction.Ignore);
 for(int i=0;i<count;i++){var c=headHits[i].collider;if(headHits[i].normal.y>-.45f||c.transform.IsChildOf(transform)||c.GetComponentInParent<TPBackroomsEnemy>()!=null)continue;clearance=Mathf.Min(clearance,headHits[i].distance);}
 return Mathf.Min(requested,Mathf.Sqrt(2*RiseGravity*Mathf.Max(.08f,clearance-.14f)));
 }
 void Launch(Vector3 direction,float power){
 Vector3 flat=new Vector3(Velocity.x,0,Velocity.z);float push=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.12f,1,power));
 if(push>.001f){Vector3 aim=direction.sqrMagnitude>.01f?direction.normalized:transform.forward;flat=aim*Mathf.Lerp(Mathf.Max(3.3f,flat.magnitude),11.4f,push);}
 else if(direction.sqrMagnitude>.01f)flat=direction.normalized*Mathf.Max(3.3f,flat.magnitude);
 Velocity=flat+Vector3.up*FitJump(Mathf.Lerp(5.8f,9.2f,power));Bouncing=true;launchPower=power;GroundBounces=0;WallBounces=0;launchAt=motorTime;lastGrounded=-100;bufferUntil=-100;Charge=0;impactDip=.025f;Cue("Launch",.4f,30);
 }
 // Input buffering, coyote time and substeps use the same clock in WebGL and replays.
 public void TickMovement(Vector2 axes,bool spaceHeld,bool brakeOrSprint,float dt){
 if(story==null||story.Paused||story.Busy||dt<=0)return;dt=Mathf.Min(dt,.05f);
 Vector3 feetBefore=transform.position;
 axes=Vector2.ClampMagnitude(axes,1);Vector3 direction=transform.right*axes.x+transform.forward*axes.y;
 if(spaceHeld&&!wasHeld)Charge=0;
 if(spaceHeld)Charge=Mathf.Min(1,Charge+dt/.55f);
 if(wasHeld&&!spaceHeld&&Charge>.005f){queuedPower=Charge;bufferUntil=motorTime+.18f;Charge=0;}
 wasHeld=spaceHeld;
 int steps=Mathf.Max(1,Mathf.CeilToInt(dt/.01f));float stepTime=dt/steps;
 for(int i=0;i<steps;i++){
 motorTime+=stepTime;bool grounded=Body.isGrounded;
 if(grounded&&Velocity.y<=0)lastGrounded=motorTime;
 bool launched=false;
 if(bufferUntil>=motorTime&&motorTime-lastGrounded<.13f){Launch(direction,queuedPower);launched=true;}
 Vector3 v=Velocity;
 if(!launched&&grounded&&v.y<0){
 if(Bouncing&&GroundBounces<1&&!spaceHeld&&!brakeOrSprint&&motorTime-launchAt>.16f){v.y=FitJump(Mathf.Lerp(3.7f,4.8f,launchPower));v.x*=.9f;v.z*=.9f;GroundBounces++;lastGrounded=-100;impactDip=.045f;Cue("Boing",.32f,22);}
 else {v.y=-2;Bouncing=false;}
 }
 Vector3 flat=new Vector3(v.x,0,v.z);
 if(brakeOrSprint&&(Bouncing||!grounded)){Bouncing=false;flat=Vector3.MoveTowards(flat,direction*(grounded?5.1f:3.3f),stepTime*60);}
 else if(grounded&&!Bouncing){float speed=brakeOrSprint?5.1f:3.3f;if(spaceHeld)speed*=.7f;flat=Vector3.MoveTowards(flat,direction*speed,stepTime*(direction.sqrMagnitude>.01f?34:40));}
 else if(!grounded){
 Vector3 wish=direction;if(motorTime-lastWallAt<.19f&&Vector3.Dot(wish,lastWallNormal)<0)wish=Vector3.ProjectOnPlane(wish,lastWallNormal);
 if(wish.sqrMagnitude>.01f){float speed=Mathf.Clamp(flat.magnitude,3.3f,11.8f);flat=Vector3.RotateTowards(flat.sqrMagnitude>.001f?flat:wish*.1f,wish.normalized*speed,stepTime*2.65f,stepTime*8);}
 else flat=Vector3.MoveTowards(flat,Vector3.zero,stepTime*.28f);
 }
 flat=Vector3.ClampMagnitude(flat,12.2f);v.x=flat.x;v.z=flat.z;v.y-= (v.y>0?RiseGravity:FallGravity)*stepTime;Velocity=v;
 contactNormal=Vector3.zero;contactCount=0;CollisionFlags flags=Body.Move(v*stepTime);
 if((flags&CollisionFlags.Above)!=0){var revised=Velocity;revised.y=Mathf.Min(revised.y,-.5f);Velocity=revised;}
 if(contactCount>0&&Bouncing){
 Vector3 normal=contactNormal.normalized;Vector3 incoming=new Vector3(Velocity.x,0,Velocity.z);float into=Vector3.Dot(incoming,normal);
 if(into<-.35f){Vector3 reflected=Vector3.Reflect(incoming,normal)*.94f;float outward=Vector3.Dot(reflected,normal);if(outward<1.5f)reflected+=normal*(1.5f-outward);Velocity=new Vector3(reflected.x,Velocity.y,reflected.z);
 if(motorTime-lastWallAt>.08f||Vector3.Dot(normal,lastWallNormal)<.5f){WallBounces++;Cue("Boing",.36f,32);}lastWallAt=motorTime;lastWallNormal=normal;impactDip=Mathf.Max(impactDip,.025f);}
 }
 }
 Vector3 footTravel=transform.position-feetBefore;footTravel.y=0;float actualSpeed=footTravel.magnitude/dt;
 bool walking=Body.isGrounded&&actualSpeed>.35f&&!Bouncing;
 if(walking)bob+=dt*(brakeOrSprint?11:8);
 if(footsteps!=null)footsteps.Tick(walking,brakeOrSprint,actualSpeed,dt);
 bobWeight=Mathf.MoveTowards(bobWeight,walking?1:0,dt*10);
 impactDip=Mathf.MoveTowards(impactDip,0,dt*.2f);float targetHeight=1.62f-Charge*.09f-impactDip+Mathf.Sin(bob)*.012f*bobWeight;cameraHeight=Mathf.Lerp(cameraHeight,targetHeight,1-Mathf.Exp(-dt*16));view.transform.localPosition=Vector3.up*cameraHeight;
 float horizontal=new Vector2(Velocity.x,Velocity.z).magnitude;float targetFov=baseFov+(Bouncing?Mathf.Clamp01((horizontal-3.3f)/8)*3:0);view.fieldOfView=Mathf.Lerp(view.fieldOfView,targetFov,1-Mathf.Exp(-dt*8));
 // Shared by every playable area: movement input also gives feedback in tight rooms.
 float leanMotion=Mathf.Clamp01(Mathf.Max(actualSpeed/3.3f,axes.magnitude));float leanTarget=Mathf.Clamp(-turnRate*.014f-axes.x*2,-4.2f,4.2f)*leanMotion;CameraLean=Mathf.Lerp(CameraLean,leanTarget,1-Mathf.Exp(-dt*9));view.transform.localRotation=Quaternion.Euler(pitch,0,CameraLean);
 }
 void OnControllerColliderHit(ControllerColliderHit hit){
 if(!Bouncing)return;var enemy=hit.collider.GetComponentInParent<TPBackroomsEnemy>();
 if(enemy!=null){if(Velocity.y<-.2f&&transform.position.y>enemy.transform.position.y+.85f&&hit.point.y>enemy.transform.position.y+1.05f&&motorTime>stompLock){enemy.Stun(2.3f);Stomp();}return;}
 if(Mathf.Abs(hit.normal.y)>.25f)return;
 Vector3 normal=hit.normal;normal.y=0;normal.Normalize();Vector3 flat=new Vector3(Velocity.x,0,Velocity.z);float incidence=-Vector3.Dot(flat,normal);
 if(incidence>.1f){contactNormal+=normal*incidence;contactCount++;}
 }
 public void Stomp(){var v=Velocity;v.y=FitJump(7.5f);Velocity=v;Bouncing=true;GroundBounces=0;launchPower=.7f;launchAt=motorTime;lastGrounded=-100;stompLock=motorTime+.35f;Stomps++;Cue("Boing",.42f,30);}
 void Cue(string sound,float volume,float noise){story.Sound(sound,volume);if(story.Stage==TPStage.Backrooms&&story.backrooms!=null)story.backrooms.Noise(transform.position,noise);}
 void ClearMotion(){Velocity=Vector3.zero;Charge=0;Bouncing=false;wasHeld=BRInput.Key(KeyCode.Space);GroundBounces=0;WallBounces=0;lastGrounded=-100;bufferUntil=-100;lastWallAt=-100;impactDip=0;cameraHeight=1.62f;CameraLean=0;turnRate=0;if(view!=null)view.fieldOfView=baseFov;}
 public void Place(Vector3 feet,float yaw,float lookPitch=0){
 Body.enabled=false;transform.SetPositionAndRotation(feet,Quaternion.Euler(0,yaw,0));ClearMotion();motorTime=0;stompLock=0;launchAt=-100;pitch=lookPitch;bob=0;
 bobWeight=0;view.transform.localPosition=Vector3.up*1.62f;view.transform.localRotation=Quaternion.Euler(pitch,0,0);Body.enabled=true;Body.Move(Vector3.down*.002f);
 }
 public void Face(Vector3 target){Vector3 direction=target-view.transform.position;transform.rotation=Quaternion.Euler(0,Mathf.Atan2(direction.x,direction.z)*Mathf.Rad2Deg,0);pitch=-Mathf.Atan2(direction.y,new Vector2(direction.x,direction.z).magnitude)*Mathf.Rad2Deg;CameraLean=0;turnRate=0;view.transform.localRotation=Quaternion.Euler(pitch,0,0);}
 }
}
