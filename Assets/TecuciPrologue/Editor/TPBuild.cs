using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Rendering;
using BounceRooms;

namespace TecuciPrologue.Editor
{
    public static class TPBuild
    {
        const string Root = "Assets/TecuciPrologue";
        public const string ScenePath = Root + "/Scenes/TecuciPrologue.unity";
        static TPStory story;
        static Material plaster, dark, brass, white, wood, concrete, asphalt, green, red, fluorescent, skin;
        static Font font;
        static string[] allPrefabs;
        static Transform group;
        static string OutputRoot { get { return Path.GetFullPath(Path.Combine(Application.dataPath,"../../../..","outputs")); } }

        [MenuItem("Tools/Tecuci/1. Assemble prologue")]
        public static void Assemble()
        {
            Directory.CreateDirectory(Root + "/Scenes"); Directory.CreateDirectory(Root + "/Materials");
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            allPrefabs = AssetDatabase.FindAssets("t:Prefab").Select(AssetDatabase.GUIDToAssetPath).ToArray();
            font = TPText.Font;
            plaster = Mat("Ivory plaster",new Color(.76f,.74f,.65f));
            dark = Mat("Petrol enamel",new Color(.065f,.15f,.16f));
            brass = Mat("Brass",new Color(.67f,.49f,.22f),.45f);
            white = Mat("Warm paper",new Color(.94f,.92f,.82f));
            wood = Mat("Oak",new Color(.32f,.19f,.11f));
            concrete = Mat("Pavement",new Color(.45f,.46f,.43f));
            asphalt = Mat("Asphalt",new Color(.12f,.14f,.15f));
            green = Mat("Park grass",new Color(.29f,.43f,.28f));
            red = Mat("Brick",new Color(.45f,.22f,.15f));
            fluorescent = Mat("Fluorescent",new Color(1,.94f,.67f),0,true);
            skin = Mat("Player hands",new Color(.64f,.42f,.28f));
            story = new GameObject("Tecuci · Story director").AddComponent<TPStory>();
            story.ui = story.gameObject.AddComponent<TPUI>(); story.ui.story = story;
            var player = new GameObject("Rafael · first person",typeof(CharacterController),typeof(TPPlayer));
            story.player = player.GetComponent<TPPlayer>(); story.player.story = story;
            var cameraObject = new GameObject("First person camera",typeof(Camera),typeof(AudioListener));
            cameraObject.transform.SetParent(player.transform,false); cameraObject.transform.localPosition = Vector3.up*1.62f;
            var cam = cameraObject.GetComponent<Camera>(); cam.tag = "MainCamera"; cam.fieldOfView = 72;
            cam.nearClipPlane = .055f; cam.farClipPlane = 220; cam.backgroundColor = new Color(.67f,.77f,.78f);
            cam.clearFlags = CameraClearFlags.Skybox; story.player.view = cam;
            var held = Document("Held application",Vector3.zero,false);
            held.transform.SetParent(cameraObject.transform,false); held.transform.localPosition = new Vector3(0,-.13f,.53f);
            held.transform.localRotation = Quaternion.Euler(12,0,-5); held.transform.localScale = Vector3.one*.75f;
            story.heldPaper = held.transform;
            var handRoot = new GameObject("Reaching hand"); handRoot.transform.SetParent(cameraObject.transform,false);
            group = handRoot.transform;
            Cube("Sleeve",Vector3.zero,new Vector3(.12f,.15f,.4f),dark,false).transform.localPosition = new Vector3(.08f,-.16f,-.14f);
            Cube("Hand",Vector3.zero,new Vector3(.12f,.065f,.19f),skin,false).transform.localPosition = Vector3.zero;
            for(int f=0; f<4; f++) Cube("Finger",Vector3.zero,new Vector3(.022f,.055f,.1f),skin,false).transform.localPosition = new Vector3(-.043f+f*.028f,.002f,.115f);
            group = null; story.hand = handRoot.transform;
            story.sun = Sun();
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(.67f,.72f,.72f);
            RenderSettings.ambientEquatorColor = new Color(.47f,.48f,.43f);
            RenderSettings.ambientGroundColor = new Color(.26f,.25f,.21f);
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(.67f,.74f,.72f); RenderSettings.fogDensity = .0045f;
            var sky = new Material(Shader.Find("Skybox/Procedural")); sky.SetColor("_SkyTint",new Color(.53f,.65f,.71f)); sky.SetFloat("_Exposure",1.1f);
            sky = Save(sky,"Morning sky"); RenderSettings.skybox = sky;
            QualitySettings.shadows = ShadowQuality.HardOnly; QualitySettings.shadowDistance = 45; QualitySettings.shadowResolution = ShadowResolution.Medium;
            Apartment(); Stairwell(); City(); TownHallInterior(); BackroomsArrival();
            TPRepair.Apply(false);
            story.roomTone = Resources.Load<AudioClip>("BounceRooms/Audio/Hum");
            story.player.transform.position = new Vector3(-1.15f,12.03f,-13.5f);
            EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(),ScenePath);
            EditorBuildSettings.scenes = new[] {
                new EditorBuildSettingsScene(ScenePath,true),
                new EditorBuildSettingsScene("Assets/BounceRooms/Scenes/BounceRooms.unity",true)
            };
            PlayerSettings.companyName = "BounceBack"; PlayerSettings.productName = "BounceBack - O zi in Tecuci";
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.defaultScreenWidth = 1600; PlayerSettings.defaultScreenHeight = 900;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed; PlayerSettings.runInBackground = false;
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.initialMemorySize = 256;
            PlayerSettings.WebGL.maximumMemorySize = 1024;
            PlayerSettings.defaultWebScreenWidth = 1280; PlayerSettings.defaultWebScreenHeight = 720;
            PlayerSettings.WebGL.template = "PROJECT:Tecuci";
            AssetDatabase.SaveAssets();
            Audit(); Debug.Log("TECUCI: assembled prologue successfully.");
        }

