using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
namespace TecuciPrologue {
 [Serializable] public sealed class TPScareCast {public string name;public Transform actor,head,spine,leftArm,rightArm;}
 public sealed class TPJumpscare:MonoBehaviour {
 public TPStory story;public AudioClip sound;public Camera portraitCamera;public TPScareCast[] cast;
 public bool Active{get;private set;}public string CatcherName{get;private set;}public float AttackProgress{get;private set;}public bool SoundPlaying{get{return speaker!=null&&speaker.isPlaying;}}
 public TPScareCast Current{get;private set;}public RenderTexture Portrait{get{return target;}}
 AudioSource speaker;RenderTexture target;GameObject overlay;RawImage portrait;bool revealing;
 void Awake(){speaker=gameObject.AddComponent<AudioSource>();speaker.playOnAwake=false;speaker.spatialBlend=0;speaker.volume=.82f;portraitCamera.enabled=false;foreach(var light in GetComponentsInChildren<Light>(true))light.intensity=light.name=="Face light"?.85f:.55f;foreach(var c in cast){c.actor.gameObject.SetActive(false);foreach(var r in c.actor.GetComponentsInChildren<Renderer>(true)){var properties=new MaterialPropertyBlock();r.GetPropertyBlock(properties);properties.SetFloat("_Glossiness",.02f);properties.SetFloat("_Metallic",0);r.SetPropertyBlock(properties);}}}
 void CreateOverlay(){
 if(overlay!=null){ResizeTarget();return;}var canvas=story.ui.hud.GetComponentInParent<Canvas>();overlay=new GameObject("Jumpscare",typeof(RectTransform),typeof(Image));overlay.transform.SetParent(canvas.transform,false);var rect=overlay.GetComponent<RectTransform>();rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;overlay.GetComponent<Image>().color=Color.black;overlay.GetComponent<Image>().raycastTarget=true;
 var image=new GameObject("Catcher",typeof(RectTransform),typeof(RawImage));image.transform.SetParent(overlay.transform,false);rect=image.GetComponent<RectTransform>();rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;portrait=image.GetComponent<RawImage>();portrait.raycastTarget=false;
 ResizeTarget();overlay.SetActive(false);
 }
 void ResizeTarget(){int width=Mathf.Min(1280,Mathf.Max(640,Screen.width));int height=Mathf.Clamp(Mathf.RoundToInt(width*(Screen.height/(float)Mathf.Max(1,Screen.width))),360,1280);if(target!=null&&target.width==width&&target.height==height)return;if(target!=null){portraitCamera.targetTexture=null;target.Release();Destroy(target);}target=new RenderTexture(width,height,24);target.Create();portrait.texture=target;portraitCamera.targetTexture=target;portraitCamera.aspect=width/(float)height;}
 public IEnumerator Play(TPBackroomsEnemy enemy){
 CreateOverlay();Active=true;CatcherName=enemy!=null?enemy.displayName:"";Current=Array.Find(cast,c=>c.name==CatcherName);AttackProgress=0;revealing=false;
 foreach(var c in cast)c.actor.gameObject.SetActive(false);portrait.color=Color.clear;overlay.SetActive(true);overlay.transform.SetAsLastSibling();story.ui.hud.SetActive(false);portraitCamera.enabled=false;
 yield return new WaitForSeconds(.16f);
 if(Current==null){yield return new WaitForSeconds(.35f);yield break;}
 Current.actor.gameObject.SetActive(true);portraitCamera.enabled=true;portrait.color=Color.white;revealing=true;if(sound!=null)speaker.PlayOneShot(sound);
 float duration=Mathf.Max(1.5f,sound!=null?sound.length:1.5f);
 for(float elapsed=0;elapsed<duration;elapsed+=Time.deltaTime){
 if(story.Paused){yield return null;continue;}
 float progress=Mathf.Clamp01(elapsed/.62f);AttackProgress=progress;float rush=progress*progress*progress;
 Current.actor.localPosition=Vector3.Lerp(new Vector3(-.08f,-1.6f,3.8f),new Vector3(.025f,-1.46f,.73f),rush)+Vector3.up*Mathf.Sin(progress*Mathf.PI)*.2f;
 Current.actor.localRotation=Quaternion.Euler(Mathf.Lerp(-8,3,progress),180,Mathf.Lerp(-11,6,rush)+Mathf.Sin(elapsed*44)*1.5f*progress);
 if(Current.spine!=null)Current.spine.localRotation=Quaternion.Euler(3,Mathf.Sin(elapsed*17),0);
 if(Current.head!=null)Current.head.localRotation=Quaternion.Euler(-3,Mathf.Sin(elapsed*21)*2,-2);
 if(Current.leftArm!=null)Current.leftArm.localRotation=Quaternion.Euler(-3+Mathf.Sin(elapsed*14)*3,0,0);
 if(Current.rightArm!=null)Current.rightArm.localRotation=Quaternion.Euler(-3-Mathf.Sin(elapsed*14)*3,0,0);
 // The supplied scans have different proportions: frame the actual head, not the root.
 if(Current.head!=null){float near=Current.name=="Martin Leonardo"?.68f:Current.name=="Dorian"?.95f:.8f;Vector3 face=Vector3.Lerp(new Vector3(-.06f,.02f,3.5f),new Vector3(0,.03f,near),rush)+Vector3.up*Mathf.Sin(progress*Mathf.PI)*.18f;Current.actor.position+=portraitCamera.transform.TransformPoint(face)-Current.head.position;}
 float fade=1-Mathf.Clamp01((elapsed-(duration-.28f))/.28f);portrait.color=new Color(1,1,1,fade);yield return null;
 }
 revealing=false;portrait.color=Color.clear;Current.actor.gameObject.SetActive(false);portraitCamera.enabled=false;speaker.Stop();
 }
 void Update(){if(!Active)return;overlay.SetActive(!story.Paused);portraitCamera.enabled=revealing&&!story.Paused;story.ui.hud.SetActive(false);}
 public void Hide(){Active=false;revealing=false;if(overlay!=null)overlay.SetActive(false);if(portraitCamera!=null)portraitCamera.enabled=false;if(speaker!=null)speaker.Stop();foreach(var c in cast)c.actor.gameObject.SetActive(false);Current=null;}
 void OnDestroy(){if(portraitCamera!=null)portraitCamera.targetTexture=null;if(target!=null){target.Release();Destroy(target);}if(overlay!=null)Destroy(overlay);}
 }
}
