#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;

namespace TecuciPrologue
{
    // Development-only integration walkthrough: uses real physics, raycasts and story coroutines.
    public sealed class TPWalkthrough : MonoBehaviour
    {
        public TPStory story;
        string output;
        int errors;
        bool finished;
        bool repairsOnly;
        void Log(string text) { Debug.Log("TECUCI QA: "+text); File.AppendAllText(Path.Combine(output,"walkthrough.txt"),text+"\n"); }
        void Check(bool valid,string text) { Log((valid?"PASS ":"FAIL ")+text); if(!valid)errors++; }
        void Start()
        {
#if UNITY_EDITOR
            repairsOnly=UnityEditor.SessionState.GetBool("TecuciRepairQA",false);
            UnityEditor.SessionState.SetBool("TecuciRepairQA",false);
#endif
            output=Application.isEditor ? Path.GetFullPath("QA/VisualQA") : Path.GetFullPath(Path.Combine(Application.dataPath,"../../QAResults"));
            if(repairsOnly)output=Path.GetFullPath("QA/RepairQA");
            Directory.CreateDirectory(output); File.WriteAllText(Path.Combine(output,"walkthrough.txt"),"");
            Application.runInBackground=true;
            Application.logMessageReceived += OnLog;
            StartCoroutine(Run());
        }
        void OnLog(string message,string stack,LogType type)
        {
            if(type==LogType.Exception || type==LogType.Error) { errors++;File.AppendAllText(Path.Combine(output,"runtime-errors.txt"),message+"\n"+stack+"\n"); }
        }
        IEnumerator Shot(string label)
        {
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(output,label+".png"));
            yield return null;
        }
        IEnumerator Wait(Func<bool> condition,float timeout,string description)
        {
            float start=Time.realtimeSinceStartup;
            while(!condition() && Time.realtimeSinceStartup-start<timeout)yield return null;
            Check(condition(),description);
        }
        IEnumerator Interact(TPInteractable target)
        {
            var col=target.GetComponentInChildren<Collider>();
            Vector3 center=col!=null?col.bounds.center:target.transform.position;
            story.player.Face(center); yield return null;
            var actual=story.FindInteraction();
            Check(actual==target,"Raycast reaches "+target.action+" (hit "+(actual!=null?actual.action.ToString():"nothing")+")");
            if(actual==target)story.InteractFocused();
            yield return null;
        }
        IEnumerator Walk(Vector3 target,float timeout=12)
        {
            story.player.inputEnabled=false;
            float start=Time.time;
            while(Time.time-start<timeout)
            {
                Vector3 p=story.player.transform.position,delta=target-p;delta.y=0;
                if(delta.magnitude<.15f && Mathf.Abs(p.y-target.y)<.38f)break;
                story.player.Body.Move((delta.normalized*2.8f+Vector3.down*4)*Time.deltaTime);
                yield return null;
            }
            Vector3 end=story.player.transform.position;Vector3 planar=target-end;planar.y=0;
            Check(planar.magnitude<.3f && Mathf.Abs(end.y-target.y)<.4f,"Walk to "+target.ToString("F1")+" ended "+end.ToString("F2"));
        }
        IEnumerator CollectAndLeave()
        {
            story.player.Place(new Vector3(.7f,12.03f,-13.25f),0);yield return Interact(story.paper);
            yield return Wait(()=>story.HasPaper && !story.Busy,9,"Paper collected and animation completed");
            story.player.Place(new Vector3(3.1f,12.03f,-9.05f),90);yield return Interact(story.apartmentDoor);
            yield return Wait(()=>story.Stage==TPStage.Stairs && !story.Busy,4,"Apartment door opens into stairwell");
        }
        IEnumerator Run()
        {
            yield return new WaitForSeconds(1);
            yield return Shot("01-menu");story.StartOrResume();
            yield return new WaitForSeconds(1.15f); yield return Shot("01b-eyes-open");
            var bed=GameObject.Find("Bed · Apartment Kit");
            float bedTop=bed.GetComponentsInChildren<Renderer>().Max(r=>r.bounds.max.y);
            Check(story.player.view.transform.position.y>bedTop+.09f,"Opening camera clears bed geometry");
            yield return Wait(()=>story.Stage==TPStage.Apartment && !story.Busy,12,"Wake-up sequence completes");
            yield return Shot("02-apartment");
            Check(story.player.Body.enabled && !story.player.Body.bounds.Intersects(bed.GetComponent<Collider>().bounds),"Player stands outside the bed collider");
            Check(FindObjectsByType<Transform>(FindObjectsSortMode.None).Where(t=>t.name=="District boundary").All(t=>t.GetComponent<Renderer>()==null && t.GetComponent<Collider>()!=null),"Street limits are invisible and still have collision");
            if(repairsOnly)
            {
                Check(FindObjectsByType<Transform>(FindObjectsSortMode.None).Where(t=>t.name=="Wall collision").All(t=>t.GetComponent<Renderer>()!=null),"All apartment wall modules have closed visible backing");
                finished=true;Log("RESULT: "+(errors==0?"PASS":"FAIL")+"; errors="+errors);
                File.WriteAllText(Path.Combine(output,"result.txt"),errors==0?"PASS":"FAIL "+errors);
                yield return new WaitForSeconds(.2f);
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying=false;
#endif
                yield break;
            }
            // Door must remain locked until the job application is picked up.
            story.player.Place(new Vector3(3.1f,12.03f,-9.05f),90);yield return Interact(story.apartmentDoor);
            Check(!story.apartmentDoor.opened && !story.HasPaper,"Cannot leave without application");
            yield return CollectAndLeave();
            yield return Walk(new Vector3(7.1f,12.03f,-8.7f));
            for(int floor=3;floor>=0;floor--)
            {
                yield return Walk(new Vector3(7.1f,floor*3+1.53f,-17.1f));
                yield return Walk(new Vector3(10.3f,floor*3+1.53f,-17.1f));
                yield return Walk(new Vector3(10.3f,floor*3+.03f,-8.7f));
                if(floor>0)yield return Walk(new Vector3(7.1f,floor*3+.03f,-8.7f));
            }
            story.player.Face(new Vector3(8.5f,1.2f,-7.3f));yield return Shot("03-stairs-ground-floor");
            yield return Walk(new Vector3(8.5f,.03f,-8.7f));yield return Interact(story.buildingDoor);
            yield return Wait(()=>story.Outside && !story.Busy,5,"Exit leads to street");
            story.player.Place(new Vector3(0,.04f,-5.7f),0);yield return Shot("04-crosswalk-red");
            // Real car sweep collision rather than calling HitByCar directly.
            story.traffic.ResetCycle();story.player.Place(new Vector3(0,.04f,-2),0);story.player.inputEnabled=true;
            yield return Wait(()=>story.Busy,9,"Red-light traffic hits player");
            yield return Wait(()=>story.Resets==1 && story.Stage==TPStage.Apartment && !story.Busy,24,"Accident resets to bed");
            Check(!story.HasPaper && story.paper.gameObject.activeSelf,"Reset restores application");
            Check(Mathf.Abs(story.LastBlackout-5)<.2f,"Accident fade lasts five seconds within frame timing tolerance ("+story.LastBlackout.ToString("F4")+")");
            yield return CollectAndLeave();
            // Stairs have already been walked above; jump to the ground floor for second attempt.
            story.player.Place(new Vector3(8.5f,.03f,-8.7f),0);yield return Interact(story.buildingDoor);
            yield return Wait(()=>story.Outside && !story.Busy,5,"Second exit works");
            story.player.Place(new Vector3(0,.04f,-5.5f),0);story.player.inputEnabled=false;
            yield return Wait(()=>story.traffic.Green,25,"Pedestrian green begins");
            Check(story.traffic.Remaining>9.9f,"Green grants full ten second window");
            yield return Shot("05-crosswalk-green");
            foreach(var car in FindObjectsByType<TPCar>(FindObjectsSortMode.None))Check(!car.Visible || Mathf.Abs(car.transform.position.x)>5,"Car cleared crosswalk at green");
            yield return Walk(new Vector3(0,.03f,5.2f),6);
            Check(story.Resets==1 && story.traffic.Green,"Player crosses safely during green");
            yield return Walk(new Vector3(3.5f,.03f,5.2f));
            yield return Walk(new Vector3(3.5f,.03f,10.5f));
            yield return Walk(new Vector3(0,.14f,17.3f),8);
            story.player.Face(new Vector3(0,2.9f,19.3f));yield return Shot("06-town-hall");
            yield return Interact(story.hallDoor);
            yield return Wait(()=>story.Stage==TPStage.Hall && !story.Busy,5,"Enter city hall updates objective");
            yield return Shot("07-town-hall-interior");
            yield return Walk(new Vector3(180,.03f,5.4f),8);
            yield return Interact(story.clerkInteraction);
            yield return Wait(()=>story.Signed,10,"Clerk signs application");
            yield return Shot("08-signature");
            yield return Wait(()=>story.Stage==TPStage.Backrooms,14,"Faint transitions to backrooms");
            yield return new WaitForSeconds(5);yield return Shot("09-backrooms-arrival");
            yield return Wait(()=>story.Stage==TPStage.Complete,8,"Prologue stops after standing up");
            finished=true;Log("RESULT: "+(errors==0?"PASS":"FAIL")+"; errors="+errors);
            File.WriteAllText(Path.Combine(output,"result.txt"),errors==0?"PASS":"FAIL "+errors);
            yield return new WaitForSeconds(.5f);
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying=false;
#else
            Application.Quit(errors==0?0:1);
#endif
        }
        void Update()
        {
            if(!finished && Time.realtimeSinceStartup>260) { Log("FAIL walkthrough timed out");File.WriteAllText(Path.Combine(output,"result.txt"),"TIMEOUT");Application.Quit(2); }
        }
    }
}
#endif
