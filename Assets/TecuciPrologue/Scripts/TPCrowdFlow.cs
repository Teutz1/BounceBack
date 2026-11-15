using System.Linq;
using UnityEngine;
namespace TecuciPrologue {
 [DefaultExecutionOrder(-50)]
 public sealed class TPCrowdFlow:MonoBehaviour {
 public TPPedestrian[] walkers;
 void Start(){
 // Separate rails, rounded turns and equal speed preserve initial headway.
 foreach(var group in walkers.Where(p=>p!=null).GroupBy(p=>Mathf.RoundToInt((p.a.z+p.b.z)*5))){
 var people=group.ToArray();Vector3 low=people[0].a,high=people[0].b;if(low.x>high.x){var swap=low;low=high;high=swap;}
 const float radius=.46f;float straight=Vector3.Distance(low,high)-2*radius,length=2*straight+2*Mathf.PI*radius;
 float commonSpeed=people.Average(p=>p.speed);
 System.Func<TPPedestrian,float> project=p=>{float along=Mathf.Clamp(Vector3.Dot(p.transform.position-low,(high-low).normalized)-radius,0,straight);return p.b.x>p.a.x?along:straight+Mathf.PI*radius+(straight-along);};
 people=people.OrderBy(project).ToArray();float spacing=length/people.Length;float bestOffset=0,bestCost=float.MaxValue;
 for(int candidate=0;candidate<people.Length;candidate++){
 float offset=project(people[candidate])-candidate*spacing,cost=0;
 for(int i=0;i<people.Length;i++){float error=Mathf.Repeat(offset+i*spacing-project(people[i])+length*.5f,length)-length*.5f;cost+=error*error;}
 if(cost<bestCost){bestCost=cost;bestOffset=offset;}
 }
 for(int i=0;i<people.Length;i++)people[i].Configure(low,high,radius,bestOffset+i*spacing,commonSpeed);
 }
 }
 }
}
