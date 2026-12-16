namespace FlixFind.Data.Entities;

/// <summary>A content warning a person leaves out of their recommendations by default. A single run can adjust it.</summary>
public sealed class UserDefaultExclusion
{
    public int UserId { get; set; }
    public short ContentWarningId { get; set; }
}