        static void Apartment()
        {
            group = new GameObject("01 · Apartment Kit · fourth floor").transform;
            // Real modular kit pieces, furnished as a compact studio rather than the vendor demo scene.
            for (int x=0;x<4;x++) for(int z=0;z<4;z++)
                Exact("Oak floor module","Int_apt_01_Floor_01",new Vector3(-3.75f+x*2.5f,11.92f,-15.75f+z*2.5f),new Vector3(2.5f,.08f,2.5f),false);
            Cube("Floor collision",new Vector3(0,11.86f,-12),new Vector3(10,.26f,10),wood);
            Cube("Ceiling",new Vector3(0,15.16f,-12),new Vector3(10,.24f,10),plaster);
            Wall(new Vector3(-5,13.55f,-12),new Vector3(.2f,3.1f,10));
            Wall(new Vector3(0,13.55f,-17),new Vector3(10,3.1f,.2f));
            Wall(new Vector3(5,13.55f,-13.65f),new Vector3(.2f,3.1f,6.7f));
            Wall(new Vector3(5,13.55f,-7.6f),new Vector3(.2f,3.1f,1.2f));
            Cube("Door lintel",new Vector3(5,14.75f,-9.05f),new Vector3(.2f,.7f,1.8f),plaster);
            Wall(new Vector3(-3.95f,13.55f,-7),new Vector3(2.1f,3.1f,.2f));
            Wall(new Vector3(3.35f,13.55f,-7),new Vector3(3.3f,3.1f,.2f));
            Cube("Window sill",new Vector3(-.6f,12.48f,-7),new Vector3(4.6f,.96f,.25f),plaster);
            Cube("Window header",new Vector3(-.6f,14.92f,-7),new Vector3(4.6f,.45f,.23f),plaster);
            Cube("Window ledge",new Vector3(-.6f,12.99f,-7.14f),new Vector3(4.7f,.1f,.42f),white);
            foreach(float x in new[]{-2.85f,-.6f,1.65f}) Cube("Window frame",new Vector3(x,13.85f,-7.02f),new Vector3(.07f,1.7f,.12f),dark);
            Cube("Window top frame",new Vector3(-.6f,14.7f,-7.02f),new Vector3(4.6f,.07f,.12f),dark);
            // Invisible pane prevents falling, without tinting the city view.
            var pane = new GameObject("Closed window collision",typeof(BoxCollider)); pane.transform.SetParent(group);
            pane.transform.position = new Vector3(-.6f,13.8f,-7); pane.GetComponent<BoxCollider>().size = new Vector3(4.6f,2,.1f);
            Model("Bed · Apartment Kit","Bed_Apt_01_01",new Vector3(-2.8f,12,-14),2.3f,0,90);
            Model("Bedside table","Table_End_01",new Vector3(-4.15f,12,-13),.65f,1);
            Model("Bedside lamp","Lamp_Table_Apt_01",new Vector3(-4.15f,12.65f,-13),.4f,1,0,false);
            Model("Dresser","Dresser_Apt_01",new Vector3(-4.3f,12,-9.3f),1.15f,1,90);
            Model("Dining table","Table_Dining_Apt_01",new Vector3(.7f,12,-11.3f),.78f,1);
            Model("Dining chair","Chair_Apt_01",new Vector3(.65f,12,-12.7f),.95f,1,0);
            Model("Kitchen cabinets","Cabinet_Base_Sink_01",new Vector3(3.9f,12,-15.8f),.92f,1,180);
            Model("Fridge","Fridge_01",new Vector3(2.4f,12,-16),1.85f,1,0);
            Model("Range","Stove_01",new Vector3(.9f,12,-16),.92f,1,0);
            Model("Sofa","Sofa_Apt_01",new Vector3(3.9f,12,-13.2f),1f,1,270);
            Model("Floor lamp","Lamp_Floor_Apt_01",new Vector3(4.15f,12,-11.5f),1.8f,1);
            Exact("Rug","Rug_Apt_01",new Vector3(-.7f,12.015f,-13.9f),new Vector3(2.8f,.015f,2),false);
            Model("Ceiling light","Lamp_Ceiling_Apt_01",new Vector3(0,14.65f,-12),.3f,1,0,false);
            Point("Warm apartment light",new Vector3(0,14.65f,-12),new Color(1,.83f,.61f),1.4f,9);
            Point("Window bounce",new Vector3(-.5f,14,-8),new Color(.78f,.89f,1),1.2f,7);
            var paper = Document("Job application on table",new Vector3(.7f,12.795f,-11.3f),true);
            paper.transform.rotation = Quaternion.Euler(90,0,12);
            story.paper = paper.AddComponent<TPInteractable>(); story.paper.action = TPAction.Paper; story.paper.prompt = "Ia job application-ul";
            story.apartmentDoor = Door("Apartment door",new Vector3(5,12,-9.05f),90,1.7f,TPAction.ApartmentDoor,"Deschide ușa apartamentului");
            MapBoard(new Vector3(3.25f,13.85f,-7.16f));
            Sign("Dimineață", "07:04\nNU UITA CEREREA.",new Vector3(.6f,13.4f,-16.85f),1.15f,.55f,180);
            group = null;
        }

