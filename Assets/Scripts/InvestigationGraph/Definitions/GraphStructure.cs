namespace ProjectSingularity.Dialogues.InvestigationGraph
{
    public enum NodeType
    {
        Info,
        Issue
    }
    
    public enum IssueState
    {
        Hidden,
        Discovered,
        Pursuable,
        Resolved
    }
    public enum InfoState
    {
        Hidden,
        Opened
    }
}