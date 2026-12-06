using System.ComponentModel.DataAnnotations;

namespace CampusResourceBooking.Web.Models;
public class ResourceDto
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public string Category { get; set; } = "";
    public string Location { get; set; } = "";
    public int Capacity { get; set; }
    public string? ImageUrl { get; set; }
}

public class AvailabilityDto
{
    public int ResourceId { get; set; }
    public DateOnly Date { get; set; }
    public List<TimeSlotDto> BusySlots { get; set; } = new();
    public List<TimeSlotDto> FreeSlots { get; set; } = new();
}

public record TimeSlotDto(DateTime Start, DateTime End);
public class ResourceForm
{
    [Required, StringLength(150, MinimumLength = 2)]
    public string Name { get; set; } = "";

    [StringLength(2000)]
    public string? Description { get; set; }

    [Required, StringLength(80)]
    public string Category { get; set; } = "";

    [Required, StringLength(150)]
    public string Location { get; set; } = "";

    [Range(1, 100000)]
    public int Capacity { get; set; } = 1;

    [Url, StringLength(500), Display(Name = "Image URL")]
    public string? ImageUrl { get; set; }
}

public class ResourceListVm
{
    public string? Search { get; set; }
    public string? Category { get; set; }

    [DataType(DataType.Date)]
    public DateOnly? Date { get; set; }
    public List<string> Categories { get; set; } = new();
    public List<ResourceDto> Resources { get; set; } = new();
}

public record ResourceDetailsVm(ResourceDto Resource, DateOnly Date, List<TimeSlotDto> FreeSlots, List<TimeSlotDto> BusySlots);
