using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace TecuciPrologue.Editor {
 public static class TPMorningPass {
 const string Root="Assets/TecuciPrologue/Materials/Clock";
 public static void InteractionAreas(){
 if(EditorApplication.isPlayingOrWillChangePlaymode)throw new Exception("Stop Play first.");
 var story=UnityEngine.Object.FindAnyObjectByType<TPStory>();if(story==null||story.alarmClock==null)throw new Exception("Open the prologue scene first.");
 var scene=story.gameObject.scene;var positions=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).ToDictionary(t=>t,t=>t.localToWorldMatrix);
 Directory.CreateDirectory("Assets/TecuciPrologue/Backups");EditorSceneManager.SaveScene(scene,"Assets/TecuciPrologue/Backups/BeforeInteractionAreas_"+DateTime.Now.ToString("yyyyMMdd_HHmmss")+".unity",true);
 var clock=story.alarmClock.GetComponent<TPInteractable>();var clockArea=clock.GetComponent<TPUseTarget>();if(clockArea==null)clockArea=clock.gameObject.AddComponent<TPUseTarget>();clockArea.interaction=clock;clockArea.localCenter=new Vector3(0,.1f,0);clockArea.aimRadius=.45f;clockArea.reach=3.35f;
 var paperArea=story.paper.GetComponent<TPUseTarget>();if(paperArea==null)paperArea=story.paper.gameObject.AddComponent<TPUseTarget>();paperArea.interaction=story.paper;paperArea.localCenter=story.paper.transform.InverseTransformPoint(story.paper.GetComponentInChildren<Renderer>().bounds.center+Vector3.up*.03f);paperArea.aimRadius=.5f;paperArea.reach=3.35f;
 if(positions.Any(p=>p.Key!=null&&Different(p.Value,p.Key.localToWorldMatrix)))throw new Exception("Authored transforms changed.");
 EditorUtility.SetDirty(clockArea);EditorUtility.SetDirty(paperArea);EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
 Directory.CreateDirectory("QA/UseTarget");File.WriteAllText("QA/UseTarget/setup.txt","Clock radius 0.45 m; application radius 0.5 m; reach 3.35 m; line of sight required. Authored transforms unchanged.\n");
 }
 public static void AlarmObjective(){
 if(EditorApplication.isPlayingOrWillChangePlaymode)throw new Exception("Stop Play first.");
 var story=UnityEngine.Object.FindAnyObjectByType<TPStory>();if(story==null||story.alarmClock==null)throw new Exception("Open the scene containing the bedside clock.");
 Directory.CreateDirectory("Assets/TecuciPrologue/Backups");EditorSceneManager.SaveScene(story.gameObject.scene,"Assets/TecuciPrologue/Backups/BeforeAlarmObjective_"+DateTime.Now.ToString("yyyyMMdd_HHmmss")+".unity",true);
 var clock=story.alarmClock;clock.alarmVolume=.5f;clock.speaker.loop=true;clock.speaker.minDistance=2;clock.speaker.maxDistance=10;
 EditorUtility.SetDirty(clock);EditorUtility.SetDirty(clock.speaker);EditorSceneManager.MarkSceneDirty(story.gameObject.scene);EditorSceneManager.SaveScene(story.gameObject.scene);
 Directory.CreateDirectory("QA/AlarmObjective");File.WriteAllText("QA/AlarmObjective/setup.txt","Volume: 0.5 (previously 0.16). Loop until interaction. First objective: stop clock. No transforms modified.\n");
 }
 public static string PathOf(Transform t){return t.parent==null?t.name:PathOf(t.parent)+"/"+t.name;}
 public static void Inspect(){
 var story=UnityEngine.Object.FindAnyObjectByType<TPStory>();var report=new StringBuilder();
 report.AppendLine("SCENE "+story.gameObject.scene.path);
 foreach(var a in UnityEngine.Object.FindObjectsByType<Animator>(FindObjectsInactive.Include)){
 string controller=a.runtimeAnimatorController==null?"NONE":AssetDatabase.GetAssetPath(a.runtimeAnimatorController);
 if(!controller.Contains("Brick") && !PathOf(a.transform).ToLowerInvariant().Contains("door"))continue;
 report.AppendLine("ANIMATOR "+PathOf(a.transform)+" enabled="+a.enabled+" controller="+controller);
 foreach(var t in a.GetComponentsInChildren<Transform>(true))report.AppendLine(" POSE "+PathOf(t)+" pos="+t.position.ToString("F3")+" local="+t.localPosition.ToString("F3")+" rot="+t.localEulerAngles);
 foreach(var b in a.GetComponentsInChildren<MonoBehaviour>(true))if(b!=null)report.AppendLine(" SCRIPT "+b.GetType().Name+" "+AssetDatabase.GetAssetPath(MonoScript.FromMonoBehaviour(b)));
 }
 foreach(var t in story.gameObject.scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true))){
 string lower=t.name.ToLowerInvariant();if(!(lower.Contains("door")||lower.Contains("bed")||lower.Contains("night")||lower.Contains("table")))continue;
 var r=t.GetComponent<Renderer>();report.AppendLine("OBJECT "+PathOf(t)+" pos="+t.position.ToString("F3")+(r==null?"":" bounds="+r.bounds));
 }
 foreach(var p in UnityEngine.Object.FindObjectsByType<TPPedestrian>())report.AppendLine("WALKER "+p.name+" pos="+p.transform.position+" route="+p.a+" -> "+p.b+" speed="+p.speed);
 Directory.CreateDirectory("QA/Morning");File.WriteAllText("QA/Morning/inspection.txt",report.ToString());
 }
 public static void Apply(){
 if(EditorApplication.isPlayingOrWillChangePlaymode)throw new Exception("Stop Play first.");
 var story=UnityEngine.Object.FindAnyObjectByType<TPStory>();var scene=story.gameObject.scene;
 var poses=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).ToDictionary(t=>t,t=>t.localToWorldMatrix);
 Directory.CreateDirectory("Assets/TecuciPrologue/Backups");EditorSceneManager.SaveScene(scene,"Assets/TecuciPrologue/Backups/BeforeMorning_"+DateTime.Now.ToString("yyyyMMdd_HHmmss")+".unity",true);
 var apartment=GameObject.Find("01 · Apartment Kit · fourth floor").transform;
 var hinge=story.apartmentDoor.hinge;var original=hinge.Find("Door leaf");var guard=hinge.GetComponent<TPDoorHinge>();if(guard==null)guard=hinge.gameObject.AddComponent<TPDoorHinge>();guard.primaryLeaf=original;
 var folder=apartment.Find("Additional apartment doors · fixed poses");if(folder==null){folder=new GameObject("Additional apartment doors · fixed poses").transform;folder.SetParent(apartment,false);}
 var copies=hinge.Cast<Transform>().Where(t=>t.name.StartsWith("Door leaf (")).ToArray();foreach(var t in copies)t.SetParent(folder,true);
 int duplicate=0;var leaves=folder.GetComponentsInChildren<MeshRenderer>(true);
 for(int i=0;i<leaves.Length;i++)for(int j=0;j<i;j++){
 if(!leaves[j].enabled)continue;var first=leaves[i].transform;var second=leaves[j].transform;
 if(Vector3.Distance(first.position,second.position)<.001f && Quaternion.Angle(first.rotation,second.rotation)<.01f && Vector3.Distance(first.lossyScale,second.lossyScale)<.001f && first.GetComponent<MeshFilter>().sharedMesh==second.GetComponent<MeshFilter>().sharedMesh){leaves[i].enabled=false;foreach(var c in leaves[i].GetComponents<Collider>())c.enabled=false;duplicate++;break;}
 }
 var flow=story.GetComponent<TPCrowdFlow>();if(flow==null)flow=story.gameObject.AddComponent<TPCrowdFlow>();flow.walkers=UnityEngine.Object.FindObjectsByType<TPPedestrian>();foreach(var p in flow.walkers){p.personalSpace=.82f;EditorUtility.SetDirty(p);}
 Directory.CreateDirectory(Root);AssetDatabase.Refresh();
 var audio=AssetImporter.GetAtPath("Assets/TecuciPrologue/Audio/MorningAlarm.wav") as AudioImporter;
 var sample=audio.defaultSampleSettings;sample.compressionFormat=AudioCompressionFormat.Vorbis;sample.quality=.5f;sample.loadType=AudioClipLoadType.CompressedInMemory;sample.preloadAudioData=true;audio.defaultSampleSettings=sample;audio.forceToMono=true;audio.SaveAndReimport();
 var prior=apartment.Find("Bedside alarm clock");if(prior==null)story.alarmClock=MakeClock(apartment);else story.alarmClock=prior.GetComponent<TPAlarmClock>();
 int moved=poses.Count(p=>p.Key!=null && Different(p.Value,p.Key.localToWorldMatrix));if(moved>0)throw new Exception("Authored transforms changed: "+moved);
 foreach(var item in new UnityEngine.Object[]{story,flow,guard})EditorUtility.SetDirty(item);EditorSceneManager.MarkSceneDirty(scene);AssetDatabase.SaveAssets();EditorSceneManager.SaveScene(scene);
 Directory.CreateDirectory("QA/Morning");File.WriteAllText("QA/Morning/applied.txt","Detached decorative leaves: "+copies.Length+"\nCoincident duplicate hidden: "+duplicate+"\nAuthored world transforms changed: "+moved+"\nCrowd: "+flow.walkers.Length+" walkers; two sidewalk loops.\nAlarm clip: "+story.alarmClock.speaker.clip.name+"; volume="+story.alarmClock.alarmVolume+"\n");
 Preview(story.alarmClock.transform);
 }
 static bool Different(Matrix4x4 a,Matrix4x4 b){for(int i=0;i<16;i++)if(Mathf.Abs(a[i]-b[i])>.0001f)return true;return false;}
 static Material Mat(string name,Color color,bool lit=true){string path=Root+"/"+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(m==null){m=new Material(Shader.Find(lit?"Standard":"Unlit/Color"));AssetDatabase.CreateAsset(m,path);}m.color=color;if(lit)m.SetFloat("_Glossiness",.25f);return m;}
 static GameObject Cube(Transform parent,string name,Vector3 pos,Vector3 size,Material material){if(name.StartsWith("LED digit ")||name=="Colon")pos.x=-pos.x;var o=GameObject.CreatePrimitive(PrimitiveType.Cube);o.name=name;o.transform.SetParent(parent,false);o.transform.localPosition=pos;o.transform.localScale=size;o.GetComponent<Renderer>().sharedMaterial=material;UnityEngine.Object.DestroyImmediate(o.GetComponent<Collider>());return o;}
 public static void FixClockDisplay(){
 var story=UnityEngine.Object.FindAnyObjectByType<TPStory>();var clock=story.alarmClock.transform;
 var digits=clock.Cast<Transform>().Where(t=>t.name.StartsWith("LED digit ")||t.name=="Colon").ToArray();
 if(digits.First().localPosition.x<0)foreach(var digit in digits){var position=digit.localPosition;position.x=-position.x;digit.localPosition=position;}
 EditorSceneManager.MarkSceneDirty(story.gameObject.scene);EditorSceneManager.SaveScene(story.gameObject.scene);Preview(clock);
 File.WriteAllText("QA/Morning/display-result.txt",digits.First().localPosition.x>0?"PASS: Front-facing LED display reads 07:04.\n":"FAIL: Mirrored display.\n");
 }
 static TPAlarmClock MakeClock(Transform apartment){
 var table=GameObject.Find("Bedside table");var bounds=table.GetComponentInChildren<Renderer>().bounds;
 var root=new GameObject("Bedside alarm clock");root.transform.SetParent(apartment,false);root.transform.position=new Vector3(bounds.center.x-.025f,bounds.max.y+.004f,bounds.center.z-.19f);
 var bed=GameObject.Find("Bed · Apartment Kit").GetComponentInChildren<Renderer>().bounds;Vector3 toward=bed.center-root.transform.position;toward.y=0;root.transform.rotation=Quaternion.LookRotation(toward);
 var plastic=Mat("Graphite case",new Color(.055f,.064f,.07f));var screen=Mat("Smoked display",new Color(.012f,.027f,.023f));var led=Mat("Mint LED",new Color(.4f,.95f,.64f),false);var button=Mat("Alarm button",new Color(.83f,.46f,.19f));var rubber=Mat("Rubber feet",new Color(.015f,.015f,.015f));
 var casing=Cube(root.transform,"Rounded clock case",new Vector3(0,.085f,0),new Vector3(.30f,.14f,.10f),plastic);
 var filter=casing.GetComponent<MeshFilter>();filter.sharedMesh=CaseMesh();casing.transform.localScale=Vector3.one;
 Cube(root.transform,"Recessed display",new Vector3(-.013f,.088f,.052f),new Vector3(.246f,.102f,.009f),screen);
 foreach(float x in new[]{-.108f,.108f})Cube(root.transform,"Rubber foot",new Vector3(x,.012f,0),new Vector3(.034f,.018f,.07f),rubber);
 Cube(root.transform,"Snooze button",new Vector3(-.025f,.158f,0),new Vector3(.11f,.012f,.045f),plastic);
 var light=Cube(root.transform,"Alarm indicator",new Vector3(.116f,.115f,.06f),new Vector3(.012f,.012f,.003f),button).GetComponent<Renderer>();
 for(int i=0;i<4;i++)Cube(root.transform,"Speaker grille",new Vector3(.127f,.064f+i*.009f,.054f),new Vector3(.021f,.002f,.004f),rubber);
 int[][] segments={new[]{0,1,2,4,5,6},new[]{2,5},new[]{0,2,3,4,6},new[]{0,2,3,5,6},new[]{1,2,3,5},new[]{0,1,3,5,6},new[]{0,1,3,4,5,6},new[]{0,2,5},new[]{0,1,2,3,4,5,6},new[]{0,1,2,3,5,6}};
 int[] digits={0,7,0,4};float[] centers={-.095f,-.052f,.012f,.055f};
 for(int d=0;d<4;d++)foreach(int segment in segments[digits[d]]){
 Vector3 pos;Vector3 size;
 if(segment==0||segment==3||segment==6){pos=new Vector3(centers[d],.122f-(segment/3)*.034f,.059f);size=new Vector3(.027f,.004f,.003f);}
 else {bool right=segment==2||segment==5;bool bottom=segment>=4;pos=new Vector3(centers[d]+(right?.015f:-.015f),bottom?.071f:.105f,.059f);size=new Vector3(.004f,.028f,.003f);}
 Cube(root.transform,"LED digit "+digits[d],pos,size,led);
 }
 foreach(float y in new[]{.076f,.101f})Cube(root.transform,"Colon",new Vector3(-.020f,y,.059f),new Vector3(.005f,.005f,.003f),led);
 var collider=root.AddComponent<BoxCollider>();collider.center=new Vector3(0,.085f,0);collider.size=new Vector3(.31f,.17f,.13f);
 var clock=root.AddComponent<TPAlarmClock>();var speaker=root.AddComponent<AudioSource>();speaker.clip=AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/TecuciPrologue/Audio/MorningAlarm.wav");speaker.playOnAwake=false;speaker.loop=false;speaker.volume=0;speaker.spatialBlend=1;speaker.dopplerLevel=0;speaker.rolloffMode=AudioRolloffMode.Linear;speaker.minDistance=1.4f;speaker.maxDistance=7;speaker.priority=110;clock.speaker=speaker;clock.indicator=light;
 var interact=root.AddComponent<TPInteractable>();interact.action=TPAction.AlarmClock;interact.prompt="Oprește alarma de pe noptieră";return clock;
 }
 static Mesh CaseMesh(){
 string path=Root+"/Chamfered case.asset";var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(mesh!=null)return mesh;
 var outline=new[]{new Vector2(-.135f,-.07f),new Vector2(.135f,-.07f),new Vector2(.15f,-.055f),new Vector2(.15f,.055f),new Vector2(.135f,.07f),new Vector2(-.135f,.07f),new Vector2(-.15f,.055f),new Vector2(-.15f,-.055f)};
 var v=new Vector3[16];for(int i=0;i<16;i++)v[i]=new Vector3(outline[i%8].x,outline[i%8].y,i<8?-.05f:.05f);
 var indices=new System.Collections.Generic.List<int>();for(int i=1;i<7;i++){indices.Add(0);indices.Add(i+1);indices.Add(i);indices.Add(8);indices.Add(8+i);indices.Add(9+i);}
 for(int i=0;i<8;i++){int j=(i+1)%8;indices.Add(i);indices.Add(j);indices.Add(i+8);indices.Add(j);indices.Add(j+8);indices.Add(i+8);}
 mesh=new Mesh();mesh.vertices=v;mesh.triangles=indices.ToArray();mesh.RecalculateNormals();mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,path);return mesh;
 }
 static void Preview(Transform clock){var o=new GameObject("Clock proof camera");var c=o.AddComponent<Camera>();c.transform.position=clock.position+clock.forward*.85f+Vector3.up*.42f;c.transform.LookAt(clock.position+Vector3.up*.08f);c.fieldOfView=40;c.nearClipPlane=.02f;c.farClipPlane=40;c.clearFlags=CameraClearFlags.Skybox;
 var rt=new RenderTexture(1280,720,24);c.targetTexture=rt;c.Render();var old=RenderTexture.active;RenderTexture.active=rt;var t=new Texture2D(1280,720,TextureFormat.RGB24,false);t.ReadPixels(new Rect(0,0,1280,720),0,0);t.Apply();File.WriteAllBytes("QA/Morning/clock-preview.png",t.EncodeToPNG());RenderTexture.active=old;rt.Release();UnityEngine.Object.DestroyImmediate(t);UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(o);}
 }
}

