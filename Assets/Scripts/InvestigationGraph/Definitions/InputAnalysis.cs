namespace ProjectSingularity.Dialogues.InvestigationGraph
{
    public enum InputIntentType
    {
        SmallTalk,
        CollectInfo,
        MentionIssue,
        PursueIssue
    }

    public enum ConclusionStrength
    {
        None,
        Possibility,
        Likely,
        Confirmed
    }

    public enum IssueOutcomeType
    {
        NoMatch,
        DiscoverOnly,
        ResolveSuccess,
        ResolveFailed
    }

    public enum IssueFailureType
    {
        None,
        MissingPrerequisite,
        InsufficientSupport,
        ReasoningLeap,
        WrongTarget
    }
}