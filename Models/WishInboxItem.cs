namespace FUStudioInventar.Models;

/// <summary>Wunsch, der vom Handy angekommen ist (Telegram) und noch übernommen oder verworfen werden muss.</summary>
public class WishInboxItem
{
    public long Id { get; set; }
    /// <summary>Eingang „yyyy-MM-dd HH:mm:ss“.</summary>
    public string Received { get; set; } = "";
    public string Source { get; set; } = "telegram";
    /// <summary>Ganze Nachricht.</summary>
    public string Text { get; set; } = "";
    /// <summary>Erster Link in der Nachricht (z. B. Thomann-Produktseite).</summary>
    public string Url { get; set; } = "";
    /// <summary>Text ohne Link und Preisangabe – wird zum Namen des Wunsches.</summary>
    public string Name { get; set; } = "";
    /// <summary>Zielpreis aus „bis 650 €“, „max. 650“ oder „650 €“.</summary>
    public double? Price { get; set; }
}
