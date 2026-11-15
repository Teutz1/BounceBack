using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace TecuciPrologue.Editor
{
    public static class TPPolish
    {
        const string Root="Assets/TecuciPrologue";
        static Font font;
        static Material paper,shadow,tape,ink,cork;
        struct Pose { public Vector3 position; public Quaternion rotation; }

        [MenuItem("Tools/Tecuci/3. Apply paper notices and Romanian font")]
        public static void Apply()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Oprește Play înainte de aplicarea stilului.");
            var story=UnityEngine.Object.FindFirstObjectByType<TPStory>();
            if(story==null)throw new InvalidOperationException("Deschide scena TecuciPrologue înainte de aplicare.");
            var scene=story.gameObject.scene;
            if(string.IsNullOrEmpty(scene.path))throw new InvalidOperationException("Salvează mai întâi scena curentă.");
            Directory.CreateDirectory(Root+"/Backups");
            string backup=Root+"/Backups/BeforePaperPolish_"+DateTime.Now.ToString("yyyyMMdd_HHmmss")+".unity";
            if(!EditorSceneManager.SaveScene(scene,backup,true))throw new IOException("Nu am putut salva copia scenei.");
            var existing=scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<Transform>(true)).ToArray();
            var poses=existing.ToDictionary(t=>t,t=>new Pose {position=t.position,rotation=t.rotation});
            AssetDatabase.ImportAsset(Root+"/Resources/TecuciPrologue/Fonts/Inter-Regular.ttf",ImportAssetOptions.ForceSynchronousImport);
            font=AssetDatabase.LoadAssetAtPath<Font>(Root+"/Resources/TecuciPrologue/Fonts/Inter-Regular.ttf");
            if(font==null)throw new InvalidOperationException("Fontul Inter nu s-a importat.");
            Directory.CreateDirectory(Root+"/Materials/Paper");
            paper=Material("Warm paper",new Color(.93f,.91f,.84f));
            shadow=Material("Paper shadow",new Color(.18f,.16f,.12f));
            tape=Material("Masking tape",new Color(.77f,.70f,.48f));
            ink=Material("Map ink",new Color(.22f,.24f,.24f));
            cork=Material("Map blocks",new Color(.69f,.7f,.66f));
            foreach(var text in existing.SelectMany(t=>t.GetComponents<Text>()))
            {
                Undo.RecordObject(text,"Romanian font");text.font=font;text.text=TPText.Clean(text.text);
                text.verticalOverflow=VerticalWrapMode.Overflow;text.alignByGeometry=false;text.lineSpacing=1.08f;
                EditorUtility.SetDirty(text);
            }
            foreach(var text in existing.SelectMany(t=>t.GetComponents<TextMesh>()))
            {
                Undo.RecordObject(text,"Romanian font");text.font=font;text.text=TPText.Clean(text.text);
                text.GetComponent<Renderer>().sharedMaterial=font.material;
            }
            story.ui.font=font;EditorUtility.SetDirty(story.ui);
            Notice("Dimineață",.85f,.64f,"NU UITA CEREREA.","Și buletinul.\n\nOriginal + copie.\nCopia nu ține loc de original.","— un vecin bine intenționat",false);
            Notice("Counter mounted plaque",1.02f,.62f,"GHIȘEUL 01","Se primesc dosare COMPLETE.\n\nPentru dosare incomplete:\nacelași ghișeu, altă zi.","CERERI ȘI PETIȚII",true);
            Notice("Official header",1.65f,.93f,"PRIMĂRIA ORAȘULUI TECUCI","RELAȚII CU PUBLICUL\n\nProgram: 08:00 – 12:00\n\nVă rugăm să pregătiți actele\nînainte să ajungeți la ghișeu.","Compartimentul cereri, petiții și reveniri",false);
            Notice("Queue ticket display",.65f,.92f,"LA RÂND","001\n\nPăstrați numărul.\nRăbdarea, după posibilități.","Vă mulțumim pentru înțelegere.",true);
            Notice("Clerk desk nameplate",.73f,.29f,"XSLAYDER","RELAȚII CU PUBLICUL","Bateți ușor. Sistemul merge greu.",false);
            var noticeBoard=Find("Notice board");
            if(noticeBoard!=null)
            {
                HideOldPrint(noticeBoard);
                var layout=GeneratedRoot(noticeBoard,"Paper notice design");
                Sheet(layout,new Vector3(-1.0f,.08f,0),new Vector2(.87f,1.22f),-1.3f,"ACTE NECESARE","□ Cerere completată\n□ Copie CI\n□ Dosar cu șină\n\nActele se depun în ordinea\nîn care vi se cer.","Lipsa unui act prelungește aventura.",true);
                Sheet(layout,new Vector3(0,-.05f,-.002f),new Vector2(.87f,1.22f),1.1f,"PROGRAM CU PUBLICUL","LUNI – VINERI\n08:00 – 12:00\n\nPauză: 10:00 – 10:30\n\nDupă program nu se mai\nprimesc «doar o întrebare».","Afișat astăzi. Valabil până se schimbă.",false);
                Sheet(layout,new Vector3(1.0f,.1f,-.004f),new Vector2(.87f,1.22f),-2,"ANUNȚ IMPORTANT","Dacă sistemul nu merge,\nvă rugăm să reveniți.\n\nDacă merge, vă rugăm\nsă aveți toate copiile.","Conducerea",true);
            }
            var map=Find("Framed city map");
            if(map!=null)
            {
                foreach(var r in map.GetComponentsInChildren<MeshRenderer>(true))
                {
                    if(r.name.Contains("backing"))r.enabled=false;
                    else r.sharedMaterial=r.name.Contains("road") || r.name.Contains("street")?ink:cork;
                }
                foreach(var image in map.GetComponentsInChildren<Image>(true))image.color=image.gameObject.name=="Printed face"?new Color(.94f,.93f,.86f):Color.clear;
                foreach(var t in map.GetComponentsInChildren<Text>(true)){t.color=new Color(.09f,.12f,.13f);t.font=font;t.resizeTextMinSize=28;}
                var layer=GeneratedRoot(map,"Paper map mounting");
                Quad(layer,"Map paper",Vector3.zero,new Vector3(2.77f,1.92f,.006f),paper,-.02f);
                AddTape(layer,new Vector2(2.7f,1.85f),-.1f);
            }
            foreach(var floor in existing.Where(t=>t.name.StartsWith("Floor sign ")))
            {
                string number=floor.name.Substring("Floor sign ".Length);
                MakeNotice(floor,.61f,.78f,number=="0"?"PARTER":"ETAJUL "+number,number=="0"?"IEȘIRE →\n\nVă rugăm să închideți ușa.":"↓ PARTER\n\nLiftul nu funcționează.\nDin nou.","ASOCIAȚIA DE PROPRIETARI",false);
            }
            Notice("Exit plaque",.62f,.3f,"IEȘIRE →","Închideți ușa, vă rugăm.","",false);
            // Existing tree boxes enclosed their entire crowns, blocking sidewalk traffic.
            foreach(var tree in existing.Where(t=>t.name=="Street tree"))
            {
                Undo.RegisterFullObjectHierarchyUndo(tree.gameObject,"Tree trunk collision");
                if(tree.TryGetComponent<BoxCollider>(out var old))UnityEngine.Object.DestroyImmediate(old);
                var capsule=tree.GetComponent<CapsuleCollider>();if(capsule==null)capsule=tree.gameObject.AddComponent<CapsuleCollider>();
                var s=tree.lossyScale;capsule.radius=.2f/Mathf.Max(.001f,Mathf.Max(Mathf.Abs(s.x),Mathf.Abs(s.z)));
                capsule.height=2.1f/Mathf.Max(.001f,Mathf.Abs(s.y));capsule.center=Vector3.up*(1.05f/Mathf.Max(.001f,Mathf.Abs(s.y)));capsule.direction=1;
            }
            int moved=poses.Count(p=>p.Key!=null && ((p.Key.position-p.Value.position).sqrMagnitude>.000001f || Quaternion.Angle(p.Key.rotation,p.Value.rotation)>.001f));
            if(moved!=0)throw new InvalidOperationException("O transformare existentă s-a schimbat; scena nu a fost salvată. Verifică Undo.");
            AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            Directory.CreateDirectory("QA");File.WriteAllText("QA/polish-result.txt","PASS: Existing object positions/rotations changed: "+moved+"\nBackup: "+backup+"\nFont: Inter Regular, embedded, Romanian glyphs\nPaper notices applied. Tree collision fits trunks.\n");
            Inspect();Debug.Log("TECUCI POLISH: paper notices and Romanian font applied; authored positions preserved.");
        }
        static Transform Find(string name) { var o=GameObject.Find(name);return o!=null?o.transform:null; }
        static void Notice(string name,float width,float height,string heading,string body,string footer,bool stamp)
        {var root=Find(name);if(root!=null)MakeNotice(root,width,height,heading,body,footer,stamp);}
        static void MakeNotice(Transform root,float width,float height,string heading,string body,string footer,bool stamp)
        {
            Undo.RegisterFullObjectHierarchyUndo(root.gameObject,"Paper notice");HideOldPrint(root);
            var data=root.GetComponent<TPNotice>();if(data==null)data=root.gameObject.AddComponent<TPNotice>();data.heading=heading;data.body=body;data.footer=footer;
            Sheet(GeneratedRoot(root,"Paper notice design"),Vector3.zero,new Vector2(width,height),-.5f,heading,body,footer,stamp);
        }
        static void HideOldPrint(Transform root)
        {
            foreach(var c in root.GetComponentsInChildren<Canvas>(true))c.gameObject.SetActive(false);
            foreach(var r in root.GetComponentsInChildren<MeshRenderer>(true))r.enabled=false;
        }
        static Transform GeneratedRoot(Transform parent,string name)
        {
            var old=parent.Find(name);if(old!=null)UnityEngine.Object.DestroyImmediate(old.gameObject);
            var root=new GameObject(name).transform;root.SetParent(parent,false);return root;
        }
        static void Sheet(Transform parent,Vector3 position,Vector2 size,float tilt,string heading,string body,string footer,bool stamp)
        {
            var sheet=new GameObject("Taped sheet · "+heading).transform;sheet.SetParent(parent,false);sheet.localPosition=position;sheet.localRotation=Quaternion.Euler(0,0,tilt);
            Quad(sheet,"Soft paper shadow",new Vector3(.009f,-.012f,0),new Vector3(size.x+.012f,size.y+.012f,.002f),shadow,-.05f);
            Quad(sheet,"Uncoated paper",Vector3.zero,new Vector3(size.x,size.y,.004f),paper,-.057f);
            AddTape(sheet,size,-.07f);
            var page=new GameObject("Printed paper",typeof(RectTransform),typeof(Canvas));page.transform.SetParent(sheet,false);
            page.GetComponent<Canvas>().renderMode=RenderMode.WorldSpace;
            float height=600*size.y/size.x;
            var rect=page.GetComponent<RectTransform>();rect.sizeDelta=new Vector2(600,height);rect.localScale=Vector3.one*size.x/600;rect.localPosition=new Vector3(0,0,-.072f);
            float titleSize=size.y<size.x*.5f?38:42;
            Print(page.transform,"Heading",heading,38,28,524,96,(int)titleSize,FontStyle.Bold,new Color(.08f,.09f,.1f));
            Print(page.transform,"Body",body,38,Mathf.Min(145,height*.34f),524,Mathf.Max(90,height-210),30,FontStyle.Normal,new Color(.13f,.14f,.14f));
            if(!string.IsNullOrEmpty(footer))Print(page.transform,"Footer",footer,38,Mathf.Max(height-65,130),524,54,18,FontStyle.Italic,new Color(.33f,.32f,.29f));
            if(stamp && height>400)
            {
                var mark=Print(page.transform,"Ink stamp","ÎNREGISTRAT\nNR. 404",320,height-175,210,90,25,FontStyle.Bold,new Color(.51f,.17f,.13f,.78f));
                mark.rectTransform.localRotation=Quaternion.Euler(0,0,-7);
            }
        }
        static Text Print(Transform parent,string name,string text,float x,float y,float width,float height,int size,FontStyle style,Color color)
        {
            var o=new GameObject(name,typeof(RectTransform),typeof(Text));o.transform.SetParent(parent,false);
            var rect=o.GetComponent<RectTransform>();rect.anchorMin=rect.anchorMax=new Vector2(0,1);rect.pivot=new Vector2(0,1);rect.anchoredPosition=new Vector2(x,-y);rect.sizeDelta=new Vector2(width,height);
            var t=o.GetComponent<Text>();t.font=font;t.text=TPText.Clean(text);t.fontSize=size;t.fontStyle=style;t.color=color;t.lineSpacing=1.12f;t.raycastTarget=false;t.verticalOverflow=VerticalWrapMode.Overflow;return t;
        }
        static void AddTape(Transform parent,Vector2 size,float z)
        {
            for(int side=-1;side<=1;side+=2)
            {
                var strip=Quad(parent,"Masking tape",new Vector3(side*size.x*.34f,size.y*.46f,0),new Vector3(Mathf.Min(.18f,size.x*.26f),.045f,.001f),tape,z);
                strip.localRotation=Quaternion.Euler(0,0,side*13);
            }
        }
        static Transform Quad(Transform parent,string name,Vector3 p,Vector3 size,Material material,float z)
        {
            var o=GameObject.CreatePrimitive(PrimitiveType.Cube);o.name=name;o.transform.SetParent(parent,false);o.transform.localPosition=p+Vector3.forward*z;o.transform.localScale=size;
            UnityEngine.Object.DestroyImmediate(o.GetComponent<Collider>());o.GetComponent<Renderer>().sharedMaterial=material;return o.transform;
        }
        static Material Material(string name,Color color)
        {
            string path=Root+"/Materials/Paper/"+name+".mat";
            var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(mat==null){mat=new Material(Shader.Find("Standard"));AssetDatabase.CreateAsset(mat,path);}
            mat.color=color;mat.SetFloat("_Glossiness",.03f);EditorUtility.SetDirty(mat);return mat;
        }
        public static void Inspect()
        {
            Directory.CreateDirectory("QA");
            var result="Pedestrian inspection\n";
            foreach(var p in UnityEngine.Object.FindObjectsByType<TPPedestrian>(FindObjectsInactive.Include))
            {
                var c=p.GetComponent<CharacterController>();var a=p.GetComponentInChildren<Animator>();
                result+=$"{p.name}: feet={p.transform.position}; scale={p.transform.lossyScale}; capsule={c.bounds}; route={p.a} -> {p.b}; animator={(a!=null?a.runtimeAnimatorController?.name:"MISSING")}\n";
            }
            foreach(var t in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include).Where(t=>t.name=="Street tree"))
                result+=$"Tree {t.position}: collider={t.GetComponent<Collider>()?.bounds}\n";
            File.WriteAllText("QA/polish-inspection.txt",result);
        }
    }
}
