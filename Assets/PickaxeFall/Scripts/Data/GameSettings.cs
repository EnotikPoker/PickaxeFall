using System;
using UnityEngine;

namespace PickaxeFall
{
    public sealed class GameSettings
    {
        const string Prefix="settings.v1.";
        readonly bool temporary, applyRuntime;
        bool dirty;
        public string Language {get;private set;}="ru";
        public float Volume { get; private set; }=.8f;
        public float MusicVolume {get;private set;}=.25f;
        public float EffectsVolume {get;private set;}=.8f;
        public float MineBrightness {get;private set;}=1;
        public int FrameRate { get; private set; }=60;
        public int EffectiveFrameRate => FrameRate==0 ? Mathf.Clamp(Mathf.RoundToInt((float)Screen.currentResolution.refreshRateRatio.value),30,360) : FrameRate;
        public bool Vibration { get; private set; }=true;
        public bool ReducedEffects { get; private set; }
        public bool LootMessages { get; private set; }=true;
        public int ReserveSteps {get;private set;}=3;
        public int TutorialHints {get;private set;}
        public bool TutorialSeen { get; private set; }
        public static readonly int[] FrameRates={30,60,90,120,144,165,240,0};
        public GameSettings(bool temporary=false,bool applyRuntime=true)
        {
            this.temporary=temporary;this.applyRuntime=applyRuntime;
            if(!temporary)
            {
                MineBrightness=BrightnessValue(PlayerPrefs.GetFloat(Prefix+"mineBrightness",1));
                MusicVolume=Mathf.Clamp01(PlayerPrefs.GetFloat(Prefix+"music",.25f));EffectsVolume=Mathf.Clamp01(PlayerPrefs.GetFloat(Prefix+"sfx",.8f));
                Volume=Mathf.Clamp01(PlayerPrefs.GetFloat(Prefix+"volume",PlayerPrefs.GetInt("soundMuted",0)==1 ? 0 : .8f));
                int saved=PlayerPrefs.GetInt(Prefix+"fps",60);FrameRate=Array.IndexOf(FrameRates,saved)>=0?saved:60;
                Vibration=PlayerPrefs.GetInt(Prefix+"vibration",1)==1;
                ReducedEffects=PlayerPrefs.GetInt(Prefix+"effects",0)==1;
                LootMessages=PlayerPrefs.GetInt(Prefix+"lootPopups",1)==1;
                TutorialSeen=PlayerPrefs.GetInt(Prefix+"tutorialSeen",0)==1;
                int reserve=PlayerPrefs.GetInt(Prefix+"reserveSteps",3);ReserveSteps=reserve is 0 or 1 or 3 or 5?reserve:3;
                TutorialHints=PlayerPrefs.GetInt(Prefix+"tutorialHints",TutorialSeen?int.MaxValue:0);
            }
            Language=temporary?"ru":PlayerPrefs.GetString(Prefix+"language",L.Language);L.SetLanguage(Language);Language=L.Language;Apply();
        }
        void Apply(){if(applyRuntime){AudioListener.volume=Volume;QualitySettings.vSyncCount=0;Application.targetFrameRate=EffectiveFrameRate;}}
        static float BrightnessValue(float value)=>float.IsNaN(value)||float.IsInfinity(value)?1:Mathf.Clamp(value,1,1.3f);
        public void SetLanguage(string value){Language=value=="ru"?"ru":"en";L.SetLanguage(Language);dirty=true;}
        public void SetMineBrightness(float value){MineBrightness=BrightnessValue(value);dirty=true;}
        public void SetVolume(float value){Volume=Mathf.Clamp01(value);dirty=true;Apply();}
        public void SetMusicVolume(float value){MusicVolume=Mathf.Clamp01(value);dirty=true;}
        public void SetEffectsVolume(float value){EffectsVolume=Mathf.Clamp01(value);dirty=true;}
        public void SetFrameRate(int value){FrameRate=Array.IndexOf(FrameRates,value)>=0?value:60;dirty=true;Apply();}
        public void SetVibration(bool value){Vibration=value;dirty=true;}
        public void SetReducedEffects(bool value){ReducedEffects=value;dirty=true;}
        public void SetLootMessages(bool value){LootMessages=value;dirty=true;}
        public void SetTutorialSeen(bool value){TutorialSeen=value;dirty=true;}
        public void SetReserveSteps(int value){ReserveSteps=value is 0 or 1 or 3 or 5?value:3;dirty=true;}
        public void SetTutorialHints(int value){TutorialHints=value;dirty=true;}
        public void Reset(){MineBrightness=1;Volume=.8f;MusicVolume=.25f;EffectsVolume=.8f;FrameRate=60;Vibration=true;ReducedEffects=false;LootMessages=true;dirty=true;Apply();}
        public void Save()
        {
            if(!dirty || temporary)return;
            PlayerPrefs.SetString(Prefix+"language",Language);PlayerPrefs.SetFloat(Prefix+"mineBrightness",MineBrightness);PlayerPrefs.SetFloat(Prefix+"music",MusicVolume);PlayerPrefs.SetFloat(Prefix+"sfx",EffectsVolume);PlayerPrefs.SetFloat(Prefix+"volume",Volume);PlayerPrefs.SetInt("soundMuted",Volume<.001f?1:0);
            PlayerPrefs.SetInt(Prefix+"vibration",Vibration?1:0);
            PlayerPrefs.SetInt(Prefix+"fps",FrameRate);PlayerPrefs.SetInt(Prefix+"effects",ReducedEffects?1:0);
            PlayerPrefs.SetInt(Prefix+"lootPopups",LootMessages?1:0);PlayerPrefs.SetInt(Prefix+"tutorialSeen",TutorialSeen?1:0);
            PlayerPrefs.SetInt(Prefix+"reserveSteps",ReserveSteps);PlayerPrefs.SetInt(Prefix+"tutorialHints",TutorialHints);
            PlayerPrefs.Save();dirty=false;
        }
    }
}
