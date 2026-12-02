namespace Stack64.Web;

// SUMMARY:
// One choice in the Speed menu: how many instructions run per frame (about 60 frames a
// second), and the label shown for it.
public class SpeedOption
{
    public string Label { get; }
    public long StepsPerFrame { get; }

    public SpeedOption(string label, long stepsPerFrame)
    {
        Label = label;
        StepsPerFrame = stepsPerFrame;
    }
}
