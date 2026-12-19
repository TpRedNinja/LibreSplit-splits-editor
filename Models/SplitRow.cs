using System.Text.Json.Nodes;

namespace LibreSplitEditor;

// One split (one line in the grid). Times are kept as text so the user can type freely.
public class SplitRow
{
    public string Title { get; set; } = "";
    public string Icon { get; set; } = "";
    public string TimeReal { get; set; } = "";
    public string TimeGame { get; set; } = "";
    public string BestTimeReal { get; set; } = "";
    public string BestTimeGame { get; set; } = "";
    public string BestSegmentReal { get; set; } = "";
    public string BestSegmentGame { get; set; } = "";

    // The original JSON of this split, so keys this editor does not know about survive saving.
    public JsonObject? Raw { get; set; }
}
