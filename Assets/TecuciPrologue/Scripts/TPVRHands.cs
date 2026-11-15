using UnityEngine;
namespace TecuciPrologue {
 public sealed class TPVRHands:MonoBehaviour {
 public TPStory story;public Transform[] fingers;Quaternion[] rest;float grip;
 void Awake(){rest=new Quaternion[fingers.Length];for(int i=0;i<fingers.Length;i++)rest[i]=fingers[i].localRotation;}
 void OnEnable(){grip=0;}
 void LateUpdate(){if(rest==null||story==null)return;grip=Mathf.MoveTowards(grip,story.heldPaper.gameObject.activeSelf?.65f:.06f,Time.deltaTime*3);for(int i=0;i<fingers.Length;i++){float amount=fingers[i].name.Contains("Thumb")?18:35;fingers[i].localRotation=rest[i]*Quaternion.Euler(amount*grip,0,0);}}
 }
}
