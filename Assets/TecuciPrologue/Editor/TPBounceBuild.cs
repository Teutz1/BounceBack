using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
namespace TecuciPrologue.Editor {
 public static class TPBounceBuild {
 const string AssetsRoot="Assets/TecuciPrologue/Backrooms/Seals";
 public static void Apply(){
 if(EditorApplication.isPlayingOrWillChangePlaymode)throw new Exception("Stop Play first.");
 var story=UnityEngine.Object.FindAnyObjectByType<TPStory>();var level=story.backrooms;var scene=story.gameObject.scene;
 var positions=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).ToDictionary(t=>t,t=>t.localToWorldMatrix);
 Directory.CreateDirectory("Assets/TecuciPrologue/Backups");EditorSceneManager.SaveScene(scene,"Assets/TecuciPrologue/Backups/BeforeBounce_"+DateTime.Now.ToString("yyyyMMdd_HHmmss")+".unity",true);
 if(level.transform.Find("Closed wall junctions")!=null)throw new Exception("Corner seals already exist. Inspect before regenerating.");
 Directory.CreateDirectory(AssetsRoot);AssetDatabase.Refresh();
 var material=new Material(AssetDatabase.LoadAssetAtPath<Material>("Assets/TecuciPrologue/Backrooms/BRW_a.mat"));material.name="Closed wallpaper corners";material.mainTextureScale=new Vector2(.095f,1);material.enableInstancing=true;AssetDatabase.CreateAsset(material,AssetsRoot+"/Corner wallpaper.mat");
 var junctions=new Dictionary<Vector3Int,Vector3>();
 foreach(var wall in level.GetComponentsInChildren<BoxCollider>(true).Where(c=>c.name.StartsWith("BR_Wall_A_3x3"))){
 foreach(float side in new[]{-1f,1f}){Vector3 p=wall.transform.TransformPoint(new Vector3(side*1.5f,0,0));var key=new Vector3Int(Mathf.RoundToInt(p.x*100),Mathf.RoundToInt(p.y*100),Mathf.RoundToInt(p.z*100));junctions[key]=p;}
 }
 if(junctions.Count==0)throw new Exception("No modular wall joints found.");
 var root=new GameObject("Closed wall junctions").transform;root.SetParent(level.transform,false);root.gameObject.layer=27;
 var batches=new Dictionary<Vector2Int,List<CombineInstance>>();
 foreach(var point in junctions.Values){
 var seal=GameObject.CreatePrimitive(PrimitiveType.Cube);seal.name="Opaque corner seal";seal.transform.SetParent(root,true);seal.transform.position=point+Vector3.up*1.5f;seal.transform.localScale=new Vector3(.28f,3.04f,.28f);seal.layer=27;seal.isStatic=true;seal.GetComponent<Renderer>().sharedMaterial=material;
 Vector3 local=level.transform.InverseTransformPoint(point);var sector=new Vector2Int(Mathf.FloorToInt(local.x/21),Mathf.FloorToInt(local.z/21));if(!batches.ContainsKey(sector))batches[sector]=new List<CombineInstance>();
 batches[sector].Add(new CombineInstance{mesh=seal.GetComponent<MeshFilter>().sharedMesh,transform=root.worldToLocalMatrix*seal.transform.localToWorldMatrix});seal.GetComponent<Renderer>().enabled=false;
 }
 foreach(var batch in batches){var mesh=new Mesh();mesh.indexFormat=IndexFormat.UInt32;mesh.CombineMeshes(batch.Value.ToArray(),true,true);mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,AssetsRoot+"/Corner mesh "+batch.Key.x+"_"+batch.Key.y+".asset");var o=new GameObject("Corner surfaces "+batch.Key,typeof(MeshFilter),typeof(MeshRenderer));o.transform.SetParent(root,false);o.layer=27;o.isStatic=true;o.GetComponent<MeshFilter>().sharedMesh=mesh;o.GetComponent<Renderer>().sharedMaterial=material;}
 var note=level.GetComponentsInChildren<TPNotice>().FirstOrDefault(n=>n.heading=="ARHIVA FĂRĂ PROGRAM");
 if(note!=null){note.body=note.body.Replace("SHIFT: fugi. E: ia actul.","SPACE: ține și eliberează pentru ricoșeu.\nSHIFT: fugi / frânează ricoșeul. E: ia actul.");var text=note.transform.Find("Printed page/Body")?.GetComponent<Text>();if(text!=null){text.text=note.body;EditorUtility.SetDirty(text);}EditorUtility.SetDirty(note);}
 int moved=positions.Count(p=>p.Key!=null&&Different(p.Value,p.Key.localToWorldMatrix));if(moved!=0)throw new Exception("Authored transforms moved: "+moved);
 AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);Directory.CreateDirectory("QA/Bounce");File.WriteAllText("QA/Bounce/setup.txt","Opaque full-height wall junctions: "+junctions.Count+"\nCombined meshes: "+batches.Count+"\nAuthored transforms moved: "+moved+"\nSpace charge/release, wall reflection, single ground rebound and enemy stomp enabled in shared player.\n");
 }
 static bool Different(Matrix4x4 a,Matrix4x4 b){for(int i=0;i<16;i++)if(Mathf.Abs(a[i]-b[i])>.0001f)return true;return false;}
 }
}
