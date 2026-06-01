using LogisticShop.Server.Data;
using LogisticShop.Shared.Models;

namespace LogisticShop.Server.Repositories
{
    public class ParcelRepository : IParcelRepository
    {
        private readonly AppDbContext _db;

        public ParcelRepository(AppDbContext db)
        {
            _db = db;
        }

        public List<Parcel> GetAll()
        {
            return _db.Parcels.ToList();
        }

        public Parcel? GetById(int id)
        {
            return _db.Parcels.Find(id);
        }

        public void Add(Parcel parcel)
        {
            _db.Parcels.Add(parcel);
            _db.SaveChanges();
        }

        public void Update(Parcel parcel)
        {
            _db.Parcels.Update(parcel);
            _db.SaveChanges();
        }

        public void Delete(int id)
        {
            var parcel = _db.Parcels.Find(id);
            if (parcel != null)
            {
                _db.Parcels.Remove(parcel);
                _db.SaveChanges();
            }
        }

        public List<Parcel> Search(string searchTerm)
        {
            return _db.Parcels
                .Where(p => p.TrackingNumber.Contains(searchTerm) ||
                           p.SenderName.Contains(searchTerm) ||
                           p.ReceiverName.Contains(searchTerm))
                .ToList();
        }
    }
}