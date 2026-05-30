namespace DataAbyss.Data
{
    public interface IScannable
    {
#if UNITY_EDITOR
        public void Scan();
#endif
    }
}