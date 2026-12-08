using System.Collections;
using UnityEngine;
using TMPro;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using Unity.Cinemachine;
public class GreenWellMenu : MonoBehaviour {
 public TMP_FontAsset optionsFont, headingFont;
 public Camera menuCamera;
 public Transform storyTarget;
 public Vector3 startPosition;
 public Quaternion startRotation;

 public GameObject options, controls, quit;
 public ReceiptControlsView receiptControls;

 public CinemachineCamera chalkboardCamera, storyCamera;
 public CinemachineBrain cameraBrain;
 public CutsceneCameraPath cutscenePath;
 public PianoAudioMenu audioMenu;
 [SerializeField] private AudioSource menuMusic;
 [SerializeField] private float musicFadeDuration = 1.5f;
 private bool storyStarted;

 void Start()
 {
     ShowMenu();
 }

 private static void SetCameraActive(Camera camera, bool active)
 {
     if (camera == null) return;
     camera.enabled = active;
     var listener = camera.GetComponent<AudioListener>();
     if (listener != null) listener.enabled = active;
 }

 private void ShowMenu()
 {
     if (cutscenePath != null) cutscenePath.Stop();
     SetCameraActive(menuCamera, true);
     if (chalkboardCamera != null) chalkboardCamera.Priority = 20;
     if (storyCamera != null) storyCamera.Priority = 10;
     storyStarted = false;
     SetMenuInteraction(true);
     Cursor.lockState = CursorLockMode.None;
     Cursor.visible = true;
     if (menuMusic)
     {
         StopAllCoroutines();
         AudioVolumeChannel.Ensure(menuMusic, AudioVolumeChannel.Channel.Music).SetPlaybackGain(1f);
         if (!menuMusic.isPlaying) menuMusic.Play();
     }
 }

 public void Audio() {
     if (storyStarted || !audioMenu) return;
     if (audioMenu.sharedMenus) audioMenu.sharedMenus.OpenAudioFromMainMenu();
     else audioMenu.Open();
 }

 public void NewGame()
 {
     if (storyStarted || (cameraBrain != null && cameraBrain.IsBlending)) return;
     if ((audioMenu && (audioMenu.IsOpen || audioMenu.IsTransitioning)) ||
         (receiptControls && (receiptControls.IsOpen || receiptControls.IsTransitioning))) return;
     storyStarted = true;
     SetMenuInteraction(false);
     if (menuMusic && menuMusic.isPlaying) StartCoroutine(FadeOutMusic());
     if (cutscenePath != null)
     {
         cutscenePath.onFinished.AddListener(StopMenuMusicOnce);
         cutscenePath.PlayFrom(menuCamera);
         SetCameraActive(menuCamera, false);
     }
     else
     {
         // Preserve the original standalone menu scenes.
         if (storyCamera != null) storyCamera.Priority = 20;
         if (chalkboardCamera != null) chalkboardCamera.Priority = 10;
     }
 }

 private void StopMenuMusicOnce()
 {
     cutscenePath.onFinished.RemoveListener(StopMenuMusicOnce);
     StopAllCoroutines();
     if (menuMusic) menuMusic.Stop();
 }

 private IEnumerator FadeOutMusic()
 {
     var channel = AudioVolumeChannel.Ensure(menuMusic, AudioVolumeChannel.Channel.Music);
     float startVolume = channel.PlaybackGain;
     float elapsed = 0f;
     while (elapsed < musicFadeDuration)
     {
         elapsed += Time.deltaTime;
         channel.SetPlaybackGain(Mathf.Lerp(startVolume, 0.5f, elapsed / musicFadeDuration));
         yield return null;
     }
     channel.SetPlaybackGain(0.5f);
 }

 private void SetMenuInteraction(bool active)
 {
     SetPanelInteraction(options, active);
     SetPanelInteraction(controls, active);
     SetPanelInteraction(quit, active);
 }

