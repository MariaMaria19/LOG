using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using LogisticShop.Server.Data;
using LogisticShop.Server.Services;
using LogisticShop.Shared.Dtos;
using LogisticShop.Shared.Models;
using LogisticShop.Server.Repositories;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace LogisticShop.Server
{
    class Program
    {
        private static AppDbContext _db = new AppDbContext();

        static void Main(string[] args)
        {
            _db.Database.EnsureCreated();

            // Добавляем тестовые посылки
            if (!_db.Parcels.Any())
            {
                _db.Parcels.Add(new Parcel
                {
                    TrackingNumber = "LOG000001",
                    SenderName = "Иван Петров",
                    ReceiverName = "Мария Сидорова",
                    CityFrom = "Москва",
                    CityTo = "Санкт-Петербург",
                    Weight = 2.5,
                    Description = "Документы",
                    Status = "В пути",
                    CreatedDate = DateTime.Now
                });
                _db.Parcels.Add(new Parcel
                {
                    TrackingNumber = "LOG000002",
                    SenderName = "Анна Иванова",
                    ReceiverName = "Петр Смирнов",
                    CityFrom = "Новосибирск",
                    CityTo = "Екатеринбург",
                    Weight = 5.0,
                    Description = "Подарки",
                    Status = "Ожидает отправки",
                    CreatedDate = DateTime.Now
                });
                _db.SaveChanges();
                Console.WriteLine("Добавлены тестовые посылки!");
            }

            var server = new TcpListener(IPAddress.Any, 8888);
            server.Start();

            Console.WriteLine("=== ЛОГИСТИКА - СЕРВЕР ЗАПУЩЕН ===");
            Console.WriteLine("Порт: 8888");
            Console.WriteLine("Ожидание подключений...\n");

            while (true)
            {
                var client = server.AcceptTcpClient();
                Console.WriteLine($"[+] Подключился клиент");
                new Thread(() => HandleClient(client)).Start();
            }
        }

        static void HandleClient(TcpClient client)
        {
            using var stream = client.GetStream();
            var buffer = new byte[4096];
            var bytesRead = stream.Read(buffer, 0, buffer.Length);
            var request = Encoding.UTF8.GetString(buffer, 0, bytesRead);
            Console.WriteLine($"Команда: {request}");
            var response = ProcessRequest(request);
            var responseBytes = Encoding.UTF8.GetBytes(response);
            stream.Write(responseBytes, 0, responseBytes.Length);
            client.Close();
            Console.WriteLine($"[-] Клиент отключился\n");
        }

        static string ProcessRequest(string request)
        {
            var parts = request.Split('|');
            var command = parts[0];
            var data = parts.Length > 1 ? parts[1] : "";

            switch (command)
            {
                case "AUTH": return Authenticate(data);
                case "GET_ALL": return GetAllParcels();
                case "ADD_ORM": return AddParcelOrm(data);
                case "ADD_SQL": return AddParcelSql(data);
                case "UPDATE_ORM": return UpdateParcelOrm(data);
                case "UPDATE_SQL": return UpdateParcelSql(data);
                case "DELETE_ORM": return DeleteParcelOrm(data);
                case "DELETE_SQL": return DeleteParcelSql(data);
                case "SEARCH_ORM": return SearchParcelsOrm(data);
                case "SEARCH_SQL": return SearchParcelsSql(data);
                default: return "ERROR|Неизвестная команда";
            }
        }

        static string Authenticate(string data)
        {
            if (data.StartsWith("{")) data = data.Substring(1);
            var authReq = JsonSerializer.Deserialize<AuthRequest>(data);
            if (authReq == null) return "AUTH_FAILED";
            var user = _db.Users.FirstOrDefault(u => u.Username == authReq.Username);
            if (user != null && user.PasswordHash == PasswordHasher.HashPassword(authReq.Password))
                return $"AUTH_SUCCESS|{JsonSerializer.Serialize(new AuthResponse { Success = true, Message = "OK", Role = user.Role })}";
            return "AUTH_FAILED";
        }

        // ========== ORM МЕТОДЫ (через репозиторий) ==========
        static string GetAllParcels()
        {
            var repository = new ParcelRepository(_db);
            var parcels = repository.GetAll();
            return $"DATA|{JsonSerializer.Serialize(parcels)}";
        }

        static string AddParcelOrm(string data)
        {
            var parcel = JsonSerializer.Deserialize<Parcel>(data);
            var repository = new ParcelRepository(_db);
            repository.Add(parcel!);
            return "SUCCESS|Посылка добавлена (ORM)";
        }

        static string UpdateParcelOrm(string data)
        {
            var parcel = JsonSerializer.Deserialize<Parcel>(data);
            var repository = new ParcelRepository(_db);
            repository.Update(parcel!);
            return "SUCCESS|Посылка обновлена (ORM)";
        }

        static string DeleteParcelOrm(string id)
        {
            var repository = new ParcelRepository(_db);
            repository.Delete(int.Parse(id));
            return "SUCCESS|Посылка удалена (ORM)";
        }

        static string SearchParcelsOrm(string searchTerm)
        {
            var repository = new ParcelRepository(_db);
            var results = repository.Search(searchTerm ?? "");
            return $"DATA|{JsonSerializer.Serialize(results)}";
        }

        // ========== SQL МЕТОДЫ ==========
        static string AddParcelSql(string data)
        {
            var parcel = JsonSerializer.Deserialize<Parcel>(data);
            using var conn = new SqliteConnection("Data Source=logistic.db");
            conn.Open();
            var cmd = new SqliteCommand(
                @"INSERT INTO Parcels (TrackingNumber, SenderName, ReceiverName, CityFrom, CityTo, Weight, Description, Status, CreatedDate) 
                  VALUES (@tn, @sn, @rn, @cf, @ct, @w, @d, @s, @cd)",
                conn);
            cmd.Parameters.AddWithValue("@tn", parcel!.TrackingNumber);
            cmd.Parameters.AddWithValue("@sn", parcel.SenderName);
            cmd.Parameters.AddWithValue("@rn", parcel.ReceiverName);
            cmd.Parameters.AddWithValue("@cf", parcel.CityFrom);
            cmd.Parameters.AddWithValue("@ct", parcel.CityTo);
            cmd.Parameters.AddWithValue("@w", parcel.Weight);
            cmd.Parameters.AddWithValue("@d", parcel.Description);
            cmd.Parameters.AddWithValue("@s", parcel.Status);
            cmd.Parameters.AddWithValue("@cd", DateTime.Now);
            cmd.ExecuteNonQuery();
            return "SUCCESS|Посылка добавлена (SQL)";
        }

        static string UpdateParcelSql(string data)
        {
            var parcel = JsonSerializer.Deserialize<Parcel>(data);
            using var conn = new SqliteConnection("Data Source=logistic.db");
            conn.Open();
            var cmd = new SqliteCommand(
                @"UPDATE Parcels SET TrackingNumber=@tn, SenderName=@sn, ReceiverName=@rn, 
                  CityFrom=@cf, CityTo=@ct, Weight=@w, Description=@d, Status=@s WHERE Id=@id",
                conn);
            cmd.Parameters.AddWithValue("@id", parcel!.Id);
            cmd.Parameters.AddWithValue("@tn", parcel.TrackingNumber);
            cmd.Parameters.AddWithValue("@sn", parcel.SenderName);
            cmd.Parameters.AddWithValue("@rn", parcel.ReceiverName);
            cmd.Parameters.AddWithValue("@cf", parcel.CityFrom);
            cmd.Parameters.AddWithValue("@ct", parcel.CityTo);
            cmd.Parameters.AddWithValue("@w", parcel.Weight);
            cmd.Parameters.AddWithValue("@d", parcel.Description);
            cmd.Parameters.AddWithValue("@s", parcel.Status);
            cmd.ExecuteNonQuery();
            return "SUCCESS|Посылка обновлена (SQL)";
        }

        static string DeleteParcelSql(string id)
        {
            using var conn = new SqliteConnection("Data Source=logistic.db");
            conn.Open();
            var cmd = new SqliteCommand("DELETE FROM Parcels WHERE Id=@id", conn);
            cmd.Parameters.AddWithValue("@id", int.Parse(id));
            cmd.ExecuteNonQuery();
            return "SUCCESS|Посылка удалена (SQL)";
        }

        static string SearchParcelsSql(string searchTerm)
        {
            using var conn = new SqliteConnection("Data Source=logistic.db");
            conn.Open();
            var cmd = new SqliteCommand(
                @"SELECT * FROM Parcels WHERE TrackingNumber LIKE @s OR 
                  SenderName LIKE @s OR ReceiverName LIKE @s",
                conn);
            cmd.Parameters.AddWithValue("@s", $"%{searchTerm}%");
            using var reader = cmd.ExecuteReader();
            var results = new List<Parcel>();
            while (reader.Read())
            {
                results.Add(new Parcel
                {
                    Id = reader.GetInt32(0),
                    TrackingNumber = reader.GetString(1),
                    SenderName = reader.GetString(2),
                    ReceiverName = reader.GetString(3),
                    CityFrom = reader.GetString(4),
                    CityTo = reader.GetString(5),
                    Weight = reader.GetDouble(6),
                    Description = reader.GetString(7),
                    Status = reader.GetString(8),
                    CreatedDate = reader.GetDateTime(9)
                });
            }
            return $"DATA|{JsonSerializer.Serialize(results)}";
        }
    }
}