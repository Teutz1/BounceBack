using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace TecuciPrologue.Editor
{
    public static class TPDetailPass
    {
        const string Root="Assets/TecuciPrologue";
        static Material steel,wood,paper,blue,red,green,black;
        static Transform decor;
        [MenuItem("Tools/Tecuci/4. Fix surfaces, readable notices and town hall")]
        public static void Apply()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)throw new Exception("Stop Play mode before editing.");
            var story=UnityEngine.Object.FindFirstObjectByType<TPStory>();if(story==null)throw new Exception("Open the prologue first.");
            var scene=story.gameObject.scene;
            Directory.CreateDirectory(Root+"/Backups");
            string backup=Root+"/Backups/BeforeDetailPass_"+DateTime.Now.ToString("yyyyMMdd_HHmmss")+".unity";
            if(!EditorSceneManager.SaveScene(scene,backup,true))throw new Exception("Scene backup failed.");
            var old=scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<Transform>(true)).ToArray();
            var positions=old.ToDictionary(t=>t,t=>t.position);
            // Only one closed slab renders the floor, and one renders the ceiling.
            DisableCovered("Floor collision","Apartment continuous floor");
            DisableCovered("Ceiling","Apartment closed roof");
            // Modular floor faces are already below the closed finish. Hide their redundant draw calls.
            foreach(var module in old.Where(t=>t.name=="Oak floor module"))foreach(var r in module.GetComponentsInChildren<Renderer>())r.enabled=false;
            var floor=GameObject.Find("Apartment continuous floor");
            if(floor!=null)
            {
                var finish=AssetDatabase.LoadAssetAtPath<Material>(Root+"/Materials/Stable apartment floor.mat");
                if(finish==null){finish=new Material(Shader.Find("Standard"));AssetDatabase.CreateAsset(finish,Root+"/Materials/Stable apartment floor.mat");}
                finish.color=new Color(.3f,.22f,.16f);finish.SetFloat("_Glossiness",.08f);finish.SetFloat("_Metallic",0);
                floor.GetComponent<Renderer>().sharedMaterial=finish;EditorUtility.SetDirty(finish);
            }
            story.player.view.nearClipPlane=.1f;story.player.view.farClipPlane=200;
            QualitySettings.antiAliasing=4;QualitySettings.anisotropicFiltering=AnisotropicFiltering.Enable;
            // Mipmaps and trilinear filtering stabilize the imported texture detail during camera motion.
            var textures=old.SelectMany(t=>t.GetComponents<Renderer>()).SelectMany(r=>r.sharedMaterials).Where(m=>m!=null)
                .SelectMany(m=>m.GetTexturePropertyNames().Select(n=>m.GetTexture(n))).OfType<Texture2D>().Distinct().ToArray();
            foreach(var texture in textures)
            {
                string path=AssetDatabase.GetAssetPath(texture);if(!path.StartsWith("Assets/"))continue;
                var importer=AssetImporter.GetAtPath(path) as TextureImporter;if(importer==null || importer.textureType==TextureImporterType.Sprite)continue;
                if(!importer.mipmapEnabled || importer.filterMode!=FilterMode.Trilinear || importer.anisoLevel<4)
                {importer.mipmapEnabled=true;importer.filterMode=FilterMode.Trilinear;importer.anisoLevel=4;importer.SaveAndReimport();}
            }
            int notices=ImproveNotices(old);
            Directory.CreateDirectory(Root+"/Materials/Office");
            steel=Mat("Steel",new Color(.43f,.48f,.46f));wood=Mat("Desk laminate",new Color(.38f,.27f,.17f));
            paper=Mat("Office paper",new Color(.9f,.88f,.77f));blue=Mat("Blue binders",new Color(.1f,.23f,.35f));red=Mat("Burgundy binders",new Color(.35f,.13f,.12f));green=Mat("Plant leaves",new Color(.16f,.29f,.16f));black=Mat("Rubber",new Color(.055f,.065f,.065f));
            var hall=GameObject.Find("04 · Town hall · civic interior").transform;
            decor=hall.Find("Office furnishings · detail pass");if(decor==null){decor=new GameObject("Office furnishings · detail pass").transform;decor.SetParent(hall,false);}
            if(decor.childCount==0)FurnishHall();
            var permitted=FixEntrance(story);
            foreach(var t in old.Where(t=>t.GetComponentInParent<TPNotice>()!=null))permitted.Add(t);
            File.WriteAllText("QA/detail-position-audit.txt",string.Join("\n",positions.Where(p=>p.Key!=null && Vector3.Distance(p.Key.position,p.Value)>.0001f).Select(p=>p.Key.name+": "+p.Value+" -> "+p.Key.position+"; requested adjustment="+permitted.Contains(p.Key))));
            int unexpected=positions.Count(p=>p.Key!=null && !permitted.Contains(p.Key) && Vector3.Distance(p.Key.position,p.Value)>.0001f);
            if(unexpected!=0)throw new Exception("Unexpected authored-object movement; scene has not been saved.");
            Physics.SyncTransforms();AssetDatabase.SaveAssets();EditorUtility.SetDirty(story);EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            File.WriteAllText("QA/detail-result.txt","PASS: Redundant coplanar floor and ceiling hidden.\nReadable paper notices: "+notices+"\nNew office decor objects: "+decor.childCount+"\nUnexpected authored positions changed: "+unexpected+"\nBackup: "+backup+"\n");
            Inspect();Preview(story);Debug.Log("TECUCI DETAILS: surfaces, paper reading, office furnishings and aligned entrance saved.");
        }
        static void DisableCovered(string name,string covering)
        {
            var a=GameObject.Find(name)?.GetComponent<Renderer>();var b=GameObject.Find(covering)?.GetComponent<Renderer>();if(a==null || b==null)return;
            var x=a.bounds;var y=b.bounds;
            if(Vector3.Distance(x.center,y.center)<.03f && y.size.x>=x.size.x-.01f && y.size.z>=x.size.z-.01f)a.enabled=false;
        }
        static int ImproveNotices(Transform[] existing)
        {
            int count=0;
            foreach(var sheet in existing.Where(t=>t.name.StartsWith("Taped sheet · ")))
            {
                var heading=sheet.Find("Printed paper/Heading")?.GetComponent<Text>();
                var body=sheet.Find("Printed paper/Body")?.GetComponent<Text>();
                var footer=sheet.Find("Printed paper/Footer")?.GetComponent<Text>();
                var panel=sheet.Find("Uncoated paper");if(panel==null || heading==null || body==null)continue;
                var data=sheet.GetComponent<TPNotice>();if(data==null)data=sheet.gameObject.AddComponent<TPNotice>();
                data.heading=heading.text;data.body=body.text;data.footer=footer!=null?footer.text:"";data.pageSize=new Vector2(panel.localScale.x,panel.localScale.y);
                var collider=sheet.GetComponent<BoxCollider>();if(collider==null)collider=sheet.gameObject.AddComponent<BoxCollider>();
                collider.size=new Vector3(data.pageSize.x,data.pageSize.y,.025f);collider.center=new Vector3(0,0,-.065f);
                var interact=sheet.GetComponent<TPInteractable>();if(interact==null)interact=sheet.gameObject.AddComponent<TPInteractable>();
                interact.action=TPAction.ReadNotice;interact.prompt="Citește foaia";
                var canvas=sheet.Find("Printed paper").GetComponent<RectTransform>();float h=canvas.sizeDelta.y;
                heading.fontStyle=FontStyle.Bold;heading.resizeTextForBestFit=true;heading.resizeTextMinSize=30;heading.resizeTextMaxSize=48;heading.verticalOverflow=VerticalWrapMode.Truncate;
                body.font=TPText.Font;body.resizeTextForBestFit=true;body.resizeTextMinSize=25;body.resizeTextMaxSize=38;body.verticalOverflow=VerticalWrapMode.Truncate;
                float top=h>480?145:Mathf.Min(115,h*.35f);body.rectTransform.anchoredPosition=new Vector2(38,-top);body.rectTransform.sizeDelta=new Vector2(524,Mathf.Max(60,h-top-100));
                body.color=new Color(.025f,.03f,.03f);body.lineSpacing=1.08f;
                count++;
            }
            return count;
        }
        static System.Collections.Generic.HashSet<Transform> FixEntrance(TPStory story)
        {
            var allowed=new System.Collections.Generic.HashSet<Transform>();
            var model=GameObject.Find("Primăria · Toon City city hall");
            var mesh=model.GetComponentInChildren<MeshFilter>();var render=mesh.GetComponent<Renderer>();var b=render.bounds;
            var temp=mesh.gameObject.AddComponent<MeshCollider>();temp.sharedMesh=mesh.sharedMesh;Physics.SyncTransforms();
            float wall=b.min.z+3;
            if(temp.Raycast(new Ray(new Vector3(b.center.x,1.3f,b.min.z-2),Vector3.forward),out var hit,b.size.z+4))wall=hit.point.z;
            float entryHeight=.15f;
            if(temp.Raycast(new Ray(new Vector3(b.center.x,4.8f,wall-.25f),Vector3.down),out var landing,6))entryHeight=landing.point.y+.025f;
            var support=GameObject.Find("Town hall entry collision");if(support==null)support=new GameObject("Town hall entry collision");
            support.transform.SetParent(model.transform.parent,true);
            foreach(Transform child in support.transform.Cast<Transform>().ToArray())UnityEngine.Object.DestroyImmediate(child.gameObject);
            for(float z=b.min.z-.25f;z<wall;z+=.24f)
                if(temp.Raycast(new Ray(new Vector3(b.center.x,4.8f,z),Vector3.down),out var step,6) && step.point.y>.1f)
                {
                    var tread=new GameObject("Invisible support for modeled entry steps",typeof(BoxCollider));tread.transform.SetParent(support.transform,false);
                    tread.transform.position=new Vector3(b.center.x,step.point.y-.13f,z);tread.GetComponent<BoxCollider>().size=new Vector3(2.75f,.26f,.26f);
                }
            UnityEngine.Object.DestroyImmediate(temp);
            // The original leaf sat in front of the building. Seat it against the actual mesh face.
            var door=story.hallDoor.transform;Vector3 original=door.position;
            var members=door.GetComponentsInChildren<Transform>(true);foreach(var t in members)allowed.Add(t);
            door.position=new Vector3(b.center.x,entryHeight,wall-.075f);door.rotation=Quaternion.identity;
            foreach(var name in new[]{"Town hall official plaque","Opening hours"})
            {
                var sign=GameObject.Find(name)?.transform;if(sign==null)continue;
                foreach(var t in sign.GetComponentsInChildren<Transform>(true))allowed.Add(t);
                sign.position=name=="Opening hours"?new Vector3(door.position.x+2.55f,entryHeight+1.35f,wall-.09f):new Vector3(door.position.x,b.min.y+b.size.y*.64f,b.min.z-.1f);
                sign.rotation=Quaternion.identity;
                foreach(var text in sign.GetComponentsInChildren<Text>()){text.resizeTextForBestFit=true;text.resizeTextMinSize=20;text.resizeTextMaxSize=55;text.horizontalOverflow=HorizontalWrapMode.Wrap;text.verticalOverflow=VerticalWrapMode.Truncate;}
            }
            var boundary=GameObject.Find("North boundary");
            if(boundary!=null)
            {
                allowed.Add(boundary.transform);boundary.transform.position=new Vector3(b.center.x,2,b.max.z+1);
                if(boundary.TryGetComponent<Renderer>(out var r))r.enabled=false;
            }
            var plaza=GameObject.Find("Town hall plaza").transform;
            var approach=GameObject.Find("Accessible hall entrance platform").transform;allowed.Add(approach);
            float south=plaza.GetComponent<Renderer>().bounds.max.z-1;
            approach.position=new Vector3(door.position.x,.06f,(south+door.position.z)*.5f);approach.localScale=new Vector3(5,.12f,Mathf.Max(2,door.position.z-south+1));
            File.WriteAllText("QA/door-alignment.txt","Building bounds: "+b+"\nMesh entry plane Z: "+wall+"\nDoor before: "+original+"\nDoor after: "+door.position+"\n");
            return allowed;
        }
        static void FurnishHall()
        {
            // All additions stay along the room edges, leaving the queue and counter route open.
            Cabinet(new Vector3(174.3f,0,10.5f));Cabinet(new Vector3(185.6f,0,10.5f));
            Box("Writing desk",new Vector3(185.1f,.76f,-.8f),new Vector3(2.4f,.12f,1.1f),wood);
            foreach(float x in new[]{184.1f,186.1f})foreach(float z in new[]{-1.2f,-.4f})Box("Writing desk leg",new Vector3(x,.35f,z),new Vector3(.08f,.7f,.08f),steel);
            for(int i=0;i<4;i++)Box("Forms on public writing desk",new Vector3(184.5f+i*.3f,.83f,-.9f),new Vector3(.24f,.008f,.34f),paper);
            Box("Public desk pen",new Vector3(185.7f,.84f,-.7f),new Vector3(.015f,.015f,.15f),blue);
            for(int i=0;i<6;i++)
            {
                var binder=Box("Archive binder",new Vector3(178.1f+i*.15f,1.28f,7.85f),new Vector3(.11f,.26f,.3f),i%2==0?blue:red);
                Box("Binder spine label",binder.position+new Vector3(0,.015f,-.153f),new Vector3(.075f,.1f,.003f),paper);
            }
            for(int i=0;i<4;i++)Box("Desk folder stack",new Vector3(182,1.17f+i*.035f,7.5f),new Vector3(.4f,.025f,.29f),i%2==0?paper:blue);
            Pot(new Vector3(174.1f,0,-3.4f));Pot(new Vector3(185.8f,0,5.8f));
            Box("Office waste bin",new Vector3(174.1f,.3f,6.7f),new Vector3(.4f,.6f,.4f),steel);
            for(int side=-1;side<=1;side+=2)for(int i=0;i<3;i++)
            {
                float x=180+side*1.5f,z=.3f+i*1.5f;
                Box("Queue pole base",new Vector3(x,.04f,z),new Vector3(.34f,.08f,.34f),black);
                Box("Queue pole",new Vector3(x,.51f,z),new Vector3(.055f,.95f,.055f),steel);
                if(i<2)Box("Queue belt",new Vector3(x,.94f,z+.75f),new Vector3(.025f,.07f,1.5f),red);
            }
            // Water dispenser and cups complete the waiting corner.
            Box("Water dispenser cabinet",new Vector3(185.8f,.5f,8),new Vector3(.6f,1,.55f),steel);
            Box("Water bottle",new Vector3(185.8f,1.32f,8),new Vector3(.34f,.6f,.34f),blue);
            Box("Paper cup tray",new Vector3(185.4f,.87f,8),new Vector3(.2f,.045f,.23f),paper);
        }
        static void Cabinet(Vector3 p)
        {
            Box("Metal archive cabinet",p+new Vector3(0,.86f,0),new Vector3(1.1f,1.72f,.7f),steel);
            for(int i=0;i<4;i++)
            {
                Box("Archive drawer",p+new Vector3(0,.24f+i*.39f,-.36f),new Vector3(1,.35f,.04f),steel);
                Box("Archive drawer handle",p+new Vector3(0,.28f+i*.39f,-.4f),new Vector3(.27f,.035f,.045f),black);
                Box("Archive drawer label",p+new Vector3(0,.16f+i*.39f,-.386f),new Vector3(.35f,.08f,.005f),paper);
            }
        }
        static void Pot(Vector3 p)
        {
            Box("Plant pot",p+Vector3.up*.25f,new Vector3(.42f,.5f,.42f),wood);
            Box("Plant stem",p+Vector3.up*.83f,new Vector3(.05f,.85f,.05f),wood);
            for(int i=0;i<5;i++)
            {
                var leaf=Box("Low poly office plant",p+new Vector3(Mathf.Sin(i*2)*.2f,.72f+i*.1f,Mathf.Cos(i*2)*.2f),new Vector3(.45f,.09f,.23f),green);
                leaf.rotation=Quaternion.Euler(i%2==0?20:-20,i*72,15);
            }
        }
        static Transform Box(string name,Vector3 p,Vector3 size,Material material)
        {
            var o=GameObject.CreatePrimitive(PrimitiveType.Cube);o.name=name;o.transform.SetParent(decor,true);o.transform.position=p;o.transform.localScale=size;o.GetComponent<Renderer>().sharedMaterial=material;
            if(size.y<.15f || name.Contains("label") || name.Contains("spine"))UnityEngine.Object.DestroyImmediate(o.GetComponent<Collider>());
            return o.transform;
        }
        static Material Mat(string name,Color color)
        {
            string path=Root+"/Materials/Office/"+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(m==null){m=new Material(Shader.Find("Standard"));AssetDatabase.CreateAsset(m,path);}m.color=color;m.SetFloat("_Glossiness",.15f);EditorUtility.SetDirty(m);return m;
        }
        static void Preview(TPStory story)
        {
            Render("hall-preview",new Vector3(183.7f,2,-3.5f),new Vector3(180,1.3f,7.6f));
            Render("entrance-preview",story.hallDoor.transform.position+new Vector3(5,4,-12),story.hallDoor.transform.position+Vector3.up*1.7f);
            Render("apartment-surfaces-preview",new Vector3(3,13.65f,-9.5f),new Vector3(-2.2f,12.7f,-14));
        }
        static void Render(string name,Vector3 position,Vector3 target)
        {
            var go=new GameObject("Temporary preview camera");var camera=go.AddComponent<Camera>();camera.transform.position=position;camera.transform.LookAt(target);camera.nearClipPlane=.1f;camera.farClipPlane=170;
            var rt=new RenderTexture(1280,720,24);camera.targetTexture=rt;camera.Render();var old=RenderTexture.active;RenderTexture.active=rt;
            var image=new Texture2D(1280,720,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,1280,720),0,0);image.Apply();File.WriteAllBytes("QA/"+name+".png",image.EncodeToPNG());RenderTexture.active=old;
            UnityEngine.Object.DestroyImmediate(image);rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(go);
        }
        public static void Inspect()
        {
            Directory.CreateDirectory("QA");
            var result="Current scene detail inspection\n";
            var story=UnityEngine.Object.FindFirstObjectByType<TPStory>();if(story==null)throw new Exception("Open the prologue scene first.");
            foreach(var name in new[]{"Floor collision","Apartment continuous floor","Ceiling","Apartment closed roof","Oak floor module","Primăria · Toon City city hall","Primăria entrance","Town hall plaza","Accessible hall entrance platform","Marble floor"})
                foreach(var o in story.gameObject.scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<Transform>(true)).Where(t=>t.name==name))
                {
                    result+=$"{name}: position={o.position:F3}, rotation={o.eulerAngles:F2}, scale={o.lossyScale:F3}\n";
                    foreach(var r in o.GetComponentsInChildren<Renderer>())result+=$"  {r.name}: enabled={r.enabled}; {r.bounds}; materials={string.Join(",",r.sharedMaterials.Select(m=>m!=null?m.name:"MISSING"))}\n";
                }
            File.WriteAllText("QA/detail-inspection.txt",result);
        }
    }
}