        static void Stairwell()
        {
            group = new GameObject("02 · Stairwell · 4 floors, 80 treads").transform;
            Cube("Stairwell west wall",new Vector3(5.2f,6,-14.3f),new Vector3(.18f,12,8.1f),plaster);
            Cube("Stairwell east wall",new Vector3(12,7.5f,-13.1f),new Vector3(.22f,15.3f,11.8f),plaster);
            Cube("Stairwell south wall",new Vector3(8.5f,7.5f,-19),new Vector3(7.2f,15.3f,.2f),plaster);
            Cube("Stairwell north wall left",new Vector3(6.2f,7.5f,-7),new Vector3(2.4f,15.3f,.2f),plaster);
            Cube("Stairwell north wall right",new Vector3(10.8f,7.5f,-7),new Vector3(2.4f,15.3f,.2f),plaster);
            Cube("Stairwell entry lintel",new Vector3(8.5f,9,-7),new Vector3(2.2f,12,.2f),plaster);
            Cube("Stairwell roof",new Vector3(8.5f,15.18f,-13),new Vector3(7.1f,.25f,12),plaster);
            Cube("Ground floor",new Vector3(8.5f,-.15f,-13),new Vector3(7,.3f,12),concrete);
            for (int floor=0;floor<=4;floor++)
            {
                float y = floor*3;
                Cube("Landing "+floor,new Vector3(8.5f,y-.12f,-8.5f),new Vector3(7,.24f,3),concrete);
                Sign("Floor sign "+floor,floor==0 ? "PARTER\nIEȘIRE →" : "ETAJUL "+floor+"\n↓ PARTER",new Vector3(11.86f,y+1.7f,-8.7f),1.3f,.65f,90);
                Point("Stair landing light",new Vector3(8.5f,y+2.4f,-8.6f),new Color(1,.9f,.73f),1,6);
                if (floor == 4) continue;
                Cube("Half landing "+floor,new Vector3(8.55f,y+1.38f,-17.5f),new Vector3(5.9f,.24f,3),concrete);
                // First flight rises going south. Second rises returning north.
                for(int step=0;step<10;step++)
                {
                    float level = (step+1)*.15f;
                    Cube("Tread A "+floor+"."+step,new Vector3(10.3f,y+level-.09f,-10.3f-step*.6f),new Vector3(2.5f,.18f,.62f),concrete);
                    Cube("Tread B "+floor+"."+step,new Vector3(7.1f,y+1.5f+level-.09f,-15.7f+step*.6f),new Vector3(2.5f,.18f,.62f),concrete);
                }
                // Continuous sloping undersides make stairs solid; individual treads remain walkable.
                Rail(new Vector3(8.95f,y+1,-10.1f),new Vector3(8.95f,y+2.45f,-16),dark);
                Rail(new Vector3(8.4f,y+2.5f,-16),new Vector3(8.4f,y+3.95f,-10.1f),dark);
                for(int j=0;j<5;j++)
                {
                    Cube("Baluster",new Vector3(8.95f,y+1.5f*j/4+.5f,-10.1f-5.9f*j/4),new Vector3(.05f,1,.05f),dark);
                    Cube("Baluster",new Vector3(8.4f,y+1.5f+1.5f*j/4+.5f,-16+5.9f*j/4),new Vector3(.05f,1,.05f),dark);
                }
            }
            // Entry is a short vestibule, separated from the stairwell by a framed door.
            story.buildingDoor = Door("Bloc exit door",new Vector3(8.5f,0,-7.3f),0,1.8f,TPAction.BuildingDoor,"Ieși din bloc");
            Sign("Exit plaque","IEȘIRE",new Vector3(8.5f,2.65f,-7.38f),1.5f,.35f,0);
            group = null;
        }

