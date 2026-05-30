/** This is an automatically generated class by FairyGUI. Please do not modify it. **/

using FairyGUI;
using FairyGUI.Utils;

namespace UI
{
    public partial class UI_Main : GComponent
    {
        public struct Page
        {
            public const int Main = 0;
            public const int 破译室 = 1;
        }
        public Controller m_Page;
        public GButton m_破译室;
        public GButton m_背包栏;
        public GButton m_势力;
        public GButton m_情报板;
        public GButton m_通讯簿;
        public GButton m_任务板;
        public GButton m_商店;
        public GButton m_设备;
        public GGraph m_decryptRoomBg;
        public GGraph m_decryptListPanel;
        public GList m_decryptList;
        public GButton m_decryptAction1;
        public GButton m_decryptAction2;
        public GButton m_decryptAction3;
        public GButton m_decryptAction4;
        public GButton m_decryptAction5;
        public GGraph m_decryptDetailPanel;
        public GTextField m_decryptInfo1;
        public GTextField m_decryptInfo2;
        public GTextField m_decryptInfo3;
        public GTextField m_remainingTimeLabel;
        public UI_RemainingTimeProgress m_remainingTimeProgress;
        public const string URL = "ui://wgi0m31zfyp90";

        public static UI_Main CreateInstance()
        {
            return (UI_Main)UIPackage.CreateObject("UI", "Main");
        }

        public override void ConstructFromXML(XML xml)
        {
            base.ConstructFromXML(xml);

            m_Page = GetControllerAt(0);
            m_破译室 = (GButton)GetChildAt(0);
            m_背包栏 = (GButton)GetChildAt(1);
            m_势力 = (GButton)GetChildAt(2);
            m_情报板 = (GButton)GetChildAt(3);
            m_通讯簿 = (GButton)GetChildAt(4);
            m_任务板 = (GButton)GetChildAt(5);
            m_商店 = (GButton)GetChildAt(6);
            m_设备 = (GButton)GetChildAt(7);
            m_decryptRoomBg = (GGraph)GetChildAt(8);
            m_decryptListPanel = (GGraph)GetChildAt(9);
            m_decryptList = (GList)GetChildAt(10);
            m_decryptAction1 = (GButton)GetChildAt(11);
            m_decryptAction2 = (GButton)GetChildAt(12);
            m_decryptAction3 = (GButton)GetChildAt(13);
            m_decryptAction4 = (GButton)GetChildAt(14);
            m_decryptAction5 = (GButton)GetChildAt(15);
            m_decryptDetailPanel = (GGraph)GetChildAt(16);
            m_decryptInfo1 = (GTextField)GetChildAt(17);
            m_decryptInfo2 = (GTextField)GetChildAt(18);
            m_decryptInfo3 = (GTextField)GetChildAt(19);
            m_remainingTimeLabel = (GTextField)GetChildAt(20);
            m_remainingTimeProgress = (UI_RemainingTimeProgress)GetChildAt(21);
            Init();
        }
        partial void Init();
    }
}