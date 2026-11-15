#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
namespace TecuciPrologue {
 public sealed class TPMinimalUIQA:MonoBehaviour {
 public TPStory story;string folder;int failures,errors;bool done;float began;
 void Start(){folder=Path.GetFullPath("QA/MinimalUI");Directory.CreateDirectory(folder);File.WriteAllText(folder+"/result.txt","");File.WriteAllText(folder+"/errors.txt","");began=Time.realtimeSinceStartup;Application.runInBackground=true;Application.logMessageReceived+=Log;StartCoroutine(Run());}
 void OnDestroy(){Application.logMessageReceived-=Log;Time.timeScale=1;AudioListener.pause=false;}
 void Log(string text,string stack,LogType type){if(type==LogType.Exception||type==LogType.Error||type==LogType.Assert){errors++;File.AppendAllText(folder+"/errors.txt",text+"\n"+stack+"\n");}}
 void Check(bool value,string text){File.AppendAllText(folder+"/result.txt",(value?"PASS ":"FAIL ")+text+"\n");if(!value)failures++;}
 Button Button(Transform root,string label){return root.GetComponentsInChildren<Button>().First(b=>b.GetComponentInChildren<Text>().text==label);}
 IEnumerator Capture(string name){yield return new WaitForEndOfFrame();ScreenCapture.CaptureScreenshot(folder+"/"+name+".png");yield return null;}
 void Aim(Vector3 center,Vector3 offset){story.player.inputEnabled=false;story.player.view.transform.position=center+offset;story.player.view.transform.LookAt(center);}
 IEnumerator Run(){
 yield return null;var ui=story.ui;
 Check(ui.menu.activeSelf&&!ui.hud.activeSelf&&ui.menu.GetComponentsInChildren<Button>().Length==4,"Home exposes exactly four choices and hides HUD");
 yield return Capture("menu");
 Button(ui.menu.transform,"Setări").onClick.Invoke();float savedVolume=ui.VolumeSlider.value;ui.VolumeSlider.value=.37f;
 Check(ui.SettingsOpen&&Mathf.Abs(AudioListener.volume-.37f)<.001f,"Settings opens and volume slider updates audio");ui.VolumeSlider.value=savedVolume;
 var quality=ui.menu.GetComponentsInChildren<Button>().First(b=>b.GetComponentInChildren<Text>().text.StartsWith("Grafică:"));string oldQuality=quality.GetComponentInChildren<Text>().text;quality.onClick.Invoke();Check(oldQuality!=quality.GetComponentInChildren<Text>().text,"Quality button changes its setting");quality.onClick.Invoke();
 yield return Capture("settings");Button(ui.menu.transform,"Înapoi").onClick.Invoke();Button(ui.menu.transform,"Comenzi").onClick.Invoke();Check(ui.ControlsOpen,"Controls opens from home");yield return Capture("controls");Button(ui.menu.transform,"Înapoi").onClick.Invoke();
 ui.startButton.onClick.Invoke();while(story.Busy)yield return null;
 Check(story.Stage==TPStage.Apartment&&ui.objective.text=="Oprește alarma."&&ui.hud.activeSelf,"Play enters normal wake with short first objective");
 story.player.inputEnabled=false;story.Pause();Check(story.Paused&&ui.menuTitle.text=="Pauză"&&ui.startButton.GetComponentInChildren<Text>().text=="Continuă","Pause uses resume and hides gameplay HUD");
 Button(ui.menu.transform,"Setări").onClick.Invoke();Check(ui.SettingsOpen&&Time.timeScale==0,"Settings remain usable during pause");Button(ui.menu.transform,"Înapoi").onClick.Invoke();yield return Capture("pause");ui.startButton.onClick.Invoke();story.player.inputEnabled=false;Check(!story.Paused&&Time.timeScale==1&&ui.hud.activeSelf,"Resume restores gameplay");
 var clock=story.alarmClock.GetComponent<TPInteractable>();Aim(story.alarmClock.GetComponent<TPUseTarget>().Center,story.alarmClock.transform.forward*.8f+Vector3.up*.45f);yield return null;Check(story.FindInteraction()==clock,"Clock interaction still targets alarm");ui.PromptFor(clock);yield return Capture("alarm");story.InteractFocused();yield return new WaitForSeconds(.6f);Check(story.AlarmStopped&&ui.objective.text=="Ia cererea de pe masă.","Alarm interaction advances short objective");
 Aim(story.paper.transform.position,Vector3.up*.8f);yield return null;story.InteractFocused();while(story.Busy)yield return null;Check(story.HasPaper&&ui.objective.text=="Mergi la primărie.","Paper collection advances existing story");
 ui.Crossing(true,true,7.2f);ui.BounceStatus(true,.65f,false,0);story.player.inputEnabled=false;yield return Capture("crossing");ui.Crossing(false,false,0);ui.BounceStatus(false,0,false,0);
 var note=FindObjectsByType<TPNotice>(FindObjectsSortMode.None).First(n=>n.heading=="ARHIVA FĂRĂ PROGRAM");ui.ShowNotice(note);Check(ui.ReadingNotice&&!ui.hud.activeSelf,"Reader hides HUD and displays a concise tutorial");yield return Capture("reader");Button(ui.transform,"Închide").onClick.Invoke();Check(!ui.ReadingNotice&&ui.hud.activeSelf,"Reader close button returns to game");
 story.StartBackroomsDirect();while(story.Busy)yield return null;story.player.inputEnabled=false;foreach(var enemy in story.backrooms.enemies)enemy.gameObject.SetActive(false);yield return null;
 Check(ui.objective.text=="Acte: 0/5"&&ui.location.gameObject.activeSelf,"Backrooms uses a single document counter and location");yield return Capture("backrooms");
 ui.ShowEnding("Angajat.","Post: arhivar.\nContract pe durată nedeterminată.");Check(!ui.hud.activeSelf&&ui.ending.GetComponentsInChildren<Button>().Length==2,"Ending has only replay and menu actions");yield return Capture("ending");Button(ui.ending.transform,"Reia backrooms").onClick.Invoke();while(story.Busy)yield return null;Check(story.Stage==TPStage.Backrooms&&ui.hud.activeSelf&&!ui.ending.activeSelf,"Ending replay starts backrooms with HUD restored");
 Check(errors==0,"No runtime errors during all UI flows");done=true;File.AppendAllText(folder+"/result.txt","RESULT: "+(failures==0?"PASS":"FAIL "+failures)+"\n");yield return new WaitForSeconds(.2f);UnityEditor.EditorApplication.isPlaying=false;
 }
 void Update(){if(!done&&Time.realtimeSinceStartup-began>100){File.AppendAllText(folder+"/result.txt","TIMEOUT\n");UnityEditor.EditorApplication.isPlaying=false;}}
 }
}
#endif
