using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace TecuciPrologue.Editor {
 public static class TPMemePass {
 public const string Root="Assets/MemeCast";
 const string Generated="Assets/TecuciPrologue/MemeCast";
 public static string[] Names={"nicusor_dan","pizza_astaastaasta","tzanca","puya","mogosu","michael_jackson","martin_leonardo","dorian_popa","dani_mocanu","xslayder"};
 public static string ModelPath(string name){return Directory.GetFiles(Root+"/"+name,"*",SearchOption.AllDirectories).First(p=>p.EndsWith(".fbx",StringComparison.OrdinalIgnoreCase)||p.EndsWith(".obj",StringComparison.OrdinalIgnoreCase)).Replace('\\','/');}
 public static void Inspect(){
 Directory.CreateDirectory("QA/MemeCast");var report=new StringBuilder();
 foreach(string name in Names){
 string path=ModelPath(name);var importer=(ModelImporter)AssetImporter.GetAtPath(path);
 importer.isReadable=true;importer.importCameras=false;importer.importLights=false;importer.SaveAndReimport();
 string textures=Root+"/"+name+"/ExtractedTextures";Directory.CreateDirectory(textures);importer.ExtractTextures(textures);AssetDatabase.Refresh();
 importer.SaveAndReimport();var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(path);
 report.AppendLine("MODEL "+name+" "+path);
 foreach(var f in prefab.GetComponentsInChildren<MeshFilter>(true))report.AppendLine("MESH "+f.name+" vertices="+f.sharedMesh.vertexCount+" triangles="+f.sharedMesh.triangles.Length/3+" bounds="+f.sharedMesh.bounds);
 foreach(var r in prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true))report.AppendLine("SKIN "+r.name+" vertices="+r.sharedMesh.vertexCount+" bones="+r.bones.Length+" bounds="+r.sharedMesh.bounds);
 report.AppendLine("BONES "+string.Join(",",prefab.GetComponentsInChildren<Transform>(true).Select(t=>t.name).Take(80)));
 foreach(var r in prefab.GetComponentsInChildren<Renderer>(true))foreach(var m in r.sharedMaterials)if(m!=null)report.AppendLine("MAT "+m.name+" shader="+m.shader.name+" tex="+(m.mainTexture==null?"NONE":AssetDatabase.GetAssetPath(m.mainTexture)));
 foreach(var c in AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>())report.AppendLine("CLIP "+c.name+" "+c.length);
 }
 File.WriteAllText("QA/MemeCast/import-report.txt",report.ToString());
 RenderSheet(0);RenderSheet(5);
 }
 public static void Prepare(){
 Directory.CreateDirectory(Generated);Directory.CreateDirectory("QA/MemeCast");
 foreach(string path in Directory.GetFiles(Root,"*",SearchOption.AllDirectories).Where(p=>p.EndsWith(".png")||p.EndsWith(".jpg")||p.EndsWith(".jpeg"))){
 var importer=AssetImporter.GetAtPath(path.Replace('\\','/')) as TextureImporter;if(importer==null)continue;
 importer.maxTextureSize=1024;importer.textureCompression=TextureImporterCompression.Compressed;importer.compressionQuality=70;importer.mipmapEnabled=true;
 if(path.Contains("_normal"))importer.textureType=TextureImporterType.NormalMap;
 importer.SaveAndReimport();
 }
 foreach(string path in Directory.GetFiles(Root,"*.wav",SearchOption.AllDirectories)){
 var importer=AssetImporter.GetAtPath(path.Replace('\\','/')) as AudioImporter;if(importer==null)continue;
 var settings=importer.defaultSampleSettings;settings.compressionFormat=AudioCompressionFormat.Vorbis;settings.quality=.5f;settings.loadType=AudioClipLoadType.CompressedInMemory;settings.preloadAudioData=true;importer.defaultSampleSettings=settings;importer.forceToMono=!path.EndsWith("Primarie.wav");importer.SaveAndReimport();
 }
 var report=new StringBuilder();foreach(string name in Names)BuildCharacter(name,report);AssetDatabase.SaveAssets();File.WriteAllText("QA/MemeCast/prepared-report.txt",report.ToString());RenderSheet(0,true);RenderSheet(5,true);
 }
 static Transform Bone(Transform parent,string name,Vector3 position){var t=new GameObject(name).transform;t.SetParent(parent,false);t.position=position;return t;}
 static void BuildCharacter(string name,StringBuilder report){
 var source=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath(name)));source.transform.position=Vector3.zero;GameObject root=null;
 try {
 var bounds=new Bounds();bool first=true;foreach(var r in source.GetComponentsInChildren<Renderer>(true)){if(first){bounds=r.bounds;first=false;}else bounds.Encapsulate(r.bounds);}
 bool pizza=name=="pizza_astaastaasta";float scale=(pizza?.98f:1.78f)/bounds.size.y;
 var fit=Matrix4x4.TRS(new Vector3(-bounds.center.x*scale,-bounds.min.y*scale+(pizza?.8f:0),-bounds.center.z*scale),Quaternion.identity,Vector3.one*scale);
 root=new GameObject(name);var motion=root.AddComponent<TPMemeMotion>();
 var pelvis=Bone(root.transform,"Pelvis",new Vector3(0,.88f,0));var spine=Bone(pelvis,"Spine",new Vector3(0,1.06f,0));var head=Bone(spine,"Head",new Vector3(0,1.5f,0));
 var lt=Bone(pelvis,"Left thigh",new Vector3(-.15f,.85f,0));var rt=Bone(pelvis,"Right thigh",new Vector3(.15f,.85f,0));var lc=Bone(lt,"Left calf",new Vector3(-.15f,.46f,0));var rc=Bone(rt,"Right calf",new Vector3(.15f,.46f,0));
 var la=Bone(spine,"Left shoulder",new Vector3(-.28f,1.42f,0));var ra=Bone(spine,"Right shoulder",new Vector3(.28f,1.42f,0));var lf=Bone(la,"Left elbow",new Vector3(-.34f,1.13f,0));var rf=Bone(ra,"Right elbow",new Vector3(.34f,1.13f,0));
 var bones=new[]{pelvis,spine,head,lt,rt,lc,rc,la,ra,lf,rf};
 motion.pelvis=pelvis;motion.spine=spine;motion.head=head;motion.leftThigh=lt;motion.rightThigh=rt;motion.leftCalf=lc;motion.rightCalf=rc;motion.leftArm=la;motion.rightArm=ra;motion.leftForearm=lf;motion.rightForearm=rf;
 int count=0,total=0;
 foreach(var filter in source.GetComponentsInChildren<MeshFilter>(true)){
 if(name=="michael_jackson")report.AppendLine(filter.name+": "+string.Join("; ",filter.GetComponent<Renderer>().sharedMaterials.Select(m=>m.name+" "+m.color)));
 var original=filter.sharedMesh;if(original==null)continue;var matrix=fit*filter.transform.localToWorldMatrix;
 var mesh=new Mesh();mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;var vertices=original.vertices;var normals=original.normals;
 for(int i=0;i<vertices.Length;i++){vertices[i]=matrix.MultiplyPoint3x4(vertices[i]);if(i<normals.Length)normals[i]=matrix.MultiplyVector(normals[i]).normalized;}
 mesh.vertices=vertices;mesh.normals=normals;mesh.uv=original.uv;mesh.subMeshCount=original.subMeshCount;
 for(int s=0;s<original.subMeshCount;s++){
 var indices=original.GetTriangles(s);
 if(pizza){var clipped=new List<int>();for(int j=0;j<indices.Length;j+=3)if(vertices[indices[j]].y>.91f && vertices[indices[j+1]].y>.91f && vertices[indices[j+2]].y>.91f){clipped.Add(indices[j]);clipped.Add(indices[j+1]);clipped.Add(indices[j+2]);}indices=clipped.ToArray();}
 mesh.SetTriangles(indices,s);
 }
 mesh.RecalculateBounds();
 if(mesh.triangles.Length/3>100000){var originalMesh=mesh;float cell=.006f;for(int step=0;step<6;step++){
 var reduced=Cluster(originalMesh,cell);if(mesh!=originalMesh)UnityEngine.Object.DestroyImmediate(mesh);mesh=reduced;if(mesh.triangles.Length/3<40000)break;cell*=1.6f;
 }UnityEngine.Object.DestroyImmediate(originalMesh);}
 var mats=filter.GetComponent<Renderer>().sharedMaterials.Select(m=>MakeMaterial(name,m,filter.name)).ToArray();
 total+=mesh.triangles.Length/3;Skin(root,mesh,bones,mats,name+"-"+count++);
 }
 if(pizza){
 var pants=MakeSolid("Pizza trousers",new Color(.10f,.12f,.17f));var shoe=MakeSolid("Pizza shoes",new Color(.035f,.035f,.04f));
 foreach(float x in new[]{-.16f,.16f}){
 CapsulePart(root,bones,new Vector3(x,.49f,0),new Vector3(.26f,.94f,.29f),pants,name+"-trouser-"+x);
 CapsulePart(root,bones,new Vector3(x,.09f,.08f),new Vector3(.28f,.18f,.46f),shoe,name+"-shoe-"+x);
 }
 CapsulePart(root,bones,new Vector3(0,.88f,0),new Vector3(.57f,.28f,.35f),pants,name+"-waist");
 }
 PrefabUtility.SaveAsPrefabAsset(root,Generated+"/"+name+".prefab");report.AppendLine(name+": "+total+" triangles, "+count+" source meshes, 11 procedural bones");
 } finally {if(root!=null)UnityEngine.Object.DestroyImmediate(root);UnityEngine.Object.DestroyImmediate(source);}
 }
 static Material MakeSolid(string name,Color color){string path=Generated+"/"+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(m==null){m=new Material(Shader.Find("Standard"));AssetDatabase.CreateAsset(m,path);}m.color=color;m.SetFloat("_Glossiness",.1f);return m;}
 static Material MakeMaterial(string name,Material source,string part){
 string materialName=source==null?"Default":source.name;string path=Generated+"/"+name+"-"+materialName.Replace('/','_')+".mat";
 var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(m==null){m=source!=null?new Material(source):new Material(Shader.Find("Standard"));AssetDatabase.CreateAsset(m,path);}
 else if(source!=null)EditorUtility.CopySerialized(source,m);
 m.shader=Shader.Find("Standard");m.SetFloat("_Glossiness",.13f);m.SetFloat("_Metallic",0);m.SetFloat("_SpecularHighlights",0);
 string folder=Root+"/"+name+(name=="xslayder"?"/XSlayder_Unity":"/ExtractedTextures");
 string texture=folder+"/texture_pbr_20250901.png";
 if(name=="xslayder" && materialName=="NewSleeves")texture=folder+"/jacket_sleeves.png";
 if(name=="xslayder" && materialName=="NewHands")texture=folder+"/skin_hands.png";
 var diffuse=AssetDatabase.LoadAssetAtPath<Texture2D>(texture);if(diffuse!=null){m.mainTexture=diffuse;m.color=Color.white;}
 var normal=AssetDatabase.LoadAssetAtPath<Texture2D>(folder+"/texture_pbr_20250901_normal.png");
 if(normal!=null && materialName!="NewSleeves" && materialName!="NewHands"){m.SetTexture("_BumpMap",normal);m.SetFloat("_BumpScale",.35f);m.EnableKeyword("_NORMALMAP");}
 if(name=="michael_jackson"){
 if(part.StartsWith("FBHead.001")){m.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(Root+"/michael_jackson/textures/Image_3.jpg");m.color=Color.white;}
 else if(part.StartsWith("Bézier"))m.color=new Color(.025f,.02f,.02f);
 else if(materialName.Contains("red_jacket") || materialName=="mj_jacket")m.color=new Color(.55f,.025f,.02f);
 else if(materialName=="Eye_r")m.color=Color.white;
 else if(part.StartsWith("FBHead"))m.color=new Color(.68f,.43f,.31f);
 else if(materialName=="Material.018")m.color=new Color(.025f,.02f,.02f);
 }
 EditorUtility.SetDirty(m);return m;
 }
 static void CapsulePart(GameObject root,Transform[] bones,Vector3 center,Vector3 scale,Material mat,string name){
 var temp=GameObject.CreatePrimitive(PrimitiveType.Capsule);var input=temp.GetComponent<MeshFilter>().sharedMesh;var mesh=UnityEngine.Object.Instantiate(input);var v=mesh.vertices;var n=mesh.normals;
 for(int i=0;i<v.Length;i++){v[i]=Vector3.Scale(v[i],new Vector3(scale.x,scale.y*.5f,scale.z))+center;n[i]=n[i].normalized;}mesh.vertices=v;mesh.normals=n;mesh.RecalculateBounds();Skin(root,mesh,bones,new[]{mat},name);UnityEngine.Object.DestroyImmediate(temp);
 }
 static void Skin(GameObject root,Mesh mesh,Transform[] bones,Material[] mats,string name){
 var weights=new BoneWeight[mesh.vertexCount];var v=mesh.vertices;
 for(int i=0;i<v.Length;i++){
 Vector3 p=v[i];int a=0,b=1;float mix=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.82f,1.05f,p.y));
 if(p.y>1.45f){a=1;b=2;mix=Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.45f,1.6f,p.y));}
 else if(Mathf.Abs(p.x)>.3f && p.y>.63f){a=p.x<0?7:8;b=p.x<0?9:10;mix=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.05f,1.22f,p.y));}
 else if(p.y<.88f){a=p.x<0?3:4;b=p.x<0?5:6;mix=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.35f,.6f,p.y));}
 weights[i]=new BoneWeight{boneIndex0=a,boneIndex1=b,weight0=1-mix,weight1=mix};
 }
 mesh.boneWeights=weights;mesh.bindposes=bones.Select(t=>t.worldToLocalMatrix*root.transform.localToWorldMatrix).ToArray();mesh.name=name;mesh.RecalculateBounds();mesh.RecalculateTangents();
 string path=Generated+"/"+name+".asset";var existing=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(existing!=null){EditorUtility.CopySerialized(mesh,existing);UnityEngine.Object.DestroyImmediate(mesh);mesh=existing;}else AssetDatabase.CreateAsset(mesh,path);
 var visual=new GameObject(name);visual.transform.SetParent(root.transform,false);var renderer=visual.AddComponent<SkinnedMeshRenderer>();renderer.sharedMesh=mesh;renderer.sharedMaterials=mats;renderer.bones=bones;renderer.rootBone=bones[0];renderer.localBounds=new Bounds(new Vector3(0,.02f,0),new Vector3(2,2.3f,2));renderer.quality=SkinQuality.Bone2;
 }
 static Mesh Cluster(Mesh source,float cell){
 var verts=source.vertices;var normals=source.normals;var uv=source.uv;var map=new Dictionary<Vector3Int,int>();var positions=new List<Vector3>();var ns=new List<Vector3>();var us=new List<Vector2>();var counts=new List<int>();var remap=new int[verts.Length];
 for(int i=0;i<verts.Length;i++){
 var p=verts[i];var key=new Vector3Int(Mathf.RoundToInt(p.x/cell),Mathf.RoundToInt(p.y/cell),Mathf.RoundToInt(p.z/cell));
 if(!map.TryGetValue(key,out int index)){index=positions.Count;map.Add(key,index);positions.Add(Vector3.zero);ns.Add(Vector3.zero);us.Add(Vector2.zero);counts.Add(0);}
 remap[i]=index;positions[index]+=p;ns[index]+=normals.Length>i?normals[i]:Vector3.up;us[index]+=uv.Length>i?uv[i]:Vector2.zero;counts[index]++;
 }
 for(int i=0;i<positions.Count;i++){positions[i]/=counts[i];ns[i]=ns[i].normalized;us[i]/=counts[i];}
 var mesh=new Mesh();mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;mesh.SetVertices(positions);mesh.SetNormals(ns);mesh.SetUVs(0,us);mesh.subMeshCount=source.subMeshCount;
 for(int sub=0;sub<source.subMeshCount;sub++){var triangles=source.GetTriangles(sub);var output=new List<int>();for(int i=0;i<triangles.Length;i+=3){int a=remap[triangles[i]],b=remap[triangles[i+1]],c=remap[triangles[i+2]];if(a==b||a==c||b==c)continue;output.Add(a);output.Add(b);output.Add(c);}mesh.SetTriangles(output,sub);}
 mesh.RecalculateBounds();return mesh;
 }
 public static void Apply(){
 if(EditorApplication.isPlayingOrWillChangePlaymode)throw new Exception("Stop Play before applying the cast.");
 var story=UnityEngine.Object.FindFirstObjectByType<TPStory>();if(story==null)throw new Exception("Open TecuciPrologue first.");
 var scene=story.gameObject.scene;var positions=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).ToDictionary(t=>t,t=>t.position);
 Directory.CreateDirectory("Assets/TecuciPrologue/Backups");EditorSceneManager.SaveScene(scene,"Assets/TecuciPrologue/Backups/BeforeMemeCast_"+DateTime.Now.ToString("yyyyMMdd_HHmmss")+".unity",true);
 var walkers=UnityEngine.Object.FindObjectsByType<TPPedestrian>(FindObjectsSortMode.None).OrderBy(p=>p.name).ToArray();
 // A shuffled roster guarantees that every supplied street character is represented.
 var order=Enumerable.Range(0,9).ToArray();var random=new System.Random(4729);for(int i=8;i>0;i--){int j=random.Next(i+1);int swap=order[i];order[i]=order[j];order[j]=swap;}
 var sounds=new List<TPMemeAudio>();
 for(int i=0;i<walkers.Length;i++){
 var walker=walkers[i];string name=Names[order[i%9]];
 foreach(var r in walker.GetComponentsInChildren<Renderer>(true))r.enabled=false;
 foreach(var a in walker.GetComponentsInChildren<Animator>(true))a.enabled=false;
 var prior=walker.transform.Find("Meme character");if(prior!=null)UnityEngine.Object.DestroyImmediate(prior.gameObject);
 var model=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Generated+"/"+name+".prefab"));model.name="Meme character";model.transform.SetParent(walker.transform,false);model.transform.localScale=Vector3.one/walker.transform.lossyScale.y;
 model.GetComponent<TPMemeMotion>().pedestrian=walker;
 var sound=walker.GetComponent<TPMemeAudio>();if(sound==null)sound=walker.gameObject.AddComponent<TPMemeAudio>();sound.characterName=name;sound.radius=6;
 var audio=walker.GetComponent<AudioSource>();if(audio==null)audio=walker.gameObject.AddComponent<AudioSource>();audio.playOnAwake=false;audio.loop=true;audio.volume=0;audio.spatialBlend=1;audio.dopplerLevel=0;audio.spread=50;audio.minDistance=2;audio.maxDistance=6;audio.rolloffMode=AudioRolloffMode.Linear;audio.priority=150;audio.clip=AssetDatabase.LoadAssetAtPath<AudioClip>(Root+"/"+name+"/Proximity.wav");sound.source=audio;sounds.Add(sound);
 EditorUtility.SetDirty(walker);
 }
 var soundscape=story.GetComponent<TPMemeSoundscape>();if(soundscape==null)soundscape=story.gameObject.AddComponent<TPMemeSoundscape>();soundscape.story=story;soundscape.characters=sounds.ToArray();
 var clerk=story.clerk;foreach(var r in clerk.GetComponentsInChildren<Renderer>(true))r.enabled=false;
 var oldClerk=clerk.transform.Find("Meme character");if(oldClerk!=null)UnityEngine.Object.DestroyImmediate(oldClerk.gameObject);
 var supplied=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Generated+"/xslayder.prefab"));supplied.name="Meme character";supplied.transform.SetParent(clerk.transform,false);supplied.transform.localScale=Vector3.one/clerk.transform.lossyScale.y;
 foreach(var t in supplied.GetComponentsInChildren<Transform>(true))t.gameObject.layer=clerk.gameObject.layer;
 supplied.GetComponent<TPMemeMotion>().clerk=clerk;clerk.head=null;clerk.leftArm=null;clerk.rightArm=null;
 story.clerkTransitionMusic=AssetDatabase.LoadAssetAtPath<AudioClip>(Root+"/xslayder/Primarie.wav");
 int moved=positions.Count(pair=>pair.Key!=null && Vector3.Distance(pair.Key.position,pair.Value)>.0001f);if(moved!=0)throw new Exception("Authored positions unexpectedly changed: "+moved);
 EditorUtility.SetDirty(story);EditorUtility.SetDirty(clerk);EditorUtility.SetDirty(soundscape);AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
 File.WriteAllText("QA/MemeCast/applied-report.txt","Street characters: "+walkers.Length+"\nUnique roster: "+sounds.Select(s=>s.characterName).Distinct().Count()+"\nAuthored positions changed: "+moved+"\nClerk: supplied XSlayder; transition: "+story.clerkTransitionMusic.name+"\n");
 }
 static void RenderSheet(int start,bool prepared=false){
 var rt=new RenderTexture(1600,960,24);var cameraObject=new GameObject("Cast preview camera");var c=cameraObject.AddComponent<Camera>();c.targetTexture=rt;c.clearFlags=CameraClearFlags.SolidColor;c.backgroundColor=new Color(.25f,.3f,.35f);c.cullingMask=1<<26;c.nearClipPlane=.02f;c.farClipPlane=50;c.fieldOfView=36;
 var key=new GameObject("Cast preview key");var light=key.AddComponent<Light>();light.type=LightType.Directional;light.intensity=1.1f;light.cullingMask=1<<26;key.transform.rotation=Quaternion.Euler(30,-30,0);
 for(int i=0;i<5;i++){
 var model=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(prepared?Generated+"/"+Names[start+i]+".prefab":ModelPath(Names[start+i])));
 foreach(var t in model.GetComponentsInChildren<Transform>(true))t.gameObject.layer=26;
 var bounds=new Bounds();bool first=true;foreach(var r in model.GetComponentsInChildren<Renderer>(true)){if(first){bounds=r.bounds;first=false;}else bounds.Encapsulate(r.bounds);}
 model.transform.localScale*=1.8f/Mathf.Max(.001f,bounds.size.y);model.transform.position=new Vector3(6000,0,0);bounds=new Bounds();first=true;foreach(var r in model.GetComponentsInChildren<Renderer>(true)){if(first){bounds=r.bounds;first=false;}else bounds.Encapsulate(r.bounds);}
 for(int side=0;side<2;side++){
 c.pixelRect=new Rect(i*320,side*480,320,480);c.transform.position=bounds.center+new Vector3(0,.1f,side==0?3.8f:-3.8f);c.transform.LookAt(bounds.center);c.Render();
 }
 UnityEngine.Object.DestroyImmediate(model);
 }
 var old=RenderTexture.active;RenderTexture.active=rt;var tex=new Texture2D(1600,960,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,1600,960),0,0);tex.Apply();File.WriteAllBytes("QA/MemeCast/"+(prepared?"prepared-":"cast-")+start+".png",tex.EncodeToPNG());RenderTexture.active=old;rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(tex);UnityEngine.Object.DestroyImmediate(cameraObject);UnityEngine.Object.DestroyImmediate(key);
 }
 }
}
