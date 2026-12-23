namespace Game.Presentation.ViewModels
{
    public enum CreatingPose
    {
        Filming,
        Editing,
        Celebrating,
    }

    public sealed class CreatingViewModel
    {
        public CreatingPose Pose { get; set; } = CreatingPose.Filming;
        public float Progress { get; set; }
        public string TopicName { get; set; }
    }
}
