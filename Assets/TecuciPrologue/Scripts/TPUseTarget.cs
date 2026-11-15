using UnityEngine;
namespace TecuciPrologue {
 // Generous selection volume independent of the object's physical collision mesh.
 public sealed class TPUseTarget:MonoBehaviour {
 public TPInteractable interaction;
 public Vector3 localCenter;
 public float aimRadius=.45f,reach=3.35f;
 readonly RaycastHit[] obstacles=new RaycastHit[32];
 public Vector3 Center{get{return transform.TransformPoint(localCenter);}}
 public bool TryScore(Camera view,Transform player,bool retain,out float score){
 score=float.MaxValue;if(!isActiveAndEnabled||interaction==null)return false;
 Vector3 delta=Center-view.transform.position;float distance=delta.magnitude;
 if(distance>reach||distance<.03f)return false;
 float along=Vector3.Dot(delta,view.transform.forward);if(along<=0)return false;
 if(along/distance<Mathf.Cos((retain?28:25)*Mathf.Deg2Rad))return false;
 float miss=(delta-view.transform.forward*along).magnitude;
 float tolerance=aimRadius*(retain?1.15f:1)+along*.045f;
 if(miss>tolerance)return false;
 // A generous aim never permits use through a wall or through the supporting table.
 int count=Physics.RaycastNonAlloc(view.transform.position,delta/distance,obstacles,distance-.02f,~0,QueryTriggerInteraction.Ignore);
 if(count==obstacles.Length)return false;
 for(int i=0;i<count;i++){
 var t=obstacles[i].collider.transform;
 if(t.IsChildOf(player)||t.IsChildOf(interaction.transform))continue;
 return false;
 }
 score=miss/tolerance+distance*.075f;return true;
 }
 }
}
