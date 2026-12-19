namespace LibreSplitEditor;

public class SrcValue
{
    public string Id { get; set; } = "";
    public string Label { get; set; } = "";
    public override string ToString() => Label;
}

public class SrcVariable
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string DefaultValueId { get; set; } = "";
    public List<SrcValue> Values { get; set; } = new List<SrcValue>();
}

public class SrcCategory
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public List<SrcVariable> Variables { get; set; } = new List<SrcVariable>();
    public override string ToString() => Name;
}

public class SrcGame
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public List<SrcCategory> Categories { get; set; } = new List<SrcCategory>();
    public override string ToString() => Name;
}

// What the speedrun.com window hands back to the main window.
// The world record fields are null when no record was fetched.
public record SpeedrunResult(string Name, string Category, string? WorldRecordReal, string? WorldRecordGame, string? WorldRecordHolder);
