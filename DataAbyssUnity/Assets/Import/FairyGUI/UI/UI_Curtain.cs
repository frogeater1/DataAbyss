/** This is an automatically generated class by FairyGUI. Please do not modify it. **/

using FairyGUI;
using FairyGUI.Utils;

namespace UI
{
    public partial class UI_Curtain : GComponent
    {
        public GGraph m_bg;
        public const string URL = "ui://wgi0m31zrtsg3";

        public static UI_Curtain CreateInstance()
        {
            return (UI_Curtain)UIPackage.CreateObject("UI", "Curtain");
        }

        public override void ConstructFromXML(XML xml)
        {
            base.ConstructFromXML(xml);

            m_bg = (GGraph)GetChildAt(0);
            Init();
        }
        partial void Init();
    }
}