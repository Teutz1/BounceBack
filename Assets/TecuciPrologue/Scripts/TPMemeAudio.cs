using UnityEngine;
namespace TecuciPrologue {
 public sealed class TPMemeAudio:MonoBehaviour {
 public string characterName;
 public AudioSource source;
 public float radius=6;
 public float Gain{get;private set;}
 public void SetAudible(bool selected){
 Gain=Mathf.MoveTowards(Gain,selected?.85f:0,Time.unscaledDeltaTime*(selected?1.5f:2));
 if(selected && !source.isPlaying){source.time=0;source.Play();}
 source.volume=Gain;
 if(!selected && Gain<=.001f && source.isPlaying)source.Stop();
 }
 void OnDisable(){if(source!=null){source.Stop();source.volume=0;}Gain=0;}
 }
}
