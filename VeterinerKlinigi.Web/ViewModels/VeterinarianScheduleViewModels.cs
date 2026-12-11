using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Web.ViewModels;

public record ScheduleServiceOption(int Id, string Name, bool IsActive, bool Selected);
public record ScheduleInterval(int Id, DayOfWeek DayOfWeek, TimeOnly StartTime, TimeOnly EndTime);
public record VeterinarianScheduleViewModel(int Id, string FullName, List<ScheduleServiceOption> Services, List<ScheduleInterval> Intervals);

public class AvailabilityFormViewModel
{
    [Required(ErrorMessage = "Gün seçiniz.")]
    [EnumDataType(typeof(DayOfWeek))]
    [Display(Name = "Gün")]
    public DayOfWeek? DayOfWeek { get; set; }
    [Required(ErrorMessage = "Başlangıç saati zorunludur.")]
    [DataType(DataType.Time)]
    [Display(Name = "Başlangıç")]
    public TimeOnly? StartTime { get; set; }
    [Required(ErrorMessage = "Bitiş saati zorunludur.")]
    [DataType(DataType.Time)]
    [Display(Name = "Bitiş")]
    public TimeOnly? EndTime { get; set; }
}
