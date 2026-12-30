namespace SifirAtik.Contracts
{
    public readonly struct DayStarted { public readonly int Day; public DayStarted(int day) { Day = day; } }
    public readonly struct HazardChanged
    {
        public readonly string Id; public readonly bool Active, Hidden;
        public HazardChanged(string id, bool active, bool hidden) { Id = id; Active = active; Hidden = hidden; }
    }
    public readonly struct ClubRequestOpened
    {
        public readonly string ClubId, GoalId; public readonly int Cost, DueDay;
        public ClubRequestOpened(string club, string goal, int cost, int due) { ClubId = club; GoalId = goal; Cost = cost; DueDay = due; }
    }
    public readonly struct ClubResult { public readonly string ClubId, GoalId; public readonly bool Success; public ClubResult(string club, string goal, bool ok) { ClubId = club; GoalId = goal; Success = ok; } }
    /// <summary>Paylaşım tetikleyicisi. Zone -1 ise olayın yeri yoktur.</summary>
    public readonly struct SocialTrigger { public readonly string Id, Subject; public readonly int Zone; public SocialTrigger(string id, int zone = -1, string subject = "") { Id = id; Zone = zone; Subject = subject; } }
    public readonly struct RobotBroke { public readonly string Name; public readonly int Zone; public RobotBroke(string name, int zone) { Name = name; Zone = zone; } }
}
