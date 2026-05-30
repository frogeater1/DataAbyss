/** This is an automatically generated class by FairyGUI. Please do not modify it. **/

using FairyGUI;
using FairyGUI.Utils;

namespace UI
{
    public partial class UI_RemainingTimeProgress : GProgressBar
    {
        public GGraph m_track;
        public const string URL = "ui://wgi0m31zrtsg5";

        public static UI_RemainingTimeProgress CreateInstance()
        {
            return (UI_RemainingTimeProgress)UIPackage.CreateObject("UI", "RemainingTimeProgress");
        }

        public override void ConstructFromXML(XML xml)
        {
            base.ConstructFromXML(xml);

            m_track = (GGraph)GetChildAt(0);
            Init();
        }
        partial void Init();
    }
}