using System.Globalization;
using Microsoft.Data.Sqlite;

namespace FUStudioInventar.Data;

/// <summary>Eingang für Wünsche vom Handy (ab 1.36.0, Telegram): noch nicht übernommene Nachrichten.</summary>
public partial class Database
{
    private static void EnsureWishInboxSchema(SqliteConnection c)
    {
        using var cmd = Cmd(c, null, @"
CREATE TABLE IF NOT EXISTS wish_inbox(
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    received TEXT NOT NULL DEFAULT '',
    source TEXT NOT NULL DEFAULT 'telegram',
    text TEXT NOT NULL DEFAULT '',
    url TEXT NOT NULL DEFAULT '',
    name TEXT NOT NULL DEFAULT '',
    price REAL NULL,
    done INTEGER NOT NULL DEFAULT 0
);");
        cmd.ExecuteNonQuery();
    }

    public List<Models.WishInboxItem> GetWishInbox()
    {
        var list = new List<Models.WishInboxItem>();
        using var c = Open();
        using var cmd = Cmd(c, null, "SELECT * FROM wish_inbox WHERE done=0 ORDER BY id");
        using var r = cmd.ExecuteReader();
        while (r.Read())
            list.Add(new Models.WishInboxItem
            {
                Id = L(r, "id"), Received = S(r, "received"), Source = S(r, "source"), Text = S(r, "text"), Url = S(r, "url"),
                Name = S(r, "name"), Price = Dbl(r, "price")
            });
        return list;
    }

    public int WishInboxCount()
    {
        using var c = Open();
        using var cmd = Cmd(c, null, "SELECT COUNT(*) FROM wish_inbox WHERE done=0");
        return Convert.ToInt32(cmd.ExecuteScalar(), CultureInfo.InvariantCulture);
    }

    public void AddWishInbox(Models.WishInboxItem i)
    {
        using var c = Open();
        using var cmd = Cmd(c, null, "INSERT INTO wish_inbox(received,source,text,url,name,price) VALUES($r,$s,$t,$u,$n,$p)",
            ("$r", i.Received ?? ""), ("$s", i.Source ?? "telegram"), ("$t", i.Text ?? ""), ("$u", i.Url ?? ""), ("$n", i.Name ?? ""), ("$p", (object)i.Price));
        cmd.ExecuteNonQuery();
    }

    /// <summary>Eintrag erledigt (übernommen oder verworfen).</summary>
    public void CloseWishInbox(long id)
    {
        using var c = Open();
        using var cmd = Cmd(c, null, "UPDATE wish_inbox SET done=1 WHERE id=$id", ("$id", id));
        cmd.ExecuteNonQuery();
    }
}
