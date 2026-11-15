using UnityEngine;
namespace TecuciPrologue {
 public sealed class TPFootsteps:MonoBehaviour {
 public TPPlayer player;public AudioClip walking,running;public AudioSource walkSource,runSource;
 public bool Moving{get;private set;}public bool Running{get;private set;}
 float walkGain,runGain;
 void Awake(){walkSource=Source(walking);runSource=Source(running);}
 AudioSource Source(AudioClip clip){var s=gameObject.AddComponent<AudioSource>();s.clip=clip;s.loop=true;s.playOnAwake=false;s.spatialBlend=0;s.volume=0;s.dopplerLevel=0;return s;}
 public void Tick(bool moving,bool sprint,float speed,float dt){
 Moving=moving;Running=moving&&sprint;walkGain=moving&&!sprint?.38f:0;runGain=moving&&sprint?.44f:0;
 walkSource.pitch=Mathf.Clamp(speed/3.3f,.82f,1.15f);runSource.pitch=Mathf.Clamp(speed/5.1f,.85f,1.12f);
 }
 void Update(){
 if(player==null||player.story==null||player.story.Busy||player.story.Paused||player.story.ui.ReadingNotice||!player.story.Started||player.story.Stage==TPStage.Complete){Moving=false;Running=false;walkGain=runGain=0;}
 Fade(walkSource,walkGain);Fade(runSource,runGain);
 }
 void Fade(AudioSource source,float target){if(target>0&&!source.isPlaying)source.Play();source.volume=Mathf.MoveTowards(source.volume,target,Time.unscaledDeltaTime*4);if(target==0&&source.volume<=.001f&&source.isPlaying)source.Stop();}
 public void Stop(){Moving=false;Running=false;walkGain=runGain=0;if(walkSource!=null){walkSource.Stop();walkSource.volume=0;}if(runSource!=null){runSource.Stop();runSource.volume=0;}}
 void OnDisable(){Stop();}
 }
}