        static void City()
        {
            group = new GameObject("03 · Tecuci · Toon City & Low Poly Road").transform;
            Cube("City ground",new Vector3(0,-.45f,5),new Vector3(150,.6f,110),green);
            Cube("Main road",new Vector3(0,-.1f,0),new Vector3(140,.2f,8),asphalt);
            Cube("South pavement",new Vector3(0,-.05f,-6),new Vector3(140,.1f,4),concrete);
            Cube("North pavement",new Vector3(0,-.05f,7),new Vector3(140,.1f,6),concrete);
            Cube("Town hall plaza",new Vector3(0,-.06f,15),new Vector3(23,.12f,12),concrete);
            for(int i=-14;i<15;i++)
            {
                Cube("Lane dash",new Vector3(i*4,.008f,0),new Vector3(1.8f,.016f,.1f),white,false);
                Cube("Pavement joint",new Vector3(i*4,.008f,-6),new Vector3(.025f,.012f,3.8f),plaster,false);
                Cube("Pavement joint",new Vector3(i*4,.008f,7),new Vector3(.025f,.012f,5.8f),plaster,false);
            }
            for(int i=0;i<9;i++) Cube("Zebra crossing",new Vector3(0,.025f,-3.6f+i*.9f),new Vector3(4,.025f,.5f),white,false);
            for(int side=-1;side<=1;side+=2)
            {
                Cube("Stop line",new Vector3(side*5,.025f,side*-2),new Vector3(.22f,.025f,3.5f),white,false);
                for(int i=-5;i<=5;i++)
                {
                    if(i==0) continue;
                    Model("Road lamp","LampPost-1",new Vector3(i*11,0,side*5.2f),5.4f,1,side<0?0:180);
                    Model("Street tree","tree-type-B",new Vector3(i*11+4,0,side<0?-7.5f:9.2f),5.3f,1,0);
                }
            }
            Model("Primăria · Toon City city hall","government-building-city-hall",new Vector3(0,0,27),22,0,180);
            Cube("Accessible hall entrance platform",new Vector3(0,.06f,18),new Vector3(8,.12f,5),concrete);
            // Dedicated accessible doorway in front of the vendor facade (no vendor collider blocking it).
            story.hallDoor = Door("Primăria entrance",new Vector3(0,0,19.4f),0,2.4f,TPAction.HallDoor,"Intră în Primăria Tecuci");
            Sign("Town hall official plaque","PRIMĂRIA ORAȘULUI TECUCI",new Vector3(0,3.05f,19.3f),7.6f,.75f,0);
            Sign("Opening hours","RELAȚII CU PUBLICUL\n08:00 – 12:00\nLUNI – VINERI",new Vector3(3.8f,1.65f,19.2f),1.65f,1.25f,0);
            Model("Mustard factory","industrial-buildings-building-B",new Vector3(36,0,26),18,0,180);
            Sign("Mustard factory sign","FABRICA DE MUȘTAR TECUCI",new Vector3(36,4,17.4f),12,.9f,0);
            for(int i=0;i<5;i++)
            {
                Model("Apartment skyline north "+i,"cb-apartment-"+(char)('A'+i),new Vector3(-59+i*12,0,28),10,0,180);
                if(i!=2) Model("Apartment skyline south "+i,"cb-apartment-"+(char)('D'+i%3),new Vector3(-45+i*20,0,-26),15,1,0);
            }
            // Exterior shell around the playable fourth floor, with a clear window opening.
            Cube("Our block lower facade",new Vector3(-.1f,5.9f,-7.4f),new Vector3(10,11.8f,.45f),plaster);
            for(int f=0;f<4;f++) for(int w=0;w<4;w++)
                Cube("Facade window",new Vector3(-3.8f+w*2.45f,1.6f+f*3,-7.14f),new Vector3(1.2f,1.5f,.025f),dark,false);
            Sign("Our block address","BLOC A4 · TECUCI",new Vector3(8.5f,3.15f,-6.88f),3,.45f,180);
            for(int side=-1;side<=1;side+=2)
            {
                for(int i=0;i<5;i++)
                    Model("Construction barrier","RoadBarrier-1",new Vector3(side*23,0,-7+i*5.6f),2.8f,0,90);
                InvisibleBoundary("District boundary",new Vector3(side*24,2,6),new Vector3(.3f,4,34));
                Sign("Roadwork notice","LUCRĂRI\nACCES RESTRICȚIONAT",new Vector3(side*23,1.9f,-3),2.7f,.9f,side<0?270:90);
            }
            Cube("South boundary",new Vector3(0,2,-20),new Vector3(47,4,.3f),plaster);
            Cube("North boundary",new Vector3(0,2,22),new Vector3(47,4,.3f),plaster);
            // Remove the town hall's own collision; story entrance sits in the playable plaza.
            foreach(var go in UnityEngine.Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None))
                if(go.name == "Primăria · Toon City city hall") foreach(var c in go.GetComponentsInChildren<Collider>()) UnityEngine.Object.DestroyImmediate(c);
            Model("Public bench","public-bench",new Vector3(-8,0,12),2.4f,0,180);
            Model("Public bench","public-bench",new Vector3(8,0,12),2.4f,0,180);
            Model("Street bin","TrashCan",new Vector3(-6,0,10.8f),1,1);
            Model("Street bin","TrashCan",new Vector3(14,0,-6.5f),1,1);
            Model("Road cones","TrafficCones",new Vector3(-21,0,-3.8f),.6f,1);
            story.traffic = new GameObject("Crosswalk · 14s red / 10s green").AddComponent<TPTraffic>(); story.traffic.story = story;
            var pedestrianLamps = new System.Collections.Generic.List<Renderer>();
            var vehicleLamps = new System.Collections.Generic.List<Renderer>();
            var countdowns = new System.Collections.Generic.List<Text>();
            for(int side=-1;side<=1;side+=2)
            {
                float x = side<0 ? -2.8f : 2.8f, z = side*4.8f;
                Model("Traffic light model","TrafficLight-1",new Vector3(x,0,z),3.5f,1,side<0?0:180,false);
                var display = Sign("Pedestrian signal","AȘTEAPTĂ\n14",new Vector3(x,2.4f,z+(side<0?-.25f:.25f)),.9f,.8f,side<0?0:180);
                countdowns.Add(display.GetComponentInChildren<Text>());
                var lamp = Cube("Pedestrian illuminated lamp",new Vector3(x,3.05f,z+(side<0?-.28f:.28f)),new Vector3(.5f,.16f,.08f),fluorescent,false);
                pedestrianLamps.Add(lamp.GetComponent<Renderer>());
                var carLamp = Cube("Vehicle illuminated lamp",new Vector3(x,3.3f,z),new Vector3(.2f,.2f,.2f),fluorescent,false);
                vehicleLamps.Add(carLamp.GetComponent<Renderer>());
            }
            story.traffic.pedestrianLamps = pedestrianLamps.ToArray(); story.traffic.vehicleLamps = vehicleLamps.ToArray(); story.traffic.countdowns = countdowns.ToArray();
            for(int lane=0;lane<2;lane++) for(int i=0;i<4;i++)
            {
                int direction = lane==0 ? 1 : -1;
                var car = Model("Traffic car "+lane+"."+i,"civil-car-"+(char)('A'+i),new Vector3(-55+i*30,0,lane==0?-2:2),3.7f,2,direction>0?90:270,false);
                var moving = car.AddComponent<TPCar>(); moving.story = story; moving.traffic = story.traffic;
                moving.direction = direction; moving.speed = 21+lane*2; moving.lane = lane==0?-2:2;
            }
            for(int i=0;i<12;i++)
            {
                float z = i<6 ? -6.3f : 7.5f;
                var person = Model("Pedestrian "+i,i%2==0?"normal man a":"normal woman b",new Vector3(-18+(i%6)*7,0,z),1.73f,1,i%2==0?90:270,false);
                var capsule = person.AddComponent<CharacterController>(); capsule.height = 1.72f; capsule.radius = .29f; capsule.center = Vector3.up*.86f; capsule.stepOffset = .2f;
                var walker = person.AddComponent<TPPedestrian>(); walker.story = story;
                walker.a = new Vector3(-20,0,z); walker.b = new Vector3(20,0,z); walker.speed = 1.05f+i%3*.12f;
                if(i%2!=0) { var swap = walker.a; walker.a=walker.b; walker.b=swap; }
            }
            group = null;
        }

        static void TownHallInterior()
        {
            group = new GameObject("04 · Town hall · civic interior").transform;
            Vector3 c = new Vector3(180,0,4);
            Cube("Marble floor",c+Vector3.down*.12f,new Vector3(14,.24f,18),plaster);
            for(int x=-6;x<=6;x+=2) for(int z=-4;z<13;z+=2)
                Cube("Marble tile",new Vector3(180+x,.008f,z),new Vector3(1.97f,.016f,1.97f),((x+z)/2)%2==0?white:concrete,false);
            Cube("Town hall rear wall",new Vector3(180,2,13),new Vector3(14,4,.2f),plaster);
            Cube("Town hall entry wall",new Vector3(180,2,-5),new Vector3(14,4,.2f),plaster);
            Cube("Town hall west wall",new Vector3(173,2,4),new Vector3(.2f,4,18),plaster);
            Cube("Town hall east wall",new Vector3(187,2,4),new Vector3(.2f,4,18),plaster);
            Cube("Town hall ceiling",new Vector3(180,4.1f,4),new Vector3(14,.2f,18),white);
            foreach(float x in new[]{173.15f,186.85f}) Cube("Enamel wainscoting",new Vector3(x,.65f,4),new Vector3(.06f,1.3f,18),dark);
            Cube("Rear wainscoting",new Vector3(180,.65f,12.85f),new Vector3(14,1.3f,.06f),dark);
            for(int z=0;z<12;z+=4)
            {
                Cube("Ceiling panel",new Vector3(180,3.92f,z),new Vector3(2,.06f,.65f),fluorescent,false);
                Point("Town hall ceiling light",new Vector3(180,3.5f,z),new Color(.95f,.94f,.85f),1.7f,9);
            }
            Cube("Service desk base",new Vector3(180,.52f,7.6f),new Vector3(5.2f,1.04f,1.15f),dark);
            Cube("Service desk oak top",new Vector3(180,1.09f,7.6f),new Vector3(5.5f,.12f,1.35f),wood);
            Sign("Counter mounted plaque","GHIȘEUL 01\nCERERI & PETIȚII",new Vector3(180,.62f,6.99f),2.6f,.62f,0);
            Sign("Official header","PRIMĂRIA ORAȘULUI TECUCI\nRELAȚII CU PUBLICUL",new Vector3(180,2.9f,12.84f),6.4f,1.15f,0);
            Sign("Queue ticket display","LA RÂND\n001",new Vector3(175,2.7f,12.83f),1.5f,1.15f,0);
            Sign("Notice board","INFORMAȚII\n\nCERERE · COPIE CI · DOSAR CU ȘINĂ\n\nVă rugăm să așteptați.\nProgram: 08:00 – 12:00",new Vector3(186.82f,2.15f,2),3.1f,1.8f,90);
            for(int i=0;i<3;i++) Model("Waiting bench","public-bench",new Vector3(175,.02f,i*2.4f),1.8f,0,90);
            Model("Clerk chair","office chair",new Vector3(180,0,9.4f),1.1f,1,180);
            Model("Computer monitor","Monitor_Apt_01",new Vector3(181.4f,1.15f,7.8f),.55f,1,180,false);
            Model("Keyboard","KeyBoard_Apt_01",new Vector3(180.8f,1.16f,8),.65f,0,180,false);
            Model("Computer tower","Computer_apt_01",new Vector3(182.2f,0,8.4f),.65f,1,0,false);
            var person = Model("XSlayder · replace with supplied model","normal man c",new Vector3(180,.02f,8.9f),1.78f,1,180,false);
            var animator = person.GetComponentInChildren<Animator>(); if(animator!=null) UnityEngine.Object.DestroyImmediate(animator);
            story.clerk = person.AddComponent<TPClerk>();
            var bones = person.GetComponentsInChildren<Transform>();
            story.clerk.head = Bone(bones,"head"); story.clerk.leftArm = Bone(bones,"UpperArm.L"); story.clerk.rightArm = Bone(bones,"UpperArm.R");
            var trigger = Cube("Clerk interaction volume",new Vector3(180,1.15f,7.5f),new Vector3(4,2,1.4f),dark);
            UnityEngine.Object.DestroyImmediate(trigger.GetComponent<Renderer>()); trigger.GetComponent<BoxCollider>().isTrigger = true;
            story.clerkInteraction = trigger.AddComponent<TPInteractable>(); story.clerkInteraction.action = TPAction.Clerk; story.clerkInteraction.prompt = "Vorbește cu XSlayder · predă cererea";
            Sign("Clerk desk nameplate","XSLAYDER\nRELAȚII CU PUBLICUL",new Vector3(178.3f,1.37f,7.12f),1.4f,.36f,0);
            var doc = Document("Application on clerk desk",new Vector3(180,1.165f,7.5f),false); doc.transform.rotation = Quaternion.Euler(90,0,5);
            doc.SetActive(false); story.deskPaper = doc;
            var signatureRoot = new GameObject("Signature · middle of application"); signatureRoot.transform.SetParent(group); signatureRoot.transform.SetPositionAndRotation(new Vector3(180,1.18f,7.5f),Quaternion.Euler(90,0,5));
            for(int i=0;i<9;i++)
            {
                var line = Cube("Ink stroke",new Vector3(-.12f+i*.027f,Mathf.Sin(i*2)*.025f,0),new Vector3(.04f,.008f,.002f),dark,false);
                line.transform.SetParent(signatureRoot.transform,false); line.transform.localRotation=Quaternion.Euler(0,0,Mathf.Sin(i)*40);
            }
            story.signature = signatureRoot.transform;
            story.pen = Cube("Clerk pen",new Vector3(179.92f,1.2f,7.5f),new Vector3(.012f,.012f,.16f),brass,false).transform;
            story.hallSpawn = Anchor("Hall spawn",new Vector3(180,.03f,-2.7f),0);
            group = null;
        }

        static void BackroomsArrival()
        {
            group = new GameObject("05 · Backrooms arrival · story stops here").transform;
            Material wall = AssetDatabase.LoadAssetAtPath<Material>("Assets/LoafbrrAssets/BackroomsLikeAssetRe/material/BRW_a.mat");
            Material floor = AssetDatabase.LoadAssetAtPath<Material>("Assets/LoafbrrAssets/BackroomsLikeAssetRe/material/BRF_a.mat");
            Material ceiling = AssetDatabase.LoadAssetAtPath<Material>("Assets/LoafbrrAssets/BackroomsLikeAssetRe/material/BRC_a.mat");
            Cube("Textured carpet",new Vector3(300,-.12f,0),new Vector3(20,.24f,24),floor ?? wood);
            Cube("Textured ceiling",new Vector3(300,3.3f,0),new Vector3(20,.2f,24),ceiling ?? plaster);
            Cube("Wallpaper left",new Vector3(290,1.6f,0),new Vector3(.2f,3.2f,24),wall ?? plaster);
            Cube("Wallpaper right",new Vector3(310,1.6f,0),new Vector3(.2f,3.2f,24),wall ?? plaster);
            Cube("Wallpaper back",new Vector3(300,1.6f,-12),new Vector3(20,3.2f,.2f),wall ?? plaster);
            Cube("Wallpaper far",new Vector3(300,1.6f,12),new Vector3(20,3.2f,.2f),wall ?? plaster);
            foreach(Vector3 p in new[]{new Vector3(295,1.6f,1),new Vector3(304,1.6f,6),new Vector3(301,1.6f,-6)})
                Cube("Offset corridor wall",p,new Vector3(.3f,3.2f,6),wall ?? plaster);
            for(int x=293;x<=307;x+=7) for(int z=-8;z<=8;z+=8)
            {
                Cube("Fluorescent fixture",new Vector3(x,3.15f,z),new Vector3(.4f,.06f,1.8f),fluorescent,false);
                Point("Sickly fluorescent light",new Vector3(x,2.8f,z),new Color(1,.89f,.5f),.8f,9);
            }
            story.backroomSpawn = Anchor("Backroom wake position",new Vector3(299,.03f,-2),17);
            group = null;
        }

        static Material Mat(string name,Color color,float metallic=0,bool unlit=false)
        {
            var m = new Material(Shader.Find(unlit?"Unlit/Color":"Standard")); m.color=color;
            if(!unlit) { m.SetFloat("_Glossiness",.16f); m.SetFloat("_Metallic",metallic); }
            return Save(m,name);
        }
        static Material Save(Material asset,string name)
        {
            string path=Root+"/Materials/"+name+".mat";
            var old=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(old!=null) { EditorUtility.CopySerialized(asset,old); UnityEngine.Object.DestroyImmediate(asset); }
            else AssetDatabase.CreateAsset(asset,path);
            return AssetDatabase.LoadAssetAtPath<Material>(path);
        }
        static GameObject Cube(string name,Vector3 position,Vector3 size,Material material,bool collision=true)
        {
            var o=GameObject.CreatePrimitive(PrimitiveType.Cube); o.name=name;
            if(group!=null)o.transform.SetParent(group,false);
            o.transform.position=position; o.transform.localScale=size; o.GetComponent<Renderer>().sharedMaterial=material;
            if(!collision)UnityEngine.Object.DestroyImmediate(o.GetComponent<Collider>());
            return o;
        }
        static Bounds BoundsOf(GameObject o)
        {
            var rs=o.GetComponentsInChildren<Renderer>(); var b=new Bounds(o.transform.position,Vector3.zero);
            if(rs.Length>0)b=rs[0].bounds; foreach(var r in rs)b.Encapsulate(r.bounds); return b;
        }
        static GameObject RawModel(string name,string filename)
        {
            string path=allPrefabs.FirstOrDefault(p=>Path.GetFileNameWithoutExtension(p).Equals(filename,StringComparison.OrdinalIgnoreCase));
            if(path==null)throw new Exception("Missing required prefab: "+filename);
            var root=new GameObject(name); if(group!=null)root.transform.SetParent(group,false);
            var model=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path));
            PrefabUtility.UnpackPrefabInstance(model,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);
            model.transform.SetParent(root.transform,false); model.transform.localPosition=Vector3.zero;
            model.transform.localRotation=Quaternion.identity; model.transform.localScale=Vector3.one;
            foreach(var c in model.GetComponentsInChildren<Collider>())UnityEngine.Object.DestroyImmediate(c);
            foreach(var c in model.GetComponentsInChildren<MonoBehaviour>())if(c!=null)UnityEngine.Object.DestroyImmediate(c);
            foreach(var c in model.GetComponentsInChildren<Light>())UnityEngine.Object.DestroyImmediate(c);
            foreach(var c in model.GetComponentsInChildren<Camera>())UnityEngine.Object.DestroyImmediate(c);
            return root;
        }
        static GameObject Model(string name,string file,Vector3 position,float dimension,int axis=1,float yaw=0,bool collide=true)
        {
            var o=RawModel(name,file); var b=BoundsOf(o); float original=axis==0?b.size.x:axis==1?b.size.y:b.size.z;
            o.transform.localScale=Vector3.one*(dimension/Mathf.Max(.001f,original)); b=BoundsOf(o);
            o.transform.GetChild(0).position-=new Vector3(b.center.x,b.min.y,b.center.z);
            if(collide) { b=BoundsOf(o); var box=o.AddComponent<BoxCollider>(); box.center=o.transform.InverseTransformPoint(b.center); box.size=new Vector3(b.size.x/o.transform.lossyScale.x,b.size.y/o.transform.lossyScale.y,b.size.z/o.transform.lossyScale.z); }
            o.transform.rotation=Quaternion.Euler(0,yaw,0); o.transform.position=position;
            return o;
        }
        static GameObject Exact(string name,string file,Vector3 position,Vector3 size,bool collision=true)
        {
            var o=RawModel(name,file);var b=BoundsOf(o);
            o.transform.localScale=new Vector3(size.x/Mathf.Max(.001f,b.size.x),size.y/Mathf.Max(.001f,b.size.y),size.z/Mathf.Max(.001f,b.size.z));
            b=BoundsOf(o);o.transform.GetChild(0).position-=b.center;
            o.transform.position=position;
            if(collision) {var box=o.AddComponent<BoxCollider>(); box.size=Vector3.one;}
            return o;
        }
        static void Wall(Vector3 p,Vector3 size)
        {
            Exact("Apartment Kit wall","Int_Apt_01_Wall_01",p,size,false);
            Vector3 core=size;
            if(core.x<core.z) core.x-=.012f; else core.z-=.012f;
            Cube("Wall collision",p,core,plaster);
        }
        static void InvisibleBoundary(string name,Vector3 position,Vector3 size)
        {
            var o=new GameObject(name,typeof(BoxCollider));if(group!=null)o.transform.SetParent(group,false);
            o.transform.position=position;o.GetComponent<BoxCollider>().size=size;
        }
        static Light Sun()
        {
            var light=new GameObject("Morning sun").AddComponent<Light>();light.type=LightType.Directional;
            light.color=new Color(1,.89f,.72f);light.intensity=1.05f;light.transform.rotation=Quaternion.Euler(36,-28,0);
            light.shadows=LightShadows.Hard;light.shadowStrength=.65f;return light;
        }
        static void Point(string name,Vector3 p,Color c,float intensity,float range)
        {
            var o=new GameObject(name);if(group!=null)o.transform.SetParent(group);o.transform.position=p;
            var l=o.AddComponent<Light>();l.type=LightType.Point;l.color=c;l.intensity=intensity;l.range=range;l.shadows=LightShadows.None;
        }
        static Transform Anchor(string name,Vector3 p,float yaw)
        {
            var o=new GameObject(name);if(group!=null)o.transform.SetParent(group);o.transform.SetPositionAndRotation(p,Quaternion.Euler(0,yaw,0));return o.transform;
        }
        static void Rail(Vector3 a,Vector3 b,Material m)
        {
            var o=Cube("Handrail",(a+b)*.5f,new Vector3(.075f,.075f,Vector3.Distance(a,b)),m);
            o.transform.rotation=Quaternion.LookRotation(b-a);
        }
        static TPInteractable Door(string name,Vector3 p,float yaw,float width,TPAction action,string prompt)
        {
            var root=new GameObject(name);if(group!=null)root.transform.SetParent(group,false);root.transform.SetPositionAndRotation(p,Quaternion.Euler(0,yaw,0));
            var saved=group;group=root.transform;
            var hinge=new GameObject("Hinge").transform;hinge.SetParent(root.transform,false);hinge.localPosition=new Vector3(-width/2,0,0);
            var leaf=Cube("Door leaf",Vector3.zero,new Vector3(width,2.35f,.09f),dark);leaf.transform.SetParent(hinge,false);leaf.transform.localPosition=new Vector3(width/2,1.175f,0);
            var handle=Cube("Brass door handle",Vector3.zero,new Vector3(.16f,.04f,.06f),brass,false);handle.transform.SetParent(hinge,false);handle.transform.localPosition=new Vector3(width-.15f,1,-.08f);
            foreach(float x in new[]{-width/2-.045f,width/2+.045f}) {var f=Cube("Door frame",Vector3.zero,new Vector3(.09f,2.45f,.17f),wood);f.transform.SetParent(root.transform,false);f.transform.localPosition=new Vector3(x,1.225f,0);}
            var top=Cube("Door frame top",Vector3.zero,new Vector3(width+.18f,.09f,.17f),wood);top.transform.SetParent(root.transform,false);top.transform.localPosition=new Vector3(0,2.45f,0);
            var interaction=root.AddComponent<TPInteractable>();interaction.action=action;interaction.prompt=prompt;interaction.hinge=hinge;
            group=saved;return interaction;
        }
        static GameObject Sign(string name,string content,Vector3 p,float width,float height,float yaw)
        {
            var root=new GameObject(name);if(group!=null)root.transform.SetParent(group,false);root.transform.SetPositionAndRotation(p,Quaternion.Euler(0,yaw,0));
            var board=Cube(name+" · backing",Vector3.zero,new Vector3(width+.05f,height+.05f,.06f),brass);board.transform.SetParent(root.transform,false);board.transform.localPosition=Vector3.zero;
            var canvasObject=new GameObject("Printed face",typeof(RectTransform),typeof(Canvas));canvasObject.transform.SetParent(root.transform,false);
            canvasObject.GetComponent<Canvas>().renderMode=RenderMode.WorldSpace;
            var rect=canvasObject.GetComponent<RectTransform>();rect.sizeDelta=new Vector2(1000,height/width*1000);rect.localScale=Vector3.one*width/1000;rect.localPosition=new Vector3(0,0,-.036f);
            var image=canvasObject.AddComponent<Image>();image.color=new Color(.06f,.13f,.14f);image.raycastTarget=false;
            var textObject=new GameObject("Printed text",typeof(RectTransform),typeof(Text));textObject.transform.SetParent(canvasObject.transform,false);
            var tr=textObject.GetComponent<RectTransform>();tr.anchorMin=Vector2.zero;tr.anchorMax=Vector2.one;tr.offsetMin=new Vector2(20,12);tr.offsetMax=new Vector2(-20,-12);
            var text=textObject.GetComponent<Text>();text.font=font;text.text=content;text.fontSize=64;text.resizeTextForBestFit=true;text.resizeTextMinSize=12;text.resizeTextMaxSize=90;text.alignment=TextAnchor.MiddleCenter;text.color=new Color(.94f,.92f,.82f);text.raycastTarget=false;
            return root;
        }
        static GameObject Document(string name,Vector3 position,bool collision)
        {
            var root=new GameObject(name);if(group!=null)root.transform.SetParent(group,false);root.transform.position=position;
            var page=Cube("Paper",Vector3.zero,new Vector3(.42f,.59f,.008f),white,collision);page.transform.SetParent(root.transform,false);page.transform.localPosition=Vector3.zero;
            var canvas=new GameObject("Application print",typeof(RectTransform),typeof(Canvas));canvas.transform.SetParent(root.transform,false);canvas.GetComponent<Canvas>().renderMode=RenderMode.WorldSpace;
            var cr=canvas.GetComponent<RectTransform>();cr.sizeDelta=new Vector2(600,850);cr.localScale=Vector3.one*.00065f;cr.localPosition=new Vector3(0,0,-.006f);
            var tx=new GameObject("Print",typeof(RectTransform),typeof(Text));tx.transform.SetParent(canvas.transform,false);
            var r=tx.GetComponent<RectTransform>();r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=new Vector2(35,28);r.offsetMax=new Vector2(-35,-28);
            var t=tx.GetComponent<Text>();t.font=font;t.fontSize=29;t.color=new Color(.08f,.12f,.14f);t.raycastTarget=false;
            t.text="TECUCI / RESURSE UMANE\n________________________\n\nJOB APPLICATION\n\nNume: Rafael\nPost dorit: orice, sincer\n\nExperiență:\nMă adaptez.\n\nCalități:\nVin cu dosarul complet.\n________________________\n\nSemnătură funcționar:\n\n\n\nData: azi. Sper.";
            return root;
        }
        static void MapBoard(Vector3 position)
        {
            var board=Sign("Framed city map","",position,2.7f,1.85f,0);
            var saved=group;group=board.transform;
            // A miniature street plan with only three named destinations.
            for(int x=-3;x<=3;x++) for(int y=-2;y<=2;y++)
            {
                if(y==0 || (x==0&&y==1) || (x==0&&y==-1) || (x==2&&y==1))continue;
                var block=Cube("Map building",Vector3.zero,new Vector3(.2f,.17f,.007f),concrete,false);block.transform.SetParent(board.transform,false);block.transform.localPosition=new Vector3(x*.34f,y*.31f,-.07f);
            }
            var road=Cube("Map main road",Vector3.zero,new Vector3(2.45f,.13f,.006f),white,false);road.transform.SetParent(board.transform,false);road.transform.localPosition=new Vector3(0,0,-.07f);
            var northSouth=Cube("Map side street",Vector3.zero,new Vector3(.09f,1.42f,.006f),white,false);northSouth.transform.SetParent(board.transform,false);northSouth.transform.localPosition=new Vector3(-.52f,0,-.07f);
            MapLabel(board.transform,"PRIMĂRIA",new Vector3(0,.38f,-.085f),.8f,.28f);
            MapLabel(board.transform,"BLOCUL TĂU",new Vector3(0,-.38f,-.085f),.8f,.28f);
            MapLabel(board.transform,"FABRICA\nDE MUȘTAR",new Vector3(.86f,.4f,-.085f),.72f,.35f);
            MapLabel(board.transform,"TECUCI / HARTA CARTIERULUI",new Vector3(0,.79f,-.085f),2.35f,.18f);
            var interactive=board.AddComponent<TPInteractable>();interactive.action=TPAction.Map;interactive.prompt="Privește harta orașului";
            group=saved;
        }
        static void MapLabel(Transform parent,string text,Vector3 local,float width,float height)
        {
            var label=Sign("Map label",text,Vector3.zero,width,height,0);label.transform.SetParent(parent,false);label.transform.localPosition=local;
            foreach(var col in label.GetComponentsInChildren<Collider>())UnityEngine.Object.DestroyImmediate(col);
        }
        static Transform Bone(Transform[] bones,params string[] names)
        {
            return bones.FirstOrDefault(t=>names.Any(n=>t.name.Equals(n,StringComparison.OrdinalIgnoreCase))) ?? bones.FirstOrDefault(t=>names.Any(n=>t.name.EndsWith(n,StringComparison.OrdinalIgnoreCase)));
        }
        public static void Audit()
        {
            var missing=UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include,FindObjectsSortMode.None).Where(m=>m==null).Count();
            if(story!=null && (story.paper==null || story.player==null || story.traffic==null))throw new Exception("Incomplete prologue wiring");
            Directory.CreateDirectory("QA");
            File.WriteAllText("QA/scene-audit.txt","Scene: "+ScenePath+"\nMissing scripts: "+missing+"\nObjects: "+UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None).Length+"\nClerk bones:\n"+(story!=null?string.Join("\n",story.clerk.GetComponentsInChildren<Transform>().Select(t=>t.name)):""));
        }
        static void Build(BuildTarget target,string path,BuildOptions options)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var result=BuildPipeline.BuildPlayer(new BuildPlayerOptions {scenes=EditorBuildSettings.scenes.Where(s=>s.enabled).Select(s=>s.path).ToArray(),target=target,locationPathName=path,options=options});
            File.WriteAllText("QA/build-details.txt", string.Join("\n",result.steps.SelectMany(s=>s.messages).Select(m=>m.type+": "+m.content)));
            if(result.summary.result!=BuildResult.Succeeded)throw new Exception("Build failed: "+result.summary.result);
            Debug.Log("TECUCI BUILD OK: "+path+" size="+result.summary.totalSize);
        }
        public static void AssembleAndBuildQA()
        {
            Assemble(); Build(BuildTarget.StandaloneWindows64,"QA/Player/TecuciQA.exe",BuildOptions.Development);
        }
        [MenuItem("Tools/Tecuci/2. Build Web for itch.io")]
        public static void BuildWebInteractive()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog("Export WebGL","Oprește Play înainte de export.","OK");
                return;
            }
            if(!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.WebGL,BuildTarget.WebGL))
            {
                EditorUtility.DisplayDialog("Lipsește modulul Web","Instalează Web Build Support pentru această versiune din Unity Hub → Installs → Add modules.","OK");
                return;
            }
            string projectRoot=Path.GetFullPath(Path.Combine(Application.dataPath,".."));
            string output=EditorUtility.SaveFolderPanel("Alege folderul exportului WebGL",Path.Combine(projectRoot,"Builds"),"Web");
            if(string.IsNullOrEmpty(output))return;
            output=Path.GetFullPath(output);
            // Keep generated files out of the project's source folders.
            if(output.Equals(projectRoot,StringComparison.OrdinalIgnoreCase) ||
                new[]{"Assets","Packages","ProjectSettings","Library"}.Any(folder=>
                    output.Equals(Path.Combine(projectRoot,folder),StringComparison.OrdinalIgnoreCase) ||
                    output.StartsWith(Path.Combine(projectRoot,folder)+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase)))
            {
                EditorUtility.DisplayDialog("Alege un folder de export","Folosește un folder separat, de exemplu Builds/Web, în afara folderelor sursă ale proiectului.","OK");
                return;
            }
            // Save the user's current edits; never assemble or repair the scene during export.
            if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
            try
            {
                PlayerSettings.WebGL.compressionFormat=WebGLCompressionFormat.Gzip;
                PlayerSettings.WebGL.decompressionFallback=true;
                Build(BuildTarget.WebGL,output,BuildOptions.None);
                string archive=Path.Combine(Path.GetDirectoryName(output),"BounceBack_Web_itch_"+DateTime.Now.ToString("yyyyMMdd_HHmmss")+".zip");
                CreateItchArchive(output,archive);
                Debug.Log("WebGL gata. Folder: "+output+"\nZIP pentru itch.io: "+archive);
                EditorUtility.DisplayDialog("Export WebGL finalizat","ZIP-ul pentru itch.io este gata:\n\n"+archive+"\n\nDupă OK, fișierul va fi selectat în Explorer.","OK");
                EditorUtility.RevealInFinder(archive);
            }
            catch(Exception error)
            {
                Debug.LogException(error);
                EditorUtility.DisplayDialog("Exportul nu s-a finalizat",error.Message+"\n\nDeschide Window → General → Console pentru detalii.","OK");
            }
        }
        static void CreateItchArchive(string output,string archive)
        {
            string index=Path.Combine(output,"index.html");
            if(!File.Exists(index))throw new FileNotFoundException("Exportul nu conține index.html.",index);
            using(var zip=new System.IO.Compression.ZipArchive(File.Create(archive),System.IO.Compression.ZipArchiveMode.Create))
            {
                var files=new System.Collections.Generic.List<string>{index};
                foreach(string folder in new[]{"Build","TemplateData","StreamingAssets"})
                {
                    string path=Path.Combine(output,folder);
                    if(Directory.Exists(path))files.AddRange(Directory.GetFiles(path,"*",SearchOption.AllDirectories));
                }
                foreach(string file in files)
                {
                    string relative=file.Substring(output.TrimEnd(Path.DirectorySeparatorChar,Path.AltDirectorySeparatorChar).Length+1).Replace('\\','/');
                    var entry=zip.CreateEntry(relative,System.IO.Compression.CompressionLevel.Optimal);
                    using(var source=File.OpenRead(file))using(var target=entry.Open())source.CopyTo(target);
                }
            }
        }

        public static void BuildWeb()
        {
            string output=Environment.GetEnvironmentVariable("TECUCI_WEB_OUTPUT");
            if(string.IsNullOrEmpty(output))output="Builds/Web";
            Build(BuildTarget.WebGL,output,BuildOptions.None);
        }
    }
}
