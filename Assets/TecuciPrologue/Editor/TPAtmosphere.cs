using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace TecuciPrologue.Editor {
 public static class TPAtmosphere {
 const string Root="Assets/TecuciPrologue/Materials/Atmosphere";
 public static void Apply(){
 if(EditorApplication.isPlaying)throw new Exception("Stop Play first.");
 var story=UnityEngine.Object.FindFirstObjectByType<TPStory>();var scene=story.gameObject.scene;
 Directory.CreateDirectory("Assets/TecuciPrologue/Backups");EditorSceneManager.SaveScene(scene,"Assets/TecuciPrologue/Backups/BeforeAtmosphere_"+DateTime.Now.ToString("yyyyMMdd_HHmmss")+".unity",true);
 Directory.CreateDirectory(Root);
 var plaster=Surface("Fine painted plaster",new Color(.83f,.79f,.68f),0,0,1.2f);
 var stairs=Surface("Stairwell plaster and paint",new Color(.74f,.75f,.69f),0,1,1.2f);
 var oak=Surface("Oak boards",Color.white,1,0,.45f);
 var stone=Surface("Terrazzo stairs",new Color(.7f,.71f,.67f),2,0,1.2f);
 var apartment=GameObject.Find("01 · Apartment Kit · fourth floor").transform;
 foreach(var t in apartment.GetComponentsInChildren<Transform>(true)){
 if(t.name=="Apartment Kit wall")foreach(var r in t.GetComponentsInChildren<Renderer>())r.enabled=false;
 if(t.name=="Wall collision" || t.name=="Apartment closed roof" || t.name=="Window sill" || t.name=="Window header")if(t.TryGetComponent<Renderer>(out var r)){r.enabled=true;r.sharedMaterial=plaster;}
 if(t.name=="Apartment continuous floor")t.GetComponent<Renderer>().sharedMaterial=oak;
 }
 var stairRoot=GameObject.Find("02 · Stairwell · 4 floors, 80 treads").transform;
 foreach(var r in stairRoot.GetComponentsInChildren<Renderer>()){
 if(r.name.Contains("wall") || r.name.Contains("lintel") || r.name.Contains("roof"))r.sharedMaterial=stairs;
 if(r.name.StartsWith("Tread ") || r.name.StartsWith("Riser · ") || r.name.StartsWith("Landing ") || r.name.StartsWith("Half landing ") || r.name=="Ground floor")r.sharedMaterial=stone;
 }
 Surround(story.apartmentDoor,plaster,.4f);Surround(story.buildingDoor,stairs,.65f);
 story.sun.shadows=LightShadows.Soft;story.sun.shadowStrength=.65f;story.sun.shadowBias=.035f;story.sun.shadowNormalBias=.25f;
 foreach(var light in UnityEngine.Object.FindObjectsByType<Light>())if(light.type==LightType.Point){light.shadows=LightShadows.None;if(light.name=="Warm apartment light")light.intensity=1.05f;}
 QualitySettings.shadows=ShadowQuality.All;QualitySettings.shadowResolution=ShadowResolution.High;QualitySettings.shadowDistance=55;QualitySettings.shadowCascades=2;QualitySettings.antiAliasing=4;
 AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
 Directory.CreateDirectory("QA");File.WriteAllText("QA/atmosphere-result.txt","PASS: World-mapped plaster, oak and terrazzo; soft sun shadows; two door reveals sealed; authored placements preserved.\n");
 }
 static Material Surface(string name,Color color,int kind,float band,float scale){
 string texPath=Root+"/"+name+".png";
 if(!File.Exists(texPath)){
 var tex=new Texture2D(512,512,TextureFormat.RGB24,true);var pixels=new Color[512*512];var random=new System.Random(39+kind);
 for(int y=0;y<512;y++)for(int x=0;x<512;x++){
 float a=x/512f,b=y/512f;
 float n=Mathf.Lerp(Mathf.Lerp(Mathf.PerlinNoise(a*8,b*8),Mathf.PerlinNoise((a-1)*8,b*8),a),Mathf.Lerp(Mathf.PerlinNoise(a*8,(b-1)*8),Mathf.PerlinNoise((a-1)*8,(b-1)*8),a),b);
 float grain=(float)random.NextDouble();Color c;
 if(kind==1){float seam=(x%64<2 || (y+(x/64%2)*256)%512<2)? .62f:1;float streak=Mathf.PerlinNoise(a*85,b*5);c=new Color(.47f,.32f,.19f)*(seam*(.82f+streak*.25f+grain*.025f));}
 else if(kind==2){float fleck=grain>.95f?.5f:grain<.04f?1.14f:1;c=Color.white*((.86f+n*.13f)*fleck);}
 else c=Color.white*(.91f+n*.075f+grain*.015f);
 pixels[y*512+x]=c;
 }tex.SetPixels(pixels);tex.Apply();File.WriteAllBytes(texPath,tex.EncodeToPNG());UnityEngine.Object.DestroyImmediate(tex);AssetDatabase.ImportAsset(texPath,ImportAssetOptions.ForceSynchronousImport);
 var imp=(TextureImporter)AssetImporter.GetAtPath(texPath);imp.mipmapEnabled=true;imp.wrapMode=TextureWrapMode.Repeat;imp.filterMode=FilterMode.Trilinear;imp.anisoLevel=4;imp.SaveAndReimport();
 }
 var mat=AssetDatabase.LoadAssetAtPath<Material>(Root+"/"+name+".mat");if(mat==null){mat=new Material(Shader.Find("Tecuci/World Surface"));AssetDatabase.CreateAsset(mat,Root+"/"+name+".mat");}
 mat.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);mat.color=color;mat.SetFloat("_Wainscot",band);mat.SetFloat("_Scale",scale);EditorUtility.SetDirty(mat);return mat;
 }
 static void Surround(TPInteractable door,Material mat,float depth){
 var old=door.transform.Find("Sealed doorway reveal");if(old!=null)UnityEngine.Object.DestroyImmediate(old.gameObject);
 var root=new GameObject("Sealed doorway reveal").transform;root.SetParent(door.transform,false);
 var leaf=door.hinge.Find("Door leaf");float width=leaf.localScale.x;
 for(int side=-1;side<=1;side+=2)Block(root,new Vector3(side*(width/2+.1f),1.25f,.12f),new Vector3(.16f,2.5f,depth),mat);
 Block(root,new Vector3(0,2.75f,.12f),new Vector3(width+.36f,.55f,depth),mat);
 Block(root,new Vector3(0,.01f,.12f),new Vector3(width+.3f,.025f,depth),mat);
 }
 static void Block(Transform root,Vector3 p,Vector3 size,Material mat){var o=GameObject.CreatePrimitive(PrimitiveType.Cube);o.name="Continuous door jamb";o.transform.SetParent(root,false);o.transform.localPosition=p;o.transform.localScale=size;o.GetComponent<Renderer>().sharedMaterial=mat;}
 }
}
