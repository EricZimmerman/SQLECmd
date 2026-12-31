using System.Collections.Generic;
using System.Data.SQLite;
using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using SQLECmd;

namespace SQLMaps.Test;

/// <summary>
///     Runs the query of a shipped browser map against a small database with the columns it reads
/// </summary>
[TestFixture]
[NonParallelizable]
public class BrowserMapTests
{
    private static List<string> Column(string mapId, string column, string setup)
    {
        NativeSqlite.Setup();
        SqlMap.LoadMaps(MapTests.ShippedMaps).Should().BeFalse();

        using var connection = new SQLiteConnection("Data Source=:memory:");
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = setup;
        command.ExecuteNonQuery();

        command.CommandText = SqlMap.MapFiles[mapId].Queries.Single().Query;
        using var reader = command.ExecuteReader();
        var values = new List<string>();
        while (reader.Read())
        {
            values.Add(reader[column].ToString());
        }

        return values;
    }

    [Test]
    public void ChromiumDownloadOpenedIsAFlag()
    {
        Column("0B575BCF-ADE3-44E5-8162-EB52A96C2B06", "Opened", @"
CREATE TABLE downloads (id, guid, current_path, target_path, original_mime_type, received_bytes, total_bytes, start_time,
    end_time, opened, last_access_time, last_modified, state, danger_type, interrupt_reason, referrer, site_url, tab_url, tab_referrer_url);
CREATE TABLE downloads_url_chains (id, chain_index, url);
INSERT INTO downloads (id, opened) VALUES (1, 0), (2, 1);
INSERT INTO downloads_url_chains VALUES (1, 0, 'http://a/'), (2, 0, 'http://b/');").Should().Equal("No", "Yes");
    }

    [Test]
    public void FirefoxCookieExpiryIsInSecondsOrMilliseconds()
    {
        // seconds up to Firefox 141, milliseconds since 142
        Column("7BE83590-8260-4C8A-9B75-C5F82290EBC2", "Expiration", @"
CREATE TABLE moz_cookies (id, host, name, value, creationTime, lastAccessed, expiry, isSecure, isHttpOnly);
INSERT INTO moz_cookies (id, expiry) VALUES (1, 1801131630), (2, 1801131630000), (3, 253402300799);")
            .Should().Equal("2027-01-28 10:20:30", "2027-01-28 10:20:30", "9999-12-31 23:59:59");
    }

    [TestCase(0)]
    [TestCase(3)]
    public void ChromiumPredictorRowsAreListedOnce(int redirects)
    {
        Column("ECCA7EC3-3C7D-4C79-A394-091E7D7F4F97", "UserText", @"
CREATE TABLE network_action_predictor (id, user_text, url, number_of_hits, number_of_misses);
CREATE TABLE resource_prefetch_predictor_host_redirect (key, proto);
INSERT INTO network_action_predictor VALUES ('a', 'exa', 'http://example.com/', 2, 0), ('b', 'exam', 'http://example.com/', 1, 1);"
            + string.Concat(Enumerable.Range(0, redirects).Select(t => $"INSERT INTO resource_prefetch_predictor_host_redirect VALUES ('host{t}', x'00');")))
            .Should().Equal("exa", "exam");
    }
}
