#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace TecuciPrologue
{
    public sealed class TPPolishQA : MonoBehaviour
    {
        public TPStory story;
        string output;
        int errors;
        bool complete;
        void Check(bool valid,string label)
        {
            File.AppendAllText(Path.Combine(output,"result.txt"),(valid?"PASS ":"FAIL ")+label+"\n");
            if(!valid)errors++;
        }
        IEnumerator Shot(string name)
        {yield return new WaitForEndOfFrame();ScreenCapture.CaptureScreenshot(Path.Combine(output,name+".png"));yield return null;}
        void Start()
        {
            output=Path.GetFullPath("QA/PolishQA");Directory.CreateDirectory(output);File.WriteAllText(Path.Combine(output,"result.txt"),"");
            Application.runInBackground=true;StartCoroutine(Run());
        }
        IEnumerator Run()
        {
            yield return null;story.StartOrResume();
            var pedestrians=FindObjectsByType<TPPedestrian>().OrderBy(p=>p.name).ToArray();
            Check(pedestrians.Length==12,"Twelve authored street pedestrians present");
            TPText.Font.RequestCharactersInTexture(TPText.RomanianGlyphs,32);
            Check("ăâîșțĂÂÎȘȚ".All(c=>TPText.Font.HasCharacter(c)),"Embedded font contains all Romanian diacritics");
            var start=pedestrians.Select(p=>p.transform.position).ToArray();
            var distance=new float[pedestrians.Length];
            var previous=(Vector3[])start.Clone();
            float minimum=100;
            for(float elapsed=0;elapsed<24;elapsed+=Time.deltaTime)
            {
                for(int i=0;i<pedestrians.Length;i++)
                {
                    Vector3 change=pedestrians[i].transform.position-previous[i];change.y=0;distance[i]+=change.magnitude;previous[i]=pedestrians[i].transform.position;
                    if(elapsed>3)for(int j=i+1;j<pedestrians.Length;j++)
                    {
                        Vector3 gap=pedestrians[i].transform.position-pedestrians[j].transform.position;gap.y=0;minimum=Mathf.Min(minimum,gap.magnitude);
                    }
                }
                yield return null;
            }
            for(int i=0;i<pedestrians.Length;i++)
            {
                var p=pedestrians[i];
                Check(distance[i]>12,p.name+" walks continuously: "+distance[i].ToString("F2")+"m");
                Check(Mathf.Abs(p.transform.position.y)<.15f,p.name+" stays on pavement");
                var animator=p.GetComponentInChildren<Animator>();
                Check(animator!=null && animator.GetCurrentAnimatorStateInfo(0).IsName("Base Layer.walk"),p.name+" plays walk animation");
                Check(p.Body.bounds.size.y>1.6f && p.Body.bounds.size.y<1.85f,p.name+" has human-sized collision");
            }
            Check(minimum>.53f,"Opposing pedestrians keep separation: minimum "+minimum.ToString("F3")+"m");
            story.player.inputEnabled=false;
            story.player.Place(new Vector3(0,.03f,4.8f),-75,0);story.player.inputEnabled=false;
            yield return Shot("01-street-pedestrians");
            story.Pause();var paused=pedestrians.Select(p=>p.transform.position).ToArray();
            yield return new WaitForSecondsRealtime(.35f);
            Check(pedestrians.Select((p,i)=>(p.transform.position-paused[i]).sqrMagnitude).All(d=>d<.00001f),"Pause freezes pedestrians");
            story.StartOrResume();yield return new WaitForSeconds(1);
            Check(pedestrians.Select((p,i)=>Vector3.Distance(p.transform.position,paused[i])).All(d=>d>.15f),"All pedestrians resume after pause");
            var notices=FindObjectsByType<TPNotice>();Check(notices.Length>=9,"Interior signs replaced by printed notices");
            var worldText=FindObjectsByType<Text>().Where(t=>t.GetComponentInParent<Canvas>()?.renderMode==RenderMode.WorldSpace).ToArray();
            Check(worldText.Length>10 && worldText.All(t=>t.font==TPText.Font),"World notices and signs use embedded font");
            var board=GameObject.Find("Notice board").transform;
            story.player.Place(board.position-board.forward*2.5f-Vector3.up*1.62f,0);story.player.inputEnabled=false;story.player.Face(board.position);
            story.ui.objective.text="Verificare: ă â î ș ț / Ă Â Î Ș Ț";
            yield return Shot("02-taped-office-notices-and-diacritics");
            var apartment=GameObject.Find("Dimineață").transform;
            story.player.Place(apartment.position-apartment.forward*1.7f-Vector3.up*1.62f,0);story.player.inputEnabled=false;story.player.Face(apartment.position);
            yield return Shot("03-apartment-reminder");
            complete=true;File.AppendAllText(Path.Combine(output,"result.txt"),"RESULT: "+(errors==0?"PASS":"FAIL")+"; failures="+errors+"\n");
            yield return new WaitForSeconds(.3f);UnityEditor.EditorApplication.isPlaying=false;
        }
        void Update()
        {
            if(!complete && Time.realtimeSinceStartup>120){File.AppendAllText(Path.Combine(output,"result.txt"),"TIMEOUT\n");UnityEditor.EditorApplication.isPlaying=false;}
        }
    }
}
#endif
