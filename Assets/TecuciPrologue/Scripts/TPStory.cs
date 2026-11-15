using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using BounceRooms;

namespace TecuciPrologue
{
    public enum TPStage { Menu, Waking, Apartment, Stairs, Street, Hall, Signing, Backrooms, Complete }

    public sealed class TPStory : MonoBehaviour
    {
        public TPPlayer player;
        public TPUI ui;
        public TPTraffic traffic;
        public TPInteractable paper, apartmentDoor, buildingDoor, hallDoor, clerkInteraction;
        public TPClerk clerk;
        public Transform hallSpawn, backroomSpawn, signature, pen;
        public Transform wakeLying, wakeSeated, wakeEdge, wakeStanding;
        public Transform heldPaper, hand;
        public GameObject deskPaper;
        public AudioClip clerkVoice;
        public AudioClip clerkTransitionMusic;
        public AudioClip roomTone;
        public AudioClip backroomsLights;
        public float backroomsLightVolume=.16f;
        public TPAlarmClock alarmClock;
        public TPBackrooms backrooms;
        public TPJumpscare jumpscare;
        public Light sun;
        public TPStage Stage { get; private set; }
        public bool Started { get; private set; }
        public bool Paused { get; private set; }
        public bool Busy { get; private set; }
        public bool HasPaper { get; private set; }
        public bool AlarmStopped { get; private set; }
        public bool Outside { get { return Stage == TPStage.Street; } }
        public bool Signed { get; private set; }
        public int Resets { get; private set; }
        public float LastBlackout { get; private set; }
        public bool Automated { get; private set; }
        public Vector3 BedFeet = new Vector3(-2.5f,12.03f,-13.8f);
        AudioSource effects, ambience, voice;
        TPInteractable focused;
        TPUseTarget clockUseTarget,paperUseTarget,hallUseTarget;
        float subtitleUntil;
        bool cinematicInput;

