using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
namespace TecuciPrologue.Editor {
 public static class TPSkyPass {
 const string Root="Assets/TecuciPrologue/Materials/Scenery";
 const string Pack="Assets/Fantasy Skybox FREE";
 public static void Apply(){
 if(EditorApplication.isPlayingOrWillChangePlaymode)throw new Exception("Stop Play first.");
 var story=UnityEngine.Object.FindFirstObjectByType<TPStory>();if(story==null)throw new Exception("Open TecuciPrologue first.");
 var scene=story.gameObject.scene;
 var existing=scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<Transform>(true)).ToDictionary(t=>t,t=>t.position);
 Directory.CreateDirectory("Assets/TecuciPrologue/Backups");EditorSceneManager.SaveScene(scene,"Assets/TecuciPrologue/Backups/BeforeSky_"+DateTime.Now.ToString("yyyyMMdd_HHmmss")+".unity",true);
 Directory.CreateDirectory(Root);
 var source=AssetDatabase.LoadAssetAtPath<Material>(Pack+"/Panoramics/FS002/FS002_Day.mat");
 var terrain=AssetDatabase.LoadAssetAtPath<TerrainData>(Pack+"/Scenes/Textures (Terrain)/SampleTerrain.asset");
 if(source==null || terrain==null)throw new Exception("Imported sky or terrain asset is missing.");
 var sky=AssetDatabase.LoadAssetAtPath<Material>(Root+"/Tecuci day sky.mat");
 if(sky==null){sky=new Material(source);AssetDatabase.CreateAsset(sky,Root+"/Tecuci day sky.mat");}
 sky.shader=Shader.Find("Skybox/Panoramic");sky.mainTexture=source.mainTexture;sky.SetFloat("_Mapping",1);sky.SetFloat("_Layout",0);sky.SetFloat("_Exposure",1);sky.SetFloat("_Rotation",100);sky.SetColor("_Tint",new Color(.5f,.5f,.5f));EditorUtility.SetDirty(sky);
 RenderSettings.skybox=sky;RenderSettings.fogMode=FogMode.ExponentialSquared;RenderSettings.fogColor=new Color(.56f,.71f,.79f);RenderSettings.fogDensity=.0015f;
 story.player.view.clearFlags=CameraClearFlags.Skybox;story.player.view.farClipPlane=TPSkyContext.ViewDistance;
 var background=GameObject.Find("Distant landscape · Fantasy Skybox terrain");
 if(background==null)background=new GameObject("Distant landscape · Fantasy Skybox terrain",typeof(MeshFilter),typeof(MeshRenderer));
 const int angles=192,rings=32;
 var vertices=new Vector3[(angles+1)*(rings+1)];var uv=new Vector2[vertices.Length];var indices=new int[angles*rings*6];
 float low=float.MaxValue,high=float.MinValue;
 for(int x=0;x<=32;x++)for(int z=0;z<=32;z++){float h=terrain.GetInterpolatedHeight(x/32f,z/32f);low=Mathf.Min(low,h);high=Mathf.Max(high,h);}
 for(int r=0;r<=rings;r++)for(int a=0;a<=angles;a++){
 float radius=Mathf.Lerp(70,620,r/(float)rings),theta=a/(float)angles*Mathf.PI*2;
 float x=Mathf.Cos(theta)*radius,z=Mathf.Sin(theta)*radius;
 float h=terrain.GetInterpolatedHeight(Mathf.Repeat(x/470f+.5f,1),Mathf.Repeat(z/470f+.5f,1));
 float sample=Mathf.InverseLerp(low,high,h);
 float rise=Mathf.SmoothStep(0,1,Mathf.InverseLerp(130,320,radius));
 float height=-.26f+rise*(25+sample*145);
 int i=r*(angles+1)+a;vertices[i]=new Vector3(x,height,z);uv[i]=new Vector2(x/35,z/35);
 }
 int k=0;for(int r=0;r<rings;r++)for(int a=0;a<angles;a++){
 int v=r*(angles+1)+a;indices[k++]=v;indices[k++]=v+1;indices[k++]=v+angles+1;indices[k++]=v+1;indices[k++]=v+angles+2;indices[k++]=v+angles+1;
 }
 var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(Root+"/Distant terrain mesh.asset");if(mesh==null){mesh=new Mesh();AssetDatabase.CreateAsset(mesh,Root+"/Distant terrain mesh.asset");}else mesh.Clear();
 mesh.name="Fantasy terrain horizon";mesh.vertices=vertices;mesh.uv=uv;mesh.triangles=indices;mesh.RecalculateNormals();mesh.RecalculateBounds();EditorUtility.SetDirty(mesh);
 var rock=AssetDatabase.LoadAssetAtPath<Texture2D>(Pack+"/Scenes/Textures (Terrain)/Texture_Rock_Diffuse.png");
 var mat=AssetDatabase.LoadAssetAtPath<Material>(Root+"/Distant rock.mat");if(mat==null){mat=new Material(Shader.Find("Tecuci/World Surface"));AssetDatabase.CreateAsset(mat,Root+"/Distant rock.mat");}
 mat.mainTexture=rock;mat.color=new Color(.51f,.6f,.54f);mat.SetFloat("_Scale",.035f);EditorUtility.SetDirty(mat);
 background.GetComponent<MeshFilter>().sharedMesh=mesh;var renderer=background.GetComponent<MeshRenderer>();renderer.sharedMaterial=mat;renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;
 var context=story.GetComponent<TPSkyContext>();if(context==null)context=story.gameObject.AddComponent<TPSkyContext>();context.story=story;context.daySky=sky;context.mountains=renderer;EditorUtility.SetDirty(context);
 // Remote interiors share the scene but must not appear as boxes beyond the city horizon.
 foreach(string name in new[]{"04 · Town hall · civic interior","05 · Backrooms arrival · story stops here"}){
 var interior=GameObject.Find(name);if(interior!=null)foreach(var child in interior.GetComponentsInChildren<Transform>(true))child.gameObject.layer=27;
 }
 int moved=existing.Count(p=>p.Key!=null && Vector3.Distance(p.Key.position,p.Value)>.0001f);if(moved!=0)throw new Exception("Authored placement changed unexpectedly.");
 AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
 Directory.CreateDirectory("QA");File.WriteAllText("QA/sky-result.txt","PASS: Embedded Fantasy Skybox FS002_Day.\nMountain mesh sampled from imported SampleTerrain, "+mesh.vertexCount+" vertices.\nCamera clear flags: Skybox. Far clip: "+story.player.view.farClipPlane+"\nAuthored positions changed: "+moved+"\n");
 Preview("sky-street",new Vector3(10,1.7f,-5.7f),new Vector3(-35,10,25));
 Preview("sky-window",new Vector3(-.6f,13.6f,-8),new Vector3(-.6f,20,150));
 Preview("sky-open-horizon",new Vector3(20,2,0),new Vector3(190,42,0));
 }
 static void Preview(string name,Vector3 position,Vector3 target){
 var o=new GameObject("Scenery verification camera");var c=o.AddComponent<Camera>();c.transform.position=position;c.transform.LookAt(target);c.clearFlags=CameraClearFlags.Skybox;c.nearClipPlane=.1f;c.farClipPlane=850;c.cullingMask&=~(1<<27);
 var rt=new RenderTexture(1280,720,24);c.targetTexture=rt;c.Render();var old=RenderTexture.active;RenderTexture.active=rt;
 var tex=new Texture2D(1280,720,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,1280,720),0,0);tex.Apply();File.WriteAllBytes("QA/"+name+".png",tex.EncodeToPNG());RenderTexture.active=old;UnityEngine.Object.DestroyImmediate(tex);rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(o);
 }
 }
}
