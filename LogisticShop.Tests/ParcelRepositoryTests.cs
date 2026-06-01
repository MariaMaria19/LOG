using LogisticShop.Server.Repositories;
using LogisticShop.Shared.Models;
using Xunit;

namespace LogisticShop.Tests
{
    public class ParcelRepositoryTests
    {
        [Fact]
        public void Add_ShouldAddParcelToDatabase()
        {
            using var context = TestDbContextFactory.CreateInMemoryDbContext();
            var repository = new ParcelRepository(context);
            var parcel = new Parcel
            {
                TrackingNumber = "TEST001",
                SenderName = "Тестовый отправитель",
                ReceiverName = "Тестовый получатель",
                CityFrom = "Москва",
                CityTo = "СПб",
                Weight = 1.5,
                Description = "Тест",
                Status = "В пути",
                CreatedDate = DateTime.Now
            };

            repository.Add(parcel);

            Assert.Single(context.Parcels);
            Assert.Equal("TEST001", context.Parcels.Single().TrackingNumber);
        }

        [Fact]
        public void Delete_ShouldRemoveParcelFromDatabase()
        {
            using var context = TestDbContextFactory.CreateInMemoryDbContext();
            var repository = new ParcelRepository(context);
            var parcel = new Parcel
            {
                TrackingNumber = "DELETE001",
                SenderName = "Тест",
                ReceiverName = "Тест",
                CityFrom = "Москва",
                CityTo = "СПб",
                Weight = 1,
                Description = "Тест",
                Status = "Ожидает",
                CreatedDate = DateTime.Now
            };
            repository.Add(parcel);

            Assert.Single(context.Parcels);

            repository.Delete(parcel.Id);

            Assert.Empty(context.Parcels);
        }

        [Fact]
        public void Search_ShouldFindParcelByTrackingNumber()
        {
            using var context = TestDbContextFactory.CreateInMemoryDbContext();
            var repository = new ParcelRepository(context);
            repository.Add(new Parcel { TrackingNumber = "LOG001", SenderName = "Иван", ReceiverName = "Петр", CityFrom = "Москва", CityTo = "СПб", Weight = 1, Description = "Тест", Status = "Ожидает", CreatedDate = DateTime.Now });
            repository.Add(new Parcel { TrackingNumber = "LOG002", SenderName = "Анна", ReceiverName = "Мария", CityFrom = "Нск", CityTo = "Ект", Weight = 2, Description = "Тест", Status = "Ожидает", CreatedDate = DateTime.Now });

            var results = repository.Search("LOG001");

            Assert.Single(results);
            Assert.Equal("LOG001", results[0].TrackingNumber);
        }

        [Fact]
        public void GetAll_ShouldReturnAllParcels()
        {
            using var context = TestDbContextFactory.CreateInMemoryDbContext();
            var repository = new ParcelRepository(context);
            repository.Add(new Parcel { TrackingNumber = "LOG001", SenderName = "Иван", ReceiverName = "Петр", CityFrom = "Москва", CityTo = "СПб", Weight = 1, Description = "Тест", Status = "Ожидает", CreatedDate = DateTime.Now });
            repository.Add(new Parcel { TrackingNumber = "LOG002", SenderName = "Анна", ReceiverName = "Мария", CityFrom = "Нск", CityTo = "Ект", Weight = 2, Description = "Тест", Status = "Ожидает", CreatedDate = DateTime.Now });

            var all = repository.GetAll();

            Assert.Equal(2, all.Count);
        }
    }
}