 private static void SetPanelInteraction(GameObject panel, bool active)
 {
     if (!panel) return;
     var group = panel.GetComponent<CanvasGroup>();
     if (!group) group = panel.AddComponent<CanvasGroup>();
     // Switching cameras alone leaves world-space UI accepting pointer and submit events.
     group.interactable = group.blocksRaycasts = active;
     if (!active && EventSystem.current && EventSystem.current.currentSelectedGameObject &&
         EventSystem.current.currentSelectedGameObject.transform.IsChildOf(panel.transform))
         EventSystem.current.SetSelectedGameObject(null);
 }

public void Back(){if(storyStarted)return;if(receiptControls && receiptControls.IsOpen){receiptControls.Close();return;}controls.SetActive(false);quit.SetActive(false);options.SetActive(true);}
 public void Controls(){if(storyStarted)return;if(receiptControls){if(receiptControls.sharedMenus)receiptControls.sharedMenus.OpenControlsFromMainMenu();else receiptControls.Open();return;}options.SetActive(false);controls.SetActive(true);}
 public void ConfirmQuit(){Quit();}
 public void Quit(){
 if (storyStarted) return;
 #if UNITY_EDITOR
 UnityEditor.EditorApplication.isPlaying=false;
 #else
 Application.Quit();
 #endif
 }
 public void Build(){
 var chalk=new Color(.94f,.91f,.82f,1);
 var root=new GameObject("Chalk Menu Canvas",typeof(RectTransform),typeof(Canvas),typeof(UnityEngine.UI.CanvasScaler),typeof(UnityEngine.UI.GraphicRaycaster));
 root.transform.SetParent(transform,false); root.transform.localPosition=new Vector3(0,0,.057f); root.transform.localRotation=Quaternion.Euler(0,180,0); root.transform.localScale=Vector3.one*.00048f;
 var canvas=root.GetComponent<Canvas>();canvas.renderMode=RenderMode.WorldSpace;canvas.worldCamera=menuCamera;
 root.GetComponent<RectTransform>().sizeDelta=new Vector2(1320,900);
 System.Func<Transform,string,float,float,float,float,RectTransform> rect=(p,n,x,y,w,h)=>{var o=new GameObject(n,typeof(RectTransform));o.transform.SetParent(p,false);var r=o.GetComponent<RectTransform>();r.sizeDelta=new Vector2(w,h);r.anchoredPosition=new Vector2(x,y);return r;};
 System.Func<Transform,string,float,float,float,float,int,TMP_FontAsset,TMP_Text> label=(p,s,x,y,w,h,size,font)=>{var r=rect(p,s,x,y,w,h);var t=r.gameObject.AddComponent<TextMeshProUGUI>();t.text=s;t.font=font;t.fontSize=size;t.color=chalk;t.alignment=TextAlignmentOptions.Center;t.raycastTarget=false;return t;};
 System.Action<Transform,float,float,float,float,float> line=(p,x,y,w,h,a)=>{var r=rect(p,"Chalk stroke",x,y,w,h);r.localRotation=Quaternion.Euler(0,0,a);var im=r.gameObject.AddComponent<UnityEngine.UI.Image>();im.color=chalk;im.raycastTarget=false;};
 System.Func<Transform,string,float,float,UnityEngine.Events.UnityAction,UnityEngine.UI.Button> button=(p,s,x,y,action)=>{var r=rect(p,s,x,y,500,80);var im=r.gameObject.AddComponent<UnityEngine.UI.Image>();im.color=new Color(1,1,1,.015f);var b=r.gameObject.AddComponent<UnityEngine.UI.Button>();b.targetGraphic=im;var col=b.colors;col.highlightedColor=new Color(1,1,1,.22f);col.selectedColor=col.highlightedColor;b.colors=col;b.onClick.AddListener(action);label(r,s,0,0,490,78,49,optionsFont);return b;};
 for(int i=0;i<30;i++)line(root.transform,-25+Mathf.Sin(i*3.1f)*1.3f,-365+i*25,2.5f,27,0);
 line(root.transform,0,405,1210,2,0);line(root.transform,0,-405,1210,2,0);
 for(int i=0;i<61;i++){label(root.transform,".",-600+i*20,382,15,20,21,optionsFont);label(root.transform,".",-600+i*20,-380,15,20,21,optionsFont);}
 string title="THE GREEN WELL";
 for(int i=0;i<title.Length;i++){float a=(150-i*120f/(title.Length-1))*Mathf.Deg2Rad;var t=label(root.transform,title[i].ToString(),-335+255*Mathf.Cos(a),20+255*Mathf.Sin(a),72,100,67,headingFont);t.rectTransform.localRotation=Quaternion.Euler(0,0,a*Mathf.Rad2Deg-90);}
 label(root.transform,"SALOON",-335,-215,520,85,66,headingFont);
 label(root.transform,"BROKEN BOUGH, OKLAHOMA",-335,-292,530,50,23,optionsFont);
 // Beer mug, drawn as chalk strokes with a foamy rim.
 line(root.transform,-410,15,5,165,-4);line(root.transform,-265,15,5,165,4);line(root.transform,-337,-67,145,5,0);
 line(root.transform,-230,40,65,5,0);line(root.transform,-202,0,5,80,0);line(root.transform,-230,-40,65,5,0);
 for(int i=0;i<3;i++)line(root.transform,-380+i*42,0,3,100,0);
 for(int i=0;i<7;i++){float a=i*Mathf.PI/3;label(root.transform,"o",-413+i*25,106+Mathf.Sin(a)*8,55,65,65,optionsFont);}
 options=rect(root.transform,"Menu Options",310,0,600,700).gameObject;
 label(options.transform,"HOLD MY BEER",0,285,530,65,53,headingFont);
 line(options.transform,0,232,430,2,0);
 button(options.transform,"New Game",0,155,NewGame);
 button(options.transform,"Audio",0,45,Audio);
 button(options.transform,"Controls",0,-65,Controls);button(options.transform,"Quit",0,-175,Quit);

 controls=rect(root.transform,"Controls Panel",310,0,600,700).gameObject;
 label(controls.transform,"CONTROLS",0,240,540,70,57,headingFont);
 label(controls.transform,"Move  -  WASD / Left Stick\n\nPause  -  Esc",0,60,540,240,34,optionsFont);
 button(controls.transform,"Back",0,-230,Back);controls.SetActive(false);
 quit=rect(root.transform,"Quit Confirmation",310,0,600,700).gameObject;
 label(quit.transform,"LEAVING SO SOON?",0,180,540,150,53,headingFont);
 button(quit.transform,"Quit Game",0,0,Quit);button(quit.transform,"Stay",0,-140,Back);quit.SetActive(false);
 }








public void StoryBack()
 {
     if (cutscenePath == null && cameraBrain != null && cameraBrain.IsBlending) return;
     ShowMenu();
 }
}

