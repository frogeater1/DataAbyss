using System;
using DataAbyss.Data;
using Sirenix.OdinInspector;
using UI;
using UnityEngine;
using Utils;


[Serializable]
public class SavedGame
{
}


public class Game : MonoSingletonBase<Game>
{
    [ShowInInspector, ReadOnly] public UI_Main uiMain;

    # region 存档

    public SavedGame OnSave()
    {
        return new SavedGame
        {
        };
    }

    public void OnLoad(SavedGame savedGame)
    {
    }

    #endregion
}