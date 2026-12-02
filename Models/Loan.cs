namespace FUStudioInventar.Models;

/// <summary>Ein Verleih: an wen, seit wann, Rückgabe bis, zurückgegeben am (leer = noch verliehen).</summary>
public class Loan
{
    public long Id { get; set; }
    public long DeviceId { get; set; }
    public string Person { get; set; } = "";
    public string Contact { get; set; } = "";
    /// <summary>Gespeichert als „yyyy-MM-dd“ (oder ungenauer, siehe Fmt.TryParseFlexDate).</summary>
    public string Since { get; set; } = "";
    public string Due { get; set; } = "";
    public string Returned { get; set; } = "";
    public string ReturnNote { get; set; } = "";
    public string PrevStatus { get; set; } = "";
    public string Notes { get; set; } = "";

    public bool IsOpen => string.IsNullOrEmpty(Returned);

    /// <summary>Rückgabe überfällig (Rückgabe-Datum liegt vor heute).</summary>
    public bool Overdue => IsOpen && Fmt.FlexDateStart(Due) is DateTime d && d.Date < DateTime.Today;
}
