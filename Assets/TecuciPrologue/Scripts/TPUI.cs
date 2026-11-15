using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif
namespace TecuciPrologue {
 public sealed class TPUI:MonoBehaviour {
 public TPStory story;public Font font;
 public Text objective,location,subtitle,prompt,signal,chapter,menuTitle,menuBody;
 public GameObject hud,menu,ending,promptRoot,subtitleRoot;
 public Image fade,lidTop,lidBottom;public Button startButton;
 public bool ReadingNotice{get{return noticeReader!=null&&noticeReader.activeSelf;}}
 public bool SettingsOpen{get{return settingsPage!=null&&settingsPage.activeSelf;}}
 public bool ControlsOpen{get{return controlsPage!=null&&controlsPage.activeSelf;}}
 public Slider VolumeSlider{get;private set;}
 RectTransform root;GameObject homePage,settingsPage,controlsPage,noticeReader,crossingCard,bounceCard;
 Button archiveButton,settingsButton,controlsButton,mainMenuButton,qualityButton;
 Text crossingTitle,crossingSeconds,endTitle,endBody,noticeHeading,noticeBody;
 Image crossingFill,bounceFill,dangerWash,reticle;
 readonly Color white=new Color(.94f,.93f,.89f),muted=new Color(.75f,.76f,.73f),dark=new Color(.025f,.028f,.026f,.92f);
 void Awake(){
 font=TPText.Font;
 var canvas=new GameObject("Game UI",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));canvas.transform.SetParent(transform,false);canvas.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;
 var scaler=canvas.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1600,900);scaler.matchWidthOrHeight=.5f;root=canvas.GetComponent<RectTransform>();
 var events=new GameObject("UI events",typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
 events.AddComponent<InputSystemUIInputModule>();
#else
 events.AddComponent<StandaloneInputModule>();
#endif
 hud=Panel("HUD",root,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero,Color.clear).gameObject;
 objective=TextAt("Objective",hud.transform,"",new Vector2(36,-30),new Vector2(620,65),21,white);Shadow(objective);
 location=TextAt("Location",hud.transform,"",new Vector2(36,-68),new Vector2(500,24),13,muted);Shadow(location);location.gameObject.SetActive(false);
 reticle=Panel("Reticle",hud.transform,new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Vector2(-1.5f,-1.5f),new Vector2(1.5f,1.5f),new Color(1,1,1,.65f)).GetComponent<Image>();
 signal=TextAt("Legacy signal",hud.transform,"",Vector2.zero,Vector2.one,12,white);signal.gameObject.SetActive(false);
 dangerWash=Panel("Danger",hud.transform,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero,Color.clear).GetComponent<Image>();dangerWash.transform.SetAsFirstSibling();
 crossingCard=Panel("Crossing countdown",hud.transform,new Vector2(.5f,0),new Vector2(.5f,0),new Vector2(-135,70),new Vector2(135,148),new Color(.025f,.028f,.026f,.65f)).gameObject;
 crossingTitle=TextAt("Signal label",crossingCard.transform,"",new Vector2(16,-17),new Vector2(170,28),18,white);
 crossingSeconds=TextAt("Seconds",crossingCard.transform,"",new Vector2(191,-9),new Vector2(62,42),32,white);crossingSeconds.alignment=TextAnchor.MiddleRight;
 var crossingTrack=Panel("Time",crossingCard.transform,new Vector2(0,0),new Vector2(1,0),new Vector2(16,12),new Vector2(-16,15),new Color(1,1,1,.12f));crossingFill=Panel("Remaining",crossingTrack,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero,white).GetComponent<Image>();crossingCard.SetActive(false);
 bounceCard=Panel("Bounce meter",hud.transform,new Vector2(.5f,0),new Vector2(.5f,0),new Vector2(-80,28),new Vector2(80,32),new Color(1,1,1,.18f)).gameObject;
 bounceFill=Panel("Charge",bounceCard.transform,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero,white).GetComponent<Image>();bounceCard.SetActive(false);
 promptRoot=Panel("Interaction prompt",hud.transform,new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Vector2(-230,-100),new Vector2(230,-56),Color.clear).gameObject;
 prompt=TextAt("Prompt",promptRoot.transform,"",new Vector2(0,-5),new Vector2(460,36),20,white);prompt.alignment=TextAnchor.MiddleCenter;Shadow(prompt);
 subtitleRoot=Panel("Subtitle background",hud.transform,new Vector2(.5f,0),new Vector2(.5f,0),new Vector2(-520,166),new Vector2(520,226),new Color(.015f,.018f,.015f,.65f)).gameObject;
 subtitle=TextAt("Subtitle",subtitleRoot.transform,"",new Vector2(18,-10),new Vector2(1004,42),21,white);subtitle.alignment=TextAnchor.MiddleCenter;
 chapter=TextAt("Chapter",hud.transform,"",Vector2.zero,new Vector2(1000,90),34,white);chapter.rectTransform.anchorMin=chapter.rectTransform.anchorMax=new Vector2(.5f,.58f);chapter.rectTransform.pivot=new Vector2(.5f,.5f);chapter.alignment=TextAnchor.MiddleCenter;Shadow(chapter);
 menu=Panel("Menu",root,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero,dark).gameObject;
 homePage=Page("Home",menu.transform);settingsPage=Page("Settings",menu.transform);controlsPage=Page("Controls",menu.transform);
 menuTitle=TextAt("Title",homePage.transform,"BOUNCEBACK",new Vector2(20,-34),new Vector2(480,80),43,white);
 menuBody=TextAt("Description",homePage.transform,"",Vector2.zero,Vector2.one,1,white);menuBody.gameObject.SetActive(false);
 startButton=ButtonAt(homePage.transform,"Joacă",new Vector2(20,-156),new Vector2(480,52),()=>story.StartOrResume());
 archiveButton=ButtonAt(homePage.transform,"Backrooms",new Vector2(20,-220),new Vector2(480,52),()=>story.StartBackroomsDirect());
 settingsButton=ButtonAt(homePage.transform,"Setări",new Vector2(20,-284),new Vector2(480,52),()=>OpenSettings());
 controlsButton=ButtonAt(homePage.transform,"Comenzi",new Vector2(20,-348),new Vector2(480,52),()=>OpenControls());
 mainMenuButton=ButtonAt(homePage.transform,"Meniu principal",new Vector2(20,-412),new Vector2(480,52),()=>story.Restart());mainMenuButton.gameObject.SetActive(false);
 TextAt("Title",settingsPage.transform,"Setări",new Vector2(20,-34),new Vector2(480,72),38,white);
 TextAt("Volume label",settingsPage.transform,"Volum",new Vector2(36,-159),new Vector2(448,30),21,white);
 var sliderRoot=Panel("Volume",settingsPage.transform,new Vector2(0,1),new Vector2(0,1),new Vector2(36,-224),new Vector2(484,-200),Color.clear);
 var sliderTrack=Panel("Track",sliderRoot,Vector2.zero,Vector2.one,new Vector2(0,10),new Vector2(0,-10),new Color(1,1,1,.2f));
 var fill=Panel("Fill",sliderTrack,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero,white);
 var handle=Panel("Handle",sliderRoot,Vector2.zero,Vector2.one,new Vector2(-5,2),new Vector2(5,-2),white);
 VolumeSlider=sliderRoot.gameObject.AddComponent<Slider>();VolumeSlider.minValue=0;VolumeSlider.maxValue=1;VolumeSlider.fillRect=fill;VolumeSlider.handleRect=handle;VolumeSlider.targetGraphic=handle.GetComponent<Image>();sliderRoot.GetComponent<Image>().raycastTarget=true;
 VolumeSlider.onValueChanged.AddListener(value=>{AudioListener.volume=value;PlayerPrefs.SetFloat("TecuciVolume",value);});VolumeSlider.value=PlayerPrefs.GetFloat("TecuciVolume",.9f);AudioListener.volume=VolumeSlider.value;
 qualityButton=ButtonAt(settingsPage.transform,"",new Vector2(20,-270),new Vector2(480,52),()=>ToggleQuality());ApplyQuality(PlayerPrefs.GetInt("TecuciHighQuality",1)==1);
 ButtonAt(settingsPage.transform,"Înapoi",new Vector2(20,-390),new Vector2(480,52),()=>ShowHome());
 TextAt("Title",controlsPage.transform,"Comenzi",new Vector2(20,-34),new Vector2(480,72),38,white);
 string[] keys={"WASD","Mouse","E","Space","Shift","Esc"};string[] actions={"Mișcare","Privire","Interacțiune","Salt / ricoșeu","Sprint / frână","Pauză"};
 for(int i=0;i<keys.Length;i++){TextAt("Key "+keys[i],controlsPage.transform,keys[i],new Vector2(36,-140-i*39),new Vector2(100,30),18,white);TextAt("Action "+keys[i],controlsPage.transform,actions[i],new Vector2(156,-140-i*39),new Vector2(328,30),18,muted);}
 ButtonAt(controlsPage.transform,"Înapoi",new Vector2(20,-414),new Vector2(480,52),()=>ShowHome());
 ending=Panel("Ending",root,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero,new Color(.02f,.024f,.02f,.88f)).gameObject;
 var endPage=Panel("Content",ending.transform,new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Vector2(-320,-220),new Vector2(320,220),Color.clear);
 endTitle=TextAt("End title",endPage,"",new Vector2(20,-34),new Vector2(600,78),42,white);
 endBody=TextAt("End text",endPage,"",new Vector2(20,-132),new Vector2(600,70),21,muted);
 ButtonAt(endPage,"Reia backrooms",new Vector2(4,-246),new Vector2(632,52),()=>story.StartBackroomsDirect());
 ButtonAt(endPage,"Meniu",new Vector2(4,-310),new Vector2(632,52),()=>story.Restart());
 fade=Panel("Fade",root,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero,Color.clear).GetComponent<Image>();
 lidTop=Panel("Upper eyelid",root,new Vector2(0,1),Vector2.one,Vector2.zero,Vector2.zero,Color.black).GetComponent<Image>();
 lidBottom=Panel("Lower eyelid",root,Vector2.zero,new Vector2(1,0),Vector2.zero,Vector2.zero,Color.black).GetComponent<Image>();
 ShowHome();promptRoot.SetActive(false);subtitleRoot.SetActive(false);ending.SetActive(false);hud.SetActive(false);
 }
 GameObject Page(string name,Transform parent){return Panel(name,parent,new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Vector2(-260,-270),new Vector2(260,270),Color.clear).gameObject;}
 public void ShowHome(){homePage.SetActive(true);settingsPage.SetActive(false);controlsPage.SetActive(false);}
 public void OpenSettings(){homePage.SetActive(false);settingsPage.SetActive(true);controlsPage.SetActive(false);}
 public void OpenControls(){homePage.SetActive(false);settingsPage.SetActive(false);controlsPage.SetActive(true);}
 public void SetMenu(bool visible,bool paused=false){
 menu.SetActive(visible);hud.SetActive(!visible);
 if(visible){ShowHome();menuTitle.text=paused?"Pauză":"BOUNCEBACK";startButton.GetComponentInChildren<Text>().text=paused?"Continuă":"Joacă";archiveButton.gameObject.SetActive(!paused);mainMenuButton.gameObject.SetActive(paused);
 settingsButton.GetComponent<RectTransform>().anchoredPosition=new Vector2(20,paused?-220:-284);controlsButton.GetComponent<RectTransform>().anchoredPosition=new Vector2(20,paused?-284:-348);mainMenuButton.GetComponent<RectTransform>().anchoredPosition=new Vector2(20,-348);
 if(EventSystem.current!=null)EventSystem.current.SetSelectedGameObject(null);
 }
 }
 public void SetFade(float value){fade.color=new Color(0,0,0,Mathf.Clamp01(value));}
 public void BounceStatus(bool canMove,float charge,bool bouncing,float speed){if(bounceCard==null)return;bounceCard.SetActive(canMove&&charge>.015f);bounceFill.rectTransform.anchorMax=new Vector2(Mathf.Clamp01(charge),1);}
 public void BackroomsStatus(bool visible,int count,int total,string hint,bool danger){
 location.gameObject.SetActive(visible);location.color=hint.StartsWith("LUMINĂ VERDE")?new Color(.64f,.78f,.65f):muted;
 dangerWash.color=visible&&danger?new Color(.3f,.035f,.01f,.035f):Color.clear;
 }
 public void ShowEnding(string title,string body){endTitle.text=title;endBody.text=body;menu.SetActive(false);ending.SetActive(true);hud.SetActive(false);Prompt("");Subtitle("");}
 public void Crossing(bool visible,bool greenLight,float seconds){
 crossingCard.SetActive(visible);if(!visible)return;
 Color color=greenLight?new Color(.68f,.84f,.69f):new Color(.9f,.58f,.47f);
 crossingTitle.text=greenLight?"Traversează":"Așteaptă";crossingSeconds.text=Mathf.CeilToInt(seconds).ToString("00");crossingSeconds.color=color;crossingFill.color=color;crossingFill.rectTransform.anchorMax=new Vector2(Mathf.Clamp01(seconds/(greenLight?10:14)),1);
 }
 void ToggleQuality(){ApplyQuality(PlayerPrefs.GetInt("TecuciHighQuality",1)==0);}
 void ApplyQuality(bool high){
 PlayerPrefs.SetInt("TecuciHighQuality",high?1:0);QualitySettings.shadows=high?ShadowQuality.All:ShadowQuality.HardOnly;QualitySettings.shadowResolution=high?ShadowResolution.High:ShadowResolution.Low;QualitySettings.shadowDistance=high?55:25;QualitySettings.antiAliasing=high?4:2;if(story.sun!=null)story.sun.shadows=high?LightShadows.Soft:LightShadows.Hard;
 if(qualityButton!=null)qualityButton.GetComponentInChildren<Text>().text=high?"Grafică: Ridicată":"Grafică: Redusă";
 }
 public void ShowNotice(TPNotice notice){
 if(noticeReader==null){
 noticeReader=Panel("Read notice",root,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero,new Color(.02f,.025f,.02f,.75f)).gameObject;
 var page=Panel("Paper",noticeReader.transform,new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Vector2(-390,-330),new Vector2(390,330),new Color(.95f,.94f,.87f));var ink=new Color(.08f,.08f,.065f);
 noticeHeading=TextAt("Heading",page,"",new Vector2(36,-30),new Vector2(708,80),29,ink);
 noticeBody=TextAt("Body",page,"",new Vector2(36,-132),new Vector2(708,400),24,ink);noticeBody.lineSpacing=1.08f;
 ButtonAt(page,"Închide",new Vector2(20,-576),new Vector2(740,48),()=>story.CloseNotice(),true);
 noticeReader.transform.SetSiblingIndex(Mathf.Max(0,root.childCount-3));
 }
 noticeHeading.text=TPText.Clean(notice.heading);
 noticeBody.text=notice.heading=="ARHIVA FĂRĂ PROGRAM"?"Strânge cele 5 acte și du-le la lift.\n\nLumina verde te protejează.\nDacă ești prins, păstrezi actele.":TPText.Clean(notice.body);
 Prompt("");hud.SetActive(false);noticeReader.SetActive(true);
 }
 public void HideNotice(){if(noticeReader!=null)noticeReader.SetActive(false);if(hud!=null)hud.SetActive(!menu.activeSelf&&!ending.activeSelf);}
 public void Eyelids(float value){lidTop.rectTransform.sizeDelta=new Vector2(0,455*value);lidTop.rectTransform.pivot=new Vector2(.5f,1);lidBottom.rectTransform.sizeDelta=new Vector2(0,455*value);lidBottom.rectTransform.pivot=new Vector2(.5f,0);}
 public void PromptFor(TPInteractable target){
 if(target==null){Prompt("");return;}string label;
 switch(target.action){
 case TPAction.AlarmClock:label="Oprește alarma";break;
 case TPAction.Paper:label="Ia cererea";break;
 case TPAction.ApartmentDoor:case TPAction.BuildingDoor:case TPAction.HallDoor:label="Deschide";break;
 case TPAction.Clerk:label="Vorbește";break;
 case TPAction.ReadNotice:label="Citește";break;
 case TPAction.Map:label="Vezi harta";break;
 case TPAction.BackroomsDocument:label="Ia actul";break;
 case TPAction.BackroomsExit:label="Folosește liftul";break;
 default:label=target.prompt;break;
 }Prompt(label);
 }
 public void Prompt(string value){promptRoot.SetActive(!string.IsNullOrEmpty(value));prompt.text=string.IsNullOrEmpty(value)?"":"E  ·  "+value;reticle.color=new Color(1,1,1,string.IsNullOrEmpty(value)?.65f:1);}
 public void Subtitle(string value){subtitleRoot.SetActive(!string.IsNullOrEmpty(value));subtitle.text=value;}
 static void Shadow(Text text){var shadow=text.gameObject.AddComponent<Shadow>();shadow.effectColor=new Color(0,0,0,.85f);shadow.effectDistance=new Vector2(1,-1);}
 RectTransform Panel(string name,Transform parent,Vector2 min,Vector2 max,Vector2 lower,Vector2 upper,Color color){
 var o=new GameObject(name,typeof(RectTransform),typeof(Image));o.transform.SetParent(parent,false);var r=o.GetComponent<RectTransform>();r.anchorMin=min;r.anchorMax=max;r.offsetMin=lower;r.offsetMax=upper;o.GetComponent<Image>().color=color;o.GetComponent<Image>().raycastTarget=false;return r;
 }
 Text TextAt(string name,Transform parent,string content,Vector2 position,Vector2 size,int fontSize,Color color){
 var o=new GameObject(name,typeof(RectTransform),typeof(Text));o.transform.SetParent(parent,false);var r=o.GetComponent<RectTransform>();r.anchorMin=r.anchorMax=new Vector2(0,1);r.pivot=new Vector2(0,1);r.anchoredPosition=position;r.sizeDelta=size;var text=o.GetComponent<Text>();text.font=font;text.fontSize=fontSize;text.color=color;text.text=content;text.horizontalOverflow=HorizontalWrapMode.Wrap;text.verticalOverflow=VerticalWrapMode.Truncate;text.raycastTarget=false;return text;
 }
 Button ButtonAt(Transform parent,string label,Vector2 position,Vector2 size,UnityEngine.Events.UnityAction action,bool onPaper=false){
 var panel=Panel(label,parent,new Vector2(0,1),new Vector2(0,1),Vector2.zero,Vector2.zero,Color.white);panel.pivot=new Vector2(0,1);panel.anchoredPosition=position;panel.sizeDelta=size;panel.GetComponent<Image>().raycastTarget=true;
 var button=panel.gameObject.AddComponent<Button>();button.targetGraphic=panel.GetComponent<Image>();var colors=button.colors;colors.normalColor=new Color(1,1,1,0);colors.highlightedColor=new Color(onPaper?0:1,onPaper?0:1,onPaper?0:1,.10f);colors.pressedColor=new Color(.7f,.7f,.7f,.18f);colors.selectedColor=new Color(1,1,1,.08f);colors.fadeDuration=.12f;button.colors=colors;button.onClick.AddListener(action);
 var text=TextAt("Label",panel,label,new Vector2(16,-10),size-new Vector2(32,16),23,onPaper?new Color(.1f,.1f,.08f):white);text.alignment=TextAnchor.MiddleLeft;return button;
 }
 }
}
