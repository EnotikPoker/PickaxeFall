using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
namespace PickaxeFall
{
    public partial class GameController
    {
        Camera villageCamera,villageBackdrop;
        bool villageWanted,villageLoading;
        public Camera VillageCamera=>villageCamera;
        public bool VillageVisible=>villageWanted;
        public void PresentVillage(bool visible)
        {
            villageWanted=visible;
            if(IsSimulation)return;
            if(visible&&villageCamera==null&&!villageLoading)StartCoroutine(LoadVillageScene());
            ApplyVillageScene();
        }
        IEnumerator LoadVillageScene()
        {
            villageLoading=true;hud?.SceneTransition(true);
            AsyncOperation operation=null;
            try{operation=SceneManager.LoadSceneAsync("Village",LoadSceneMode.Additive);}
            catch(System.Exception e){Debug.LogError("Village scene: "+e.Message);}
            if(operation!=null)yield return operation;
            var scene=SceneManager.GetSceneByName("Village");
            if(scene.IsValid()&&scene.isLoaded)
            {
                var clear=new GameObject("Village background");SceneManager.MoveGameObjectToScene(clear,scene);villageBackdrop=clear.AddComponent<Camera>();villageBackdrop.clearFlags=CameraClearFlags.SolidColor;villageBackdrop.backgroundColor=new Color32(71,112,65,255);villageBackdrop.cullingMask=0;villageBackdrop.depth=4;
                var obj=new GameObject("Village Camera");SceneManager.MoveGameObjectToScene(obj,scene);villageCamera=obj.AddComponent<Camera>();
                villageCamera.orthographic=true;villageCamera.orthographicSize=12;villageCamera.backgroundColor=new Color32(71,112,65,255);
                villageCamera.clearFlags=CameraClearFlags.SolidColor;villageCamera.cullingMask=1<<30;villageCamera.depth=5;
                hud?.AttachVillage(villageCamera,scene);
            }
            villageLoading=false;
            if(villageCamera==null){villageWanted=false;hud?.SelectTab(HubTab.Mine);hud?.Toast(L.T("Не удалось открыть деревню. Попробуй ещё раз."));}
            ApplyVillageScene();hud?.SceneTransition(false);
        }
        void ApplyVillageScene()
        {
            bool show=villageWanted&&villageCamera!=null;
            if(cameraFollow){var camera=cameraFollow.GetComponent<Camera>();camera.cullingMask&=~(1<<30);camera.enabled=!show;}
            if(villageCamera)villageCamera.enabled=show;
            if(villageBackdrop)villageBackdrop.enabled=show;
            Audio?.SetVillage(show);
        }
    }
}
