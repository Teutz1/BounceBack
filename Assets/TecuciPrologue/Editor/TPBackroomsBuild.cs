using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Rendering;
namespace TecuciPrologue.Editor {
 public static class TPBackroomsBuild {
 const string Pack="Assets/LoafbrrAssets/BackroomsLikeAssetRe";
 const string Generated="Assets/TecuciPrologue/Backrooms";
 static Transform root;static TPBackrooms level;static Dictionary<string,Material> materials;
 static Material wall,floor,ceiling,paper,steel,wood,led,green,tape;
 static readonly Vector2Int[] DocumentCells={new Vector2Int(10,2),new Vector2Int(18,3),new Vector2Int(2,10),new Vector2Int(17,11),new Vector2Int(10,18)};
 public static void Build(){
 if(EditorApplication.isPlayingOrWillChangePlaymode)throw new Exception("Stop Play first.");
 var story=UnityEngine.Object.FindAnyObjectByType<TPStory>();if(story==null)throw new Exception("Open TecuciPrologue first.");
 var scene=story.gameObject.scene;
 var authored=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).ToDictionary(t=>t,t=>t.localToWorldMatrix);
 Directory.CreateDirectory("Assets/TecuciPrologue/Backups");EditorSceneManager.SaveScene(scene,"Assets/TecuciPrologue/Backups/BeforeBackrooms_"+DateTime.Now.ToString("yyyyMMdd_HHmmss")+".unity",true);
 var prior=GameObject.Find("06 · Arhiva fără program");if(prior!=null)throw new Exception("The archive is already present; inspect it before rebuilding.");
 Directory.CreateDirectory(Generated);Directory.CreateDirectory("QA/Backrooms");AssetDatabase.Refresh();PrepareMaterials();
 root=new GameObject("06 · Arhiva fără program").transform;root.position=new Vector3(600,0,0);root.gameObject.layer=27;level=root.gameObject.AddComponent<TPBackrooms>();level.story=story;level.origin=root.position;level.width=21;level.cellSize=3;
 bool[,] cells=new bool[21,21];
 for(int roomZ=0;roomZ<3;roomZ++)for(int roomX=0;roomX<3;roomX++)for(int z=1+roomZ*7;z<=5+roomZ*7;z++)for(int x=1+roomX*7;x<=5+roomX*7;x++)cells[x,z]=true;
 foreach(int line in new[]{3,10,17})for(int i=1;i<=19;i++){cells[i,line]=true;cells[line,i]=true;}
 foreach(var p in new[]{new Vector2Int(10,3),new Vector2Int(17,3),new Vector2Int(3,10),new Vector2Int(10,10),new Vector2Int(17,10),new Vector2Int(10,17),new Vector2Int(17,17)})cells[p.x,p.y]=false;
 // Partitions break sight lines while each room keeps a walkable loop around them.
 foreach(var p in new[]{new Vector2Int(11,3),new Vector2Int(17,2),new Vector2Int(3,11),new Vector2Int(10,11),new Vector2Int(16,10),new Vector2Int(11,17),new Vector2Int(17,16)})cells[p.x,p.y]=false;
 var ids=new List<int>();var lights=new List<Light>();int walls=0;
 for(int z=0;z<21;z++)for(int x=0;x<21;x++)if(cells[x,z]){
 ids.Add(x+z*21);Vector3 p=level.Cell(x,z);
 Module("Floor/BR_Floor_3x3",p,0);
 Box("Acoustic ceiling",p+Vector3.up*3.12f,new Vector3(3,.24f,3),ceiling,true);
 foreach(var direction in new[]{Vector2Int.left,Vector2Int.right,Vector2Int.up,Vector2Int.down}){
 int nx=x+direction.x,nz=z+direction.y;if(nx>=0&&nx<21&&nz>=0&&nz<21&&cells[nx,nz])continue;
 Module("Wall/BR_Wall_A_3x3",p+new Vector3(direction.x*1.5f,0,direction.y*1.5f),direction.x!=0?90:0);walls++;
 }
 if(x%2==1&&z%2==1){
 Box("Fluorescent housing",p+Vector3.up*2.94f,new Vector3(.55f,.08f,1.45f),steel,false);
 Box("Diffused fluorescent tube",p+Vector3.up*2.89f,new Vector3(.42f,.025f,1.3f),led,false);
 }
 }
 level.walkCells=ids.ToArray();
 for(int rz=0;rz<3;rz++)for(int rx=0;rx<3;rx++){
 var p=level.Cell(3+rx*7,3+rz*7);lights.Add(LightAt("Ceiling circuit "+rx+"-"+rz,p+new Vector3(-2,2.65f,-2),new Color(1,.87f,.57f),1.05f,13));lights.Add(LightAt("Office spill",p+new Vector3(3,2.55f,3),new Color(.85f,.88f,.68f),.8f,11));
 }
 level.ceilingLights=lights.ToArray();
 level.arrival=Anchor("Backrooms wake / checkpoint",level.Cell(3,3)+Vector3.up*.03f,0);
 var shelters=new List<Transform>();foreach(var p in new[]{new Vector2Int(3,3),new Vector2Int(9,9),new Vector2Int(3,17)}){
 var position=level.Cell(p.x,p.y);shelters.Add(Anchor("Refugiu · lumină verde",position,0));
 var ring=GameObject.CreatePrimitive(PrimitiveType.Cylinder);ring.name="Worn green refuge marker";ring.transform.SetParent(root,true);ring.transform.position=position+Vector3.up*.006f;ring.transform.localScale=new Vector3(3,.005f,3);ring.GetComponent<Renderer>().sharedMaterial=green;UnityEngine.Object.DestroyImmediate(ring.GetComponent<Collider>());ring.layer=27;
 LightAt("Refuge indicator",position+Vector3.up*2.5f,new Color(.45f,1,.65f),.5f,4);
 }
 level.refuges=shelters.ToArray();
 var useTargets=new List<TPUseTarget>();var docs=new List<TPBackroomsDocument>();
 string[] titles={"COPIE CI","DOVADĂ DE EXISTENȚĂ","ADEVERINȚĂ DE ADEVERINȚĂ","DOSAR CU ȘINĂ","AVIZUL FINAL"};
 string[] jokes={"Fotografia trebuie să semene cu tine, nu invers.","Se confirmă: încă exiști. Pentru moment.","Adeverește că ai cerut o adeverință.","Șina există. Destinația, mai puțin.","Avizat favorabil. De cine, nu se știe."};
 for(int i=0;i<DocumentCells.Length;i++){
 var c=DocumentCells[i];Vector3[] offsets={new Vector3(0,0,.85f),new Vector3(-.85f,0,0),new Vector3(.85f,0,0),new Vector3(0,0,-.85f),new Vector3(0,0,-.85f)};Vector3 p=level.Cell(c.x,c.y)+offsets[i];Desk(p,offsets[i].x!=0?90:0);
 var document=Document("Act "+(i+1),p+Vector3.up*.97f,titles[i],"RAFAEL / DOSAR 0001\n\n"+jokes[i]+"\n\nSemnătură: ................");
 var item=document.gameObject.AddComponent<TPBackroomsDocument>();item.level=level;item.title=titles[i];item.comment=jokes[i];docs.Add(item);useTargets.Add(document.GetComponent<TPUseTarget>());
 var beacon=LightAt("Document task light",p+new Vector3(0,1.9f,-.3f),new Color(.73f,.86f,1),.35f,3.4f);
 beacon.transform.SetParent(document.transform,true);
 }
 level.documents=docs.ToArray();
 for(int rz=0;rz<3;rz++)for(int rx=0;rx<3;rx++){
 Vector3 p=level.Cell(1+rx*7,2+rz*7);Shelf(p+new Vector3(-.9f,0,0),90,rx+rz*3);
 if(rx!=0||rz!=0){Vector3 q=level.Cell(5+rx*7,4+rz*7);Prop("office chair",q+new Vector3(.75f,0,0),1,200+rz*35);}
 }
 var instructions=Notice("Instructions pinned at reception",level.Cell(1,3)+new Vector3(-1.35f,1.65f,0),270,"ARHIVA FĂRĂ PROGRAM","Dosarul tău a fost transferat.\n\nCaută cele 5 acte din birouri și du-le la liftul de serviciu.\n\nSHIFT: fugi. E: ia actul.\nLumina verde: refugiu. Aici nu intră.\nDacă auzi melodia cuiva, schimbă coridorul.\n\nDacă ești prins, actele rămân la tine.","Nu alergați pe hol. Decât dacă trebuie.");useTargets.Add(instructions.GetComponent<TPUseTarget>());
 Notice("Archive plan",level.Cell(3,1)+new Vector3(0,1.6f,-1.35f),180,"PLANUL ARHIVEI","SUS: copii / cantină\nMIJLOC: dovezi / verificări\nJOS: dosare / avize / lift\n\nBirourile comunică prin trei coridoare.\nDacă un drum e ocupat, există altul.","Orientarea pe plan este orientativă.");
 Vector3 lift=level.Cell(18,19)+new Vector3(0,0,1.23f);var liftRoot=new GameObject("Lift de serviciu · predă dosarul");liftRoot.transform.SetParent(root,true);liftRoot.transform.position=lift;liftRoot.layer=27;
 Box("Lift frame",lift+new Vector3(0,1.3f,0),new Vector3(2.65f,2.6f,.14f),steel,false);
 foreach(float side in new[]{-.61f,.61f})Box("Brushed elevator panel",lift+new Vector3(side,1.23f,-.09f),new Vector3(1.18f,2.38f,.07f),materials["Lift steel"],false);
 Box("Lift centre seam",lift+new Vector3(0,1.2f,-.14f),new Vector3(.022f,2.4f,.02f),steel,false);
 var hitbox=liftRoot.AddComponent<BoxCollider>();hitbox.center=new Vector3(0,1.25f,-.1f);hitbox.size=new Vector3(2.6f,2.5f,.22f);
 var exit=liftRoot.AddComponent<TPInteractable>();exit.action=TPAction.BackroomsExit;exit.prompt="Lift de serviciu · predă dosarul";level.exit=exit;var exitArea=liftRoot.AddComponent<TPUseTarget>();exitArea.interaction=exit;exitArea.localCenter=new Vector3(0,1.3f,-.2f);exitArea.aimRadius=.9f;exitArea.reach=3.35f;useTargets.Add(exitArea);
 Notice("Elevator notice",lift+new Vector3(0,2.68f,-.16f),0,"LIFT DE SERVICIU","ACCES CU DOSAR COMPLET","PENTRU ANGAJAȚI ȘI VIITORI ANGAJAȚI",false);
 level.useTargets=useTargets.ToArray();
 level.enemies=new[]{Enemy("pizza_astaastaasta","Pizza",level.Cell(17,5),new[]{level.Cell(17,5),level.Cell(10,7),level.Cell(12,10),level.Cell(17,12)},0,"Assets/MemeCast/pizza_astaastaasta/Proximity.wav"),Enemy("dorian_popa","Dorian",level.Cell(3,14),new[]{level.Cell(3,14),level.Cell(5,17),level.Cell(10,14),level.Cell(5,10)},2,"Assets/MemeCast/dorian_popa/Proximity.wav"),Enemy("xslayder","XSlayder",level.Cell(18,18),new[]{level.Cell(18,18),level.Cell(17,14),level.Cell(13,17),level.Cell(10,19)},4,"Assets/TecuciPrologue/Audio/XSlayderBackrooms.wav")};
 BuildEndingRoom();
 foreach(var t in root.GetComponentsInChildren<Transform>(true))t.gameObject.layer=27;
 CombineStaticGeometry();
 var legacy=GameObject.Find("05 · Backrooms arrival · story stops here");if(legacy!=null)legacy.SetActive(false);
 story.backrooms=level;story.backroomSpawn=level.arrival;EditorUtility.SetDirty(story);
 int moved=0;foreach(var pair in authored)if(pair.Key!=null){for(int i=0;i<16;i++)if(Mathf.Abs(pair.Value[i]-pair.Key.localToWorldMatrix[i])>.0001f){moved++;break;}}
 if(moved!=0)throw new Exception("Authored transforms unexpectedly moved: "+moved);
 AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
 File.WriteAllText("QA/Backrooms/build.txt","Walkable cells: "+ids.Count+"\nImported modular walls: "+walls+"\nDocuments: "+docs.Count+"\nPursuers: 3\nRefuges: 3\nAuthored transforms moved: "+moved+"\n");
 Preview("arrival",level.arrival.position+Vector3.up*1.62f,level.Cell(5,4)+Vector3.up*1.5f);Preview("corridor",level.Cell(10,6)+Vector3.up*1.62f,level.Cell(10,12)+Vector3.up*1.5f);
 }
 static void PrepareMaterials(){
 var modelImporter=AssetImporter.GetAtPath(Pack+"/FBX/BackroomsLikeAsset-RE.fbx") as ModelImporter;if(modelImporter!=null&&!modelImporter.isReadable){modelImporter.isReadable=true;modelImporter.SaveAndReimport();}
 materials=new Dictionary<string,Material>(StringComparer.OrdinalIgnoreCase);
 foreach(string name in new[]{"BRW_B","BRW_a","BRF_B","BRF_a","BRC_a","DWTrim_A","DWTrim_B","Surface_Concrete_A","Surface_Concrete_B","Surface_Concrete_C"}){
 string folder=name.StartsWith("DWTrim")?"DWTrim":name.StartsWith("Surface")?"Surface_Concrete_A":name.ToUpperInvariant();string dir=Pack+"/Textures/"+folder;
 string texture=Directory.GetFiles(dir,"*.png").FirstOrDefault(p=>p.IndexOf("Diffuse_1K",StringComparison.OrdinalIgnoreCase)>=0);
 if(name.StartsWith("DWTrim")){string suffix=name.Substring(name.Length-1);texture=Directory.GetFiles(dir,"*.png").FirstOrDefault(p=>p.EndsWith("Diffuse_1K_"+suffix+".png",StringComparison.OrdinalIgnoreCase));}
 if(name.StartsWith("Surface")){string suffix=name.Substring(name.Length-1);texture=Directory.GetFiles(dir,"*.png").FirstOrDefault(p=>p.EndsWith("Diffuse_1K_"+suffix+".png",StringComparison.OrdinalIgnoreCase));}
 var mat=MakeMat(name,new Color(.92f,.91f,.85f));if(texture!=null){var importer=AssetImporter.GetAtPath(texture.Replace('\\','/')) as TextureImporter;if(importer!=null){importer.maxTextureSize=1024;importer.mipmapEnabled=true;importer.textureCompression=TextureImporterCompression.Compressed;importer.SaveAndReimport();}mat.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(texture.Replace('\\','/'));}materials[name]=mat;
 }
 wall=materials["BRW_B"];floor=materials["BRF_B"];ceiling=materials["BRC_a"];
 paper=MakeMat("Uncoated forms",new Color(.9f,.88f,.72f));steel=MakeMat("Office steel",new Color(.16f,.18f,.16f));wood=MakeMat("Office laminate",new Color(.29f,.23f,.16f));led=MakeMat("Fluorescent diffuser",new Color(.95f,.94f,.7f),true);green=MakeMat("Refuge paint",new Color(.1f,.29f,.19f));tape=MakeMat("Yellowed tape",new Color(.6f,.53f,.27f));materials["Lift steel"]=MakeMat("Lift steel",new Color(.44f,.46f,.4f));
 var audio=AssetImporter.GetAtPath("Assets/TecuciPrologue/Audio/XSlayderBackrooms.wav") as AudioImporter;if(audio!=null){var sample=audio.defaultSampleSettings;sample.compressionFormat=AudioCompressionFormat.Vorbis;sample.quality=.45f;sample.loadType=AudioClipLoadType.CompressedInMemory;sample.preloadAudioData=true;audio.defaultSampleSettings=sample;audio.forceToMono=true;audio.SaveAndReimport();}
 }
 static Material MakeMat(string name,Color color,bool unlit=false){string path=Generated+"/"+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(m==null){m=new Material(Shader.Find(unlit?"Unlit/Color":"Standard"));AssetDatabase.CreateAsset(m,path);}m.color=color;m.enableInstancing=true;if(!unlit){m.SetFloat("_Glossiness",.08f);m.SetFloat("_Metallic",0);}return m;}
 static GameObject Box(string name,Vector3 p,Vector3 size,Material m,bool collision){var o=GameObject.CreatePrimitive(PrimitiveType.Cube);o.name=name;o.transform.SetParent(root,true);o.transform.position=p;o.transform.localScale=size;o.GetComponent<Renderer>().sharedMaterial=m;o.layer=27;o.isStatic=true;if(!collision)UnityEngine.Object.DestroyImmediate(o.GetComponent<Collider>());return o;}
 static Transform Anchor(string name,Vector3 p,float yaw){var t=new GameObject(name).transform;t.SetParent(root,true);t.SetPositionAndRotation(p,Quaternion.Euler(0,yaw,0));return t;}
 static Light LightAt(string name,Vector3 p,Color color,float strength,float range){var t=Anchor(name,p,0);var l=t.gameObject.AddComponent<Light>();l.type=LightType.Point;l.intensity=strength;l.range=range;l.color=color;l.shadows=LightShadows.None;l.cullingMask=1<<27;return l;}
 static GameObject Module(string relative,Vector3 p,float yaw){var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(Pack+"/prefab/"+relative+".prefab");var o=(GameObject)PrefabUtility.InstantiatePrefab(prefab);o.transform.SetParent(root,true);o.transform.SetPositionAndRotation(p,Quaternion.Euler(0,yaw,0));
 foreach(var r in o.GetComponentsInChildren<Renderer>()){r.sharedMaterials=r.sharedMaterials.Select(m=>m!=null&&materials.TryGetValue(m.name,out var fixedMat)?fixedMat:wall).ToArray();}
 foreach(var c in o.GetComponentsInChildren<Collider>())UnityEngine.Object.DestroyImmediate(c);
 var box=o.AddComponent<BoxCollider>();if(relative.StartsWith("Wall")){box.center=new Vector3(0,1.5f,0);box.size=new Vector3(3,3,.25f);}else{box.center=Vector3.down*.125f;box.size=new Vector3(3,.25f,3);}
 foreach(var t in o.GetComponentsInChildren<Transform>()){t.gameObject.layer=27;t.gameObject.isStatic=true;}return o;}
 static void Desk(Vector3 p,float yaw=0){int before=root.childCount;Box("Municipal desk",p+Vector3.up*.9f,new Vector3(1.5f,.12f,.82f),wood,true);foreach(float x in new[]{-.62f,.62f})foreach(float z in new[]{-.28f,.28f})Box("Desk leg",p+new Vector3(x,.43f,z),new Vector3(.07f,.86f,.07f),steel,false);
 for(int i=0;i<3;i++)Box("Unprocessed paperwork",p+new Vector3(.5f,.98f+i*.017f,.12f),new Vector3(.3f,.015f,.36f),paper,false);var children=root.Cast<Transform>().Skip(before).ToArray();var desk=Anchor("Office writing desk",p,0);foreach(var child in children)child.SetParent(desk,true);desk.rotation=Quaternion.Euler(0,yaw,0);}
 static void Shelf(Vector3 p,float yaw,int seed){
 var shelf=new GameObject("Archive shelves").transform;shelf.SetParent(root,true);shelf.SetPositionAndRotation(p,Quaternion.Euler(0,yaw,0));
 foreach(float y in new[]{.15f,.7f,1.25f,1.8f}){var board=Box("Archive shelf",Vector3.zero,new Vector3(1.6f,.06f,.48f),steel,false);board.transform.SetParent(shelf,false);board.transform.localPosition=new Vector3(0,y,0);
 for(int i=0;i<6;i++){var folder=Box("Filed folder",Vector3.zero,new Vector3(.14f,.34f,.27f),i%3==0?paper:wood,false);folder.transform.SetParent(shelf,false);folder.transform.localPosition=new Vector3(-.63f+i*.24f,y+.2f,.025f);}}
 foreach(float x in new[]{-.8f,.8f}){var support=Box("Shelf support",Vector3.zero,new Vector3(.055f,1.94f,.5f),steel,false);support.transform.SetParent(shelf,false);support.transform.localPosition=new Vector3(x,.97f,0);}var box=shelf.gameObject.AddComponent<BoxCollider>();box.center=Vector3.up*.97f;box.size=new Vector3(1.67f,1.94f,.52f);
 }
 static GameObject Prop(string name,Vector3 p,float height,float yaw){string path=AssetDatabase.FindAssets(name+" t:Prefab").Select(AssetDatabase.GUIDToAssetPath).FirstOrDefault(s=>Path.GetFileNameWithoutExtension(s)==name);if(path==null)return null;
 var o=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path));var renderers=o.GetComponentsInChildren<Renderer>();var b=renderers[0].bounds;foreach(var r in renderers)b.Encapsulate(r.bounds);o.transform.localScale*=height/Mathf.Max(.01f,b.size.y);b=renderers[0].bounds;foreach(var r in renderers)b.Encapsulate(r.bounds);o.transform.position-=new Vector3(b.center.x,b.min.y,b.center.z);var wrapper=Anchor("Office chair",p,yaw);o.transform.SetParent(wrapper,false);
 foreach(var a in o.GetComponentsInChildren<Animator>())a.enabled=false;foreach(var script in o.GetComponentsInChildren<MonoBehaviour>())if(script!=null)script.enabled=false;foreach(var c in o.GetComponentsInChildren<Collider>())UnityEngine.Object.DestroyImmediate(c);return o;}
 static TPInteractable Document(string name,Vector3 p,string title,string body){var t=Anchor(name,p,0);t.rotation=Quaternion.Euler(90,0,-5);var sheet=Box("Collectible paper",Vector3.zero,new Vector3(.54f,.74f,.014f),paper,false);sheet.transform.SetParent(t,false);sheet.transform.localPosition=Vector3.zero;
 var collider=t.gameObject.AddComponent<BoxCollider>();collider.size=new Vector3(.54f,.74f,.035f);Print(t,title,body,"DOSAR 0001 / ORIGINAL",.54f,.74f);
 var use=t.gameObject.AddComponent<TPInteractable>();use.action=TPAction.BackroomsDocument;use.prompt="Ia actul · "+title;var area=t.gameObject.AddComponent<TPUseTarget>();area.interaction=use;area.localCenter=new Vector3(0,0,-.035f);area.aimRadius=.6f;area.reach=3.35f;return use;}
 static TPInteractable Notice(string name,Vector3 p,float yaw,string title,string body,string footer,bool readable=true){var t=Anchor(name,p,yaw);var card=Box("Pinned office notice",Vector3.zero,new Vector3(1.05f,.8f,.012f),paper,false);card.transform.SetParent(t,false);card.transform.localPosition=Vector3.zero;
 foreach(float x in new[]{-.4f,.4f}){var strip=Box("Tape",Vector3.zero,new Vector3(.2f,.07f,.008f),tape,false);strip.transform.SetParent(t,false);strip.transform.localPosition=new Vector3(x,.37f,-.012f);strip.transform.localRotation=Quaternion.Euler(0,0,x*17);}
 Print(t,title,body,footer,1.05f,.8f);if(!readable)return null;
 var data=t.gameObject.AddComponent<TPNotice>();data.heading=title;data.body=body;data.footer=footer;data.pageSize=new Vector2(1.05f,.8f);
 var box=t.gameObject.AddComponent<BoxCollider>();box.size=new Vector3(1.05f,.8f,.03f);var use=t.gameObject.AddComponent<TPInteractable>();use.action=TPAction.ReadNotice;use.prompt="Citește nota · "+title;var area=t.gameObject.AddComponent<TPUseTarget>();area.interaction=use;area.aimRadius=.7f;area.reach=3.35f;return use;}
 static void Print(Transform parent,string title,string body,string footer,float width,float height){var o=new GameObject("Printed page",typeof(RectTransform),typeof(Canvas));o.transform.SetParent(parent,false);var canvas=o.GetComponent<Canvas>();canvas.renderMode=RenderMode.WorldSpace;var r=o.GetComponent<RectTransform>();r.sizeDelta=new Vector2(width*1000,height*1000);r.localScale=Vector3.one*.001f;r.localPosition=new Vector3(0,0,-.012f);
 PageText(o.transform,"Heading",title,new Vector2(35,-30),new Vector2(width*1000-70,95),36,true);PageText(o.transform,"Body",body,new Vector2(35,-135),new Vector2(width*1000-70,height*1000-235),24,false);PageText(o.transform,"Footer",footer,new Vector2(35,-height*1000+75),new Vector2(width*1000-70,60),18,false);}
 static void PageText(Transform p,string name,string content,Vector2 pos,Vector2 size,int fontSize,bool bold){var o=new GameObject(name,typeof(RectTransform),typeof(Text));o.transform.SetParent(p,false);var r=o.GetComponent<RectTransform>();r.anchorMin=r.anchorMax=new Vector2(0,1);r.pivot=new Vector2(0,1);r.anchoredPosition=pos;r.sizeDelta=size;var text=o.GetComponent<Text>();text.font=TPText.Font;text.text=content;text.fontSize=fontSize;text.fontStyle=bold?FontStyle.Bold:FontStyle.Normal;text.color=new Color(.065f,.06f,.045f);text.raycastTarget=false;text.verticalOverflow=VerticalWrapMode.Truncate;}
 static TPBackroomsEnemy Enemy(string name,string label,Vector3 p,Vector3[] route,int unlock,string song){var t=Anchor("Urmăritor · "+label,p+Vector3.up*.03f,180);var e=t.gameObject.AddComponent<TPBackroomsEnemy>();e.level=level;e.displayName=label;e.home=t.position;e.patrol=route;e.unlockDocuments=unlock;
 var model=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/TecuciPrologue/MemeCast/"+name+".prefab"));model.transform.SetParent(t,false);model.GetComponent<TPMemeMotion>().pursuer=e;
 var source=t.gameObject.AddComponent<AudioSource>();source.playOnAwake=false;source.loop=true;source.spatialBlend=1;source.minDistance=3;source.maxDistance=25;source.rolloffMode=AudioRolloffMode.Linear;source.dopplerLevel=0;source.volume=0;source.clip=AssetDatabase.LoadAssetAtPath<AudioClip>(song);e.song=source;return e;}
 static void BuildEndingRoom(){
 Vector3 c=root.position+new Vector3(84,0,84);Box("Contract office floor",c+Vector3.down*.12f,new Vector3(10,.24f,10),floor,true);Box("Contract office ceiling",c+Vector3.up*3.12f,new Vector3(10,.24f,10),ceiling,true);
 foreach(var p in new[]{new Vector3(-5,1.5f,0),new Vector3(5,1.5f,0),new Vector3(0,1.5f,-5),new Vector3(0,1.5f,5)})Box("Office boundary",c+p,p.x!=0?new Vector3(.25f,3,10):new Vector3(10,3,.25f),wall,true);
 LightAt("Your new workplace",c+new Vector3(0,2.6f,1),new Color(.8f,.9f,.8f),1.7f,12);Desk(c+new Vector3(0,0,1.5f));Notice("Employment confirmation",c+new Vector3(0,2.1f,4.84f),0,"BINE AI VENIT, RAFAEL","POST APROBAT: ARHIVAR\nDURATĂ: NEDETERMINATĂ","Începi de ieri. Nu pleci mâine.",false);
 var document=Document("Contract signed by the archive",c+new Vector3(0,.97f,1.5f),"CONTRACT DE MUNCĂ","Nume: Rafael\nFuncție: arhivar\nLoc de muncă: AICI\n\nData începerii: IERI");UnityEngine.Object.DestroyImmediate(document.GetComponent<TPUseTarget>());UnityEngine.Object.DestroyImmediate(document);
 var clerkRoot=Anchor("XSlayder · final recruitment",c+new Vector3(0,0,2.8f),180);var model=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/TecuciPrologue/MemeCast/xslayder.prefab"));model.transform.SetParent(clerkRoot,false);var clerk=clerkRoot.gameObject.AddComponent<TPClerk>();model.GetComponent<TPMemeMotion>().clerk=clerk;
 level.endingSpawn=Anchor("Employment ending camera",c+new Vector3(0,.03f,-1.5f),0);
 }
 static void CombineStaticGeometry(){
 var groups=new Dictionary<string,List<CombineInstance>>();var mats=new Dictionary<string,Material>();var sources=new HashSet<MeshRenderer>();
 foreach(var filter in root.GetComponentsInChildren<MeshFilter>()){
 var renderer=filter.GetComponent<MeshRenderer>();if(renderer==null||!renderer.enabled||filter.sharedMesh==null||!filter.sharedMesh.isReadable||filter.GetComponentInParent<TPInteractable>()!=null||filter.GetComponentInParent<TPBackroomsEnemy>()!=null||filter.GetComponentInParent<TPMemeMotion>()!=null||filter.name=="Refuge indicator")continue;
 if(filter.name=="Collectible paper"||filter.GetComponentInParent<TPClerk>()!=null)continue;
 int sectorX=Mathf.FloorToInt((filter.transform.position.x-root.position.x)/21),sectorZ=Mathf.FloorToInt((filter.transform.position.z-root.position.z)/21);
 for(int s=0;s<filter.sharedMesh.subMeshCount;s++){var m=renderer.sharedMaterials[Mathf.Min(s,renderer.sharedMaterials.Length-1)];if(m==null)continue;string key=sectorX+"_"+sectorZ+"_"+m.name;if(!groups.ContainsKey(key)){groups[key]=new List<CombineInstance>();mats[key]=m;}groups[key].Add(new CombineInstance{mesh=filter.sharedMesh,subMeshIndex=s,transform=root.worldToLocalMatrix*filter.transform.localToWorldMatrix});}
 sources.Add(renderer);
 }
 foreach(var entry in groups){var mesh=new Mesh();mesh.indexFormat=IndexFormat.UInt32;mesh.CombineMeshes(entry.Value.ToArray(),true,true);mesh.RecalculateBounds();string path=Generated+"/Combined_"+entry.Key.Replace('/','_')+".asset";AssetDatabase.CreateAsset(mesh,path);var o=new GameObject("Batched surfaces "+entry.Key,typeof(MeshFilter),typeof(MeshRenderer));o.transform.SetParent(root,false);o.GetComponent<MeshFilter>().sharedMesh=mesh;o.GetComponent<MeshRenderer>().sharedMaterial=mats[entry.Key];o.layer=27;o.isStatic=true;}
 foreach(var r in sources)r.enabled=false;
 }
 static void Preview(string name,Vector3 position,Vector3 target){var go=new GameObject("Archive proof camera");var c=go.AddComponent<Camera>();c.transform.position=position;c.transform.LookAt(target);c.clearFlags=CameraClearFlags.SolidColor;c.backgroundColor=new Color(.12f,.11f,.06f);c.nearClipPlane=.05f;c.farClipPlane=75;c.cullingMask=1<<27;var rt=new RenderTexture(1280,720,24);c.targetTexture=rt;c.Render();var old=RenderTexture.active;RenderTexture.active=rt;var t=new Texture2D(1280,720,TextureFormat.RGB24,false);t.ReadPixels(new Rect(0,0,1280,720),0,0);t.Apply();File.WriteAllBytes("QA/Backrooms/"+name+".png",t.EncodeToPNG());RenderTexture.active=old;rt.Release();UnityEngine.Object.DestroyImmediate(t);UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(go);}
 public static void Inspect(){
 Directory.CreateDirectory("QA/Backrooms");var text=new StringBuilder();
 foreach(string relative in new[]{"Wall/BR_Wall_A_3x3","Floor/BR_Floor_3x3","Ceiling/BR_Ceiling_3x3","DoorWindow/Door_A_Grp","Level/TstLevel"}){
 string path=Pack+"/prefab/"+relative+".prefab";var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(path);if(prefab==null){text.AppendLine("MISSING "+path);continue;}
 var o=UnityEngine.Object.Instantiate(prefab);text.AppendLine(path);
 foreach(var r in o.GetComponentsInChildren<Renderer>()){text.AppendLine(r.name+" "+r.bounds.ToString("F3")+" mats="+string.Join(",",r.sharedMaterials.Select(m=>m==null?"NONE":m.name+" shader="+m.shader.name+" tex="+AssetDatabase.GetAssetPath(m.mainTexture))));}
 text.AppendLine("Colliders "+o.GetComponentsInChildren<Collider>().Length);UnityEngine.Object.DestroyImmediate(o);
 }
 foreach(var d in Directory.GetDirectories(Pack+"/prefab")){text.AppendLine(Path.GetFileName(d)+": "+string.Join(",",Directory.GetFiles(d,"*.prefab").Select(Path.GetFileNameWithoutExtension)));}
 File.WriteAllText("QA/Backrooms/assets.txt",text.ToString());
 }
 }
}
