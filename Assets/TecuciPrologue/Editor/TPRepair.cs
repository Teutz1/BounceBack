using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TecuciPrologue.Editor
{
    public static class TPRepair
    {
        [MenuItem("Tools/Tecuci/Repair bed, building and boundaries")]
        public static void ApplyMenu() { Apply(); }

        public static void Apply(bool save=true)
        {
            if(EditorApplication.isPlaying)throw new System.InvalidOperationException("Stop Play mode before repairing the scene.");
            var story=Object.FindFirstObjectByType<TPStory>();
            if(story==null)throw new System.InvalidOperationException("Open TecuciPrologue.unity first.");
            var bed=GameObject.Find("Bed · Apartment Kit");
            if(bed==null)throw new System.InvalidOperationException("Apartment Kit bed is missing.");
            Material plaster=AssetDatabase.LoadAssetAtPath<Material>("Assets/TecuciPrologue/Materials/Ivory plaster.mat");
            Material oak=AssetDatabase.LoadAssetAtPath<Material>("Assets/TecuciPrologue/Materials/Oak.mat");
            var apartment=GameObject.Find("01 · Apartment Kit · fourth floor").transform;
            var stairs=GameObject.Find("02 · Stairwell · 4 floors, 80 treads").transform;
            var city=GameObject.Find("03 · Tecuci · Toon City & Low Poly Road").transform;
            // The imported bed's long axis is X. The original fit used its short axis and doubled its size.
            bed.transform.rotation=Quaternion.identity;
            Bounds bounds=BoundsOf(bed);
            bed.transform.localScale*=2.3f/bounds.size.x;
            bed.transform.SetPositionAndRotation(new Vector3(-2.8f,12,-14),Quaternion.Euler(0,90,0));
            bounds=BoundsOf(bed);
            var pillow=bed.GetComponentsInChildren<Renderer>().First(r=>r.name.Contains("Pillow"));
            float floor=12.03f;
            Vector3 lying=new Vector3(bounds.center.x,Mathf.Max(pillow.bounds.max.y+.17f,bounds.max.y+.14f),pillow.bounds.center.z-.05f);
            Vector3 seated=new Vector3(lying.x,Mathf.Max(lying.y+.43f,floor+1.5f),lying.z-.2f);
            Vector3 edge=new Vector3(bounds.max.x+.45f,floor+1.45f,lying.z-.3f);
            Vector3 standing=edge+new Vector3(.15f,.17f,0);
            story.wakeLying=Pose("Wake pose · above pillow",apartment,lying,new Vector3(-68,180,-3));
            story.wakeSeated=Pose("Wake pose · seated",apartment,seated,new Vector3(-5,95,3));
            story.wakeEdge=Pose("Wake pose · beside mattress",apartment,edge,new Vector3(8,40,0));
            story.wakeStanding=Pose("Wake pose · standing clear",apartment,standing,new Vector3(8,24,0));

            foreach(var wall in apartment.GetComponentsInChildren<Transform>().Where(t=>t.name=="Wall collision"))
            {
                // Keep the kit surface while backing every single-sided module with closed geometry.
                var renderer=wall.GetComponent<MeshRenderer>();
                if(renderer==null)renderer=wall.gameObject.AddComponent<MeshRenderer>();
                renderer.sharedMaterial=plaster;
                var size=wall.localScale;
                if(size.x<size.z)size.x=.188f;else size.z=.188f;
                wall.localScale=size;
            }
            // Close the complete apartment volume below the furnished fourth floor.
            Solid("Our block lower facade",city,new Vector3(0,6,-7),new Vector3(10.2f,12,.22f),plaster);
            Solid("Block lower west shell",city,new Vector3(-5.02f,6,-12),new Vector3(.24f,12,10.2f),plaster);
            Solid("Block lower south shell",city,new Vector3(0,6,-17),new Vector3(10.25f,12,.24f),plaster);
            Solid("Block lower east shell",city,new Vector3(5.02f,6,-12),new Vector3(.24f,12,10.2f),plaster);
            Solid("Stairwell west wall",stairs,new Vector3(5.15f,7.5f,-14.65f),new Vector3(.24f,15.3f,8.9f),plaster);
            Solid("Stairwell west upper corner",stairs,new Vector3(5.15f,13.55f,-7.6f),new Vector3(.24f,3.1f,1.2f),plaster);
            Solid("Stairwell east wall",stairs,new Vector3(12,7.5f,-13),new Vector3(.24f,15.3f,12.25f),plaster);
            Solid("Stairwell south wall",stairs,new Vector3(8.55f,7.5f,-19),new Vector3(7.15f,15.3f,.24f),plaster);
            // Only the ground-floor entrance remains open in the north facade.
            Solid("Stairwell north wall left",stairs,new Vector3(6.2f,7.5f,-7),new Vector3(2.6f,15.3f,.24f),plaster);
            Solid("Stairwell north wall right",stairs,new Vector3(10.8f,7.5f,-7),new Vector3(2.6f,15.3f,.24f),plaster);
            Solid("Stairwell entry lintel",stairs,new Vector3(8.5f,8.89f,-7),new Vector3(2.1f,12.52f,.24f),plaster);
            Solid("Apartment continuous floor",apartment,new Vector3(0,11.86f,-12),new Vector3(10.2f,.26f,10.2f),oak);
            Solid("Apartment closed roof",apartment,new Vector3(0,15.16f,-12),new Vector3(10.25f,.24f,10.2f),plaster);
            // Treads gain solid risers, removing visible slits without changing their walking heights.
            foreach(var tread in stairs.GetComponentsInChildren<Transform>().Where(t=>t.name.StartsWith("Tread ")))
            {
                Vector3 position=tread.position;
                var solid=Solid("Riser · "+tread.name,stairs,position-Vector3.up*.13f,new Vector3(2.5f,.26f,.62f),AssetDatabase.LoadAssetAtPath<Material>("Assets/TecuciPrologue/Materials/Pavement.mat"));
                solid.GetComponent<Collider>().enabled=false;
            }
            foreach(var boundary in city.GetComponentsInChildren<Transform>().Where(t=>t.name=="District boundary"))
            {
                // Collider dimensions stay intact; no renderer or material remains on the limit.
                if(boundary.TryGetComponent<Renderer>(out var renderer))Object.DestroyImmediate(renderer);
                if(boundary.TryGetComponent<MeshFilter>(out var mesh))Object.DestroyImmediate(mesh);
            }
            // Seal the fourth-floor door opening tightly to its frame rather than leaving side gaps.
            Solid("Apartment door south jamb",apartment,new Vector3(5,13.18f,-10.05f),new Vector3(.22f,2.36f,.3f),plaster);
            // A continuous surface under the whole district prevents cracks at the pavement/plaza joins.
            var ground=GameObject.Find("City ground");
            if(ground!=null){ ground.transform.position=new Vector3(0,-.35f,5);ground.transform.localScale=new Vector3(180,.5f,130); }
            Physics.SyncTransforms();
            EditorUtility.SetDirty(story);
            EditorSceneManager.MarkSceneDirty(story.gameObject.scene);
            if(save)EditorSceneManager.SaveScene(story.gameObject.scene);
            Inspect();
            File.WriteAllText("QA/repair-result.txt","Bed length: "+BoundsOf(bed).size+"\nPillow top: "+pillow.bounds.max.y+"\nLying eye height: "+lying.y+"\nStanding feet: "+(standing-Vector3.up*1.62f)+"\nDistrict boundaries: collider only.\nClosed wall backing, four lower facades, upper stairwell corners and stair risers repaired.");
            Debug.Log("TECUCI REPAIR: bed camera, building shell and invisible boundaries saved.");
        }

        static Bounds BoundsOf(GameObject o)
        {
            var renderers=o.GetComponentsInChildren<Renderer>();var b=renderers[0].bounds;
            foreach(var r in renderers)b.Encapsulate(r.bounds);return b;
        }
        static Transform Pose(string name,Transform parent,Vector3 position,Vector3 rotation)
        {
            var t=parent.Find(name);if(t==null){t=new GameObject(name).transform;t.SetParent(parent,false);}
            t.SetPositionAndRotation(position,Quaternion.Euler(rotation));return t;
        }
        static GameObject Solid(string name,Transform parent,Vector3 position,Vector3 size,Material material)
        {
            var t=parent.Find(name);
            var o=t!=null?t.gameObject:GameObject.CreatePrimitive(PrimitiveType.Cube);
            o.name=name;o.transform.SetParent(parent,false);o.transform.SetPositionAndRotation(position,Quaternion.identity);o.transform.localScale=size;
            o.GetComponent<Renderer>().sharedMaterial=material;
            return o;
        }
        public static void Inspect()
        {
            var bed=GameObject.Find("Bed · Apartment Kit");
            var text="Bed renderers:\n";
            if(bed!=null) foreach(var r in bed.GetComponentsInChildren<Renderer>()) text+=r.name+" "+r.bounds+"\n";
            Physics.SyncTransforms();
            text+="\nPlaza colliders:\n";
            foreach(var c in Physics.OverlapBox(new Vector3(0,.9f,7.6f),new Vector3(1,1,1)))text+=c.name+" "+c.bounds+"\n";
            Directory.CreateDirectory("QA");File.WriteAllText("QA/repair-inspection.txt",text);
        }
    }
}
