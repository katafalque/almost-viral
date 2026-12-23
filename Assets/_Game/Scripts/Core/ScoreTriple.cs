namespace Game.Core
{
    public readonly struct ScoreTriple
    {
        public readonly int Creativity;
        public readonly int Freshness;
        public readonly int Visuals;

        public ScoreTriple(int creativity, int freshness, int visuals)
        {
            Creativity = creativity;
            Freshness = freshness;
            Visuals = visuals;
        }

        public int Sum => Creativity + Freshness + Visuals;
    }
}
