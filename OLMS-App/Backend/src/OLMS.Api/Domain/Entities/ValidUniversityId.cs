namespace OLMS.Api.Domain.Entities;

public class ValidUniversityId
{
    public string UniversityId { get; set; } = string.Empty;
    public string StudentName { get; set; } = string.Empty;
    public bool Registered { get; set; }
}
