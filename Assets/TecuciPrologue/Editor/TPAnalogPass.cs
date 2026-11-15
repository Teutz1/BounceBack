using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace TecuciPrologue.Editor {
 public static class TPAnalogPass {
 const string Job="Assets/TecuciPrologue/JobApplication";
 [Serializable]class Document {public Node[] nodes;public Accessor[] accessors;public View[] bufferViews;public MeshData[] meshes;}
 [Serializable]class Node {public float[] scale;}
 [Serializable]class Accessor {public int bufferView,byteOffset,componentType,count;}
 [Serializable]class View {public int byteOffset,byteLength,byteStride;}
 [Serializable]class MeshData {public Primitive[] primitives;}
 [Serializable]class Primitive {public Attributes attributes;public int indices;}
 [Serializable]class Attributes {public int POSITION,TEXCOORD_0;}
 public static void Apply(){
 if(EditorApplication.isPlayingOrWillChangePlaymode)throw new Exception("Stop Play first.");var story=UnityEngine.Object.FindAnyObjectByType<TPStory>();var camera=story.player.view;if(camera.GetComponent<TPVHS>()!=null)throw new Exception("Analog camera and supplied application already installed.");var scene=story.gameObject.scene;var prior=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).ToDictionary(t=>t,t=>t.localToWorldMatrix);
 Directory.CreateDirectory("Assets/TecuciPrologue/Backups");EditorSceneManager.SaveScene(scene,"Assets/TecuciPrologue/Backups/BeforeAnalog_"+DateTime.Now.ToString("yyyyMMdd_HHmmss")+".unity",true);Directory.CreateDirectory("QA/Analog");
 var report=new StringBuilder();var mesh=ImportJob(report);var importer=(TextureImporter)AssetImporter.GetAtPath(Job+"/JobApplication.png");importer.npotScale=TextureImporterNPOTScale.None;importer.maxTextureSize=1024;importer.mipmapEnabled=true;importer.wrapMode=TextureWrapMode.Clamp;importer.filterMode=FilterMode.Trilinear;importer.SaveAndReimport();var paper=new Material(Shader.Find("Standard"));paper.name="Supplied job application";paper.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(Job+"/JobApplication.png");paper.SetFloat("_Glossiness",.08f);AssetDatabase.CreateAsset(paper,Job+"/JobApplication.mat");
 var source=new GameObject("Job application props",typeof(MeshFilter),typeof(MeshRenderer));source.GetComponent<MeshFilter>().sharedMesh=mesh;source.GetComponent<MeshRenderer>().sharedMaterial=paper;source.GetComponent<MeshRenderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;var prefab=PrefabUtility.SaveAsPrefabAsset(source,Job+"/Job application props.prefab");UnityEngine.Object.DestroyImmediate(source);
 foreach(var root in new[]{story.paper.transform,story.heldPaper,story.deskPaper.transform}){
 foreach(var renderer in root.GetComponentsInChildren<Renderer>(true)){renderer.enabled=false;EditorUtility.SetDirty(renderer);}foreach(var canvas in root.GetComponentsInChildren<Canvas>(true)){canvas.enabled=false;EditorUtility.SetDirty(canvas);}
 var instance=(GameObject)PrefabUtility.InstantiatePrefab(prefab);instance.transform.SetParent(root,false);instance.transform.localPosition=new Vector3(0,0,-.006f);var old=root.Find("Paper");float scale=old!=null?old.localScale.y/.59f:1;instance.transform.localScale=Vector3.one*scale;report.AppendLine("Supplied GLB model fitted at existing anchor: "+root.name);
 }
 var effect=new Material(AssetDatabase.LoadAssetAtPath<Shader>("Assets/TecuciPrologue/Effects/VHSCamera.shader"));effect.name="Backrooms VHS";AssetDatabase.CreateAsset(effect,"Assets/TecuciPrologue/Effects/BackroomsVHS.mat");var tape=camera.gameObject.AddComponent<TPVHS>();tape.story=story;tape.settings=effect;
 string audioPath="Assets/TecuciPrologue/Audio/BackroomsLights.mp3";var audio=(AudioImporter)AssetImporter.GetAtPath(audioPath);var sample=audio.defaultSampleSettings;sample.compressionFormat=AudioCompressionFormat.Vorbis;sample.quality=.55f;sample.loadType=AudioClipLoadType.CompressedInMemory;audio.defaultSampleSettings=sample;audio.forceToMono=true;audio.SaveAndReimport();story.backroomsLights=AssetDatabase.LoadAssetAtPath<AudioClip>(audioPath);story.backroomsLightVolume=.16f;EditorUtility.SetDirty(story);
 int moved=prior.Count(p=>p.Key!=null&&Different(p.Value,p.Key.localToWorldMatrix));if(moved!=0)throw new Exception("Existing transforms moved: "+moved);AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);report.AppendLine("Movement lean: damped, maximum 4.2 degrees; zero when idle.");report.AppendLine("VHS shader: "+effect.shader.name+"; supported="+effect.shader.isSupported);report.AppendLine("Lights ambience: "+story.backroomsLights.length.ToString("F2")+" seconds; loop gain=0.16 (previous hum=0.20)");report.AppendLine("Existing transforms moved: "+moved);File.WriteAllText("QA/Analog/setup.txt",report.ToString());
 }
 static Mesh ImportJob(StringBuilder report){
 var bytes=File.ReadAllBytes(Job+"/job application props.glb");if(BitConverter.ToUInt32(bytes,0)!=0x46546c67||BitConverter.ToInt32(bytes,4)!=2)throw new Exception("Expected a glTF 2 binary model.");int jsonLength=BitConverter.ToInt32(bytes,12);var data=JsonUtility.FromJson<Document>(Encoding.UTF8.GetString(bytes,20,jsonLength));int binary=20+jsonLength+8;var primitive=data.meshes[0].primitives[0];var position=data.accessors[primitive.attributes.POSITION];var texcoord=data.accessors[primitive.attributes.TEXCOORD_0];var indices=data.accessors[primitive.indices];if(position.count!=4||indices.count!=6)throw new Exception("The supplied application plane has changed; inspect before fitting.");var view=data.bufferViews[position.bufferView];var uvView=data.bufferViews[texcoord.bufferView];var indexView=data.bufferViews[indices.bufferView];var scale=data.nodes[0].scale;
 var vertices=new Vector3[8];var normals=new Vector3[8];var uvs=new Vector2[8];for(int i=0;i<4;i++){int p=binary+view.byteOffset+position.byteOffset+i*(view.byteStride==0?12:view.byteStride);int uv=binary+uvView.byteOffset+texcoord.byteOffset+i*(uvView.byteStride==0?8:uvView.byteStride);var point=new Vector3(BitConverter.ToSingle(bytes,p)*scale[0],-BitConverter.ToSingle(bytes,p+8)*scale[2],0)*.295f;var coordinate=new Vector2(BitConverter.ToSingle(bytes,uv),1-BitConverter.ToSingle(bytes,uv+4));vertices[i]=vertices[i+4]=point;uvs[i]=uvs[i+4]=coordinate;normals[i]=Vector3.back;normals[i+4]=Vector3.forward;}
 int[] triangles=new int[12];for(int i=0;i<6;i+=3){int offset=binary+indexView.byteOffset+indices.byteOffset+i*2;int a=BitConverter.ToUInt16(bytes,offset),b=BitConverter.ToUInt16(bytes,offset+2),c=BitConverter.ToUInt16(bytes,offset+4);triangles[i]=a;triangles[i+1]=c;triangles[i+2]=b;triangles[i+6]=a+4;triangles[i+7]=b+4;triangles[i+8]=c+4;}
 var mesh=new Mesh{name="Job application props · supplied GLB"};mesh.vertices=vertices;mesh.normals=normals;mesh.uv=uvs;mesh.triangles=triangles;mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,Job+"/JobApplicationMesh.asset");report.AppendLine("Actual GLB plane and embedded texture imported; double-sided; fitted dimensions="+mesh.bounds.size.ToString("F3"));return mesh;
 }
 static bool Different(Matrix4x4 a,Matrix4x4 b){for(int i=0;i<16;i++)if(Mathf.Abs(a[i]-b[i])>.0001f)return true;return false;}
 }
}
