#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
namespace TecuciPrologue {
 public sealed class TPMemeQA:MonoBehaviour {
 public TPStory story;int failures,runtimeErrors;bool complete;float started;string folder;
 void Check(bool pass,string message){File.AppendAllText(folder+"/result.txt",(pass?"PASS ":"FAIL ")+message+"\n");if(!pass)failures++;}
 void Start(){folder=Path.GetFullPath("QA/MemeQA");Directory.CreateDirectory(folder);File.WriteAllText(folder+"/result.txt","");started=Time.realtimeSinceStartup;Application.runInBackground=true;Application.logMessageReceived+=Log;StartCoroutine(Run());}
 void Log(string message,string stack,LogType type){if(type==LogType.Exception||type==LogType.Error||type==LogType.Assert){runtimeErrors++;File.AppendAllText(folder+"/errors.txt",message+"\n"+stack+"\n");}}
 void OnDestroy(){Application.logMessageReceived-=Log;}
 IEnumerator Call(string name){return (IEnumerator)typeof(TPStory).GetMethod(name,BindingFlags.Instance|BindingFlags.NonPublic).Invoke(story,null);}
 IEnumerator Run(){
 yield return null;story.StartOrResume();while(story.Busy)yield return null;
 var soundscape=story.GetComponent<TPMemeSoundscape>();var walkers=FindObjectsByType<TPPedestrian>(FindObjectsSortMode.None);
 Check(walkers.Length==12,"Twelve existing pedestrian routes retained");
 Check(soundscape.characters.Select(c=>c.characterName).Distinct().Count()==9,"All nine supplied street characters represented");
 Check(soundscape.Current==null && soundscape.characters.All(c=>!c.source.isPlaying),"Street music stays silent in apartment");
 Check(walkers.All(p=>p.GetComponentInChildren<TPMemeMotion>()!=null && p.GetComponent<TPMemeAudio>().source.clip!=null),"Each walker has a skinned meme model and matching song");
 Check(walkers.All(p=>p.GetComponentsInChildren<Renderer>().Where(r=>r.enabled).All(r=>r is SkinnedMeshRenderer)),"Original pack character renderers are hidden");
 Check(walkers.All(p=>p.Body.enabled && p.Body.height>1.65f && p.Body.height<1.8f),"Player/environment collision capsules remain enabled and correctly sized");
 typeof(TPStory).GetProperty("HasPaper").SetValue(story,true);yield return Call("EnterStreet");
 foreach(var car in FindObjectsByType<TPCar>(FindObjectsSortMode.None))car.enabled=false;
 story.player.Place(new Vector3(0,.05f,-30),0);story.player.inputEnabled=false;
 var old=walkers.Select(p=>p.transform.position).ToArray();var motion=walkers[0].GetComponentInChildren<TPMemeMotion>();var rest=motion.leftThigh.localRotation;
 yield return new WaitForSeconds(.3f);Check(Quaternion.Angle(rest,motion.leftThigh.localRotation)>1,"Procedural walk animation moves the legs");
 var previous=walkers.Select(p=>p.transform.position).ToArray();var travel=new float[walkers.Length];float until=Time.time+4.7f;
 while(Time.time<until){yield return null;for(int i=0;i<walkers.Length;i++){travel[i]+=Vector3.Distance(previous[i],walkers[i].transform.position);previous[i]=walkers[i].transform.position;}}
 for(int i=0;i<walkers.Length;i++)File.AppendAllText(folder+"/result.txt","DISTANCE "+walkers[i].name+": path="+travel[i].ToString("F2")+" net="+Vector3.Distance(old[i],walkers[i].transform.position).ToString("F2")+"\n");
 Check(travel.All(d=>d>.5f),"All twelve NPCs advance on their routes, including direction changes");
 Check(soundscape.Current==null && soundscape.characters.All(c=>!c.source.isPlaying),"Music is silent outside proximity range");
 foreach(var p in walkers)p.enabled=false;
 foreach(var character in soundscape.characters.GroupBy(c=>c.characterName).Select(g=>g.First())){
 story.player.Place(character.transform.position+Vector3.back*1.8f,0);story.player.inputEnabled=false;
 yield return new WaitForSeconds(.85f);
 var expected=soundscape.characters.OrderBy(c=>Vector3.Distance(c.transform.position,story.player.transform.position)).First();
 var chosen=soundscape.Current;
 Check(chosen!=null && chosen.source.isPlaying && chosen.Gain>.7f && Vector3.Distance(chosen.transform.position,story.player.transform.position)<=Vector3.Distance(expected.transform.position,story.player.transform.position)+.81f,"Approaching "+character.characterName+" plays nearest character song");
 Check(chosen!=null && UnityEditor.AssetDatabase.GetAssetPath(chosen.source.clip).Contains("/"+chosen.characterName+"/"),"Audio/model pairing: "+character.characterName);
 Check(soundscape.characters.Count(c=>c.source.isPlaying)<=2,"At most two songs overlap during crossfade");
 }
 var target=soundscape.characters.First(c=>c.characterName=="nicusor_dan");story.player.Place(target.transform.position+Vector3.forward*2.8f,180);story.player.Face(target.transform.position+Vector3.up*1.3f);story.player.inputEnabled=false;
 yield return new WaitForEndOfFrame();ScreenCapture.CaptureScreenshot(folder+"/street.png");yield return null;
 story.Pause();yield return new WaitForSecondsRealtime(.9f);
 Check(AudioListener.pause && soundscape.Current==null && soundscape.characters.All(c=>c.Gain<.001f),"Pause silences proximity music");story.StartOrResume();
 yield return Call("EnterHall");yield return new WaitForSeconds(.8f);story.player.inputEnabled=false;
 Check(soundscape.Current==null && soundscape.characters.All(c=>!c.source.isPlaying),"Street songs stop when entering town hall");
 Check(story.clerk.GetComponentInChildren<TPMemeMotion>().clerk==story.clerk,"Supplied XSlayder controls the clerk animation");
 Check(story.clerkTransitionMusic!=null && UnityEditor.AssetDatabase.GetAssetPath(story.clerkTransitionMusic).EndsWith("xslayder/Primarie.wav"),"xslayder_primarie assigned to transition");
 story.player.Place(new Vector3(180,.03f,5.3f),0);story.player.Face(story.clerk.transform.position+Vector3.up*1.35f);
 yield return new WaitForEndOfFrame();ScreenCapture.CaptureScreenshot(folder+"/clerk.png");yield return null;
 story.StartCoroutine(Call("SignApplication"));yield return new WaitForSeconds(6);
 var track=story.GetComponents<AudioSource>().FirstOrDefault(a=>a.clip==story.clerkTransitionMusic);
 Check(story.Signed && track!=null && track.isPlaying,"Signing triggers requested XSlayder track during collapse");
 while(story.Stage==TPStage.Signing)yield return null;
 Check(story.Stage==TPStage.Backrooms && track!=null && !track.isPlaying,"Transition completes and music ends before backrooms wake-up");
 while(story.Stage!=TPStage.Complete)yield return null;
 Check(story.Signed,"End-to-end signing/backrooms story completes");
 Check(runtimeErrors==0,"No runtime errors during street/audio/clerk/backrooms walkthrough");
 File.AppendAllText(folder+"/result.txt","RESULT: "+(failures==0?"PASS":"FAIL "+failures)+"\n");complete=true;yield return new WaitForSeconds(.2f);UnityEditor.EditorApplication.isPlaying=false;
 }
 void Update(){if(!complete && Time.realtimeSinceStartup-started>140){File.AppendAllText(folder+"/result.txt","TIMEOUT\n");UnityEditor.EditorApplication.isPlaying=false;}}
 }
}
#endif
