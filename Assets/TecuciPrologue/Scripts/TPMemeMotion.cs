using UnityEngine;
namespace TecuciPrologue {
 // The supplied scans have no skeleton. Their fitted soft skin is animated here;
 // the pedestrian controller remains responsible for routes and collision.
 public sealed class TPMemeMotion:MonoBehaviour {
 public Transform pelvis,spine,head,leftThigh,rightThigh,leftCalf,rightCalf,leftArm,rightArm,leftForearm,rightForearm;
 public TPPedestrian pedestrian;
 public TPClerk clerk;
 public TPBackroomsEnemy pursuer;
 Vector3 previous,pelvisRest;float phase,amount;
 void Start(){previous=transform.position;pelvisRest=pelvis.localPosition;phase=(transform.position.x+transform.position.z)*1.73f;}
 void LateUpdate(){
 if(Time.deltaTime<=0)return;
 float speed=Vector3.Distance(transform.position,previous)/Mathf.Max(.001f,Time.deltaTime);previous=transform.position;
 if(clerk!=null){AnimateClerk();return;}
 bool active=pursuer!=null?pursuer.LevelRunning:pedestrian!=null && pedestrian.story!=null && pedestrian.story.Started && !pedestrian.story.Paused;
 amount=Mathf.MoveTowards(amount,active?Mathf.Clamp01(speed/1.1f):0,Time.deltaTime*5);
 phase+=Time.deltaTime*Mathf.Clamp(speed,0,pursuer!=null?3.5f:1.6f)*7;
 float gait=Mathf.Sin(phase)*amount;
 pelvis.localPosition=pelvisRest+Vector3.up*(Mathf.Abs(Mathf.Sin(phase))*.016f*amount);
 spine.localRotation=Quaternion.Euler(0,Mathf.Sin(phase)*2*amount,Mathf.Sin(phase)*1.2f*amount);
 head.localRotation=Quaternion.Euler(0,Mathf.Sin(phase*.35f)*3*amount,0);
 leftThigh.localRotation=Quaternion.Euler(gait*19,0,0);rightThigh.localRotation=Quaternion.Euler(-gait*19,0,0);
 leftCalf.localRotation=Quaternion.Euler(-Mathf.Max(0,-gait)*23,0,0);rightCalf.localRotation=Quaternion.Euler(-Mathf.Max(0,gait)*23,0,0);
 leftArm.localRotation=Quaternion.Euler(-gait*8,0,0);rightArm.localRotation=Quaternion.Euler(gait*8,0,0);
 }
 void AnimateClerk(){
 int mode=clerk.mode;float t=Time.time;
 float lean=mode==0?9:mode==2?13:mode==3?-5:0;
 spine.localRotation=Quaternion.Slerp(spine.localRotation,Quaternion.Euler(lean,0,0),Time.deltaTime*5);
 head.localRotation=Quaternion.Slerp(head.localRotation,Quaternion.Euler(mode==0||mode==2?14:-5,Mathf.Sin(t*.8f)*2,0),Time.deltaTime*6);
 float hands=mode==0?Mathf.Sin(t*9)*3:mode==2?Mathf.Sin(t*15)*4:0;
 leftArm.localRotation=Quaternion.Euler(-49+(mode==0?hands:0),0,-3);
 rightArm.localRotation=Quaternion.Euler(-53+hands,mode==2?Mathf.Sin(t*13)*4:0,3);
 leftForearm.localRotation=Quaternion.Euler(-42,0,0);rightForearm.localRotation=Quaternion.Euler(-43,0,0);
 }
 }
}
