using BlazorApp.Logger.Client.Entities;
using BlazorApp.Logger.Client.Interfaces;
using Microsoft.Data.Sqlite;
using System.Text.Json;

namespace BlazorApp.Logger.Client.Logger
{
    public class SQLiteSink : ILogSink
    {
        private readonly string _conn;

        public SQLiteSink(string conn)
        {
            _conn = conn;
            Init();
        }

        private void Init()
        {
            using var con = new SqliteConnection(_conn);
            con.Open();
            var cmd = con.CreateCommand();
            cmd.CommandText = @"
            CREATE TABLE IF NOT EXISTS Logs (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Timestamp TEXT,
                Module TEXT,
                User TEXT,
                Action TEXT,
                Level TEXT,
                Payload TEXT
            );";
            cmd.ExecuteNonQuery();
        }

        public async Task WriteAsync(LogEventDto evt, CancellationToken ct = default)
        {
            using var con = new SqliteConnection(_conn);
            await con.OpenAsync();
            var cmd = con.CreateCommand();
            cmd.CommandText = "INSERT INTO Logs (Timestamp, Module, User, Action, Level, Payload) VALUES (@t,@m,@u,@a,@l,@p)";
            cmd.Parameters.AddWithValue("@t", evt.TimestampUtc.ToString("O"));
            cmd.Parameters.AddWithValue("@m", evt.Module);
            cmd.Parameters.AddWithValue("@u", evt.User);
            cmd.Parameters.AddWithValue("@a", evt.Message);
            cmd.Parameters.AddWithValue("@l", evt.Level);
            cmd.Parameters.AddWithValue("@p", JsonSerializer.Serialize(evt.PayloadJson));
            await cmd.ExecuteNonQueryAsync();
        }
    }

}
