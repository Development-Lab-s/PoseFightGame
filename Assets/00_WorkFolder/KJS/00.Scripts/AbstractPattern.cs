namespace _00_WorkFolder.KJS._00.Scripts
{
    public abstract class AbstractPattern
    {
        public int Timing { get; set; }
        
        protected abstract void Apply(int timing);
    }
}