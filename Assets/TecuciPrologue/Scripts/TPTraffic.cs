using UnityEngine;
using UnityEngine.UI;

namespace TecuciPrologue
{
    public sealed class TPTraffic : MonoBehaviour
    {
        public TPStory story;
        public Renderer[] pedestrianLamps;
        public Renderer[] vehicleLamps;
        public Text[] countdowns;
        public Collider westBoundary,eastBoundary;
        public float WestLimit { get { return westBoundary!=null?westBoundary.bounds.max.x:-23.85f; } }
        public float EastLimit { get { return eastBoundary!=null?eastBoundary.bounds.min.x:23.85f; } }
        public void ResolveBoundaries()
        {
            if(westBoundary!=null && eastBoundary!=null)return;
            foreach(var c in FindObjectsByType<Collider>())
                if(c.name=="District boundary")
                {
                    if(c.bounds.center.x<0)westBoundary=c;else eastBoundary=c;
                }
        }
        public const float GreenDuration = 10;
        public const float RedDuration = 14;
        public float Clock { get; private set; }
        public bool Green { get { return Clock >= RedDuration; } }
        public float Remaining { get { return (Green ? RedDuration + GreenDuration : RedDuration) - Clock; } }
        Material pedestrianMaterial, vehicleMaterial;
        bool previous;
        void Start()
        {
            ResolveBoundaries();
            pedestrianMaterial = new Material(Shader.Find("Unlit/Color"));
            vehicleMaterial = new Material(Shader.Find("Unlit/Color"));
            foreach (var r in pedestrianLamps) r.sharedMaterial = pedestrianMaterial;
            foreach (var r in vehicleLamps) r.sharedMaterial = vehicleMaterial;
        }
        public void ResetCycle() { Clock = 0; }
        void Update()
        {
            if (!story.Started || story.Paused || story.Busy) return;
            Clock = (Clock + Time.deltaTime) % (RedDuration + GreenDuration);
            pedestrianMaterial.color = Green ? new Color(.15f, 1, .55f) : new Color(1, .2f, .16f);
            vehicleMaterial.color = Green ? new Color(1, .18f, .1f) : new Color(.3f, 1, .52f);
            foreach (var text in countdowns)
            {
                if(text==null)continue;
                text.text=Green?Mathf.CeilToInt(Remaining).ToString("00"):"STOP";
                text.fontStyle=FontStyle.Bold;text.color=Green?new Color(.65f,1,.68f):new Color(1,.62f,.52f);
            }
            if (Green && !previous)
            {
                foreach (var car in FindObjectsByType<TPCar>(FindObjectsSortMode.None)) car.ClearCrossing();
                if (story.Outside) story.Sound("Stamp", .2f, 1.8f);
            }
            previous = Green;
        }
    }
}
