using UnityEngine;

namespace TecuciPrologue
{
    public sealed class TPCar : MonoBehaviour
    {
        public TPTraffic traffic;
        public TPStory story;
        public int direction = 1;
        public float speed = 22;
        public float halfLength = 2;
        public float lane;
        public bool Visible { get; private set; }
        public int DespawnCount { get; private set; }
        float currentSpeed;
        Renderer[] visuals;
        Collider[] colliders;
        float respawnAfter, baseY;
        void Start()
        {
            visuals=GetComponentsInChildren<Renderer>();colliders=GetComponentsInChildren<Collider>();
            baseY=transform.position.y;
            if(visuals.Length>0)
            {
                var bounds=visuals[0].bounds;foreach(var r in visuals)bounds.Encapsulate(r.bounds);
                halfLength=Mathf.Max(.5f,bounds.extents.x);
            }
            Visible=true;
            traffic.ResolveBoundaries();
            if(transform.position.x-halfLength<traffic.WestLimit || transform.position.x+halfLength>traffic.EastLimit)
                Despawn(.3f+Mathf.Abs(transform.GetSiblingIndex()%5)*.6f);
        }
        void Despawn(float delay)
        {
            Visible=false;DespawnCount++;respawnAfter=delay;
            foreach(var r in visuals)r.enabled=false;
            foreach(var c in colliders)c.enabled=false;
        }
        bool Respawn()
        {
            float x=direction>0?traffic.WestLimit+halfLength+.15f:traffic.EastLimit-halfLength-.15f;
            foreach(var other in FindObjectsByType<TPCar>())
                if(other!=this && other.Visible && Mathf.Abs(other.lane-lane)<.5f && Mathf.Abs(other.transform.position.x-x)<halfLength+other.halfLength+2.2f)return false;
            transform.position=new Vector3(x,baseY,lane);Visible=true;
            foreach(var r in visuals)r.enabled=true;
            foreach(var c in colliders)c.enabled=true;
            return true;
        }

        void Update()
        {
            if (story.Paused || !story.Started || story.Busy) return;
            if(!Visible)
            {
                respawnAfter-=Time.deltaTime;
                if(respawnAfter<=0)Respawn();
                return;
            }
            // Every vehicle waits before the crosswalk while pedestrians have green.
            // Vehicles already beyond it are parked too, guaranteeing a fully safe 10 seconds.
            if (traffic.Green) { currentSpeed = 0; return; }
            currentSpeed = speed;
            Vector3 previous = transform.position;
            Vector3 next=transform.position+Vector3.right*(direction*currentSpeed*Time.deltaTime);
            if((direction>0 && next.x+halfLength>=traffic.EastLimit) || (direction<0 && next.x-halfLength<=traffic.WestLimit))
            { Despawn(.8f);return; }
            transform.position=next;
            if (!story.Outside || !story.player.inputEnabled) return;
            Vector3 p = story.player.transform.position;
            float min = Mathf.Min(previous.x, transform.position.x) - halfLength - .3f;
            float max = Mathf.Max(previous.x, transform.position.x) + halfLength + .3f;
            // Swept interval catches collisions even at low browser frame rates.
            if (Mathf.Abs(transform.position.x - previous.x) < 20 && p.x >= min && p.x <= max &&
                Mathf.Abs(p.z - lane) < 1.15f && p.y < 1.7f)
                story.HitByCar(direction);
        }

        public void ClearCrossing()
        {
            // Invoked at the red-to-green boundary, before the player can enter.
            if (Visible && Mathf.Abs(transform.position.x) < 5 + halfLength)Despawn(.4f);
        }
    }
}
