using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace TecuciPrologue.Editor
{
    [InitializeOnLoad]
    public static class TPAutoBuild
    {
        static double nextPoll;
        static TPAutoBuild()
        {
            EditorApplication.delayCall += RunRequestedBuild;
            EditorApplication.update += Poll;
        }
        static void Poll()
        {
            if(EditorApplication.timeSinceStartup<nextPoll)return;
            nextPoll=EditorApplication.timeSinceStartup+1;
            if(!EditorApplication.isPlayingOrWillChangePlaymode && !EditorApplication.isCompiling && !EditorApplication.isUpdating && File.Exists("QA/build-request.txt"))RunRequestedBuild();
        }
        static void RunRequestedBuild()
        {
            if(EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode)
            { EditorApplication.delayCall += RunRequestedBuild;return; }
            string request=Path.GetFullPath("QA/build-request.txt");
            if(!File.Exists(request))return;
            string mode=File.ReadAllText(request).Trim();File.Move(request,request+".started-"+DateTime.UtcNow.Ticks);
            try
            {
                if(mode=="QA") TPBuild.AssembleAndBuildQA();
                else if(mode=="WEB") TPBuild.BuildWeb();
                else if(mode=="ANALOG") TPAnalogPass.Apply();
                else if(mode=="ANALOG_QA") {SessionState.SetBool("TecuciAnalogQA",true);EditorApplication.ExecuteMenuItem("Window/General/Game");EditorApplication.isPlaying=true;}
                else if(mode=="STAIR_POSTERS") TPStairPostersPass.Apply();
                else if(mode=="STAIR_POSTER_SIZES") TPStairPostersPass.SourceSizes();
                else if(mode=="EXPERIENCE_INSPECT") TPExperiencePass.Inspect();
                else if(mode=="EXPERIENCE") TPExperiencePass.Apply();
                else if(mode=="EXPERIENCE_QA") {SessionState.SetBool("TecuciExperienceQA",true);EditorApplication.ExecuteMenuItem("Window/General/Game");EditorApplication.isPlaying=true;}
                else if(mode=="UI_QA") {SessionState.SetBool("TecuciMinimalUIQA",true);EditorApplication.ExecuteMenuItem("Window/General/Game");EditorApplication.isPlaying=true;}
                else if(mode=="ARCHIVE_PATROL") TPArchivePatrolPass.Apply();
                else if(mode=="BOUNCE_FEEL") TPBounceFeelPass.Apply();
                else if(mode=="BOUNCE_VIEW") TPBounceFeelPass.Preview();
                else if(mode=="PURSUIT_QA") {SessionState.SetBool("TecuciPursuitQA",true);EditorApplication.ExecuteMenuItem("Window/General/Game");EditorApplication.isPlaying=true;}
                else if(mode=="PATROL_QA") {SessionState.SetBool("TecuciPatrolQA",true);EditorApplication.ExecuteMenuItem("Window/General/Game");EditorApplication.isPlaying=true;}
                else if(mode=="PATROL_RECOVERY_QA") {SessionState.SetBool("TecuciPatrolQA",true);SessionState.SetBool("TecuciPatrolRecoveryOnly",true);EditorApplication.ExecuteMenuItem("Window/General/Game");EditorApplication.isPlaying=true;}
                else if(mode=="INSPECT") TPRepair.Inspect();
                else if(mode=="POLISH_INSPECT") TPPolish.Inspect();
                else if(mode=="DETAIL_INSPECT") TPDetailPass.Inspect();
                else if(mode=="DETAIL") TPDetailPass.Apply();
                else if(mode=="ATMOSPHERE") TPAtmosphere.Apply();
                else if(mode=="SKY") TPSkyPass.Apply();
                else if(mode=="MEME_INSPECT") TPMemePass.Inspect();
                else if(mode=="MORNING_INSPECT") TPMorningPass.Inspect();
                else if(mode=="MORNING") TPMorningPass.Apply();
                else if(mode=="ALARM_SETUP") TPMorningPass.AlarmObjective();
                else if(mode=="USE_SETUP") TPMorningPass.InteractionAreas();
                else if(mode=="BACKROOMS_INSPECT") TPBackroomsBuild.Inspect();
                else if(mode=="BOUNCE_SETUP") TPBounceBuild.Apply();
                else if(mode=="BOUNCE_QA") {SessionState.SetBool("TecuciBounceQA",true);EditorApplication.ExecuteMenuItem("Window/General/Game");EditorApplication.isPlaying=true;}
                else if(mode=="BACKROOMS_BUILD") TPBackroomsBuild.Build();
                else if(mode=="BACKROOMS_QA") {SessionState.SetBool("TecuciBackroomsQA",true);EditorApplication.ExecuteMenuItem("Window/General/Game");EditorApplication.isPlaying=true;}
                else if(mode=="BACKROOMS_VISUAL") {SessionState.SetBool("TecuciBackroomsVisual",true);EditorApplication.ExecuteMenuItem("Window/General/Game");EditorApplication.isPlaying=true;}
                else if(mode=="USE_QA") {SessionState.SetBool("TecuciUseTargetQA",true);EditorApplication.ExecuteMenuItem("Window/General/Game");EditorApplication.isPlaying=true;}
                else if(mode=="ALARM_QA") {SessionState.SetBool("TecuciAlarmObjectiveQA",true);EditorApplication.ExecuteMenuItem("Window/General/Game");EditorApplication.isPlaying=true;}
                else if(mode=="CLOCK_DISPLAY") TPMorningPass.FixClockDisplay();
                else if(mode=="MORNING_QA") {SessionState.SetBool("TecuciMorningQA",true);EditorApplication.ExecuteMenuItem("Window/General/Game");EditorApplication.isPlaying=true;}
                else if(mode=="MEME_PREPARE") TPMemePass.Prepare();
                else if(mode=="MEME") TPMemePass.Apply();
                else if(mode=="MEME_QA") { SessionState.SetBool("TecuciMemeQA",true);EditorApplication.ExecuteMenuItem("Window/General/Game");EditorApplication.isPlaying=true; }
                else if(mode=="SKY_QA"){
                    SessionState.SetBool("TecuciSkyQA",true);EditorApplication.ExecuteMenuItem("Window/General/Game");EditorApplication.isPlaying=true;
                }
                else if(mode=="REFRESH") AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);
                else if(mode=="DETAIL_QA")
                {
                    SessionState.SetBool("TecuciDetailQA",true);
                    EditorApplication.ExecuteMenuItem("Window/General/Game");
                    EditorApplication.isPlaying=true;
                }
                else if(mode=="POLISH") TPPolish.Apply();
                else if(mode=="POLISH_QA")
                {
                    SessionState.SetBool("TecuciPolishQA",true);
                    EditorApplication.ExecuteMenuItem("Window/General/Game");
                    EditorApplication.isPlaying=true;
                }
                else if(mode=="REPAIR") TPRepair.Apply();
                else if(mode=="VISUALQA" || mode=="REPAIRQA")
                {
                    SessionState.SetBool("TecuciVisualQA",true);
                    SessionState.SetBool("TecuciRepairQA",mode=="REPAIRQA");
                    EditorApplication.ExecuteMenuItem("Window/General/Game");
                    EditorApplication.isPlaying=true;
                }
                else throw new InvalidOperationException("Unknown request mode: "+mode+". Import changed scripts first.");
                File.WriteAllText("QA/build-result.txt","SUCCESS "+mode);
            }
            catch(Exception error)
            { File.WriteAllText("QA/build-result.txt",error.ToString());Debug.LogException(error); }
        }
    }
}