        void Start()
        {
            Stage = TPStage.Menu;
            effects = gameObject.AddComponent<AudioSource>(); effects.playOnAwake = false;
            ambience = gameObject.AddComponent<AudioSource>(); ambience.playOnAwake = false; ambience.loop = true;
            voice = gameObject.AddComponent<AudioSource>(); voice.playOnAwake = false;
            clockUseTarget=alarmClock!=null?alarmClock.GetComponent<TPUseTarget>():null;
            paperUseTarget=paper!=null?paper.GetComponent<TPUseTarget>():null;
            hallUseTarget=hallDoor!=null?hallDoor.GetComponent<TPUseTarget>():null;
            if (clerkVoice == null) clerkVoice = Resources.Load<AudioClip>("TecuciPrologue/Rafaele");
            player.Place(new Vector3(-1.6f,12.03f,-13.5f), 22);
            player.inputEnabled = false;
            heldPaper.gameObject.SetActive(false); hand.gameObject.SetActive(false);
            signature.gameObject.SetActive(false);
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
            Application.targetFrameRate = 60;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            Automated = Array.IndexOf(Environment.GetCommandLineArgs(), "-prologueQA") >= 0;
#if UNITY_EDITOR
            Automated |= UnityEditor.SessionState.GetBool("TecuciVisualQA",false);
            UnityEditor.SessionState.SetBool("TecuciVisualQA",false);
            bool polishQA=UnityEditor.SessionState.GetBool("TecuciPolishQA",false);
            bool skyQA=UnityEditor.SessionState.GetBool("TecuciSkyQA",false);UnityEditor.SessionState.SetBool("TecuciSkyQA",false);
            bool memeQA=UnityEditor.SessionState.GetBool("TecuciMemeQA",false);UnityEditor.SessionState.SetBool("TecuciMemeQA",false);
            bool morningQA=UnityEditor.SessionState.GetBool("TecuciMorningQA",false);UnityEditor.SessionState.SetBool("TecuciMorningQA",false);
            bool alarmQA=UnityEditor.SessionState.GetBool("TecuciAlarmObjectiveQA",false);UnityEditor.SessionState.SetBool("TecuciAlarmObjectiveQA",false);
            bool useQA=UnityEditor.SessionState.GetBool("TecuciUseTargetQA",false);UnityEditor.SessionState.SetBool("TecuciUseTargetQA",false);
            bool backroomsQA=UnityEditor.SessionState.GetBool("TecuciBackroomsQA",false);UnityEditor.SessionState.SetBool("TecuciBackroomsQA",false);
            bool backroomsVisual=UnityEditor.SessionState.GetBool("TecuciBackroomsVisual",false);UnityEditor.SessionState.SetBool("TecuciBackroomsVisual",false);
            bool bounceQA=UnityEditor.SessionState.GetBool("TecuciBounceQA",false);UnityEditor.SessionState.SetBool("TecuciBounceQA",false);
            bool minimalUIQA=UnityEditor.SessionState.GetBool("TecuciMinimalUIQA",false);UnityEditor.SessionState.SetBool("TecuciMinimalUIQA",false);
            bool patrolQA=UnityEditor.SessionState.GetBool("TecuciPatrolQA",false);UnityEditor.SessionState.SetBool("TecuciPatrolQA",false);
            bool pursuitQA=UnityEditor.SessionState.GetBool("TecuciPursuitQA",false);UnityEditor.SessionState.SetBool("TecuciPursuitQA",false);
            bool experienceQA=UnityEditor.SessionState.GetBool("TecuciExperienceQA",false);UnityEditor.SessionState.SetBool("TecuciExperienceQA",false);
            bool analogQA=UnityEditor.SessionState.GetBool("TecuciAnalogQA",false);UnityEditor.SessionState.SetBool("TecuciAnalogQA",false);
            if(analogQA){Automated=true;gameObject.AddComponent<TPAnalogQA>().story=this;return;}
            if(experienceQA){Automated=true;gameObject.AddComponent<TPExperienceQA>().story=this;return;}
            if(pursuitQA){Automated=true;gameObject.AddComponent<TPPursuitQA>().story=this;return;}
            if(patrolQA){Automated=true;gameObject.AddComponent<TPArchivePatrolQA>().story=this;return;}
            if(minimalUIQA){Automated=true;gameObject.AddComponent<TPMinimalUIQA>().story=this;return;}
            if(bounceQA){Automated=true;gameObject.AddComponent<TPBounceQA>().story=this;return;}
            if(backroomsVisual){Automated=true;gameObject.AddComponent<TPBackroomsVisualQA>().story=this;return;}
            if(backroomsQA){Automated=true;gameObject.AddComponent<TPBackroomsQA>().story=this;return;}
            if(useQA){Automated=true;gameObject.AddComponent<TPUseTargetQA>().story=this;return;}
            if(alarmQA){Automated=true;gameObject.AddComponent<TPAlarmObjectiveQA>().story=this;return;}
            if(morningQA){Automated=true;gameObject.AddComponent<TPMorningQA>().story=this;return;}
            if(memeQA){Automated=true;gameObject.AddComponent<TPMemeQA>().story=this;return;}
            if(skyQA){Automated=true;gameObject.AddComponent<TPSkyQA>().story=this;return;}
            UnityEditor.SessionState.SetBool("TecuciPolishQA",false);
            bool detailQA=UnityEditor.SessionState.GetBool("TecuciDetailQA",false);
            UnityEditor.SessionState.SetBool("TecuciDetailQA",false);
            if(detailQA){Automated=true;gameObject.AddComponent<TPDetailQA>().story=this;return;}
            if(polishQA){Automated=true;gameObject.AddComponent<TPPolishQA>().story=this;return;}
#endif
            if (Automated)
                gameObject.AddComponent<TPWalkthrough>().story = this;
#endif
        }

        public void StartOrResume()
        {
            if (Paused)
            {
                Paused = false; Time.timeScale = 1;
                AudioListener.pause = false; ui.SetMenu(false);
                Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;
                player.inputEnabled = !Busy && Stage != TPStage.Complete;
                return;
            }
            if (Started) return;
            Started = true; ui.SetMenu(false);
            Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;
            ambience.clip = roomTone; ambience.volume = .07f; if (roomTone != null) ambience.Play();
            StartCoroutine(Wake());
        }

