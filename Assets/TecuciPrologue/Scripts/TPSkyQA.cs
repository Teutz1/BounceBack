#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Reflection;
using UnityEngine;
namespace TecuciPrologue {
 public sealed class TPSkyQA:MonoBehaviour {
 public TPStory story;int errors;string output;bool complete;
 void Check(bool pass,string text){File.AppendAllText(output+"/result.txt",(pass?"PASS ":"FAIL ")+text+"\n");if(!pass)errors++;}
 void Start(){output=Path.GetFullPath("QA/SkyQA");Directory.CreateDirectory(output);File.WriteAllText(output+"/result.txt","");Application.runInBackground=true;StartCoroutine(Run());}
 IEnumerator Run(){
 yield return null;story.StartOrResume();while(story.Busy)yield return null;yield return null;
 var context=story.GetComponent<TPSkyContext>();
 Check(story.player.view.clearFlags==CameraClearFlags.Skybox,"Gameplay camera renders the skybox");
 Check(story.player.view.farClipPlane>=850,"Wake sequence retains the landscape view distance");
 Check(RenderSettings.skybox==context.daySky && context.daySky.mainTexture!=null,"Imported daytime sky is referenced at runtime");
 Check(context.mountains.enabled,"Landscape is visible in city/apartment stages");
 Check((story.player.view.cullingMask&(1<<27))==0,"Remote interior rooms are hidden from city view");
 story.player.Place(new Vector3(0,.03f,-5.5f),-30,-10);story.player.inputEnabled=false;yield return new WaitForEndOfFrame();ScreenCapture.CaptureScreenshot(output+"/sky-runtime.png");yield return null;
 var enter=(IEnumerator)typeof(TPStory).GetMethod("EnterHall",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(story,null);story.StartCoroutine(enter);
 while(story.Busy)yield return null;yield return null;
 Check(story.Stage==TPStage.Hall,"Hall entry still completes");
 Check(!story.ui.subtitleRoot.activeSelf,"Hall entry has no automatic subtitle message");
 Check(!context.mountains.enabled,"Landscape is hidden while inside the remote hall");
 Check((story.player.view.cullingMask&(1<<27))!=0,"Hall renderer layer is restored on entry");
 complete=true;File.AppendAllText(output+"/result.txt","RESULT: "+(errors==0?"PASS":"FAIL")+"\n");yield return new WaitForSeconds(.2f);UnityEditor.EditorApplication.isPlaying=false;
 }
 void Update(){if(!complete && Time.realtimeSinceStartup>45){File.AppendAllText(output+"/result.txt","TIMEOUT\n");UnityEditor.EditorApplication.isPlaying=false;}}
 }
}
#endif
