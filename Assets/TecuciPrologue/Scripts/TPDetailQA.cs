#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;

namespace TecuciPrologue
{
    public sealed class TPDetailQA : MonoBehaviour
    {
        public TPStory story;
        string output;
        int errors;
        bool complete;
        void Check(bool ok,string label){File.AppendAllText(Path.Combine(output,"result.txt"),(ok?"PASS ":"FAIL ")+label+"\n");if(!ok)errors++;}
        IEnumerator Shot(string name){yield return new WaitForEndOfFrame();ScreenCapture.CaptureScreenshot(Path.Combine(output,name+".png"));yield return null;}
        void Start(){output=Path.GetFullPath("QA/DetailQA");Directory.CreateDirectory(output);File.WriteAllText(Path.Combine(output,"result.txt"),"");Application.runInBackground=true;StartCoroutine(Run());}
        IEnumerator Run()
        {
            yield return null;story.StartOrResume();
            while(story.Busy)yield return null;
            Check(!GameObject.Find("Floor collision").GetComponent<Renderer>().enabled,"Duplicate floor draw surface is hidden");
            Check(!GameObject.Find("Ceiling").GetComponent<Renderer>().enabled,"Duplicate ceiling draw surface is hidden");
            Check(GameObject.Find("Apartment continuous floor").GetComponent<Renderer>().enabled,"One continuous visible floor remains");
            Check(GameObject.Find("Apartment continuous floor").GetComponent<Renderer>().sharedMaterial.shader.name=="Tecuci/World Surface","Stable world-mapped floor texture is assigned");
            Check(story.apartmentDoor.transform.Find("Sealed doorway reveal")!=null && story.buildingDoor.transform.Find("Sealed doorway reveal")!=null,"Both door openings have continuous reveals");
            story.player.inputEnabled=false;story.player.Place(new Vector3(3.1f,12.03f,-9.2f),235,10);story.player.inputEnabled=false;
            yield return Shot("01-apartment-surfaces");
            var cars=FindObjectsByType<TPCar>();int before=cars.Sum(c=>c.DespawnCount);bool clipped=false,hiddenCorrectly=true;
            for(float elapsed=0;elapsed<9;elapsed+=Time.deltaTime)
            {
                foreach(var car in cars)
                {
                    if(car.Visible && (car.transform.position.x-car.halfLength<story.traffic.WestLimit-.01f || car.transform.position.x+car.halfLength>story.traffic.EastLimit+.01f))clipped=true;
                    if(!car.Visible && car.GetComponentsInChildren<Renderer>().Any(r=>r.enabled))hiddenCorrectly=false;
                }
                yield return null;
            }
            Check(!clipped,"Visible cars stay inside both invisible boundaries");
            Check(hiddenCorrectly,"Despawned cars have no visible meshes");
            Check(cars.Sum(c=>c.DespawnCount)-before>=4,"Cars despawn on reaching exits and recycle: "+(cars.Sum(c=>c.DespawnCount)-before));
            var candidates=FindObjectsByType<TPNotice>().Where(n=>n.TryGetComponent<TPInteractable>(out var i) && i.action==TPAction.ReadNotice).ToArray();
            TPNotice note=null;Vector3 eye=Vector3.zero;
            foreach(var candidate in candidates)
            {
                Vector3 target=candidate.GetComponent<Collider>().bounds.center;
                Vector3 origin=target-candidate.transform.forward*1.1f;
                if(Physics.Raycast(origin,(target-origin).normalized,out var paperHit,1.2f,~0,QueryTriggerInteraction.Collide)
                    && paperHit.collider.GetComponentInParent<TPInteractable>()?.action==TPAction.ReadNotice)
                {note=candidate;eye=origin;break;}
            }
            if(note==null){Check(false,"No accessible paper found");note=candidates[0];eye=note.transform.position-note.transform.forward*.4f;}
            story.player.Place(eye-Vector3.up*1.62f,0);story.player.inputEnabled=false;story.player.Face(note.GetComponent<Collider>().bounds.center);Physics.SyncTransforms();yield return null;
            var aimed=story.FindInteraction();
            Check(aimed!=null && aimed.action==TPAction.ReadNotice,"Paper can be targeted by interaction ray");
            story.InteractFocused();yield return null;
            Check(story.ui.ReadingNotice,"E opens a large, readable paper overlay");yield return Shot("02-readable-paper");
            story.CloseNotice();Check(!story.ui.ReadingNotice,"Closing paper restores gameplay");
            story.player.Place(new Vector3(180,.03f,-2.7f),0);story.player.inputEnabled=false;
            for(float elapsed=0;elapsed<5;elapsed+=Time.deltaTime)
            {
                var delta=new Vector3(180,0,5.4f)-story.player.transform.position;delta.y=0;
                if(delta.magnitude<.2f)break;
                story.player.Body.Move((delta.normalized*3+Vector3.down*3)*Time.deltaTime);yield return null;
            }
            Check(story.player.transform.position.z>5.1f,"Furnished hall leaves route to clerk unobstructed");
            Check(GameObject.Find("Office furnishings · detail pass").transform.childCount>70,"Office includes cabinets, folders, queue and waiting-area props");
            story.player.Place(new Vector3(183.7f,.03f,-2.8f),-18);story.player.inputEnabled=false;story.player.Face(new Vector3(180,1.5f,7.6f));story.ui.hud.SetActive(false);yield return Shot("03-furnished-town-hall");story.ui.hud.SetActive(true);
            var door=story.hallDoor.transform;story.player.Place(door.position+new Vector3(0,.03f,-2),0);story.player.inputEnabled=false;story.player.Face(door.position+Vector3.up*1.2f);Physics.SyncTransforms();yield return null;
            Check(story.FindInteraction()==story.hallDoor,"Aligned entrance remains reachable with E");
            yield return Shot("04-aligned-entrance");
            typeof(TPStory).GetProperty("Stage").SetValue(story,TPStage.Street);
            story.player.Place(new Vector3(0,.03f,-5.5f),0);story.player.inputEnabled=false;
            while(!story.traffic.Green || story.traffic.Remaining<8)yield return null;
            yield return null;yield return Shot("05-pedestrian-green-countdown");
            complete=true;File.AppendAllText(Path.Combine(output,"result.txt"),"RESULT: "+(errors==0?"PASS":"FAIL")+"; failures="+errors+"\n");
            yield return new WaitForSeconds(.2f);UnityEditor.EditorApplication.isPlaying=false;
        }
        void Update(){if(!complete && Time.realtimeSinceStartup>100){File.AppendAllText(Path.Combine(output,"result.txt"),"TIMEOUT\n");UnityEditor.EditorApplication.isPlaying=false;}}
    }
}
#endif
