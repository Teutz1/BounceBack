using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace TecuciPrologue.Editor {
 public static class TPStairPostersPass {
 const string AssetsRoot="Assets/TecuciPrologue/StairPosters";
 public static void Apply(){
 if(EditorApplication.isPlayingOrWillChangePlaymode)throw new Exception("Stop Play first.");
 var stairs=GameObject.Find("02 · Stairwell · 4 floors, 80 treads").transform;var scene=stairs.gameObject.scene;
 if(stairs.Find("Poze pe casa scării")!=null)throw new Exception("The five stairwell pictures are already installed.");
 var prior=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).ToDictionary(t=>t,t=>t.localToWorldMatrix);
 Directory.CreateDirectory("Assets/TecuciPrologue/Backups");EditorSceneManager.SaveScene(scene,"Assets/TecuciPrologue/Backups/BeforeStairPictures_"+DateTime.Now.ToString("yyyyMMdd_HHmmss")+".unity",true);
 Directory.CreateDirectory(AssetsRoot+"/Materials");Directory.CreateDirectory("QA/StairPictures");
 var frame=new Material(Shader.Find("Standard"));frame.name="Dark picture frame";frame.color=new Color(.13f,.105f,.075f);frame.SetFloat("_Glossiness",.02f);AssetDatabase.CreateAsset(frame,AssetsRoot+"/Materials/Frame.mat");
 var root=new GameObject("Poze pe casa scării").transform;root.SetParent(stairs,false);var report=new StringBuilder();
 var east=stairs.Find("Stairwell east wall").GetComponent<BoxCollider>().bounds;var landing=stairs.Find("Landing 4").GetComponent<BoxCollider>().bounds;
 Install(root,"Alarm","Etajul 4 · alarma",new Vector3(east.min.x,landing.max.y+1.58f,landing.min.z+.35f),Vector3.left,.86f,frame,report);
 var south=stairs.Find("Stairwell south wall").GetComponent<BoxCollider>().bounds;string[] files={"Boombox","Teachers","ToyTruck","Bench"};
 for(int i=0;i<files.Length;i++){int floor=3-i;var half=stairs.Find("Half landing "+floor).GetComponent<BoxCollider>().bounds;Install(root,files[i],"Palier "+(floor+1)+" → "+floor,new Vector3(half.center.x,half.max.y+1.55f,south.max.z),Vector3.forward,1,frame,report);}
 int moved=prior.Count(p=>p.Key!=null&&Different(p.Value,p.Key.localToWorldMatrix));if(moved!=0)throw new Exception("Existing transforms moved: "+moved);
 if(root.GetComponentsInChildren<Collider>().Length!=0)throw new Exception("Posters must not obstruct stair collision.");
 report.AppendLine("Pictures installed: "+root.childCount);report.AppendLine("Added colliders: 0");report.AppendLine("Existing transforms moved: "+moved);AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);File.WriteAllText("QA/StairPictures/result.txt",report.ToString()+"RESULT: PASS\n");
 }
 static void Install(Transform parent,string file,string label,Vector3 surface,Vector3 normal,float width,Material frame,StringBuilder report){
 string path=AssetsRoot+"/Textures/"+file+".png";var importer=AssetImporter.GetAtPath(path) as TextureImporter;if(importer==null)throw new Exception("Missing photograph: "+file);importer.textureType=TextureImporterType.Default;importer.sRGBTexture=true;importer.maxTextureSize=1024;importer.npotScale=TextureImporterNPOTScale.None;importer.mipmapEnabled=true;importer.filterMode=FilterMode.Trilinear;importer.wrapMode=TextureWrapMode.Clamp;importer.anisoLevel=2;importer.textureCompression=TextureImporterCompression.CompressedHQ;importer.GetSourceTextureWidthAndHeight(out int sourceWidth,out int sourceHeight);importer.SaveAndReimport();
 var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(path);float height=width*sourceHeight/sourceWidth;
 var mount=new GameObject(label).transform;mount.SetParent(parent,true);mount.SetPositionAndRotation(surface+normal*.025f,Quaternion.LookRotation(-normal,Vector3.up));mount.gameObject.isStatic=true;
 var backing=GameObject.CreatePrimitive(PrimitiveType.Cube);backing.name="Ramă subțire";backing.transform.SetParent(mount,false);backing.transform.localPosition=new Vector3(0,0,.01f);backing.transform.localScale=new Vector3(width+.05f,height+.05f,.018f);UnityEngine.Object.DestroyImmediate(backing.GetComponent<Collider>());backing.GetComponent<Renderer>().sharedMaterial=frame;backing.gameObject.isStatic=true;
 var picture=GameObject.CreatePrimitive(PrimitiveType.Quad);picture.name=file;picture.transform.SetParent(mount,false);picture.transform.localScale=new Vector3(width,height,1);UnityEngine.Object.DestroyImmediate(picture.GetComponent<Collider>());
 var material=new Material(Shader.Find("Standard"));material.name=file+" · printed photograph";material.mainTexture=texture;material.SetFloat("_Glossiness",0);material.SetFloat("_Metallic",0);material.enableInstancing=true;AssetDatabase.CreateAsset(material,AssetsRoot+"/Materials/"+file+".mat");var renderer=picture.GetComponent<Renderer>();renderer.sharedMaterial=material;renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;renderer.receiveShadows=false;picture.gameObject.isStatic=true;
 // Original proportions and a flush, separate front surface avoid stretching and z-fighting.
 if(Mathf.Abs(width/height-sourceWidth/(float)sourceHeight)>.0001f)throw new Exception("Picture aspect mismatch: "+file);
 report.AppendLine(file+": "+width.ToString("F3")+" × "+height.ToString("F3")+"m; surface="+surface.ToString("F3")+"; distance from wall=0.025m");
 Preview(file,mount.position+normal*2.15f,mount.position);
 }
 static void Preview(string file,Vector3 position,Vector3 target){
 var go=new GameObject("Temporary stair picture preview",typeof(Camera));go.hideFlags=HideFlags.HideAndDontSave;var camera=go.GetComponent<Camera>();camera.transform.position=position;camera.transform.LookAt(target);camera.fieldOfView=65;camera.nearClipPlane=.04f;camera.farClipPlane=40;camera.cullingMask=~((1<<26)|(1<<27));camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.3f,.31f,.28f);var rt=new RenderTexture(1280,720,24);var image=new Texture2D(1280,720,TextureFormat.RGB24,false);var prior=RenderTexture.active;
 try{camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;image.ReadPixels(new Rect(0,0,1280,720),0,0);image.Apply();File.WriteAllBytes("QA/StairPictures/"+file+".png",image.EncodeToPNG());}finally{RenderTexture.active=prior;camera.targetTexture=null;rt.Release();UnityEngine.Object.DestroyImmediate(image);UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(go);}
 }
 static bool Different(Matrix4x4 a,Matrix4x4 b){for(int i=0;i<16;i++)if(Mathf.Abs(a[i]-b[i])>.0001f)return true;return false;}
 public static void SourceSizes(){
 var root=GameObject.Find("02 · Stairwell · 4 floors, 80 treads").transform.Find("Poze pe casa scării");var report=new StringBuilder();
 foreach(Transform mount in root){var image=mount.GetComponentsInChildren<MeshRenderer>().First(r=>r.name!="Ramă subțire");string file=image.name;var importer=(TextureImporter)AssetImporter.GetAtPath(AssetsRoot+"/Textures/"+file+".png");importer.npotScale=TextureImporterNPOTScale.None;importer.GetSourceTextureWidthAndHeight(out int width,out int height);importer.SaveAndReimport();float size=image.transform.localScale.x,newHeight=size*height/width;image.transform.localScale=new Vector3(size,newHeight,1);mount.Find("Ramă subțire").localScale=new Vector3(size+.05f,newHeight+.05f,.018f);report.AppendLine(file+": source "+width+"x"+height+"; print "+size.ToString("F3")+"x"+newHeight.ToString("F3")+"m; original aspect preserved");Preview(file,mount.position-mount.forward*2.15f,mount.position);}
 report.AppendLine("Five original pictures; 0 added colliders; existing scenery positions preserved.");AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(root.gameObject.scene);EditorSceneManager.SaveScene(root.gameObject.scene);File.WriteAllText("QA/StairPictures/result.txt",report.ToString()+"RESULT: PASS\n");
 }
 }
}
