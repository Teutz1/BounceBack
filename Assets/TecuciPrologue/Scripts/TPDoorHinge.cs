using UnityEngine;
namespace TecuciPrologue {
 [DefaultExecutionOrder(-900)]
 public sealed class TPDoorHinge:MonoBehaviour {
 public Transform primaryLeaf;
 void Awake(){
 if(primaryLeaf==null)return;
 // Duplicated leaves must not inherit the original door's hinge movement.
 var children=new System.Collections.Generic.List<Transform>();foreach(Transform child in transform)children.Add(child);
 foreach(var child in children)if(child!=primaryLeaf && child.name.StartsWith(primaryLeaf.name+" ("))child.SetParent(transform.parent,true);
 }
 }
}
