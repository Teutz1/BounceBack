using UnityEngine;
namespace TecuciPrologue {
 public sealed class TPMemeSoundscape:MonoBehaviour {
 public TPStory story;
 public TPMemeAudio[] characters;
 public TPMemeAudio Current{get;private set;}
 void Update(){
 bool active=story!=null && story.Started && !story.Paused && story.Stage==TPStage.Street && !story.Busy;
 TPMemeAudio nearest=null;float distance=float.MaxValue;
 if(active)foreach(var character in characters){
 if(character==null || !character.isActiveAndEnabled)continue;
 Vector3 gap=character.transform.position-story.player.transform.position;
 if(Mathf.Abs(gap.y)>2.5f)continue;
 float d=gap.magnitude;
 if(d<character.radius && d<distance){distance=d;nearest=character;}
 }
 // Hysteresis avoids rapidly switching songs between two passing NPCs.
 if(active && Current!=null && Current.isActiveAndEnabled){float d=Vector3.Distance(Current.transform.position,story.player.transform.position);if(d<Current.radius && d<distance+.8f)nearest=Current;}
 Current=nearest;
 foreach(var character in characters)if(character!=null)character.SetAudible(character==Current);
 }
 }
}
