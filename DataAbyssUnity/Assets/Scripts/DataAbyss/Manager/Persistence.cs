using System.Threading;
using Cysharp.Threading.Tasks;
using DataAbyss.Data;
using FairyGUI;
using Sirenix.OdinInspector;
using UI;
using UnityEngine;
using UnityEngine.SceneManagement;
using Utils;

public class Persistence : MonoSingletonBase<Persistence>, IScannable
{
    public UI_Launcher uiLauncher;
    public UI_Curtain uiCurtain;

    protected override void Awake()
    {
        base.Awake();
        DontDestroyOnLoad(gameObject);

        if (UIPackage.GetByName("UI") == null)
        {
            UIPackage.AddPackage("UI");
        }

        UIBinder.BindAll();


        uiCurtain = UI_Curtain.CreateInstance();
        GRoot.inst.AddChild(uiCurtain);
        uiCurtain.visible = false;
    }


    public async UniTask LoadScene(string sceneName)
    {
        // KillAllUniTask();
        // globalCts = new CancellationTokenSource();
        await uiCurtain.渐显();
        await SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);
        await uiCurtain.渐隐();
    }

    public void Scan()
    {
    }
}