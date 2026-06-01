using LogisticShop.Shared.Models;

namespace LogisticShop.Server.Repositories
{
    public interface IParcelRepository
    {
        List<Parcel> GetAll();
        Parcel? GetById(int id);
        void Add(Parcel parcel);
        void Update(Parcel parcel);
        void Delete(int id);
        List<Parcel> Search(string searchTerm);
    }
}