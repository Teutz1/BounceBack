using UnityEngine;
using UnityEngine.Serialization;
namespace TecuciPrologue {
 public sealed class TPAlarmClock:MonoBehaviour {
 public AudioSource speaker;public Renderer indicator;
 [FormerlySerializedAs("quietVolume"),Range(0,1)] public float alarmVolume=.5f;
 public bool Ringing{get;private set;}
 float elapsed;bool stopping;float gain;
 public void BeginWake(){
 if(speaker==null||speaker.clip==null)return;
 speaker.Stop();speaker.time=0;speaker.volume=0;speaker.loop=true;speaker.Play();elapsed=0;gain=0;stopping=false;Ringing=true;
 }
 public void StopAlarm(){stopping=true;}
 void Update(){
 if(!Ringing)return;elapsed+=Time.deltaTime;
 gain=Mathf.MoveTowards(gain,stopping?0:alarmVolume,Time.deltaTime*(stopping?1.2f:.8f));speaker.volume=gain;
 if(indicator!=null)indicator.enabled=Mathf.Sin(elapsed*5)>-.3f;
 if(stopping && gain<=.001f){speaker.Stop();Ringing=false;if(indicator!=null)indicator.enabled=true;}
 }
 }
}
