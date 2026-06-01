namespace LogisticShop.Shared.Models
{
    public class Parcel
    {
        public int Id { get; set; }
        public string TrackingNumber { get; set; } = string.Empty;
        public string SenderName { get; set; } = string.Empty;
        public string ReceiverName { get; set; } = string.Empty;
        public string CityFrom { get; set; } = string.Empty;
        public string CityTo { get; set; } = string.Empty;
        public double Weight { get; set; }
        public string Description { get; set; } = string.Empty;
        public string Status { get; set; } = "Ожидает отправки";
        public DateTime CreatedDate { get; set; }
    }
}