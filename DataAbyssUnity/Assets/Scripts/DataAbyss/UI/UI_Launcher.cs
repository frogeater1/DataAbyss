namespace UI
{
    public partial class UI_Launcher
    {
        public int test;

        partial void Init()
        {
            Persistence.Instance.uiLauncher = this;

            m_start.onClick.Set(async () => { await Persistence.Instance.LoadScene("Game"); });
        }
    }
}