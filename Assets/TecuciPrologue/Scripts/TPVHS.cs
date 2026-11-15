using UnityEngine;
using UnityEngine.UI;
namespace TecuciPrologue {
 [RequireComponent(typeof(Camera))]
 public sealed class TPVHS:MonoBehaviour {
 public TPStory story;public Material settings;Material effect;GameObject frame;
 public bool Active{get{return story!=null&&story.Stage==TPStage.Backrooms&&!story.Paused&&!story.ui.ReadingNotice&&(story.jumpscare==null||!story.jumpscare.Active);}}
 public bool Supported{get{return effect!=null&&effect.shader.isSupported;}}
 void Awake(){if(settings!=null)effect=new Material(settings){hideFlags=HideFlags.HideAndDontSave};}
 void Update(){if(frame==null&&story.ui.hud!=null)BuildFrame();if(frame!=null)frame.SetActive(Active);}
 void BuildFrame(){
 frame=new GameObject("VHS viewfinder",typeof(RectTransform));frame.transform.SetParent(story.ui.hud.transform,false);var r=frame.GetComponent<RectTransform>();r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=r.offsetMax=Vector2.zero;
 foreach(int x in new[]{0,1})foreach(int y in new[]{0,1}){Vector2 corner=new Vector2(x,y);var h=Mark("Corner horizontal",corner,new Vector2(x==0?28:-76,y==0?18:-21),new Vector2(48,3));var v=Mark("Corner vertical",corner,new Vector2(x==0?28:-31,y==0?18:-50),new Vector2(3,32));}
 Label("REC",new Vector2(1,1),new Vector2(-130,-28),new Vector2(100,28),18);var dot=Mark("Recording light",Vector2.one,new Vector2(-153,-46),new Vector2(10,10));dot.GetComponent<Image>().color=new Color(.95f,.23f,.14f,.9f);
 Label("AF\nF2.8",new Vector2(0,0),new Vector2(42,70),new Vector2(100,43),13);frame.SetActive(false);
 }
 RectTransform Mark(string name,Vector2 anchor,Vector2 pos,Vector2 size){var o=new GameObject(name,typeof(RectTransform),typeof(Image));o.transform.SetParent(frame.transform,false);var r=o.GetComponent<RectTransform>();r.anchorMin=r.anchorMax=anchor;r.pivot=Vector2.zero;r.anchoredPosition=pos;r.sizeDelta=size;var image=o.GetComponent<Image>();image.color=new Color(.94f,.93f,.88f,.75f);image.raycastTarget=false;return r;}
 void Label(string text,Vector2 anchor,Vector2 pos,Vector2 size,int fontSize){var o=new GameObject(text,typeof(RectTransform),typeof(Text));o.transform.SetParent(frame.transform,false);var r=o.GetComponent<RectTransform>();r.anchorMin=r.anchorMax=anchor;r.pivot=new Vector2(0,1);r.anchoredPosition=pos;r.sizeDelta=size;var label=o.GetComponent<Text>();label.font=TPText.Font;label.text=text;label.fontSize=fontSize;label.color=new Color(.94f,.93f,.88f,.88f);label.raycastTarget=false;}
 void OnRenderImage(RenderTexture source,RenderTexture destination){if(Active&&Supported){effect.SetFloat("_TapeTime",Time.time);Graphics.Blit(source,destination,effect);}else Graphics.Blit(source,destination);}
 void OnDestroy(){if(effect!=null)Destroy(effect);if(frame!=null)Destroy(frame);}
 }
}