        void Update()
        {
            if (!Started || Stage == TPStage.Complete) return;
            if(ui.ReadingNotice)
            {
                if(!Automated&&(BRInput.Key(KeyCode.Escape,true) || BRInput.Key(KeyCode.E,true)))CloseNotice();
                return;
            }
            if (!Automated&&BRInput.Key(KeyCode.Escape,true)) { if (Paused) StartOrResume(); else Pause(); return; }
            if (Paused) return;
            if (!Automated && Cursor.lockState != CursorLockMode.Locked) { Pause(); return; }
            if (Time.time > subtitleUntil && subtitleUntil > 0) { ui.Subtitle(""); subtitleUntil = 0; }
            ui.location.text = Stage == TPStage.Apartment ? "ETAJUL 4 · ACASĂ" :
                Stage == TPStage.Stairs ? "BLOCUL TĂU · ETAJUL " + Mathf.Clamp(Mathf.CeilToInt(player.transform.position.y / 3),0,4) :
                Stage == TPStage.Street ? "STRADA PRINCIPALĂ · TECUCI" :
                Stage == TPStage.Hall || Stage == TPStage.Signing ? "PRIMĂRIA TECUCI · RELAȚII CU PUBLICUL" :
                Stage == TPStage.Backrooms ? (backrooms!=null?backrooms.LocationName:"LOCAȚIE NECUNOSCUTĂ") : "TECUCI · DIMINEAȚĂ";
            if (Outside && Mathf.Abs(player.transform.position.z) < 7)
            {
                ui.signal.text = traffic.Green ? "●  VERDE PIETONI  ·  " + Mathf.CeilToInt(traffic.Remaining) + " s" : "●  ROȘU PIETONI  ·  Așteaptă pe trotuar";
                ui.signal.color = traffic.Green ? new Color(.65f,1,.68f) : new Color(1,.62f,.45f);
            }
            else ui.signal.text = "";
            ui.Crossing(Outside && Mathf.Abs(player.transform.position.z)<7,traffic.Green,traffic.Remaining);
            ui.signal.text="";
            if (Busy || !player.inputEnabled) { focused = null; ui.Prompt(""); return; }
            focused = FindInteraction();
            ui.PromptFor(focused);
            if (!Automated&&BRInput.Key(KeyCode.E,true)) InteractFocused();
        }

        public TPInteractable FindInteraction()
        {
            RaycastHit hit;
            if (Physics.Raycast(player.view.transform.position,player.view.transform.forward,out hit,3.1f,~0,QueryTriggerInteraction.Collide))
            {
                var target=hit.collider.GetComponentInParent<TPInteractable>();
                if(CanFocus(target))return target;
            }
            TPInteractable candidate=null;float score=float.MaxValue;
            ConsiderUseTarget(clockUseTarget,ref candidate,ref score);
            ConsiderUseTarget(paperUseTarget,ref candidate,ref score);
            if(Stage==TPStage.Street)ConsiderUseTarget(hallUseTarget,ref candidate,ref score);
            if(Stage==TPStage.Backrooms&&backrooms!=null)foreach(var area in backrooms.useTargets)ConsiderUseTarget(area,ref candidate,ref score);
            return candidate;
        }
        bool CanFocus(TPInteractable target){
            if(target==null||!target.gameObject.activeInHierarchy)return false;
            if(target.action==TPAction.AlarmClock)return alarmClock!=null&&alarmClock.Ringing&&!AlarmStopped;
            if(target.action==TPAction.Paper)return !HasPaper;
            if(target.action==TPAction.BackroomsDocument){var doc=target.GetComponent<TPBackroomsDocument>();return Stage==TPStage.Backrooms&&doc!=null&&!doc.Collected;}
            if(target.action==TPAction.BackroomsExit)return Stage==TPStage.Backrooms;
            return true;
        }
        void ConsiderUseTarget(TPUseTarget area,ref TPInteractable candidate,ref float best){
            if(area==null||!CanFocus(area.interaction))return;
            if(area.TryScore(player.view,player.transform,focused==area.interaction,out float score)&&score<best){best=score;candidate=area.interaction;}
        }
        public void InteractFocused()
        {
            if (Paused || Busy) return;
            TPInteractable target = FindInteraction();
            if (target == null) return;
            switch (target.action)
            {
                case TPAction.BackroomsDocument:
                    if(backrooms!=null)backrooms.Collect(target.GetComponent<TPBackroomsDocument>());
                    break;
                case TPAction.BackroomsExit:
                    if(backrooms!=null)backrooms.UseExit();
                    break;
                case TPAction.AlarmClock:
                    if(Stage==TPStage.Apartment && !AlarmStopped && alarmClock!=null){
                        alarmClock.StopAlarm();AlarmStopped=true;
                        ui.objective.text="Ia cererea de pe masă.";
                    }
                    break;
                case TPAction.ReadNotice:
                    var notice=target.GetComponent<TPNotice>();
                    if(notice!=null){player.inputEnabled=false;ui.ShowNotice(notice);Cursor.lockState=CursorLockMode.None;Cursor.visible=true;}
                    break;
                case TPAction.Paper:
                    if (Stage == TPStage.Apartment && !HasPaper) StartCoroutine(PickUpPaper());
                    break;
                case TPAction.ApartmentDoor:
                    if (!AlarmStopped) { Say("Oprește alarma.",2); break; }
                    if (!HasPaper) { Say("Ia cererea de pe masă.",2); break; }
                    if (!target.opened) StartCoroutine(LeaveApartment());
                    break;
                case TPAction.BuildingDoor:
                    if (Stage == TPStage.Stairs) StartCoroutine(EnterStreet());
                    break;
                case TPAction.HallDoor:
                    if (Outside && HasPaper) StartCoroutine(EnterHall());
                    break;
                case TPAction.Clerk:
                    if (Stage == TPStage.Hall && HasPaper) StartCoroutine(SignApplication());
                    break;
                case TPAction.Map:
                    Say("Blocul tău. Primăria peste drum. Fabrica de muștar în dreapta.",5);
                    break;
            }
        }

