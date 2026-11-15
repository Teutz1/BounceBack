using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace TecuciPrologue.Editor {
 public static class TPBounceFeelPass {
 sealed class Span {public bool alongX;public float plane,bottom,top,from,to;public List<BoxCollider> originals=new List<BoxCollider>();}
 public static void Apply(){
 if(EditorApplication.isPlayingOrWillChangePlaymode)throw new Exception("Stop Play first.");var level=UnityEngine.Object.FindAnyObjectByType<TPBackrooms>();if(level==null)throw new Exception("Open the existing archive scene.");
 if(level.transform.Find("Continuous wall collision")!=null)throw new Exception("Continuous wall collision already exists. Inspect before changing it.");
 var scene=level.gameObject.scene;var positions=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).ToDictionary(t=>t,t=>t.localToWorldMatrix);
 Directory.CreateDirectory("Assets/TecuciPrologue/Backups");EditorSceneManager.SaveScene(scene,"Assets/TecuciPrologue/Backups/BeforeBounceFeel_"+DateTime.Now.ToString("yyyyMMdd_HHmmss")+".unity",true);
 var groups=new Dictionary<string,List<Span>>();var originals=level.GetComponentsInChildren<BoxCollider>(true).Where(c=>c.name.StartsWith("BR_Wall_A_3x3")).ToArray();
 foreach(var c in originals){var b=c.bounds;bool x=b.size.x>b.size.z;float plane=x?b.center.z:b.center.x;string key=(x?"X":"Z")+Mathf.RoundToInt(plane*100)+"_"+Mathf.RoundToInt(b.min.y*100)+"_"+Mathf.RoundToInt(b.max.y*100);if(!groups.ContainsKey(key))groups[key]=new List<Span>();var s=new Span{alongX=x,plane=plane,bottom=b.min.y,top=b.max.y,from=x?b.min.x:b.min.z,to=x?b.max.x:b.max.z};s.originals.Add(c);groups[key].Add(s);}
 var spans=new List<Span>();foreach(var group in groups.Values){Span current=null;foreach(var s in group.OrderBy(p=>p.from)){if(current!=null&&s.from<=current.to+.025f){current.to=Mathf.Max(current.to,s.to);current.originals.AddRange(s.originals);}else{current=s;spans.Add(current);}}}
 var root=new GameObject("Continuous wall collision").transform;root.SetParent(level.transform,false);root.gameObject.layer=27;
 foreach(var s in spans){var o=new GameObject("Smooth wall span",typeof(BoxCollider));o.transform.SetParent(root,true);o.layer=27;o.isStatic=true;float middle=(s.from+s.to)*.5f,height=s.top-s.bottom;o.transform.position=s.alongX?new Vector3(middle,(s.top+s.bottom)*.5f,s.plane):new Vector3(s.plane,(s.top+s.bottom)*.5f,middle);o.GetComponent<BoxCollider>().size=s.alongX?new Vector3(s.to-s.from+.26f,height,.27f):new Vector3(.27f,height,s.to-s.from+.26f);}
 foreach(var c in originals){c.enabled=false;EditorUtility.SetDirty(c);}var seams=level.transform.Find("Closed wall junctions");if(seams!=null)foreach(var c in seams.GetComponentsInChildren<BoxCollider>()){c.enabled=false;EditorUtility.SetDirty(c);}
 // Use the pack's own surface normal, with restrained strength to avoid shimmer.
 string normalPath="Assets/LoafbrrAssets/BackroomsLikeAssetRe/Textures/BRW_B/BRW_B_Normal_1K.png";var importer=AssetImporter.GetAtPath(normalPath) as TextureImporter;if(importer!=null){importer.textureType=TextureImporterType.NormalMap;importer.maxTextureSize=1024;importer.mipmapEnabled=true;importer.SaveAndReimport();}
 var material=AssetDatabase.LoadAssetAtPath<Material>("Assets/TecuciPrologue/Backrooms/BRW_B.mat");if(material!=null){material.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath));material.SetFloat("_BumpScale",.3f);material.SetFloat("_Glossiness",.04f);material.EnableKeyword("_NORMALMAP");EditorUtility.SetDirty(material);}
 int moved=positions.Count(p=>p.Key!=null&&Different(p.Value,p.Key.localToWorldMatrix));if(moved!=0)throw new Exception("Existing transforms moved: "+moved);AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);Directory.CreateDirectory("QA/BounceFeel");File.WriteAllText("QA/BounceFeel/setup.txt","Original modular wall colliders: "+originals.Length+"\nContinuous sealed collision spans: "+spans.Count+"\nExisting transforms moved: "+moved+"\nWallpaper normal map strength: 0.3\n");
 }
 static bool Different(Matrix4x4 a,Matrix4x4 b){for(int i=0;i<16;i++)if(Mathf.Abs(a[i]-b[i])>.0001f)return true;return false;}
 public static void Preview(){
 var level=UnityEngine.Object.FindAnyObjectByType<TPBackrooms>();var settings=new {fog=RenderSettings.fog,color=RenderSettings.fogColor,density=RenderSettings.fogDensity,mode=RenderSettings.ambientMode,ambient=RenderSettings.ambientLight,sun=level.story.sun.enabled};
 var go=new GameObject("Temporary wall preview",typeof(Camera));go.hideFlags=HideFlags.HideAndDontSave;var camera=go.GetComponent<Camera>();var rt=new RenderTexture(1280,720,24);var texture=new Texture2D(1280,720,TextureFormat.RGB24,false);var old=RenderTexture.active;
 try{level.story.sun.enabled=false;RenderSettings.fog=true;RenderSettings.fogColor=new Color(.15f,.14f,.075f);RenderSettings.fogDensity=.022f;RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;RenderSettings.ambientLight=new Color(.24f,.23f,.17f);
 camera.transform.position=level.Cell(9,2)+Vector3.up*1.62f;camera.transform.LookAt(level.Cell(10,3)+new Vector3(-1.5f,1.5f,-1.5f));camera.fieldOfView=72;camera.cullingMask=1<<27;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=RenderSettings.fogColor;camera.nearClipPlane=.05f;camera.farClipPlane=75;camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;texture.ReadPixels(new Rect(0,0,1280,720),0,0);texture.Apply();Directory.CreateDirectory("QA/BounceFeel");File.WriteAllBytes("QA/BounceFeel/walls.png",texture.EncodeToPNG());
 }finally{RenderTexture.active=old;camera.targetTexture=null;rt.Release();UnityEngine.Object.DestroyImmediate(texture);UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(go);RenderSettings.fog=settings.fog;RenderSettings.fogColor=settings.color;RenderSettings.fogDensity=settings.density;RenderSettings.ambientMode=settings.mode;RenderSettings.ambientLight=settings.ambient;level.story.sun.enabled=settings.sun;}
 }
 }
}
