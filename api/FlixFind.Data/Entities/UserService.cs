namespace FlixFind.Data.Entities;

/// <summary>A streaming service a person subscribes to.</summary>
public sealed class UserService
{
    public int UserId { get; set; }
    public short ServiceId { get; set; }
}
