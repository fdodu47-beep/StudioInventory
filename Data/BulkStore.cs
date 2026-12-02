using FUStudioInventar.Models;

namespace FUStudioInventar.Data;

/// <summary>Sammelaktionen für mehrere Geräte (ab 1.28.0, Mehrfachauswahl im Gerätekatalog).</summary>
public partial class Database
{
    public void SetDevicesStatus(IEnumerable<long> ids, string status) => SetDevicesColumn(ids, "status", status);
    public void SetDevicesCategory(IEnumerable<long> ids, string category) => SetDevicesColumn(ids, "category", category);

    private void SetDevicesColumn(IEnumerable<long> ids, string column, string value)
    {
        if (column is not ("status" or "category")) throw new ArgumentException(column);
        using var c = Open();
        using var tx = c.BeginTransaction();
        var now = Now();
        foreach (var id in ids)
        {
            using var cmd = Cmd(c, tx, $"UPDATE devices SET {column}=$v, updated_at=$u WHERE id=$id", ("$v", value ?? ""), ("$u", now), ("$id", id));
            cmd.ExecuteNonQuery();
            if (column == "status" && value != Catalog.StatusLent)
            {
                using var ret = Cmd(c, tx, "UPDATE loans SET returned=$t WHERE device_id=$id AND returned=''", ("$t", now[..10]), ("$id", id));
                ret.ExecuteNonQuery();
            }
        }
        tx.Commit();
    }

    public void SetFavorites(IEnumerable<long> ids, bool fav)
    {
        foreach (var id in ids) SetFavorite(id, fav);
    }
}
