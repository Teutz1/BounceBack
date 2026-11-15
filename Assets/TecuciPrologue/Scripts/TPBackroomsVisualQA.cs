#if UNITY_EDITOR
using System.Collections;
using System.IO;
using UnityEngine;
namespace TecuciPrologue {
 public sealed class TPBackroomsVisualQA:MonoBehaviour {
 public TPStory story;float began;bool done;
 void Start(){began=Time.realtimeSinceStartup;Application.runInBackground=true;StartCoroutine(Run());}
 IEnumerator Run(){
 yield return null;story.StartBackroomsDirect();while(story.Busy)yield return null;story.player.inputEnabled=false;yield return null;
 var hud=story.ui.hud.transform;var hint=hud.Find("Archive sound hint");
 var subtitle=RectTransformUtility.CalculateRelativeRectTransformBounds(hud,story.ui.subtitleRoot.transform);
 var threat=RectTransformUtility.CalculateRelativeRectTransformBounds(hud,hint);
 bool clear=subtitle.min.y>threat.max.y;
 File.WriteAllText("QA/BackroomsQA/visual.txt",(clear?"PASS":"FAIL")+": Subtitle and pursuit hint do not overlap.\n");
 yield return new WaitForEndOfFrame();ScreenCapture.CaptureScreenshot("QA/BackroomsQA/05-clear-hud.png");yield return null;
 story.player.Place(story.backrooms.Cell(10,2)+new Vector3(0,.03f,-1),0);story.player.inputEnabled=false;story.player.Face(story.backrooms.documents[0].transform.position);yield return new WaitForEndOfFrame();ScreenCapture.CaptureScreenshot("QA/BackroomsQA/06-document.png");yield return null;
 done=true;UnityEditor.EditorApplication.isPlaying=false;
 }
 void Update(){if(!done&&Time.realtimeSinceStartup-began>25)UnityEditor.EditorApplication.isPlaying=false;}
 }
}
#endif
