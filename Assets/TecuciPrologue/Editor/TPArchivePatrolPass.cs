using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace TecuciPrologue.Editor {
 public static class TPArchivePatrolPass {
 public static void Apply(){
 if(EditorApplication.isPlayingOrWillChangePlaymode)throw new Exception("Stop Play first.");
 var level=UnityEngine.Object.FindAnyObjectByType<TPBackrooms>();if(level==null)throw new Exception("Open the existing archive scene first.");
 var scene=level.gameObject.scene;var transforms=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).ToDictionary(t=>t,t=>t.localToWorldMatrix);
 Directory.CreateDirectory("Assets/TecuciPrologue/Backups");EditorSceneManager.SaveScene(scene,"Assets/TecuciPrologue/Backups/BeforeMartin_"+DateTime.Now.ToString("yyyyMMdd_HHmmss")+".unity",true);
 var martin=level.enemies.FirstOrDefault(e=>e.displayName=="Martin Leonardo");
 if(martin==null){
 var root=new GameObject("Urmăritor · Martin Leonardo",typeof(CharacterController));root.transform.SetParent(level.transform,true);root.transform.position=level.Cell(17,9)+Vector3.up*.03f;root.transform.rotation=Quaternion.Euler(0,270,0);
 martin=root.AddComponent<TPBackroomsEnemy>();martin.level=level;martin.displayName="Martin Leonardo";martin.home=root.transform.position;martin.unlockDocuments=1;martin.patrol=new[]{level.Cell(17,9),level.Cell(12,10),level.Cell(10,14),level.Cell(17,17)};
 var asset=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/TecuciPrologue/MemeCast/martin_leonardo.prefab");if(asset==null)throw new Exception("Missing Martin model.");
 var model=(GameObject)PrefabUtility.InstantiatePrefab(asset);model.transform.SetParent(root.transform,false);model.GetComponent<TPMemeMotion>().pursuer=martin;
 var source=root.AddComponent<AudioSource>();source.playOnAwake=false;source.loop=true;source.spatialBlend=1;source.minDistance=3;source.maxDistance=25;source.rolloffMode=AudioRolloffMode.Linear;source.dopplerLevel=0;source.volume=0;source.clip=AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/MemeCast/martin_leonardo/Proximity.wav");if(source.clip==null)throw new Exception("Missing Martin song.");martin.song=source;
 foreach(var child in root.GetComponentsInChildren<Transform>(true)){child.gameObject.layer=27;child.gameObject.isStatic=false;}
 level.enemies=level.enemies.Concat(new[]{martin}).ToArray();EditorUtility.SetDirty(level);
 }
 int moved=transforms.Count(p=>p.Key!=null&&Different(p.Value,p.Key.localToWorldMatrix));if(moved!=0)throw new Exception("Existing transforms moved: "+moved);
 EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();Directory.CreateDirectory("QA/ArchivePatrol");File.WriteAllText("QA/ArchivePatrol/setup.txt","Pursuers: "+level.enemies.Length+"\nMartin Leonardo model and spatial song added.\nExisting transforms moved: "+moved+"\n");
 }
 static bool Different(Matrix4x4 a,Matrix4x4 b){for(int i=0;i<16;i++)if(Mathf.Abs(a[i]-b[i])>.0001f)return true;return false;}
 }
}