        public void Say(string text, float duration)
        {
            ui.Subtitle(text); subtitleUntil = Time.time + duration;
        }
        public void CloseNotice()
        {
            ui.HideNotice();player.inputEnabled=!Busy && !Paused;
            Cursor.lockState=Paused?CursorLockMode.None:CursorLockMode.Locked;Cursor.visible=Paused;
        }
        public void Sound(string name, float volume = .5f, float pitch = 1)
        {
            var clip = Resources.Load<AudioClip>("BounceRooms/Audio/" + name);
            if (clip != null) { effects.pitch = pitch; effects.PlayOneShot(clip, volume); }
        }

        void BeginSequence() { Busy = true; player.inputEnabled = false; ui.Prompt(""); }
        void EndSequence() { Busy = false; player.inputEnabled = true; }
        IEnumerator Fade(float from, float to, float duration)
        {
            float elapsed = 0;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime; ui.SetFade(Mathf.Lerp(from,to,elapsed/duration)); yield return null;
            }
            ui.SetFade(to);
        }
        IEnumerator CameraTo(Vector3 localPosition, Quaternion rotation, float duration)
        {
            Transform cam = player.view.transform;
            Vector3 from = cam.localPosition; Quaternion oldRotation = cam.localRotation;
            float elapsed = 0;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime; float t = Mathf.SmoothStep(0,1,elapsed/duration);
                cam.localPosition = Vector3.Lerp(from,localPosition,t);
                cam.localRotation = Quaternion.Slerp(oldRotation,rotation,t);
                yield return null;
            }
        }
        IEnumerator Blink(float duration, bool open)
        {
            float elapsed = 0;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                ui.Eyelids(Mathf.Lerp(open ? 1 : 0, open ? 0 : 1,Mathf.SmoothStep(0,1,elapsed/duration)));
                yield return null;
            }
            ui.Eyelids(open ? 0 : 1);
        }
        IEnumerator Wake()
        {
            BeginSequence(); Stage = TPStage.Waking;
            AlarmStopped=alarmClock==null;
            if(alarmClock!=null)alarmClock.BeginWake();
            Vector3 standingFeet = wakeStanding.position - Vector3.up * 1.62f;
            // The controller waits beside the bed; only the camera follows the cinematic poses.
            // All poses are measured from the real mattress/pillow bounds when the scene is repaired.
            player.Place(standingFeet,wakeStanding.eulerAngles.y,8);
            player.Body.enabled = false; player.view.farClipPlane = TPSkyContext.ViewDistance;
            player.view.transform.SetPositionAndRotation(wakeLying.position,wakeLying.rotation);
            ui.SetFade(0); ui.Eyelids(1);
            ui.objective.text = AlarmStopped?"Ia cererea de pe masă.":"Oprește alarma.";
            yield return new WaitForSeconds(.4f);
            yield return Blink(.65f,true); yield return new WaitForSeconds(.35f);
            yield return Blink(.12f,false); yield return Blink(.7f,true);
            ui.chapter.text = "";
            yield return WakeCameraTo(wakeSeated,1.6f);
            yield return WakeCameraTo(wakeEdge,.85f);
            yield return WakeCameraTo(wakeStanding,.8f);
            player.Place(standingFeet,wakeStanding.eulerAngles.y,8);
            ui.chapter.text = ""; Stage = TPStage.Apartment; EndSequence();
        }
        IEnumerator WakeCameraTo(Transform pose,float duration)
        {
            var cam=player.view.transform;
            Vector3 from=cam.position;Quaternion rotation=cam.rotation;
            for(float elapsed=0;elapsed<duration;elapsed+=Time.deltaTime)
            {
                float t=Mathf.SmoothStep(0,1,elapsed/duration);
                cam.SetPositionAndRotation(Vector3.Lerp(from,pose.position,t),Quaternion.Slerp(rotation,pose.rotation,t));
                yield return null;
            }
            cam.SetPositionAndRotation(pose.position,pose.rotation);
        }

        IEnumerator PickUpPaper()
        {
            if(!AlarmStopped){Say("Oprește alarma.",2);yield break;}
            BeginSequence();
            hand.gameObject.SetActive(true); hand.localPosition = new Vector3(0,-.55f,.28f);
            for (float t = 0; t < .55f; t += Time.deltaTime)
            { hand.localPosition = Vector3.Lerp(new Vector3(0,-.55f,.28f),new Vector3(0,-.3f,.5f),Mathf.SmoothStep(0,1,t/.55f)); yield return null; }
            paper.gameObject.SetActive(false); HasPaper = true;
            heldPaper.gameObject.SetActive(true);
            for (float t = 0; t < .75f; t += Time.deltaTime)
            { heldPaper.localPosition = Vector3.Lerp(new Vector3(0,-.25f,.8f),new Vector3(0,-.13f,.53f),Mathf.SmoothStep(0,1,t/.75f));hand.localPosition=heldPaper.localPosition+new Vector3(0,-.07f,-.12f);yield return null; }
            yield return new WaitForSeconds(1.5f);
            heldPaper.gameObject.SetActive(false); hand.gameObject.SetActive(false);
            ui.objective.text = "Mergi la primărie."; EndSequence();
        }
        IEnumerator LeaveApartment()
        {
            if(alarmClock!=null)alarmClock.StopAlarm();
            BeginSequence(); Sound("Door",.55f);
            yield return apartmentDoor.Open(); Stage = TPStage.Stairs;
            ui.objective.text = "Coboară și ieși din bloc."; EndSequence();
        }
        IEnumerator EnterStreet()
        {
            BeginSequence(); Sound("Door",.55f); yield return buildingDoor.Open();
            yield return Fade(0,1,.35f);
            player.Place(new Vector3(8, .05f,-6),-65);
            traffic.ResetCycle(); Stage = TPStage.Street;
            ui.objective.text = "Intră în primărie.";
            yield return Fade(1,0,.5f); EndSequence();
        }
        IEnumerator EnterHall()
        {
            BeginSequence(); Sound("Door",.6f); yield return hallDoor.Open();
            ui.Subtitle("");subtitleUntil=0;
            yield return Fade(0,1,.4f);
            player.Place(hallSpawn.position,hallSpawn.eulerAngles.y);
            Stage = TPStage.Hall; ambience.volume = .035f;
            ui.objective.text = "Vorbește cu XSlayder.";
            yield return Fade(1,0,.55f); EndSequence();
        }

        IEnumerator SignApplication()
        {
            BeginSequence(); Stage = TPStage.Signing;
            player.Place(new Vector3(180, .03f,5.4f),0);
            player.Face(clerk.transform.position + Vector3.up * 1.35f);
            hand.gameObject.SetActive(true); hand.localPosition = new Vector3(0,-.24f,.43f);
            heldPaper.gameObject.SetActive(true); heldPaper.localPosition = new Vector3(0,-.17f,.55f);
            Say("RAFAEL: Bună dimineața. Aș vrea să depun o cerere.",4);
            yield return new WaitForSeconds(1.3f);
            clerk.mode = 1;
            for (float t = 0; t < 1.1f; t += Time.deltaTime)
            { heldPaper.localPosition = Vector3.Lerp(new Vector3(0,-.17f,.55f),new Vector3(0,-.35f,1.02f),Mathf.SmoothStep(0,1,t/1.1f));hand.localPosition=heldPaper.localPosition+new Vector3(0,-.07f,-.12f);yield return null; }
            heldPaper.gameObject.SetActive(false); hand.gameObject.SetActive(false);
            if (deskPaper != null) deskPaper.SetActive(true);
            yield return new WaitForSeconds(.7f);
            clerk.mode = 2; pen.gameObject.SetActive(true);
            Vector3 penStart = pen.position;
            for (float t = 0; t < 2; t += Time.deltaTime)
            {
                pen.position = penStart + new Vector3(Mathf.Sin(t*19)*.055f + t*.055f,Mathf.Abs(Mathf.Sin(t*12))*.018f,Mathf.Sin(t*11)*.025f);
                if (t > .5f) signature.gameObject.SetActive(true);
                yield return null;
            }
            Signed = true; Sound("Stamp",.7f); clerk.mode = 3;
            yield return new WaitForSeconds(.35f);
            Say("XSLAYDER: RAFAELE, MI-AI OMORÂT TOȚI COPILAȘII!",clerkVoice != null ? Mathf.Max(4,clerkVoice.length) : 4);
            float transitionStarted=Time.time;
            if (clerkTransitionMusic != null) { voice.clip=clerkTransitionMusic;voice.volume=.9f;voice.Play(); }
            else if (clerkVoice != null) { voice.clip = clerkVoice; voice.volume = 1; voice.Play(); }
            else Sound("Alarm",.25f,.65f);
            Quaternion rest = player.view.transform.localRotation;
            for (float t = 0; t < 2.4f; t += Time.deltaTime)
            {
                player.view.transform.localRotation = rest * Quaternion.Euler(Mathf.Sin(t*47)*t,Mathf.Sin(t*39)*t,Mathf.Cos(t*43)*t*.7f);
                yield return null;
            }
            yield return CameraTo(new Vector3(.18f,.23f,.17f),Quaternion.Euler(20,0,78),1.25f);
            Sound("Caught",.45f,.7f); yield return Fade(0,1,1);
            yield return new WaitForSeconds(clerkTransitionMusic!=null?Mathf.Max(1.6f,clerkTransitionMusic.length-(Time.time-transitionStarted)+.15f):1.6f);
            voice.Stop();
            yield return WakeInBackrooms(true);
        }
        public void StartBackroomsDirect(){
            if(Busy||backrooms==null)return;
            Started=true;Paused=false;Time.timeScale=1;AudioListener.pause=false;ui.SetMenu(false);ui.ending.SetActive(false);
            Cursor.lockState=CursorLockMode.Locked;Cursor.visible=false;StartCoroutine(WakeInBackrooms(true));
        }
        IEnumerator WakeInBackrooms(bool fresh){
            BeginSequence();if(backrooms!=null)backrooms.Prepare(fresh);
            ui.SetFade(1);ui.Subtitle("");subtitleUntil=0;heldPaper.gameObject.SetActive(false);hand.gameObject.SetActive(false);
            voice.Stop();effects.Stop();if(sun!=null)sun.enabled=false;
            Stage = TPStage.Backrooms; player.Place(backroomSpawn.position,backroomSpawn.eulerAngles.y);
            player.view.transform.localPosition = new Vector3(.15f,.23f,0); player.view.transform.localRotation = Quaternion.Euler(15,0,78);
            RenderSettings.fog = true; RenderSettings.fogColor = new Color(.15f,.14f,.075f); RenderSettings.fogDensity = .022f;
            RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;RenderSettings.ambientLight=new Color(.24f,.23f,.17f);
            player.view.clearFlags=CameraClearFlags.SolidColor;player.view.backgroundColor=RenderSettings.fogColor;player.view.farClipPlane=75;
            ambience.clip = backroomsLights!=null?backroomsLights:Resources.Load<AudioClip>("BounceRooms/Audio/Hum"); ambience.volume = backroomsLightVolume; ambience.Play();
            ui.objective.text = "Ridică-te."; ui.Subtitle(""); subtitleUntil = 0;
            ui.Eyelids(1); ui.SetFade(0);
            yield return Blink(.8f,true); yield return Blink(.12f,false); yield return Blink(.55f,true);
            yield return CameraTo(new Vector3(0,.9f,0),Quaternion.Euler(12,0,12),1.7f);
            yield return CameraTo(Vector3.up*1.62f,Quaternion.identity,1.4f);
            ui.chapter.text = "Backrooms";
            yield return new WaitForSeconds(2); ui.chapter.text = "";
            EndSequence();if(backrooms!=null)backrooms.Activate();
        }
        public void CaughtInBackrooms(TPBackroomsEnemy enemy){if(!Busy&&Stage==TPStage.Backrooms)StartCoroutine(RecoverBackrooms(enemy));}
        IEnumerator RecoverBackrooms(TPBackroomsEnemy enemy){
            BeginSequence();ui.Subtitle("");subtitleUntil=0;float roomGain=ambience.volume;ambience.volume=0;foreach(var pursuer in backrooms.enemies)if(pursuer.song!=null)pursuer.song.Stop();
            if(jumpscare!=null)yield return jumpscare.Play(enemy);else yield return Fade(0,1,.3f);
            ui.SetFade(1);if(jumpscare!=null)jumpscare.Hide();backrooms.ResetEnemies();player.Place(backroomSpawn.position,backroomSpawn.eulerAngles.y);backrooms.GrantGrace();backrooms.UpdateObjective();ambience.volume=roomGain;ui.hud.SetActive(true);yield return Fade(1,0,.65f);EndSequence();Say("Actele rămân la tine.",2);
        }
        public void FinishBackrooms(){if(!Busy&&backrooms!=null&&backrooms.Collected==backrooms.documents.Length)StartCoroutine(BackroomsEnding());}
        IEnumerator BackroomsEnding(){
            BeginSequence();backrooms.Stop();Sound("Stamp",.65f);yield return Fade(0,1,1);ambience.volume=.08f;
            player.Place(backrooms.endingSpawn.position,backrooms.endingSpawn.eulerAngles.y);ui.objective.text="Cerere aprobată.";ui.Subtitle("");subtitleUntil=0;
            yield return Fade(1,0,.8f);Say("Ești angajat, Rafael.",3);ui.chapter.text="Cerere aprobată.";
            yield return new WaitForSeconds(4);ui.chapter.text="";if(alarmClock!=null&&alarmClock.speaker.clip!=null)effects.PlayOneShot(alarmClock.speaker.clip,.13f);
            yield return new WaitForSeconds(1.4f);Stage=TPStage.Complete;Busy=false;player.inputEnabled=false;
            ui.ShowEnding("Angajat.","Post: arhivar.\nContract pe durată nedeterminată.");
            ambience.Stop();Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
        }

        public void HitByCar(int direction)
        {
            if (Busy || !Outside) return;
            StartCoroutine(Accident(direction));
        }
        public void ReturnToBed() { if (!Busy && Started){if(Stage==TPStage.Backrooms&&backrooms!=null)backrooms.Catch(null);else StartCoroutine(Accident(1));} }
        IEnumerator Accident(int direction)
        {
            BeginSequence(); Sound("Caught",.7f); Say("Ai traversat pe roșu.",2.2f);
            Vector3 origin = player.transform.position;
            player.Body.enabled = false;
            for (float t = 0; t < 1.2f; t += Time.deltaTime)
            {
                player.transform.position = origin + new Vector3(direction*t*4,6*t-2*t*t,1.4f*t);
                player.view.transform.localRotation = Quaternion.Euler(t*190,0,direction*t*240);
                yield return null;
            }
            // Exactly five seconds of fade-to-black, then a brief fully black hold.
            float fadeStart = Time.time;
            yield return Fade(0,1,5);
            LastBlackout = Time.time-fadeStart;
            yield return new WaitForSeconds(.4f);
            paper.gameObject.SetActive(true); HasPaper = false; Signed = false;
            apartmentDoor.ResetDoor(); buildingDoor.ResetDoor(); traffic.ResetCycle();
            player.Body.enabled = true; Resets++;
            yield return Wake();
        }

        public void Pause()
        {
            if (Paused || !Started || Stage == TPStage.Complete) return;
            ui.HideNotice();
            Paused = true; player.inputEnabled = false; Time.timeScale = 0; AudioListener.pause = true;
            ui.SetMenu(true,true); Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
        }
        void OnApplicationFocus(bool focus) { if (!focus && Started && !Automated) Pause(); }
        void OnDestroy() { Time.timeScale = 1; AudioListener.pause = false; }
        public void Restart() { Time.timeScale = 1; AudioListener.pause = false; SceneManager.LoadScene("TecuciPrologue"); }
        public void OpenOriginal() { Time.timeScale = 1; AudioListener.pause = false; SceneManager.LoadScene("BounceRooms"); }
    }
}
